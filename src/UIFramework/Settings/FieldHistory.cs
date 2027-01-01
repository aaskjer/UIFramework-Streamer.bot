using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace UIFramework;

/// <summary>The unsaved changes of each page in the order they were made: what the footer's undo takes back, the last
/// one first. One step is what the user sees as one change: a text typed, a slider dragged, a dropdown gone through,
/// each box of a <c>multi</c> field and each name of a list for itself, a cell of a list or one row more or less. A
/// page put back to its defaults and everything a button's answer sets are one step as well.</summary>
/// <remarks>A step holds only fields that are still unsaved: what was saved, or reads again as it is saved, is no change
/// to take back (<see cref="Settle"/>). So a page without unsaved changes has nothing to undo. A preset, a transient field
/// that asks the project, is never unsaved itself: it goes back with the fields it set, and a step of presets alone is none
/// to take back. Any other transient field is left alone.</remarks>
internal sealed class FieldHistory
{
    private sealed class Step
    {
        // The field the user changed, which the next change of it goes on with; null where one act changed several.
        internal FrameworkElement Origin;
        // In a list: the cell that was typed in.
        internal (object Row, string Column) Cell;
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
    private bool _heldBack;

    /// <param name="pages">The window's pages, in the order <see cref="CanUndo"/> and <see cref="Undo"/> count them.</param>
    /// <param name="baseline">What each field holds saved; the window keeps it current.</param>
    /// <param name="presets">The keys of the presets.</param>
    internal FieldHistory(IReadOnlyList<UIElement> pages, Dictionary<object, string> baseline, ICollection<string> presets)
    {
        _baseline = baseline;
        _steps = new List<Step>[pages.Count];
        for (int i = 0; i < pages.Count; i++)
        {
            int page = i;
            _steps[i] = [];
            FieldBinding.VisitTree(pages[i], node =>
            {
                if (FieldBinding.ControlValue(node, true) is not string value || (FieldTag.Of(((FrameworkElement)node).Tag) is { Transient: true } tag && !presets.Contains(tag.Key)))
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
        string now = FieldBinding.ControlValue(field, true), was = _held[field];
        if (now == null || now == was)
            return;
        _held[field] = now;
        if (_quiet || StepFor(field, page, now) is not Step step)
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

    private Step StepFor(FrameworkElement field, int page, string now)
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
        (object Row, string Column) cell = field is ListEditor list ? list.TypedIn : default;
        if (_act == null && last != null && ReferenceEquals(last.Origin, field) && (GoesOn(field, last, cell) || Undoes(field, last, now)))
            return last;
        var step = new Step { Origin = _act == null ? field : null, Cell = cell };
        if (_act != null)
            _act[page] = step;
        steps.Add(step);
        return step;
    }

    // Whether a change belongs to the one before it in the same field. Boxes and names count one by one in the footer.
    private static bool GoesOn(FrameworkElement field, Step last, (object Row, string Column) cell)
    {
        if (field is ListEditor)
            return cell.Row != null && cell == last.Cell;
        var tag = FieldTag.Of(field.Tag);
        return tag != null && tag.Choices == null && !tag.Names;
    }

    // A box ticked and cleared again, a row added and taken out: no change, where a step of its own would bring it back.
    private static bool Undoes(FrameworkElement field, Step last, string now) =>
        last.Before.Count == 1 && ReferenceEquals(last.Before[0].Field, field) && last.Before[0].Was == now;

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
            if (own != null && (ReferenceEquals(own.Origin, field) || own.IndexOf(field) >= 0))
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

    /// <summary>A save went through. A field that was set again meanwhile is still unsaved, and what it goes back to is what
    /// is saved now.</summary>
    internal void Saved()
    {
        Settle();
        foreach (List<Step> steps in _steps)
        {
            steps.RemoveAll(step => !Unsaved(step));
            foreach (FrameworkElement field in steps.SelectMany(step => step.Before).Select(b => b.Field).Distinct().ToList())
                if (_baseline.TryGetValue(field, out string saved))
                    StartFrom(field, saved);
        }
    }

    /// <summary>What a field is unsaved against is <paramref name="saved"/> now: its first change goes back to that.</summary>
    internal void StartFrom(FrameworkElement field, string saved)
    {
        if (!_pageOf.TryGetValue(field, out int page))
            return;
        var changes = _steps[page].Where(step => step.IndexOf(field) >= 0).ToList();
        if (changes.Count == 0)
            return;
        int first = Math.Max(0, changes.FindLastIndex(step => step.Before[step.IndexOf(field)].Was == saved));
        changes[first].Before[changes[first].IndexOf(field)] = (field, saved);
        foreach (Step older in changes.Take(first))
        {
            older.Before.RemoveAt(older.IndexOf(field));
            if (older.Before.Count == 0)
                _steps[page].Remove(older);
        }
    }

    // Presets alone are no unsaved change.
    private static bool Unsaved(Step step) => step.Before.Any(b => FieldTag.Of(b.Field.Tag)?.Transient != true);

    /// <summary>Whether the page has a change to take back.</summary>
    internal bool CanUndo(int page) => page >= 0 && page < _steps.Length && _steps[page].Any(Unsaved);

    /// <summary>Whether <see cref="Undo"/> is at work: the project is not asked about what it puts back, or the answer
    /// would set the other fields anew.</summary>
    internal bool PuttingBack { get; private set; }

    /// <summary>A field went straight back to what it held: a list whose rows it names has unsaved changes.</summary>
    internal void HeldBack() => _heldBack = true;

    /// <summary>Takes back the page's last change and returns the fields that read otherwise now, each with what it held
    /// until then; none when there was nothing to take back. A field that cannot take its old value (an option the project
    /// no longer offers) is passed over, and the change before it goes instead. One that is held back
    /// (<see cref="HeldBack"/>) stays the last change, for when it is free. With the last change of the page every preset
    /// stands again where it stood before the first.</summary>
    internal List<(FrameworkElement Field, string Was)> Undo(int page)
    {
        List<Step> steps = _steps[page];
        var undone = new List<(FrameworkElement Field, string Was)>();
        bool free = true;
        while (free && undone.Count == 0 && CanUndo(page))
        {
            bool unsaved = Unsaved(steps.Last());
            List<(FrameworkElement Field, string Was)> changed = PutLastBack(steps, out free);
            if (unsaved)
                undone = changed;
        }
        while (free && !CanUndo(page) && steps.Count > 0)
            PutLastBack(steps, out free);
        return undone;
    }

    // Puts back what the last step changed and takes the step away, but for what is held back.
    private List<(FrameworkElement Field, string Was)> PutLastBack(List<Step> steps, out bool free)
    {
        Step step = steps.Last();
        steps.Remove(step);
        var held = step.Before.Select(b => (b.Field, Was: _held[b.Field])).ToList();
        _heldBack = false;
        PuttingBack = true;
        try
        {
            Quietly(() =>
            {
                foreach ((FrameworkElement field, string was) in step.Before)
                    FieldBinding.Put(field, was);
            });
        }
        finally
        {
            PuttingBack = false;
        }
        var changed = held.Where(h => _held[h.Field] != h.Was).ToList();
        free = !_heldBack;
        if (_heldBack)
        {
            step.Before.RemoveAll(b => changed.Any(c => ReferenceEquals(c.Field, b.Field)));
            if (step.Before.Count > 0)
                steps.Add(step);
        }
        return changed;
    }
}
