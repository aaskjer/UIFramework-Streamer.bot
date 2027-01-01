using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>The unsaved changes of each page in the order they were made: what the footer's undo takes back, the last
/// one first. One step is what the user sees as one change: a text typed, a slider dragged, a dropdown gone through,
/// each box of a <c>multi</c> field and each name of a list for itself, a cell of a list or one row more or less. A
/// page put back to its defaults and everything a button's answer sets are one step as well.</summary>
/// <remarks>A step holds only fields that are still unsaved: what was saved, or reads again as it is saved, is no change
/// to take back (<see cref="Settle"/>). So a page without unsaved changes has no steps.</remarks>
internal sealed class FieldHistory
{
    private sealed class Step
    {
        // The field the user changed, which the next change of it goes on with; null where one act changed several.
        internal FrameworkElement Origin;
        // In a list: the row and the column that was typed in.
        internal string Cell;
        // What each field held before, in the order they changed.
        internal readonly List<(FrameworkElement Field, string Was)> Before = [];

        internal int IndexOf(FrameworkElement field) => Before.FindIndex(b => ReferenceEquals(b.Field, field));
    }

    private readonly List<Step>[] _steps;
    private readonly Dictionary<object, int> _pageOf = [];
    private readonly Dictionary<object, string> _held = [];
    private readonly Dictionary<object, string> _baseline;
    // While one act changes several fields: its step on each page it reaches.
    private Dictionary<int, Step> _act;
    // While the answer of a panel that follows all fields sets some.
    private bool _follows;
    private bool _quiet;

    /// <param name="pages">The window's pages, in the order <see cref="CanUndo"/> and <see cref="Undo"/> count them.</param>
    /// <param name="baseline">What each field holds saved; the window keeps it current.</param>
    internal FieldHistory(IReadOnlyList<UIElement> pages, Dictionary<object, string> baseline)
    {
        _baseline = baseline;
        _steps = new List<Step>[pages.Count];
        for (int i = 0; i < pages.Count; i++)
        {
            int page = i;
            _steps[i] = [];
            FieldBinding.VisitTree(pages[i], node =>
            {
                if (FieldBinding.ControlValue(node) is not string value)
                    return;
                _pageOf[node] = page;
                _held[node] = value;
            });
        }
    }

    /// <summary>A field changed, or may have.</summary>
    internal void Note(FrameworkElement field)
    {
        if (field == null || !_pageOf.TryGetValue(field, out int page))
            return;
        string now = FieldBinding.ControlValue(field), was = _held[field];
        if (now == null || now == was)
            return;
        _held[field] = now;
        if (_quiet || StepFor(field, page, was, now) is not Step step)
            return;
        int at = step.IndexOf(field);
        if (at < 0)
            step.Before.Add((field, was));
        // There and back: no change.
        else if (step.Before[at].Was == now)
        {
            step.Before.RemoveAt(at);
            if (step.Before.Count == 0)
                _steps[page].Remove(step);
        }
    }

    private Step StepFor(FrameworkElement field, int page, string was, string now)
    {
        List<Step> steps = _steps[page];
        Step last = steps.LastOrDefault();
        if (_act != null && _act.TryGetValue(page, out Step open))
        {
            // Settled in the middle of the act, when all it had changed so far reads as it is saved.
            if (!steps.Contains(open))
                steps.Add(open);
            return open;
        }
        // Such a panel asks by itself, also after an undo: as a step of its own, its `set` would come back each time it
        // was taken back, and no earlier change would ever be reached.
        if (_act == null && _follows)
            return last;
        string cell = field is ListEditor ? CellOf(was, now) : null;
        if (_act == null && last != null && ReferenceEquals(last.Origin, field) && GoesOn(field, last, cell))
            return last;
        var step = new Step { Origin = _act == null ? field : null, Cell = cell };
        if (_act != null)
            _act[page] = step;
        steps.Add(step);
        return step;
    }

    // Whether a change belongs to the one before it in the same field. Boxes and names count one by one in the footer.
    private static bool GoesOn(FrameworkElement field, Step last, string cell)
    {
        if (field is ListEditor)
            return cell != null && cell == last.Cell;
        var tag = FieldTag.Of(field.Tag);
        return tag != null && tag.Choices == null && !tag.Names;
    }

    // The row and the column of the one cell two states of a list differ in, a row begun by typing included; null for
    // anything else: a row added, taken out or moved, all of them replaced.
    private static string CellOf(string was, string now)
    {
        var before = (JArray)JsonText.Parse(was);
        var after = (JArray)JsonText.Parse(now);
        if (after.Count != before.Count && after.Count != before.Count + 1)
            return null;
        string cell = null;
        for (int i = 0; i < after.Count; i++)
        {
            JToken old = i < before.Count ? before[i] : null;
            if (JToken.DeepEquals(old, after[i]))
                continue;
            if (cell != null || after[i] is not JObject row)
                return null;
            List<string> columns = old is JObject had
                ? row.Properties().Select(p => p.Name).Union(had.Properties().Select(p => p.Name)).Where(name => !JToken.DeepEquals(row[name], had[name])).ToList()
                : row.Properties().Where(p => !Blank(p.Value)).Select(p => p.Name).ToList();
            if (columns.Count != 1)
                return null;
            cell = $"{i}/{columns[0]}";
        }
        return cell;
    }

    private static bool Blank(JToken value) =>
        value.Type == JTokenType.Boolean ? !(bool)value : value is JValue && string.IsNullOrWhiteSpace(FieldBinding.Invariant(value));

    /// <summary>What <paramref name="change"/> does to the fields is one step, on each page it reaches.</summary>
    internal void Together(Action change)
    {
        Dictionary<int, Step> outer = _act;
        _act ??= [];
        try
        {
            change();
        }
        finally
        {
            _act = outer;
        }
    }

    /// <summary>The project's answer to a change sets fields, without a click that asked for it. It goes with the change of
    /// <paramref name="field"/>, the field that asks, when that is the last one; with none (a panel that follows all
    /// fields) it goes with whatever came last, and is no step where there is nothing.</summary>
    internal void Following(FrameworkElement field, Action change)
    {
        if (field == null)
        {
            bool follows = _follows;
            _follows = true;
            try
            {
                change();
            }
            finally
            {
                _follows = follows;
            }
            return;
        }
        // The field's own change first: the answer may be here before the window has heard of it.
        Note(field);
        Step own = _pageOf.TryGetValue(field, out int page) ? _steps[page].LastOrDefault() : null;
        // What the answer sets elsewhere (on another page, or after a later change) is one step.
        Together(() =>
        {
            if (own != null && ReferenceEquals(own.Origin, field))
                _act[page] = own;
            change();
        });
    }

    /// <summary>Changes that are nobody's to take back: rows the project handed over.</summary>
    internal void Quietly(Action change)
    {
        bool quiet = _quiet;
        _quiet = true;
        try
        {
            change();
        }
        finally
        {
            _quiet = quiet;
        }
    }

    /// <summary>Lets go of what is saved by now, or reads again as it is saved.</summary>
    internal void Settle()
    {
        foreach (List<Step> steps in _steps)
            for (int i = steps.Count - 1; i >= 0; i--)
            {
                steps[i].Before.RemoveAll(b => _baseline.TryGetValue(b.Field, out string saved) && saved == _held[b.Field]);
                if (steps[i].Before.Count == 0)
                    steps.RemoveAt(i);
            }
    }

    /// <summary>Whether the page has a change to take back.</summary>
    internal bool CanUndo(int page) => page >= 0 && page < _steps.Length && _steps[page].Count > 0;

    /// <summary>Takes back the page's last change and returns the fields that read otherwise now; none when there was
    /// nothing to take back. A field that cannot take its old value (an option the project no longer offers) is passed
    /// over, and the change before it goes instead.</summary>
    internal List<FrameworkElement> Undo(int page)
    {
        var undone = new List<FrameworkElement>();
        while (undone.Count == 0 && CanUndo(page))
        {
            Step step = _steps[page].Last();
            _steps[page].Remove(step);
            var held = step.Before.Select(b => _held[b.Field]).ToList();
            // The field that asks the project comes first, so what its answer sets is put back after it.
            Quietly(() =>
            {
                foreach ((FrameworkElement field, string was) in step.Before)
                    FieldBinding.Put(field, was);
            });
            for (int i = 0; i < step.Before.Count; i++)
                if (_held[step.Before[i].Field] != held[i])
                    undone.Add(step.Before[i].Field);
        }
        return undone;
    }
}
