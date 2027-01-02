using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// The customise mode: fields get a grip and a menu (rename, hide, move, reset), rail entries too (rename,
/// icon, hide, reset), both can be dragged to reorder or a field dropped on a page. A section moves by its
/// heading, with all its fields, and can stand beside another. Every change goes into the layout file at once
/// and the window rebuilds from the four layers; the names the user gives go into a language of their own
/// (<see cref="OwnLanguage"/>). Values cannot be edited while the mode is on; that keeps "where it sits" apart
/// from "what it is".
/// </summary>
public static class Customize
{
    private const string FieldFormat = "UIFramework.Field";
    private const string PageFormat = "UIFramework.Page";
    // A whole section, by the key of its first field.
    private const string SectionFormat = "UIFramework.Section";
    // The layout file of the window a drag started in: with two games' windows open, a field or page dragged
    // from one is not dropped into the other (where a key of the same name would be moved instead).
    private const string OwnerFormat = "UIFramework.Layout";

    private static DataObject DragData(PageContext ctx, string format, string id)
    {
        var data = new DataObject(format, id);
        data.SetData(OwnerFormat, ctx.Layout?.Path ?? "");
        return data;
    }

    /// <summary>The field key or page id being dragged, when it is one of this window's; null otherwise.</summary>
    private static string Dragged(PageContext ctx, IDataObject data, string format)
    {
        if (!data.GetDataPresent(format) || !data.GetDataPresent(OwnerFormat))
            return null;
        if (!string.Equals(data.GetData(OwnerFormat) as string, ctx.Layout?.Path ?? "", StringComparison.OrdinalIgnoreCase))
            return null;
        return data.GetData(format) as string;
    }

    // ---- Fields ------------------------------------------------------------------------------------

    // The field and the page a keyboard move was made on: the window is built again after it, and the moved one
    // gets the keyboard back, so it can be moved on.
    [ThreadStatic] private static string _focusField;
    [ThreadStatic] private static string _focusPage;
    [ThreadStatic] private static string _focusSection;

    /// <summary>A field in the customise mode: its control disabled, in a frame with a grip to drag it by and its
    /// menu (rename, hide, move to a page, up and down, reset). F2 or a double click renames it, Alt+Up and Alt+Down
    /// move it.</summary>
    public static FrameworkElement Wrap(PageContext ctx, Setting setting, FrameworkElement element, string pageId)
    {
        if (IsMessage(setting))
            pageId = Messages;
        element.IsEnabled = false;
        var grip = new TextBlock
        {
            Text = "⋮⋮",
            FontSize = 14,
            Foreground = Theme.SubFg,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.SizeAll,
            ToolTip = Text.T("cust.drag.field")
        };
        var tag = new TextBlock
        {
            FontSize = 11,
            Foreground = Theme.MutedFg,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        var dock = new DockPanel();
        DockPanel.SetDock(grip, Dock.Left);
        DockPanel.SetDock(tag, Dock.Right);
        dock.Children.Add(grip);
        dock.Children.Add(tag);
        dock.Children.Add(element);

        var box = new NamedFrame
        {
            Tag = setting.Key,
            Child = dock,
            Padding = new Thickness(6, 4, 6, 4),
            Margin = new Thickness(0, 2, 0, 2),
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Theme.Line),
            Background = new SolidColorBrush(Theme.Surface),
            AllowDrop = true,
            Cursor = Cursors.Hand,
            ToolTip = setting.Key
        };
        // A field the normal window does not show is faded as a whole, with the disabled controls in it, and a word says so.
        bool hidden = setting.Hidden, byCondition = false;
        MenuItem hide = null;
        void ShowHidden()
        {
            if (hide != null)
                hide.Header = Text.T(hidden ? "cust.show" : "cust.hide");
            tag.Text = hidden ? Text.T("cust.hidden") : "";
            box.Opacity = hidden ? Ui.DisabledOpacity : 1.0;
            box.SetValue(Ui.FadedProperty, hidden);
        }
        ShowHidden();
        if (setting.Condition is string condition)
            HiddenState.Follow(ctx, setting, condition, (now, away) =>
            {
                hidden = setting.Hidden || now;
                byCondition = away;
                ShowHidden();
            });
        System.Windows.Automation.AutomationProperties.SetName(box, string.IsNullOrWhiteSpace(setting.Label) ? setting.Key : setting.Label);

        // Also by a double click and by F2.
        void Rename()
        {
            string name = Prompt(box, Text.T("cust.rename.field", setting.Label), Text.T("cust.label"), setting.Label);
            if (name == null || !NamesGoTo(ctx, box, name, out OwnLanguage own))
                return;
            NameField(ctx, own, setting.Key, name);
            Commit(ctx, pageId, own);
        }
        bool message = IsMessage(setting);
        bool kept = !message && setting.SectionKeepsFields;
        if (message)
            grip.ToolTip = Text.T("cust.drag.message");
        else if (kept)
            grip.ToolTip = Text.T("cust.drag.kept", setting.Section);
        // Without the mouse: Tab reaches the field, the Menu key (or Shift+F10) opens this menu, and Move up and
        // Move down, also Alt+Up and Alt+Down, do what dragging does. The moved field keeps the keyboard. A step goes
        // to the next field of the field's own tab; one on another tab is not next to it on the page.
        // The place of a section the user added is one to step to while it has no field.
        List<Setting> Mates()
        {
            var mates = FieldsOn(ctx.Spec, pageId).Where(s => s.TabId == setting.TabId).ToList();
            mates.RemoveAll(s => s.Stub && mates.Any(m => !m.Stub && m.SectionId == s.SectionId));
            return mates;
        }
        // What a step that way does, or null where there is none.
        Action Step(int by)
        {
            List<Setting> fields = Mates();
            var keys = fields.Select(s => s.Key).ToList();
            int at = keys.IndexOf(setting.Key), to = at + by;
            if (at < 0 || to < 0 || to >= keys.Count)
                return null;
            // A heading between the field and the next one that way: the step takes the field across it, into the
            // section on the other side, and leaves it where it is. Swapped with that field, it landed past the
            // last field of the section above or the first of the one below, and never next to the heading. A
            // section that keeps its fields lets none out and none in. Above the first heading, it leaves its section.
            Setting across = fields[to];
            List<SectionRun> runs = SchemaPage.Runs(fields);
            if (pageId != Messages && RunOf(runs, across.Key) != RunOf(runs, setting.Key))
            {
                if (!MayJoin(setting, across))
                    return null;
                return () =>
                {
                    _focusField = setting.Key;
                    List<FieldLine> stay = WithoutField(ctx, pageId, setting, out int parts);
                    TakeSection(ctx, pageId, setting, across);
                    Hold(ctx, stay, parts);
                    // Out of a section the user added, whose own place says where its fields stand: down it is where the page
                    // shows it, up it goes above that place, too.
                    if (setting.SectionAdded)
                    {
                        var order = FieldsOn(ctx.Spec, pageId).Select(s => s.Key).ToList();
                        if (by < 0)
                        {
                            order.Remove(setting.Key);
                            order.Insert(order.IndexOf(Resolve.PlaceKey(pageId, setting.TabId, setting.SectionId)), setting.Key);
                        }
                        WriteOrders(ctx, pageId, order, setting);
                    }
                    Commit(ctx, pageId);
                };
            }
            // Down is the next field going up past this one, so the two keep the section they share. Put in front of
            // the field after the next, this one took that field's section, the next section's at the end of its own.
            // Where a line's fields have places the user gave them, a step there changes the place, and one past it is past
            // all of it.
            bool placed = pageId != Messages && new[] { setting.Key, across.Key }.Any(k => SchemaPage.HasCells(SpotOf(ctx, pageId, k)?.Kind) && SharesLine(ctx, pageId, k));
            Setting mate = !placed ? null : LinesOf(ctx, setting).First(l => l.Has(setting.Key)).Fields.FirstOrDefault(f => f.Key != setting.Key);
            bool together = placed && SpotOf(ctx, pageId, setting.Key).Line == SpotOf(ctx, pageId, across.Key).Line;
            return () =>
            {
                _focusField = setting.Key;
                if (together)
                {
                    SwapFields(ctx, pageId, setting.Key, across.Key);
                    Commit(ctx, pageId);
                }
                else if (placed)
                    PlaceField(ctx, pageId, setting.Key, (mate ?? across).Key, by < 0, false);
                else if (by < 0)
                    ReorderFields(ctx, pageId, setting.Key, keys[to]);
                else
                    ReorderFields(ctx, pageId, keys[to], setting.Key);
            };
        }
        void Move(int by) => Step(by)?.Invoke();
        void Across(int by)
        {
            if (message || !StepAcross(ctx, pageId, setting.Key, by))
                return;
            _focusField = setting.Key;
            Commit(ctx, pageId);
        }
        void Fill(ContextMenu menu)
        {
            MenuItem rename = Item(Text.T("cust.rename"), Rename);
            rename.InputGestureText = "F2";
            menu.Items.Add(rename);
            hide = Item(Text.T(hidden ? "cust.show" : "cust.hide"), () =>
            {
                HiddenState.Set(ctx.Layout, setting.Key, !hidden, HiddenByGame(ctx.Spec, setting.Key), byCondition);
                Commit(ctx, pageId);
            });
            menu.Items.Add(hide);
            // Half the width of its line with nothing beside it; two such fields one after the other share a line. A
            // field in a row with others has the row's width. A number with no other number beside it is half the width
            // by itself: taken off, it gets the whole line ("half": false).
            if (!message)
            {
                // A row whose other fields have gone holds the field back no longer.
                bool named = SchemaPage.SharesRow(setting.Row), inRow = named && SharesLine(ctx, pageId, setting.Key);
                (bool isHalf, bool byItself) = HalfNow(ctx, pageId, setting);
                var half = new MenuItem { Header = Text.T("cust.half"), IsCheckable = true, IsChecked = isHalf && !inRow, IsEnabled = !inRow };
                if (inRow)
                {
                    ToolTipService.SetShowOnDisabled(half, true);
                    half.ToolTip = Text.T("cust.half.inRow");
                }
                half.Click += (s, e) =>
                {
                    List<FieldLine> stay = WithoutField(ctx, pageId, setting, out int parts);
                    JToken value = isHalf ? (byItself ? (JToken)false : null) : (byItself ? null : (JToken)true);
                    ctx.Layout.SetField(setting.Key, "half", value);
                    LeaveCell(ctx, setting.Key);
                    if (named)
                        ctx.Layout.SetField(setting.Key, "row", "");
                    // The one it shared a line with stays on its side.
                    if (isHalf)
                        Hold(ctx, stay, parts);
                    Commit(ctx, pageId);
                };
                menu.Items.Add(half);
                if (SchemaPage.TakesStyle(setting))
                    menu.Items.Add(StyleMenu(setting.Style, style =>
                    {
                        string declared = ctx.Spec.Schema?.Settings.FirstOrDefault(s => s.Key == setting.Key)?.Style;
                        ctx.Layout.SetField(setting.Key, "style", StyleOverride(style, declared));
                        _focusField = setting.Key;
                        Commit(ctx, pageId);
                    }));
            }
            // A field whose section keeps its fields moves within it only; the section moves it along as a whole.
            if (message)
            {
                menu.Items.Add(new MenuItem { Header = Text.T("cust.staysMessages"), IsEnabled = false });
            }
            else if (kept)
            {
                menu.Items.Add(new MenuItem { Header = Text.T("cust.staysSection", setting.Section), IsEnabled = false });
            }
            else
            {
                var move = new MenuItem { Header = Text.T("cust.moveTo") };
                AddPages(ctx, move, pageId, setting.TabId, [setting], (page, tab) => MoveToPage(ctx, setting, page, tab));
                move.IsEnabled = !Stays(setting);
                menu.Items.Add(move);
                // Into another section of its tab, or a new one under its own. A section that keeps its fields takes none.
                var into = new MenuItem { Header = Text.T("cust.moveToSection") };
                var runs = SchemaPage.Reading(RunsOn(ctx, pageId)).Where(r => r.Tab == setting.TabId).ToList();
                SectionRun own = RunOf(runs, setting.Key);
                foreach (SectionRun run in runs.Where(r => r.Title != null && r != own))
                {
                    SectionRun target = run;
                    MenuItem entry = Item(run.Title, () => PlaceField(ctx, pageId, setting.Key, target.Fields[target.Fields.Count - 1].Key, false, false));
                    entry.IsEnabled = MayJoin(setting, run.Fields[0]);
                    into.Items.Add(entry);
                }
                if (into.Items.Count > 0)
                    into.Items.Add(new Separator());
                into.Items.Add(Item(Text.T("cust.newSection"), () => NewSection(ctx, pageId, setting, box)));
                menu.Items.Add(into);
            }
            MenuItem up = Item(Text.T("cust.moveUp"), () => Move(-1));
            up.IsEnabled = Step(-1) != null;
            up.InputGestureText = "Alt+↑";
            MenuItem down = Item(Text.T("cust.moveDown"), () => Move(1));
            down.IsEnabled = Step(1) != null;
            down.InputGestureText = "Alt+↓";
            menu.Items.Add(up);
            menu.Items.Add(down);
            // Across its line, where that has more places than one.
            if (!message && SpotOf(ctx, pageId, setting.Key)?.Cells > 1)
                foreach ((string text, string gesture, int by) in new[] { ("cust.moveLeft", "Alt+←", -1), ("cust.moveRight", "Alt+→", 1) })
                {
                    MenuItem side = Item(Text.T(text), () => Across(by));
                    side.IsEnabled = MayStepAcross(ctx, pageId, setting.Key, by);
                    side.InputGestureText = gesture;
                    menu.Items.Add(side);
                }
            // One alone on a line of two has Half width for it.
            if (!message && LinesOf(ctx, setting).FirstOrDefault(l => l.Has(setting.Key)) is { Cells: > 2 } gapped && gapped.Fields.Count < gapped.Cells)
                menu.Items.Add(Item(Text.T("cust.closeGap"), () =>
                {
                    CloseGaps(ctx, pageId, setting.Key);
                    _focusField = setting.Key;
                    Commit(ctx, pageId);
                }));
            // Swapped with another field of its tab, each takes the other's place, those in sections under their heading.
            MenuItem swap = SwapMenu();
            foreach (SectionRun run in message ? [new SectionRun { Id = null }] : SchemaPage.Reading(SchemaPage.Runs(FieldsOn(ctx.Spec, pageId).Where(s => s.TabId == setting.TabId))))
            {
                ItemsControl to = run.Title == null ? swap : new MenuItem { Header = run.Title };
                foreach (Setting other in (message ? FieldsOn(ctx.Spec, pageId).Where(s => s.Group == setting.Group) : run.Fields).Where(s => MaySwap(pageId, setting, s)))
                    to.Items.Add(Item(string.IsNullOrWhiteSpace(other.Label) ? other.Key : other.Label, () =>
                    {
                        if (!SwapFields(ctx, pageId, setting.Key, other.Key))
                            return;
                        _focusField = setting.Key;
                        Commit(ctx, pageId);
                    }));
                if (to != swap && to.Items.Count > 0)
                    swap.Items.Add(to);
            }
            swap.IsEnabled = swap.Items.Count > 0;
            menu.Items.Add(swap);
            menu.Items.Add(new Separator());
            // The name the user's own language has for the field goes with what the layout file says about it.
            MenuItem reset = Item(Text.T("cust.resetField"), () =>
            {
                OwnLanguage own = ctx.Spec.OwnLanguage;
                ctx.Layout.ResetField(setting.Key);
                own?.SetLabel(setting.Key, null);
                Commit(ctx, pageId, own);
            });
            reset.IsEnabled = ctx.Layout.Field(setting.Key) != null || ctx.Spec.OwnLanguage?.Label(setting.Key) != null;
            menu.Items.Add(reset);
        }
        AttachMenu(ctx, box, Fill);
        box.Focusable = true;
        box.KeyDown += (s, e) =>
        {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.F2 && Keyboard.Modifiers == ModifierKeys.None)
            {
                e.Handled = true;
                Rename();
                return;
            }
            if ((Keyboard.Modifiers & ModifierKeys.Alt) == 0 || key is not (Key.Up or Key.Down or Key.Left or Key.Right))
                return;
            if (key is Key.Left or Key.Right)
                Across(key == Key.Left ? -1 : 1);
            else
                Move(key == Key.Up ? -1 : 1);
            e.Handled = true;
        };
        if (setting.Key == _focusField)
        {
            _focusField = null;
            box.Loaded += (s, e) => box.Focus();
        }

        // Drag: the key travels; drop on another field reorders, drop on a rail page moves.
        Point? pressed = null;
        box.PreviewMouseLeftButtonDown += (s, e) =>
        {
            if (e.ClickCount == 2)
            {
                pressed = null;
                e.Handled = true;
                box.Dispatcher.BeginInvoke(new Action(Rename));
                return;
            }
            pressed = e.GetPosition(box);
        };
        box.PreviewMouseMove += (s, e) =>
        {
            if (pressed == null || e.LeftButton != MouseButtonState.Pressed)
                return;
            Vector delta = e.GetPosition(box) - pressed.Value;
            if (Math.Abs(delta.X) < 6 && Math.Abs(delta.Y) < 6)
                return;
            pressed = null;
            DragDrop.DoDragDrop(box, DragData(ctx, FieldFormat, setting.Key), DragDropEffects.Move);
        };
        box.PreviewMouseLeftButtonUp += (s, e) => pressed = null;
        // The drop itself is taken by the page (see AcceptDrops), so it lands wherever the mouse is let go. While
        // a field is dragged over this one, an accent edge shows where it would go: left or right of it on the same
        // line, above or below it on a line of its own.
        var line = new SolidColorBrush(Theme.Line);
        var accent = new SolidColorBrush(Theme.Accent);
        void Plain()
        {
            box.BorderBrush = line;
            box.BorderThickness = new Thickness(1);
        }
        box.DragOver += (s, e) =>
        {
            // A section on its way: the section this field is in shows where it would go.
            if (Dragged(ctx, e.Data, SectionFormat) != null)
                return;
            string over = Dragged(ctx, e.Data, FieldFormat);
            bool field = over != null && over != setting.Key;
            e.Effects = over != null ? DragDropEffects.Move : DragDropEffects.None;
            if (field && Swapping(e))
            {
                // Ctrl: the two change places. All of the frame shows it.
                bool may = MaySwap(pageId, ctx.Spec.ResolvedSettings.FirstOrDefault(x => x.Key == over), setting);
                e.Effects = may ? DragDropEffects.Move : DragDropEffects.None;
                box.BorderBrush = may ? accent : line;
                box.BorderThickness = new Thickness(may ? 2 : 1);
            }
            else if (field)
            {
                box.BorderBrush = accent;
                switch (Zone(box, e.GetPosition(box)))
                {
                    case DropZone.Left:
                        box.BorderThickness = new Thickness(4, 1, 1, 1);
                        break;
                    case DropZone.Right:
                        box.BorderThickness = new Thickness(1, 1, 4, 1);
                        break;
                    case DropZone.Above:
                        box.BorderThickness = new Thickness(1, 4, 1, 1);
                        break;
                    default:
                        box.BorderThickness = new Thickness(1, 1, 1, 4);
                        break;
                }
            }
            e.Handled = true;
        };
        box.DragLeave += (s, e) => Plain();
        box.Drop += (s, e) => Plain();
        return box;
    }

    /// <summary>Gives a frame its menu. In the window it is filled as it opens: a page has a frame for every field, and
    /// their menus with all their entries took seconds after every change. Elsewhere it is filled at once.</summary>
    private static void AttachMenu(PageContext ctx, FrameworkElement frame, Action<ContextMenu> fill)
    {
        var menu = new ContextMenu();
        frame.ContextMenu = menu;
        if (!ctx.MenusOnDemand)
        {
            fill(menu);
            return;
        }
        frame.ContextMenuOpening += (s, e) =>
        {
            if (menu.Items.Count == 0)
                fill(menu);
        };
    }

    private static MenuItem SwapMenu() => new() { Header = Text.T("cust.swap"), ToolTip = Text.T("cust.swap.tip") };

    private static bool Swapping(DragEventArgs e) => (e.KeyStates & DragDropKeyStates.ControlKey) != 0;

    /// <summary>Whether two fields can change places: both on this page and tab, neither the place of a section without
    /// fields, and no section that keeps its fields between them.</summary>
    private static bool MaySwap(string pageId, Setting one, Setting other) =>
        one != null && other != null && one.Key != other.Key && !one.Stub && !other.Stub && PageOf(one) == pageId && PageOf(other) == pageId
        && one.TabId == other.TabId && (pageId == Messages || MayJoin(one, other));

    /// <summary>Swaps two fields of a page: each takes the other's place, with the section, the line and the width it has
    /// there. False when they cannot. The file is not written here.</summary>
    public static bool SwapFields(PageContext ctx, string pageId, string key, string otherKey)
    {
        Setting one = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == key), other = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == otherKey);
        if (one != null && IsMessage(one))
            pageId = Messages;
        if (!MaySwap(pageId, one, other))
            return false;
        var keys = FieldsOn(ctx.Spec, pageId).Select(s => s.Key).ToList();
        int at = keys.IndexOf(key), to = keys.IndexOf(otherKey);
        if (at < 0 || to < 0)
            return false;
        (keys[at], keys[to]) = (otherKey, key);
        if (pageId == Messages)
        {
            WriteOrders(ctx, pageId, keys, one, other);
            return true;
        }
        // The lines as they are, with the two exchanged: nothing else on them moves.
        List<SectionRun> runs = RunsOn(ctx, pageId);
        var both = new[] { RunOf(runs, key), RunOf(runs, otherKey) }.Distinct().Select(run => (run.Parts, Lines: LinesIn(run))).ToList();
        foreach (FieldLine line in both.SelectMany(b => b.Lines))
        {
            // A button that comes to a line without one takes no more and no less than its place there.
            line.Even |= line.Fields.Count > 1 && line.Fields.All(f => f.Kind != "action");
            for (int i = 0; i < line.Fields.Count; i++)
                line.Fields[i] = line.Fields[i].Key == key ? other : line.Fields[i].Key == otherKey ? one : line.Fields[i];
        }
        TakePlace(ctx, one, other);
        TakePlace(ctx, other, one);
        TakeSection(ctx, pageId, one, other);
        TakeSection(ctx, pageId, other, one);
        WriteOrders(ctx, pageId, keys, one, other);
        foreach ((int parts, List<FieldLine> lines) in both)
        {
            // One with a line to itself has the width it takes there.
            foreach (FieldLine line in lines.Where(l => l.Fields.Count == 1 && (l.Fields[0] == one || l.Fields[0] == other)))
                line.Own(Now(ctx, line.Fields[0]), parts);
            Hold(ctx, lines, parts);
        }
        return true;
    }

    // The line, the width and the cell of another field's place.
    private static void TakePlace(PageContext ctx, Setting field, Setting place)
    {
        if (field.Cells != place.Cells || field.Cell != place.Cell)
        {
            ctx.Layout.SetField(field.Key, "column", place.Cells != null && place.Cell > 0 ? place.Cell : null);
            ctx.Layout.SetField(field.Key, "columns", place.Half && place.Cells == 2 ? null : place.Cells);
        }
        if (field.Row != place.Row)
        {
            bool declares = ctx.Spec.Schema?.Settings.FirstOrDefault(s => s.Key == field.Key)?.Row != null;
            ctx.Layout.SetField(field.Key, "row", place.Row ?? (declares ? "" : null));
        }
        if (field.Half != place.Half || field.FullWidth != place.FullWidth)
            ctx.Layout.SetField(field.Key, "half", place.Half ? true : place.FullWidth ? (JToken)false : null);
    }

    /// <summary>Swaps two sections of a page and a tab (by their first fields): each takes the other's place, beside or
    /// under others where that one stood so. False when they cannot: a pinned one, and one on its line, stays. The file is
    /// not written here.</summary>
    public static bool SwapSections(PageContext ctx, string pageId, string head, string other)
    {
        if (pageId == Messages)
            return false;
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun one = RunOf(runs, head), two = RunOf(runs, other);
        if (!MaySwap(runs, one, two))
            return false;
        List<List<SectionRun>> lines = SectionLines(runs);
        string was = Shape(lines);
        List<SectionRun> here = lines.First(l => l.Contains(one)), there = lines.First(l => l.Contains(two));
        int at = here.IndexOf(one), to = there.IndexOf(two);
        here[at] = two;
        there[to] = one;
        (one.Under, two.Under) = (two.Under, one.Under);
        (one.In, two.In) = (two.In, one.In);
        return WriteSections(ctx, pageId, was, lines);
    }

    private static bool MaySwap(List<SectionRun> runs, SectionRun one, SectionRun two) =>
        one?.Title != null && two?.Title != null && one != two && !one.Held && !two.Held && MayStandBy(runs, one, two) && MayStandBy(runs, two, one);

    /// <summary>The menu's entry for how a label or a heading is written: each of the styles with a tick, any of them
    /// together.</summary>
    private static MenuItem StyleMenu(string style, Action<string> write)
    {
        var menu = new MenuItem { Header = Text.T("cust.style") };
        List<string> has = LabelStyle.Parse(style);
        foreach (string word in LabelStyle.Names)
        {
            MenuItem entry = Item(Text.T($"cust.style.{word}"), () => write(LabelStyle.Toggled(style, word)));
            entry.IsCheckable = true;
            entry.IsChecked = has.Contains(word);
            menu.Items.Add(entry);
        }
        return menu;
    }

    // Nothing where the extension writes it that way already, else the user's style, "" for none.
    private static JToken StyleOverride(string style, string declared) =>
        LabelStyle.Parse(style).SequenceEqual(LabelStyle.Parse(declared)) ? null : (JToken)style;

    /// <summary>Whether the game itself hides a field (its schema), whatever the user's layout says.</summary>
    private static bool HiddenByGame(WindowSpec spec, string key)
        => spec.Schema?.Settings.FirstOrDefault(s => s.Key == key)?.Hidden == true;

    /// <summary>What Show and Hide write into the layout: nothing (null, which takes the layout's own word away)
    /// where the game says the same already, the wanted state where it does not. A field the game hides has no
    /// layout entry to take away, so showing it needs a "false" of the user's.</summary>
    public static JToken HiddenOverride(bool hide, bool hiddenByGame) => hide == hiddenByGame ? null : (JToken)hide;

    private enum DropZone { Left, Right, Above, Below, Into }

    /// <summary>Where a drop over a field lands: the outer quarters of its width put the dragged field beside it,
    /// the rest above or below it on a line of its own.</summary>
    private static DropZone Zone(FrameworkElement box, Point at)
    {
        double w = box.ActualWidth, h = box.ActualHeight;
        if (w > 0 && at.X < w * 0.25)
            return DropZone.Left;
        if (w > 0 && at.X > w * 0.75)
            return DropZone.Right;
        return h > 0 && at.Y < h / 2 ? DropZone.Above : DropZone.Below;
    }

    /// <summary>The field frame under a point of the page, wherever it sits (a line of its own or a row).</summary>
    private static Border FieldAt(StackPanel page, Point at)
    {
        Border found = null;
        VisualTreeHelper.HitTest(page, null, result =>
        {
            for (DependencyObject d = result.VisualHit; d != null && d != page; d = VisualTreeHelper.GetParent(d))
                if (d is Border b && b.Tag is string && b.AllowDrop)
                {
                    found = b;
                    return HitTestResultBehavior.Stop;
                }
            return HitTestResultBehavior.Continue;
        }, new PointHitTestParameters(at));
        return found;
    }

    /// <summary>Makes a customise page take a dragged field anywhere. Let go over another field, the dragged
    /// one takes that field's place: after it when it came from above, before it when it came from below.
    /// Let go over a heading or a gap, it goes between the fields there; below the last field, to the end.
    /// The page scrolls slowly while the drag is at its top or bottom edge. <paramref name="area"/>: what takes the
    /// drops, where the fields are only a part of what scrolls (above the Help and the About page, and among About's
    /// switches); null for all of it. <paramref name="tab"/>: the tab of the page it shows. Where the page's sections are the
    /// window's to draw, a right-click on a free spot adds an empty one there.</summary>
    public static void AcceptDrops(PageContext ctx, ScrollViewer scroll, StackPanel page, string pageId, FrameworkElement area = null, string tab = null)
    {
        if (string.IsNullOrEmpty(pageId))
            return;
        page.Background = Brushes.Transparent;
        page.AllowDrop = true;
        bool part = area != null;
        area ??= scroll;
        area.AllowDrop = true;
        if (!part && Resolve.TakesPins(pageId))
            FreeSpotMenu(ctx, scroll, page, pageId, tab);
        area.PreviewDragOver += (s, e) =>
        {
            if (scroll == null || (Dragged(ctx, e.Data, FieldFormat) == null && Dragged(ctx, e.Data, SectionFormat) == null))
                return;
            double y = e.GetPosition(scroll).Y;
            if (y < 20)
                scroll.ScrollToVerticalOffset(scroll.VerticalOffset - 5);
            else if (y > scroll.ActualHeight - 20)
                scroll.ScrollToVerticalOffset(scroll.VerticalOffset + 5);
        };
        area.DragOver += (s, e) =>
        {
            bool ours = Dragged(ctx, e.Data, FieldFormat) != null || (pageId != Messages && Dragged(ctx, e.Data, SectionFormat) != null);
            e.Effects = ours ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        };
        area.Drop += (s, e) =>
        {
            // A whole section: over another one, beside it (its left or right quarter), or above or under it: in its
            // column where it stands beside others, else above or below its line; over the fields without a heading
            // or a gap, between the sections there, on a line of its own.
            string section = Dragged(ctx, e.Data, SectionFormat);
            if (section != null)
            {
                e.Handled = true;
                Point at = e.GetPosition(page);
                Border onto = SectionAt(page, at);
                bool moved;
                if (onto != null)
                {
                    Point spot = e.GetPosition(onto);
                    DropZone zone = SectionZone(ctx, pageId, onto, spot, section);
                    string other = ((SectionMark)onto.Tag).Head;
                    if (Swapping(e))
                        moved = SwapSections(ctx, pageId, section, other);
                    else if (zone == DropZone.Into)
                    {
                        // Between the sections in it by height, else behind them.
                        Border next = BlockBelow((Panel)onto.Child, page, at);
                        moved = next == null ? PutSectionInto(ctx, pageId, section, other)
                            : WriteSettled(ctx, pageId, PlacedLines(ctx, pageId, section, ((SectionMark)next.Tag).Head, true, false, spot.X / Math.Max(1, onto.ActualWidth)));
                    }
                    else
                        moved = zone == DropZone.Left || zone == DropZone.Right
                            ? PlaceSection(ctx, pageId, section, other, zone == DropZone.Left, true)
                            : WriteSettled(ctx, pageId, StackedLines(ctx, pageId, section, other, zone == DropZone.Above, Across(onto, spot)));
                }
                else
                {
                    Border next = BlockBelow(page, page, at);
                    Border beside = next ?? LastBlock(page);
                    moved = beside != null && WriteSettled(ctx, pageId, PlacedLines(ctx, pageId, section, ((SectionMark)beside.Tag).Head, next != null, false, at.X / Math.Max(1, page.ActualWidth)));
                }
                if (moved)
                    Commit(ctx, pageId);
                return;
            }
            string dragged = Dragged(ctx, e.Data, FieldFormat);
            if (dragged == null)
                return;
            double y = e.GetPosition(page).Y;
            e.Handled = true;

            // Over another field: beside it on its line (left or right quarter), or above or below it on a line
            // of its own.
            Border target = FieldAt(page, e.GetPosition(page));
            if (target != null && (string)target.Tag != dragged)
            {
                if (Swapping(e))
                {
                    if (SwapFields(ctx, pageId, dragged, (string)target.Tag))
                        Commit(ctx, pageId);
                    return;
                }
                DropZone zone = Zone(target, e.GetPosition(target));
                if (Placed(ctx, pageId, dragged, (string)target.Tag, zone == DropZone.Left || zone == DropZone.Above, zone == DropZone.Left || zone == DropZone.Right, AcrossLine(target, e)))
                    Commit(ctx, pageId);
                return;
            }

            // Within a section's frame its fields are the ones to go between: beside another section, the fields of
            // both are at the same height.
            Border within = SectionAt(page, e.GetPosition(page));
            // In a section that holds others, its own: their fields are in theirs.
            SectionRun holder = (within?.Tag as SectionMark)?.Run is { Added: true } held ? held : null;
            var boxes = (within?.Child is Panel inside ? Frames(inside, holder == null) : Frames(page)).ToList();
            if (holder != null && boxes.Count == 0)
            {
                PlaceField(ctx, pageId, dragged, holder.Fields[0].Key, false, false);
                return;
            }
            int from = boxes.FindIndex(b => (string)b.Tag == dragged);
            int over = boxes.FindIndex(b =>
            {
                double top = b.TranslatePoint(new Point(0, 0), page).Y;
                return y >= top && y < top + b.ActualHeight;
            });
            if (over >= 0 && over == from)
                return;
            string before = null;
            double side = e.GetPosition(within ?? (FrameworkElement)page).X / Math.Max(1, (within ?? (FrameworkElement)page).ActualWidth);
            if (over >= 0 && from >= 0)
            {
                // At the height of another field of this page: after its line from above, before it from below.
                if (pageId != Messages)
                {
                    DropBetween(ctx, pageId, dragged, (string)boxes[over].Tag, over < from, side);
                    return;
                }
                int at = over > from ? over + 1 : over;
                before = at < boxes.Count ? (string)boxes[at].Tag : null;
            }
            else
            {
                // Over a heading, a gap or a field dragged in from another page: between the fields by height.
                foreach (Border box in boxes)
                {
                    double top = box.TranslatePoint(new Point(0, 0), page).Y;
                    if (y < top + box.ActualHeight / 2)
                    {
                        before = (string)box.Tag;
                        break;
                    }
                }
            }
            // Below the last field of a section or of the page: to that one's end.
            if (pageId != Messages && boxes.Count > 0)
                DropBetween(ctx, pageId, dragged, before ?? (string)boxes[boxes.Count - 1].Tag, before != null, side);
            else
                ReorderFields(ctx, pageId, dragged, before);
        };
    }

    /// <summary>How far across its line a point over a field is, from 0 to 1.</summary>
    private static double AcrossLine(Border box, DragEventArgs e)
    {
        FrameworkElement line = box;
        for (DependencyObject d = box; d != null; d = VisualTreeHelper.GetParent(d))
            if (d is FieldRow row)
            {
                line = row;
                break;
            }
        return e.GetPosition(line).X / Math.Max(1, line.ActualWidth);
    }

    /// <summary>Every field frame of a page in reading order, rows and the frames of sections included;
    /// <paramref name="sections"/> false: without those in the frame of a section.</summary>
    private static IEnumerable<Border> Frames(Panel panel, bool sections = true)
    {
        foreach (UIElement child in panel.Children)
        {
            Panel inner = child as Panel ?? (child as Border)?.Child as Panel;
            if (child is Border b && b.Tag is string)
                yield return b;
            else if (inner != null && (sections || (child as Border)?.Tag is not SectionMark))
                foreach (Border nested in Frames(inner, sections))
                    yield return nested;
        }
    }

    /// <summary>The first section of a panel that a point of the page is above the middle of, or null.</summary>
    private static Border BlockBelow(Panel panel, Panel page, Point at) =>
        Blocks(panel).FirstOrDefault(b => at.Y < b.TranslatePoint(new Point(0, 0), page).Y + b.ActualHeight / 2);

    /// <summary>The last section of a page above what is pinned to its bottom, or null.</summary>
    private static Border LastBlock(Panel page) =>
        Blocks(page).LastOrDefault(b => SchemaPage.PinOf(((SectionMark)b.Tag).Run.Shared) != PinnedSection.Bottom);

    /// <summary>The menu of a page's free spots, those in the frame of a section included: an empty section, added where
    /// the click was.</summary>
    private static void FreeSpotMenu(PageContext ctx, ScrollViewer scroll, StackPanel page, string pageId, string tab)
    {
        // The edges of the page take the click too.
        scroll.Background ??= Brushes.Transparent;
        Point at = default;
        // By the keyboard, there is no click: where the focus is.
        scroll.ContextMenuOpening += (s, e) => at = e.CursorLeft < 0 && e.OriginalSource is UIElement focused ? focused.TranslatePoint(default, page) : Mouse.GetPosition(page);
        AttachMenu(ctx, scroll, menu => menu.Items.Add(Item(Text.T("cust.newEmptySection"), () =>
        {
            Border onto = SectionAt(page, at);
            var mark = onto?.Tag as SectionMark;
            string target = mark?.Head;
            bool before = false, into = mark?.Run.Added == true;
            if (mark == null)
            {
                Border next = BlockBelow(page, page, at);
                before = next != null;
                target = ((next ?? LastBlock(page))?.Tag as SectionMark)?.Head;
            }
            NewEmptySection(ctx, pageId, tab, scroll, target, before, into);
        })));
    }

    /// <summary>The pages a field or a section can be moved to: those the window builds, but About. On
    /// the framework's own (Messages, Help, Log) they stand above what it shows there.</summary>
    private static IEnumerable<PageSpec> PagesForFields(PageContext ctx) =>
        ctx.Spec.Pages.Where(p => p.Build != null && p.Id != Resolve.AboutId);

    /// <summary>What the customise mode calls the page of the message templates, which are no fields: those declared on or
    /// moved to the page <c>messages</c> stand above them, as on any other page.</summary>
    private const string Messages = "messages/templates";

    private static bool IsMessage(Setting setting) => setting.Kind == "template" && setting.Page == "messages";

    // The page a field is on, the templates of the Messages page apart from its fields.
    private static string PageOf(Setting setting) => IsMessage(setting) ? Messages : setting.Page;

    /// <summary>Whether a field can go to a page: none to About, which stays as declared, and a template among the messages
    /// would become one of them. A section the user added stands on the pages the window draws from their fields.</summary>
    private static bool Fits(Setting setting, string pageId) =>
        pageId != Resolve.AboutId && (pageId != "messages" || setting.Kind != "template") && (!setting.Stub || Resolve.TakesPins(pageId));

    /// <summary>Whether the About page shows a field among its own switches: a switch in no section. The others stand
    /// above, whatever their order.</summary>
    internal static bool AboutSwitch(Setting setting) => setting.Page == "about" && setting.Kind == "bool" && setting.Section == null;

    /// <summary>The pages of a <i>Move to page</i> menu. A page with more than one tab opens them beside it; where the
    /// thing is already is greyed.</summary>
    private static void AddPages(PageContext ctx, MenuItem menu, string herePage, string hereTab, IEnumerable<Setting> fields, Action<string, string> go)
    {
        foreach (PageSpec page in PagesForFields(ctx).Where(p => fields.All(f => Fits(f, p.Id))))
        {
            string pageId = page.Id;
            if (page.AllTabs.Count < 2)
            {
                MenuItem entry = Item(page.Title, () => go(pageId, null));
                entry.IsEnabled = pageId != herePage;
                menu.Items.Add(entry);
                continue;
            }
            var tabs = new MenuItem { Header = page.Title };
            foreach (PageTab tab in page.AllTabs)
            {
                string tabId = tab.Id;
                MenuItem entry = Item(tab.Title, () => go(pageId, tabId));
                entry.IsEnabled = pageId != herePage || tabId != hereTab;
                tabs.Items.Add(entry);
            }
            menu.Items.Add(tabs);
        }
    }

    /// <summary>Writes the page and the tab a field goes to. The tab is written only where it is another than the one
    /// the project's declaration puts the field on there. Returns the tab it ends up on.</summary>
    private static string PutOn(PageContext ctx, Setting setting, string pageId, string tab)
    {
        string declared = ctx.Spec.TabOf?.Invoke(setting.Key, pageId);
        if (setting.Page != pageId)
            ctx.Layout.SetField(setting.Key, "page", pageId);
        ctx.Layout.SetField(setting.Key, "tab", tab == null || tab == declared ? null : tab);
        return tab ?? declared;
    }

    /// <summary>Saves a move to a page and shows the tab it went to.</summary>
    private static void CommitTo(PageContext ctx, string pageId, string tab)
    {
        if (tab != null)
            ctx.Spec.ShownTabs[pageId] = tab;
        Commit(ctx, pageId);
    }

    /// <summary>The fields the customise mode shows on a page, in their order: the templates on the Messages page, and
    /// on any other page its fields but those the Messages and Log pages draw wherever they are declared (the sender
    /// switches, the number format, the log switch). Counted among a page's fields, they took a Move up or Move down
    /// that changed nothing on it, and lent a field dropped beside them their section.</summary>
    internal static List<Setting> FieldsOn(WindowSpec spec, string pageId)
    {
        SenderKeys senders = spec.Senders;
        var elsewhere = new HashSet<string>(new[] { senders.UseBot, senders.SendAction, senders.CooldownUseBot, senders.CooldownSendAction, senders.NumberSeparator, spec.Log?.WriteLogKey }
            .Where(k => k != null), StringComparer.Ordinal);
        return spec.ResolvedSettings
            .Where(s => PageOf(s) == pageId && !elsewhere.Contains(s.Key))
            // The switches among About's own are in none of its sections.
            .OrderBy(s => AboutSwitch(s) ? 0 : 1).ThenBy(s => s.Order).ToList();
    }

    /// <summary>Everything on a page, on the Messages page the templates behind its fields.</summary>
    internal static List<Setting> OnPage(WindowSpec spec, string pageId) =>
        pageId == "messages" ? FieldsOn(spec, pageId).Concat(FieldsOn(spec, Messages)).ToList() : FieldsOn(spec, pageId);

    /// <summary>Puts the dragged field before or after the target. Beside it: both on the target's line (its row,
    /// or a new one named after it). Above or below it: the dragged field on a line of its own.</summary>
    private static void PlaceField(PageContext ctx, string pageId, string dragged, string target, bool before, bool beside)
    {
        if (Placed(ctx, pageId, dragged, target, before, beside))
            Commit(ctx, pageId);
    }

    /// <summary>What <see cref="PlaceField"/> writes, without writing the file: the other fields keep the lines and the
    /// cells they have. False where the field may not go there, or is there already. <paramref name="across"/>: how far
    /// across the line it was dropped, from 0 to 1, which picks the side one of half the width gets; null: the one it had
    /// with a line to itself, else the left.</summary>
    private static bool Placed(PageContext ctx, string pageId, string dragged, string target, bool before, bool beside, double? across = null)
    {
        Setting targetSetting = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == target);
        Setting draggedSetting = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == dragged);
        if (targetSetting == null || draggedSetting == null)
            return false;
        if (IsMessage(draggedSetting) != (pageId == Messages) || !Fits(draggedSetting, pageId))
            return false;
        // Taken into the target's section: not out of a section that keeps its fields, nor into one.
        if (pageId != Messages && (!MayJoin(draggedSetting, targetSetting) || (PageOf(draggedSetting) != pageId && Stays(draggedSetting))))
            return false;
        if (pageId == Messages)
        {
            ctx.Layout.SetField(dragged, "row", "");
            var messages = FieldsOn(ctx.Spec, pageId).Select(s => s.Key).ToList();
            messages.Remove(dragged);
            int at = messages.IndexOf(target);
            messages.Insert(at < 0 ? messages.Count : before ? at : at + 1, dragged);
            WriteOrders(ctx, pageId, messages, draggedSetting);
            return true;
        }
        SectionRun onto = RunOf(RunsOn(ctx, pageId), target);
        List<FieldLine> lines = LinesIn(onto), stay = null;
        int parts = 1;
        string was = TextOf(lines);
        // The side it has to itself stays its own.
        if (lines.Concat(LinesOf(ctx, draggedSetting)).FirstOrDefault(l => l.Has(dragged)) is { Fields.Count: 1, Cells: 2 } alone)
            across ??= alone.At[0];
        if (RunOf([onto], dragged) != null)
            TakeOff(lines, dragged);
        else
            stay = WithoutField(ctx, PageOf(draggedSetting), draggedSetting, out parts);
        // The place of a section without fields: the field goes into it, on a line of its own.
        FieldLine line = lines.FirstOrDefault(l => l.Has(target));
        if (beside && line != null)
        {
            line.PutBeside(draggedSetting, line.Fields.First(f => f.Key == target), before);
        }
        else
        {
            // Above or below a field that shares a line with others: above or below that whole line.
            int at = line == null ? 0 : lines.IndexOf(line) + (before ? 0 : 1);
            line = new FieldLine();
            line.Put(draggedSetting, 0);
            lines.Insert(at, line);
            Setting own = draggedSetting.Clone();
            (own.Row, own.Cells) = ($"~{dragged}", null);
            line.Own(own, onto.Parts);
            if (across >= 0.5 && line.Cells == 2)
                line.At[0] = 1;
        }
        if (stay == null && TextOf(lines) == was)
            return false;
        PutOnLine(ctx, pageId, draggedSetting, targetSetting, lines, onto.Parts);
        if (stay != null)
            Hold(ctx, stay, parts);
        return true;
    }

    /// <summary>Puts the dragged field into an empty cell of a line, which <paramref name="mate"/> is on: that field itself
    /// where it is the only one there. Nothing else moves. False where it may not go there. The file is not written
    /// here.</summary>
    public static bool PlaceInCell(PageContext ctx, string pageId, string dragged, string mate, int cell)
    {
        Setting targetSetting = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == mate);
        Setting draggedSetting = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == dragged);
        if (targetSetting == null || draggedSetting == null || pageId == Messages || IsMessage(draggedSetting) || PageOf(targetSetting) != pageId || !Fits(draggedSetting, pageId)
            || !MayJoin(draggedSetting, targetSetting) || (PageOf(draggedSetting) != pageId && Stays(draggedSetting)))
            return false;
        SectionRun onto = RunOf(RunsOn(ctx, pageId), mate);
        List<FieldLine> lines = LinesIn(onto), stay = null;
        int parts = 1;
        FieldLine line = lines.FirstOrDefault(l => l.Has(mate));
        if (line == null || cell < 0 || cell >= line.Cells || line.At.Contains(cell))
            return false;
        if (line.Has(dragged))
            line.Take(dragged);
        else if (RunOf([onto], dragged) != null)
            TakeOff(lines, dragged);
        else
            stay = WithoutField(ctx, PageOf(draggedSetting), draggedSetting, out parts);
        line.Even = true;
        line.Put(draggedSetting, cell);
        PutOnLine(ctx, pageId, draggedSetting, targetSetting, lines, onto.Parts);
        if (stay != null)
            Hold(ctx, stay, parts);
        return true;
    }

    /// <summary>Whether <see cref="StepAcross"/> has somewhere to take a field.</summary>
    private static bool MayStepAcross(PageContext ctx, string pageId, string key, int by) =>
        SpotOf(ctx, pageId, key) is FieldSpot spot && spot.Cell + by >= 0 && spot.Cell + by < spot.Cells;

    /// <summary>Takes a field one cell to the left (<paramref name="by"/> -1) or the right (1) on its line; one that stands
    /// there takes its place. False at the end of the line. The file is not written here.</summary>
    public static bool StepAcross(PageContext ctx, string pageId, string key, int by)
    {
        if (pageId == Messages || !MayStepAcross(ctx, pageId, key, by))
            return false;
        FieldLine line = LinesIn(RunOf(RunsOn(ctx, pageId), key)).First(l => l.Has(key));
        int cell = line.At[line.Fields.FindIndex(f => f.Key == key)] + by, there = line.At.IndexOf(cell);
        return there < 0 ? PlaceInCell(ctx, pageId, key, line.Fields[0].Key, cell) : SwapFields(ctx, pageId, key, line.Fields[there].Key);
    }

    /// <summary>Gives the fields of a line (<paramref name="mate"/> is one) all of its width, its empty cells gone. The file
    /// is not written here.</summary>
    public static void CloseGaps(PageContext ctx, string pageId, string mate)
    {
        SectionRun run = RunOf(RunsOn(ctx, pageId), mate);
        List<FieldLine> lines = run == null ? [] : LinesIn(run);
        if (lines.FirstOrDefault(l => l.Has(mate)) is not FieldLine line)
            return;
        line.Even = false;
        line.Pack();
        Hold(ctx, lines, run.Parts, line);
    }

    /// <summary>Drops a field between the lines of a page: above or below the whole line <paramref name="target"/> is on.
    /// In front of a section that keeps its fields, it goes to the end of the one above.</summary>
    private static void DropBetween(PageContext ctx, string pageId, string dragged, string target, bool before, double across)
    {
        Setting Find(string key) => ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == key);
        // Out of the line it shares, to right below it.
        if (target == dragged)
            target = LinesOf(ctx, Find(dragged)).FirstOrDefault(l => l.Has(dragged))?.Fields.FirstOrDefault(f => f.Key != dragged)?.Key;
        Setting moved = Find(dragged), onto = Find(target);
        if (moved == null || onto == null)
            return;
        if (before && !MayJoin(moved, onto))
        {
            var mates = FieldsOn(ctx.Spec, pageId).Where(s => s.TabId == onto.TabId && s.Key != dragged).ToList();
            int at = mates.FindIndex(s => s.Key == target) - 1;
            if (at < 0)
                return;
            (target, before) = (mates[at].Key, false);
        }
        if (Placed(ctx, pageId, dragged, target, before, false, across))
            Commit(ctx, pageId);
    }

    /// <summary>Writes a field on the line of its new section it has in <paramref name="lines"/>: its page, tab and section,
    /// the order of all fields, and what the line takes.</summary>
    private static void PutOnLine(PageContext ctx, string pageId, Setting moved, Setting target, List<FieldLine> lines, int parts)
    {
        var onPage = FieldsOn(ctx.Spec, pageId).Select(s => s.Key).ToList();
        onPage.Remove(moved.Key);
        FieldLine its = lines.First(l => l.Has(moved.Key));
        var line = its.Fields.Select(f => f.Key).ToList();
        int index = lines.IndexOf(its);
        var others = line.Where(k => k != moved.Key).ToList();
        int at = others.Count > 0 ? others.Min(onPage.IndexOf)
            : index > 0 ? lines[index - 1].Fields.Max(f => onPage.IndexOf(f.Key)) + 1
            : index + 1 < lines.Count ? lines[index + 1].Fields.Min(f => onPage.IndexOf(f.Key))
            : onPage.IndexOf(target.Key) + 1;
        onPage.RemoveAll(others.Contains);
        onPage.InsertRange(Math.Min(at, onPage.Count), line);
        if (PageOf(moved) != pageId || moved.TabId != target.TabId)
            PutOn(ctx, moved, pageId, target.TabId);
        TakeSection(ctx, pageId, moved, target);
        WriteOrders(ctx, pageId, onPage, moved);
        Hold(ctx, lines, parts, its);
    }

    // ---- Lines of fields ---------------------------------------------------------------------------

    /// <summary>One line of a section's fields, as the page draws it or as it is to be.</summary>
    private sealed class FieldLine
    {
        /// <summary>The fields from left to right, and the cell each stands in.</summary>
        public readonly List<Setting> Fields = [];
        public readonly List<int> At = [];

        /// <summary>How many cells the line has, empty ones included.</summary>
        public int Cells = 1;

        /// <summary>The field the line's row is named after where it has no name yet; null: its first.</summary>
        public string Named;

        /// <summary>The cells are all of one width, a button's too, as on a line that has or had an empty one: a button that
        /// takes its place leaves the other fields where they are.</summary>
        public bool Even;

        private bool FullWithButton => Fields.Count > 1 && Fields.Count == Cells && Fields.Any(f => f.Kind == "action");

        /// <summary>A line with a button in it: each field has the width it needs, so none of its cells can stay empty.</summary>
        private bool Loose => FullWithButton && !Even;

        /// <summary>Whether the file has to say which cell each field stands in, and how many there are.</summary>
        public bool NeedsCells => Fields.Count < Cells || (FullWithButton && Even);

        public bool Has(string key) => Fields.Any(f => f.Key == key);

        /// <summary>Puts a field into an empty cell.</summary>
        public void Put(Setting field, int cell)
        {
            int at = At.FindIndex(c => c > cell);
            at = at < 0 ? At.Count : at;
            Fields.Insert(at, field);
            At.Insert(at, cell);
        }

        /// <summary>Takes a field off the line. The others stay in their cells.</summary>
        public void Take(string key)
        {
            bool loose = Loose;
            int at = Fields.FindIndex(f => f.Key == key);
            Fields.RemoveAt(at);
            At.RemoveAt(at);
            if (loose)
                Pack();
        }

        /// <summary>The fields side by side with no cell empty.</summary>
        public void Pack()
        {
            Cells = Math.Max(1, Fields.Count);
            for (int i = 0; i < At.Count; i++)
                At[i] = i;
        }

        /// <summary>The width its only field has by itself on a line of its own.</summary>
        public void Own(Setting now, int parts)
        {
            FieldSpot spot = SchemaPage.Spots([now], parts)[0];
            (Cells, At[0]) = (spot.Cells, spot.Cell);
        }

        /// <summary>Puts a field left or right of another one: into the empty cell there, else into the nearest one, with
        /// those up to it moving over; on a full line all get narrower.</summary>
        public void PutBeside(Setting field, Setting target, bool before)
        {
            Named ??= target.Key;
            int at = Fields.IndexOf(target), cell = At[at];
            int free = Enumerable.Range(0, Cells).Where(c => !At.Contains(c)).OrderBy(c => Math.Abs(c - (before ? cell - 1 : cell + 1))).DefaultIfEmpty(-1).First();
            if (free < 0)
            {
                at = before ? at : at + 1;
                Fields.Insert(at, field);
                At.Insert(at, 0);
                Pack();
                return;
            }
            Even = true;
            bool right = free > cell;
            int takes = right ? (before ? cell : cell + 1) : before ? cell - 1 : cell;
            for (int i = 0; i < At.Count; i++)
                if (right ? At[i] >= takes && At[i] < free : At[i] <= takes && At[i] > free)
                    At[i] += right ? 1 : -1;
            Put(field, takes);
        }

        /// <summary>Whether the page draws the line as it is here.</summary>
        public bool Is(List<(Setting Field, FieldSpot Spot)> drawn)
        {
            var mine = Fields.Select(f => drawn.First(d => d.Field.Key == f.Key).Spot).ToList();
            return mine.All(s => s.Line == mine[0].Line) && drawn.Count(d => d.Spot.Line == mine[0].Line) == mine.Count
                && mine[0].Cells == Cells && mine.Select(s => s.Cell).SequenceEqual(At) && (!FullWithButton || SchemaPage.HasCells(mine[0].Kind) == Even);
        }

        public override string ToString() => $"{Cells}: {string.Join(" ", Fields.Select((f, i) => $"{f.Key}@{At[i]}"))}";
    }

    private static string TextOf(List<FieldLine> lines) => string.Join("\n", lines);

    /// <summary>The lines of a section's fields as the page draws them.</summary>
    private static List<FieldLine> LinesIn(SectionRun run)
    {
        var fields = run.Fields.Where(f => !f.Stub).ToList();
        List<FieldSpot> spots = SchemaPage.Spots(fields, run.Parts);
        var lines = new List<FieldLine>();
        for (int i = 0; i < fields.Count; i++)
        {
            if (i == 0 || spots[i].Line != spots[i - 1].Line)
                lines.Add(new FieldLine { Cells = spots[i].Cells, Even = SchemaPage.HasCells(spots[i].Kind) });
            lines[lines.Count - 1].Put(fields[i], spots[i].Cell);
        }
        return lines;
    }

    /// <summary>The lines of the section a field is in.</summary>
    private static List<FieldLine> LinesOf(PageContext ctx, Setting field) =>
        IsMessage(field) || RunOf(RunsOn(ctx, field.Page), field.Key) is not SectionRun run ? [] : LinesIn(run);

    /// <summary>The lines of the section a field is in, without it: where the others are to stay once it has gone.</summary>
    private static List<FieldLine> WithoutField(PageContext ctx, string pageId, Setting field, out int parts)
    {
        SectionRun run = RunOf(RunsOn(ctx, pageId), field.Key);
        parts = run?.Parts ?? 1;
        List<FieldLine> lines = run == null ? [] : LinesIn(run);
        TakeOff(lines, field.Key);
        return lines;
    }

    private static void TakeOff(List<FieldLine> lines, string key)
    {
        if (lines.FirstOrDefault(l => l.Has(key)) is not FieldLine line)
            return;
        line.Take(key);
        if (line.Fields.Count == 0)
            lines.Remove(line);
    }

    /// <summary>Where the page draws a field, or null.</summary>
    private static FieldSpot SpotOf(PageContext ctx, string pageId, string key)
    {
        SectionRun run = pageId == Messages ? null : RunOf(RunsOn(ctx, pageId), key);
        if (run == null)
            return null;
        var fields = run.Fields.Where(f => !f.Stub).ToList();
        int at = fields.FindIndex(f => f.Key == key);
        return at < 0 ? null : SchemaPage.Spots(fields, run.Parts)[at];
    }

    /// <summary>A field as the layout file has its line now.</summary>
    private static Setting Now(PageContext ctx, Setting field)
    {
        Setting now = field.Clone();
        Resolve.PutOnLine(now, ctx.Layout.Field(field.Key) ?? new LayoutField());
        return now;
    }

    /// <summary>Takes back the cell the user gave a field.</summary>
    private static void LeaveCell(PageContext ctx, string key)
    {
        ctx.Layout.SetField(key, "column", null);
        ctx.Layout.SetField(key, "columns", null);
    }

    /// <summary>Sees to it that a section's fields are drawn on these lines: one that would be drawn otherwise, for the page
    /// fills its lines with the fields that follow each other, is written down. Nothing is written for the others, but for
    /// <paramref name="its"/>, the line a field was put on. Call it once the layout says what the move does.</summary>
    private static void Hold(PageContext ctx, List<FieldLine> lines, int parts, FieldLine its = null)
    {
        if (its != null)
            WriteLine(ctx, its, lines, parts);
        var written = new HashSet<FieldLine> { its };
        while (true)
        {
            var fields = lines.SelectMany(l => l.Fields).ToList();
            List<FieldSpot> spots = SchemaPage.Spots(fields.Select(f => Now(ctx, f)).ToList(), parts);
            var drawn = fields.Select((f, i) => (f, spots[i])).ToList();
            var wrong = lines.Where(l => !written.Contains(l) && !l.Is(drawn)).ToList();
            if (wrong.Count == 0)
                return;
            foreach (FieldLine line in wrong)
            {
                WriteLine(ctx, line, lines, parts);
                written.Add(line);
            }
        }
    }

    /// <summary>Writes a line of fields so that the page draws it as it is, whatever stands above and below it.</summary>
    private static void WriteLine(PageContext ctx, FieldLine line, List<FieldLine> lines, int parts)
    {
        void Row(Setting field, string row)
        {
            if (Now(ctx, field).Row != (row.Length == 0 ? $"~{field.Key}" : row))
                ctx.Layout.SetField(field.Key, "row", row);
        }
        if (line.Fields.Count == 1)
        {
            Setting field = line.Fields[0];
            Row(field, "");
            LeaveCell(ctx, field.Key);
            if (line.Cells > 2)
            {
                ctx.Layout.SetField(field.Key, "column", line.At[0]);
                ctx.Layout.SetField(field.Key, "columns", line.Cells);
                return;
            }
            bool Drawn() => line.Is([(field, SchemaPage.Spots([Now(ctx, field)], parts)[0])]);
            if (Drawn())
                return;
            // Half the width is a number's by itself, and every other field's by the file.
            ctx.Layout.SetField(field.Key, "half", line.Cells == 2 ? true : null);
            if (line.At[0] > 0)
                ctx.Layout.SetField(field.Key, "column", line.At[0]);
            if (!Drawn())
                ctx.Layout.SetField(field.Key, "half", false);
            return;
        }
        // The name the line has, unless another line has it, too.
        string name = line.Fields.Select(f => Now(ctx, f).Row)
            .FirstOrDefault(r => SchemaPage.SharesRow(r) && !lines.Any(l => l != line && l.Fields.Any(f => Now(ctx, f).Row == r)));
        name ??= NewRow(ctx, line.Named ?? line.Fields[0].Key, line.Fields);
        bool cells = line.NeedsCells;
        for (int i = 0; i < line.Fields.Count; i++)
        {
            Row(line.Fields[i], name);
            ctx.Layout.SetField(line.Fields[i].Key, "column", cells ? line.At[i] : null);
            ctx.Layout.SetField(line.Fields[i].Key, "columns", cells ? line.Cells : null);
        }
    }

    /// <summary>A name for the line these fields are on: after one of them, unless a line of its earlier neighbours still
    /// has that name.</summary>
    private static string NewRow(PageContext ctx, string target, List<Setting> fields)
    {
        string name = $"row-{target}";
        for (int n = 2; ctx.Spec.ResolvedSettings.Any(s => s.Row == name && !fields.Contains(s)); n++)
            name = $"row-{target}-{n}";
        return name;
    }

    /// <summary>Whether another field stands on the field's line, as the page draws it.</summary>
    private static bool SharesLine(PageContext ctx, string pageId, string key)
    {
        List<Setting> fields = FieldsOn(ctx.Spec, pageId);
        List<int> lines = Lines(fields);
        int at = fields.FindIndex(f => f.Key == key);
        return at >= 0 && lines.Count(l => l == lines[at]) > 1;
    }

    /// <summary>Writes the order of a page's fields as <paramref name="keys"/> has them. A section a pin keeps in its
    /// place stays when <paramref name="moved"/> was its last field: its own entry keeps the order then, here and on the
    /// page the field came from. Call it once the layout says where the field went.</summary>
    private static void WriteOrders(PageContext ctx, string pageId, List<string> keys, Setting moved, Setting swapped = null,
        Dictionary<string, SectionRun> arriving = null)
    {
        if (PageOf(moved) != pageId && !IsMessage(moved))
            KeepEmptied(ctx, moved.Page, FieldsOn(ctx.Spec, moved.Page).Select(s => s.Key).Where(k => k != moved.Key).ToList(), moved, true);
        if (pageId == Messages)
            for (int i = 0; i < keys.Count; i++)
                ctx.Layout.SetField(keys[i], "order", i * 10);
        else
            KeepEmptied(ctx, pageId, keys, moved, false, swapped, arriving);
    }

    /// <summary>Writes the order of a page's fields and of its sections without any. <paramref name="onlyThen"/>: only
    /// where a section is without fields now that was not before. <paramref name="arriving"/>: sections the user added that
    /// come from another page, by the keys of their places.</summary>
    private static void KeepEmptied(PageContext ctx, string pageId, List<string> keys, Setting moved, bool onlyThen, Setting swapped = null,
        Dictionary<string, SectionRun> arriving = null)
    {
        List<Setting> was = FieldsOn(ctx.Spec, pageId);
        List<SectionRun> runs = SchemaPage.Runs(was);
        KeepSections(ctx, runs, moved, swapped);
        // Where each field is after the move, by what the layout file says now.
        bool In(Setting field, SectionRun run)
        {
            LayoutField mine = ctx.Layout.Field(field.Key);
            string page = mine?.Page ?? field.Page;
            string tab = page != pageId ? null : mine?.Tab ?? (field.Page == pageId && ctx.Spec.TabOf == null ? field.TabId : ctx.Spec.TabOf?.Invoke(field.Key, pageId));
            string section = mine?.Section ?? field.SectionId;
            return page == pageId && tab == run.Tab && section == run.Id;
        }
        var places = new Dictionary<string, SectionRun>(arriving ?? [], StringComparer.Ordinal);
        bool emptied = false;
        // One the user added has its own place, with fields and without.
        foreach (SectionRun run in runs.Where(r => r.Added))
            places[run.Fields.First(f => f.Stub).Key] = run;
        foreach (SectionRun run in runs.Where(r => r.Id != null && r.Held && !r.Added))
        {
            bool filled = ctx.Spec.ResolvedSettings.Any(s => !s.Stub && In(s, run));
            Setting stub = run.Fields.FirstOrDefault(f => f.Stub);
            if (filled)
            {
                if (stub != null)
                    keys.Remove(stub.Key);
                ctx.Layout.SetSection(pageId, run.Tab, run.Id, "order", null);
                continue;
            }
            string key = stub?.Key;
            if (key == null)
            {
                emptied = true;
                key = $"~{run.Id}";
                // Behind what stood before it, else in front.
                int first = was.FindIndex(s => s.Key == run.Fields[0].Key);
                string before = was.Take(first).Select(s => s.Key).LastOrDefault(keys.Contains);
                keys.Insert(before == null ? 0 : keys.IndexOf(before) + 1, key);
            }
            places[key] = run;
        }
        // Also where only an unpinned section is without fields now: the one beside it keeps its width.
        HoldPlaces(ctx, pageId, runs);
        List<SectionRun> rest = runs;
        foreach (SectionRun gone in runs.Where(r => r.Id != null && !r.Held && !r.Added && !ctx.Spec.ResolvedSettings.Any(s => !s.Stub && In(s, r))).ToList())
        {
            List<List<SectionRun>> lines = Without(rest, gone);
            rest = lines.SelectMany(l => l).ToList();
            foreach (List<SectionRun> line in lines.Where(l => l[0].Line == gone.Line))
            {
                KeepWidth(line);
                WriteLine(ctx, pageId, line);
            }
        }
        if (onlyThen && !emptied)
            return;
        for (int i = 0; i < keys.Count; i++)
            if (places.TryGetValue(keys[i], out SectionRun run))
                ctx.Layout.SetSection(pageId, run.Tab, run.Id, "order", i * 10);
            else
                ctx.Layout.SetField(keys[i], "order", i * 10);
    }

    /// <summary>Writes the line each section pinned where it is stands on, and the column of each pinned one beside others,
    /// where the file does not have it yet: what the others do from now on leaves it there.</summary>
    private static void HoldPlaces(PageContext ctx, string pageId, List<SectionRun> runs)
    {
        foreach (SectionRun run in runs.Where(r => r.Held && r.Columns > 1 && ctx.Layout.SectionOf(pageId, r.Tab, r.Id)?.Columns == null))
            HoldColumn(ctx, pageId, run, true);
        foreach (IGrouping<(string Tab, string In), List<SectionRun>> space in SectionLines(runs).GroupBy(l => (l[0].Tab, l[0].In)))
        {
            var lines = space.ToList();
            for (int i = 0; i < lines.Count; i++)
                foreach (SectionRun run in lines[i].Where(r => r.Pin == PinnedSection.Here && r.At == null))
                {
                    run.At = i;
                    ctx.Layout.SetSection(pageId, run.Tab, run.Id, "at", i);
                }
        }
    }

    /// <summary>Writes where a pinned section stands on a line of several columns, or takes that away.</summary>
    private static void HoldColumn(PageContext ctx, string pageId, SectionRun run, bool pinned)
    {
        pinned &= run.Columns > 1;
        ctx.Layout.SetSection(pageId, run.Tab, run.Id, "column", pinned ? run.Column : null);
        ctx.Layout.SetSection(pageId, run.Tab, run.Id, "columns", pinned ? run.Columns : null);
        ctx.Layout.SetSection(pageId, run.Tab, run.Id, "depth", pinned && run.Depth > 0 ? run.Depth : null);
    }

    /// <summary>Whether a field is half the width in the customise mode, and whether it is by itself (a number with no
    /// other number beside it), as the page draws it.</summary>
    private static (bool Half, bool ByItself) HalfNow(PageContext ctx, string pageId, Setting setting)
    {
        SectionRun run = RunOf(RunsOn(ctx, pageId), setting.Key);
        int at = run?.Fields.FindIndex(f => f.Key == setting.Key) ?? -1;
        if (at < 0)
            return (setting.Half, false);
        FieldSpot spot = SchemaPage.Spots(run.Fields, run.Parts)[at];
        return (SchemaPage.IsHalf(spot.Kind) || (spot.Cells == 2 && SchemaPage.HasCells(spot.Kind)), SchemaPage.StandsAlone(run.Fields, at, run.Parts));
    }

    /// <summary>The line each field of a page sits on, as the page draws them (SchemaPage.Fill): fields naming
    /// the same row share one, and so do up to three numbers, two switches or two fields of half the width that
    /// follow each other within a section. One number per field, in the order given; the fields of one line have the same.</summary>
    public static List<int> Lines(IList<Setting> fields)
    {
        // The sections come tab by tab; the numbers go back in the order the fields were given.
        var lineOf = new Dictionary<Setting, int>();
        int line = -1;
        foreach (SectionRun run in SchemaPage.Runs(fields))
        {
            string lineKind = null;
            int count = 0, most = 1;
            // Fewer to a line in a section that stands beside another, as the page draws it.
            List<(string Kind, int Most)> kinds = SchemaPage.LinesOf(run.Fields, run.Parts);
            for (int i = 0; i < run.Fields.Count; i++)
            {
                Setting setting = run.Fields[i];
                (string kind, int max) = kinds[i];
                if (lineKind == null || kind == "single" || kind != lineKind || count >= most)
                {
                    line++;
                    count = 0;
                }
                lineKind = kind;
                most = max;
                count++;
                lineOf[setting] = line;
            }
        }
        return fields.Select(f => lineOf.TryGetValue(f, out int at) ? at : -1).ToList();
    }

    /// <summary>Puts the dragged field in front of the target (null: at the end) and writes an order for every
    /// field on the page. Nothing is written when that leaves the page as it is.</summary>
    private static void ReorderFields(PageContext ctx, string pageId, string dragged, string before)
    {
        var onPage = FieldsOn(ctx.Spec, pageId).Select(s => s.Key).ToList();
        Setting draggedSetting = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == dragged);
        if (draggedSetting == null || dragged == before)
            return;
        // A message template stays on the Messages page, and nothing else is dropped between the messages.
        if (IsMessage(draggedSetting) != (pageId == Messages) || !Fits(draggedSetting, pageId))
            return;
        var wanted = new List<string>(onPage);
        wanted.Remove(dragged);
        int at = before == null ? wanted.Count : wanted.IndexOf(before);
        if (at < 0)
            at = wanted.Count;
        wanted.Insert(at, dragged);
        if (PageOf(draggedSetting) == pageId && wanted.SequenceEqual(onPage))
            return;
        // Dropped in front of a field, it joins that field's section; at the end, the last one's. The fields around it
        // are those of its own tab: a field stays on its tab, and the last one of a tab is not in front of the next
        // tab's first. In front of a section that keeps its fields, it goes to the end of the section above instead;
        // a field of such a section stays in it.
        Setting Find(string key) => key == null ? null : ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == key);
        List<string> mates = PageOf(draggedSetting) == pageId ? wanted.Where(k => k == dragged || Find(k)?.TabId == draggedSetting.TabId).ToList() : wanted;
        int here = mates.IndexOf(dragged);
        Setting next = here + 1 < mates.Count ? Find(mates[here + 1]) : null, previous = here > 0 ? Find(mates[here - 1]) : null;
        Setting neighbour = next ?? previous;
        if (pageId != Messages && !MayJoin(draggedSetting, neighbour))
        {
            if (previous == null || previous == neighbour || !MayJoin(draggedSetting, previous))
                return;
            neighbour = previous;
        }
        if (pageId != Messages && draggedSetting.Page != pageId && Stays(draggedSetting))
            return;
        if (PageOf(draggedSetting) != pageId)
            PutOn(ctx, draggedSetting, pageId, neighbour?.TabId);
        TakeSection(ctx, pageId, draggedSetting, neighbour);
        WriteOrders(ctx, pageId, wanted, draggedSetting);
        Commit(ctx, pageId);
    }

    /// <summary>Moves a field to another page or another tab (its menu, or dropped on the page in the rail, which names
    /// no tab): after the last field of its own section where that tab has the section, else at the end, so no heading shows twice. Every field
    /// there gets an order, as on a drop: by the order the game declared, the field landed wherever that number fell
    /// among the orders of a page the user had sorted, often inside another section.</summary>
    private static void MoveToPage(PageContext ctx, Setting setting, string pageId, string tab = null)
    {
        // A field of a section that keeps its fields goes along with its section only.
        if (Stays(setting) || !Fits(setting, pageId))
            return;
        List<FieldLine> stay = WithoutField(ctx, setting.Page, setting, out int parts), lines = [];
        var there = FieldsOn(ctx.Spec, pageId).Where(s => s.Key != setting.Key).ToList();
        string lands = PutOn(ctx, setting, pageId, tab);
        string section = setting.SectionId;
        int at = section == null ? -1 : there.FindLastIndex(s => s.SectionId == section && s.TabId == lands);
        SectionRun joins = at < 0 ? null : RunOf(SchemaPage.Runs(there), there[at].Key);
        there.Insert(at < 0 ? there.Count : at + 1, setting);
        // A row is a line of the page it was on: the field arrives on a line of its own, and the others stay on theirs.
        if (!string.IsNullOrEmpty(setting.Row))
            ctx.Layout.SetField(setting.Key, "row", "");
        LeaveCell(ctx, setting.Key);
        if (joins != null)
            lines = LinesIn(joins);
        lines.Add(new FieldLine());
        lines[lines.Count - 1].Put(setting, 0);
        lines[lines.Count - 1].Own(Now(ctx, setting), joins?.Parts ?? 1);
        var keys = there.Select(s => s.Key).ToList();
        // Out of a section the user added, one of that name begins there, and so does one the project puts others into there.
        bool given = ctx.Spec.DeclaredHolder(section, pageId, lands);
        Dictionary<string, SectionRun> arriving = joins == null && (given || (setting.SectionAdded && !setting.SectionGiven)) ? Begin(ctx, pageId, lands, section, keys, setting.Key) : null;
        if (arriving != null && !given)
            ctx.Layout.SetSection(pageId, lands, section, "title", ctx.Layout.SectionOf(setting.Page, setting.TabId, section)?.Title);
        WriteOrders(ctx, pageId, keys, setting, null, arriving);
        Hold(ctx, stay, parts);
        Hold(ctx, lines, joins?.Parts ?? 1);
        CommitTo(ctx, pageId, lands);
    }

    /// <summary>A field dropped among the fields of another section joins it, so no section is split in two and its
    /// heading does not show twice. The section goes into the layout by the name the game declared, so it holds in
    /// every language; "Reset this field" brings the field's own back.</summary>
    private static void TakeSection(PageContext ctx, string pageId, Setting dragged, Setting neighbour)
    {
        if (pageId == Messages || neighbour == null || neighbour.Key == dragged.Key)
            return;
        string section = neighbour.SectionId ?? RunOf(RunsOn(ctx, neighbour.Page), neighbour.Key)?.Id;
        if (section == dragged.SectionId && (section != null || !neighbour.Headless))
            return;
        // Among the fields before the first heading it is in none: "" where the project declares one for it, or where a
        // section pinned to the top stands above them.
        if (section == null && (neighbour.Headless || DeclaredSection(ctx, dragged) != null))
            section = "";
        ctx.Layout.SetField(dragged.Key, "section", section);
    }

    private static string DeclaredSection(PageContext ctx, Setting field) => ctx.Spec.Schema?.Settings.FirstOrDefault(s => s.Key == field.Key)?.Section;

    /// <summary>Writes the section of each field that names none itself and is in the one of the field before it, where
    /// that would no longer tell: on a page with a pinned section, whose sections stand in another order than they are
    /// declared in. Not <paramref name="moved"/> and
    /// <paramref name="swapped"/>, which have their new ones already.</summary>
    private static void KeepSections(PageContext ctx, List<SectionRun> runs, Setting moved, Setting swapped = null)
    {
        foreach (SectionRun run in runs)
            foreach (Setting field in run.Fields.Where(f => !f.Stub && f.Key != moved?.Key && f.Key != swapped?.Key))
            {
                string section = field.SectionId ?? (field.Headless ? "" : null);
                if (section != null && ctx.Layout.Field(field.Key)?.Section == null && section != DeclaredSection(ctx, field))
                    ctx.Layout.SetField(field.Key, "section", section);
            }
    }

    /// <summary>Whether a field may go into the section another field is in: it is its own, or neither of the two
    /// keeps its fields, and the sections around both that do are the same.</summary>
    private static bool MayJoin(Setting field, Setting other) =>
        other == null || other.SectionId == field.SectionId
        || (!field.SectionKeepsFields && !other.SectionKeepsFields && field.SectionKeptIn == other.SectionKeptIn);

    /// <summary>Whether a field stays on its page: its section keeps its fields, or one around that does.</summary>
    private static bool Stays(Setting field) => field.SectionKeepsFields || field.SectionKeptIn != null;

    /// <summary>Asks for the name of a section and puts the field into it (its menu, <i>New section…</i>).</summary>
    private static void NewSection(PageContext ctx, string pageId, Setting setting, FrameworkElement owner)
    {
        string name = Prompt(owner, Text.T("cust.newSection.title", setting.Label), Text.T("cust.title"), "", Text.T("cust.newSection.note", setting.Label));
        if (name == null || !PutInSection(ctx, pageId, setting.Key, name))
            return;
        _focusField = setting.Key;
        Commit(ctx, pageId);
    }

    /// <summary>Puts a field into the section a name stands for: one the extension declares or a field is in, by its
    /// name or by its heading as the window shows it, else a section of the user's own by that name. A section that
    /// lost all its fields so comes back, with what the layout file says about it. Where that section is on the
    /// field's tab, the field goes to its end; else it starts the section right under the one it is in now, one the
    /// extension does not declare as <see cref="AddSection"/> adds it. Nothing is
    /// written, and false returned, where the field is in that section already, where it or that section keeps its
    /// fields, or for a field of the Messages page. The file is not written here.</summary>
    public static bool PutInSection(PageContext ctx, string pageId, string key, string name)
    {
        Setting setting = ctx.Spec.ResolvedSettings.FirstOrDefault(s => s.Key == key);
        name = Clean(name);
        if (setting == null || name == null || pageId == Messages || PageOf(setting) != pageId || setting.SectionKeepsFields)
            return false;
        string id = SectionIdFor(ctx, name);
        var runs = RunsOn(ctx, pageId).Where(r => r.Tab == setting.TabId).ToList();
        SectionRun there = runs.FirstOrDefault(r => r.Id == id), own = RunOf(runs, setting.Key);
        if (there == own)
            return false;
        if (there != null)
            return Placed(ctx, pageId, setting.Key, there.Fields[there.Fields.Count - 1].Key, false, false);
        List<FieldLine> stay = WithoutField(ctx, pageId, setting, out int parts);
        bool shared = SharesLine(ctx, pageId, key);
        var onPage = FieldsOn(ctx.Spec, pageId).Select(s => s.Key).ToList();
        int was = onPage.IndexOf(setting.Key);
        string last = own?.Fields[own.Fields.Count - 1].Key;
        onPage.Remove(setting.Key);
        int after = last == null || last == setting.Key ? -1 : onPage.IndexOf(last);
        onPage.Insert(after >= 0 ? after + 1 : Math.Max(0, Math.Min(was, onPage.Count)), setting.Key);
        ctx.Layout.SetField(setting.Key, "section", id);
        Dictionary<string, SectionRun> arriving = ctx.Spec.Schema?.Settings.Any(s => s.Section == id) == true && !ctx.Spec.DeclaredHolder(id, pageId, setting.TabId)
            ? null : Begin(ctx, pageId, setting.TabId, id, onPage, setting.Key);
        // Right under the one it was in, in the section that one stands in.
        ctx.Layout.SetSection(pageId, setting.TabId, id, "in", InEntry(ctx, pageId, setting.TabId, id, own?.In));
        if (SchemaPage.SharesRow(setting.Row))
            ctx.Layout.SetField(setting.Key, "row", "");
        if (shared)
            LeaveCell(ctx, setting.Key);
        WriteOrders(ctx, pageId, onPage, setting, null, arriving);
        Hold(ctx, stay, parts);
        return true;
    }

    /// <summary>A section of the user's own that starts with a field, or one the project puts others into that had nothing left
    /// in it: written as <see cref="AddSection"/> writes one, its place put in front of the field's in <paramref name="keys"/>. Returns it by the key of that place; null on a page
    /// whose sections are not the window's to draw.</summary>
    private static Dictionary<string, SectionRun> Begin(PageContext ctx, string pageId, string tab, string id, List<string> keys, string first)
    {
        if (!Resolve.TakesPins(pageId))
            return null;
        if (!ctx.Spec.DeclaredHolder(id, pageId, tab))
            ctx.Layout.SetSection(pageId, tab, id, "added", true);
        string place = Resolve.PlaceKey(pageId, tab, id);
        keys.Insert(keys.IndexOf(first), place);
        return new Dictionary<string, SectionRun>(StringComparer.Ordinal) { [place] = new SectionRun { Id = id, Tab = tab, Added = true } };
    }

    /// <summary>The section a name typed in the mode stands for: one the extension declares or a field is in, by its
    /// name or by its heading as the window shows it; else the name itself, a section of the user's own.</summary>
    private static string SectionIdFor(PageContext ctx, string name)
    {
        Lang lang = ctx.Spec.Conventions?.Lang;
        var known = ctx.Spec.ResolvedSettings.Where(s => s.SectionId != null).Select(s => (Id: s.SectionId, Title: s.Section))
            .Concat((ctx.Spec.Schema?.Settings ?? []).Where(s => s.Section != null).Select(s => s.Section).Concat(ctx.Spec.NestedSections.Select(n => n.Inside))
                .Select(id => (Id: id, Title: lang?.Section(id) ?? id)))
            .ToList();
        return known.Where(k => k.Id == name).Select(k => k.Id).FirstOrDefault()
            ?? known.Where(k => string.Equals(k.Title, name, StringComparison.CurrentCultureIgnoreCase) || string.Equals(k.Id, name, StringComparison.CurrentCultureIgnoreCase))
                .Select(k => k.Id).FirstOrDefault()
            ?? name;
    }

    // ---- Sections ----------------------------------------------------------------------------------

    /// <summary>A section of the user's own, not on the page yet: without a field, by a name no heading of that tab has.
    /// Null for a name that is empty or taken, and on a page whose sections are not the window's to draw.</summary>
    private static SectionRun Newcomer(PageContext ctx, string pageId, string tab, string name, List<SectionRun> runs)
    {
        name = Clean(name);
        if (name == null || !Resolve.TakesPins(pageId) || HasHeading(runs, tab, name))
            return null;
        string id = FreeId(ctx, pageId, tab, SectionIdFor(ctx, name), runs);
        var fresh = new SectionRun { Id = id, Title = name, Tab = tab, Added = true };
        fresh.Fields.Add(new Setting
        {
            Key = Resolve.PlaceKey(pageId, tab, id),
            Kind = "note",
            Stub = true,
            Page = pageId,
            TabId = tab,
            Section = name,
            SectionId = id,
            SectionAdded = true
        });
        return fresh;
    }

    private static bool HasHeading(List<SectionRun> runs, string tab, string name) =>
        runs.Any(r => r.Tab == tab && string.Equals(r.Title, name, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>The name a section is known by on a tab: the one wanted, with a number behind it where another has it.</summary>
    private static string FreeId(PageContext ctx, string pageId, string tab, string wanted, List<SectionRun> runs)
    {
        string id = wanted;
        for (int n = 2; runs.Any(r => r.Tab == tab && r.Id == id) || ctx.Layout.SectionOf(pageId, tab, id)?.Added == true; n++)
            id = $"{wanted} {n}";
        return id;
    }

    /// <summary>Writes the page with a <see cref="Newcomer"/> on its lines.</summary>
    private static bool Enter(PageContext ctx, string pageId, SectionRun fresh, string was, List<List<SectionRun>> lines)
    {
        lines = Settled(ctx, pageId, was, lines);
        if (lines == null)
            return false;
        // What a section of that name left in the file is not this one's.
        ctx.Layout.ResetSection(pageId, fresh.Tab, fresh.Id);
        WriteSettled(ctx, pageId, lines);
        ctx.Layout.SetSection(pageId, fresh.Tab, fresh.Id, "added", true);
        // The heading is the name, unless it is known by another one.
        Lang lang = ctx.Spec.Conventions?.Lang;
        string shown = lang?.Translates == true ? lang.Section(fresh.Id) : fresh.Id;
        if (!string.Equals(shown, fresh.Title, StringComparison.CurrentCultureIgnoreCase) && !string.Equals(fresh.Id, fresh.Title, StringComparison.CurrentCultureIgnoreCase))
            ctx.Layout.SetSection(pageId, fresh.Tab, fresh.Id, "title", fresh.Title);
        return true;
    }

    /// <summary>Adds an empty section to a page (to <paramref name="tab"/>, null on a page without tabs). It takes fields
    /// and whole sections, and stays without any until it is deleted. <paramref name="target"/>: the first field of the
    /// section it goes above (<paramref name="before"/>) or below; <paramref name="into"/>: that one was added too, and it
    /// goes into that one; null: to the end of the page. False where the name is empty or a heading of that tab, and on
    /// the pages the framework draws (Messages, Log, Help, About). The file is not written here.</summary>
    public static bool AddSection(PageContext ctx, string pageId, string tab, string name, string target = null, bool before = false, bool into = false)
    {
        tab ??= ctx.Spec.Pages.FirstOrDefault(p => p.Id == pageId)?.AllTabs.FirstOrDefault()?.Id;
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun fresh = Newcomer(ctx, pageId, tab, name, runs), onto = target == null ? null : RunOf(runs, target);
        if (fresh == null)
            return false;
        // One that keeps what is in it takes none: below it, then.
        if (into && (onto?.Added != true || Keepers(runs, onto).Count > 0))
            into = false;
        while (!into && onto != null && SchemaPage.HolderOf(runs, onto) is SectionRun holder && Keepers(runs, holder).Count > 0)
            (onto, before) = (holder, false);
        List<List<SectionRun>> lines = SectionLines(runs);
        string was = Shape(lines);
        fresh.In = into ? onto.Id : onto?.In;
        // Below the fields without a heading, whichever side was asked for.
        int at = into || onto == null ? lines.Count : lines.FindIndex(l => l.Contains(onto)) + (before && onto.Title != null ? 0 : 1);
        lines.Insert(at, [fresh]);
        return Enter(ctx, pageId, fresh, was, lines);
    }

    /// <summary>Puts a section (by its first field) into a new one of that name, which takes its place on the page. False
    /// where <see cref="AddSection"/> would not add one, and for a pinned section. The file is not written here.</summary>
    public static bool PutSectionInNew(PageContext ctx, string pageId, string head, string name)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun moved = RunOf(runs, head);
        if (moved?.Title == null || moved.Held)
            return false;
        SectionRun fresh = Newcomer(ctx, pageId, moved.Tab, name, runs);
        if (fresh == null)
            return false;
        List<List<SectionRun>> lines = SectionLines(runs);
        string was = Shape(lines);
        List<SectionRun> line = lines.First(l => l.Contains(moved));
        line[line.IndexOf(moved)] = fresh;
        (fresh.In, fresh.Under, fresh.Half, fresh.Column, fresh.Columns) = (moved.In, moved.Under, moved.Half, moved.Column, moved.Columns);
        (moved.In, moved.Under, moved.Half, moved.Column, moved.Columns) = (fresh.Id, false, false, 0, 1);
        lines.Add([moved]);
        return Enter(ctx, pageId, fresh, was, lines);
    }

    /// <summary>Puts a section (by its first field) into one the user added, below what is in it. False when nothing
    /// moved: it is pinned, the last one there already, or one of the two keeps what is in it. The file is not written
    /// here.</summary>
    public static bool PutSectionInto(PageContext ctx, string pageId, string head, string holder)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun moved = RunOf(runs, head), onto = RunOf(runs, holder);
        if (moved?.Title == null || moved.Held || onto?.Added != true || !MayStand(runs, moved, onto.Id, onto.Tab))
            return false;
        string was = Shape(SectionLines(runs));
        List<List<SectionRun>> lines = Without(runs, moved);
        moved.In = onto.Id;
        lines.Add([moved]);
        return WriteSections(ctx, pageId, was, lines);
    }

    /// <summary>Takes a section (by its first field) out of the one it stands in, to right below that one. False when it is
    /// in none, pinned, or kept there. The file is not written here.</summary>
    public static bool TakeSectionOut(PageContext ctx, string pageId, string head)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun moved = RunOf(runs, head), holder = moved == null ? null : SchemaPage.HolderOf(runs, moved);
        if (holder == null || moved.Held || !MayStandBy(runs, moved, holder))
            return false;
        string was = Shape(SectionLines(runs));
        List<List<SectionRun>> lines = Without(runs, moved);
        moved.In = holder.In;
        lines.Insert(lines.FindIndex(l => l.Contains(holder)) + 1, [moved]);
        return WriteSections(ctx, pageId, was, lines);
    }

    /// <summary>Deletes a section the user added (by what stands for it, see <see cref="AddSection"/>). False while a field
    /// or a section is in it. The file is not written here.</summary>
    public static bool DeleteSection(PageContext ctx, string pageId, string head)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun run = RunOf(runs, head);
        if (run == null || !IsEmpty(runs, run))
            return false;
        HoldPlaces(ctx, pageId, runs);
        LeaveLine(ctx, pageId, runs, run);
        ctx.Layout.ResetSection(pageId, run.Tab, run.Id);
        return true;
    }

    private static bool IsEmpty(List<SectionRun> runs, SectionRun run) => run.Added && run.Fields.All(f => f.Stub) && SchemaPage.Whole(runs, run).Count() == 1;

    /// <summary>Writes the line a section leaves as it is without it: a section under it heads its column, and what is left
    /// of one column is lines of their own.</summary>
    private static void LeaveLine(PageContext ctx, string pageId, List<SectionRun> runs, SectionRun moved)
    {
        int line = moved.Line;
        var stay = Without(runs, moved).Where(l => l.Any(r => r.Line == line)).ToList();
        stay.ForEach(KeepWidth);
        foreach (List<SectionRun> left in Normal(stay))
            WriteLine(ctx, pageId, left);
    }

    /// <summary>Asks for the name of a section of a tab; null when cancelled, and for one that is there already, which the
    /// user is told.</summary>
    private static string AskSectionName(PageContext ctx, FrameworkElement owner, string pageId, string tab, string title, string note)
    {
        string name = Clean(Prompt(owner, title, Text.T("cust.title"), "", note));
        if (name == null || !HasHeading(RunsOn(ctx, pageId), tab, name))
            return name;
        Say(Text.T("cust.sectionTaken", name));
        return null;
    }

    /// <summary>Asks for a name and adds an empty section (see <see cref="AddSection"/>). <paramref name="focus"/>: the
    /// section that has the keyboard afterwards.</summary>
    private static void NewEmptySection(PageContext ctx, string pageId, string tab, FrameworkElement owner, string target, bool before, bool into, string focus = null)
    {
        string name = AskSectionName(ctx, owner, pageId, tab, Text.T("cust.newEmptySection.title"), Text.T("cust.newEmptySection.note"));
        if (name == null || !AddSection(ctx, pageId, tab, name, target, before, into))
            return;
        _focusSection = focus;
        Commit(ctx, pageId);
    }

    /// <summary>What a section's frame carries: the key of its first field, which tells it from the page's other
    /// sections (two of them may show the same heading).</summary>
    private sealed class SectionMark
    {
        public string Head;
        public SectionRun Run;

        /// <summary>Whether another section has no room on its line, for a pinned one there that keeps its width.</summary>
        public bool Full(string dragged) =>
            Run.Shared.Any(r => r.Held) && Run.Shared.Count(r => !r.Under) >= Run.Columns && RunOf(Run.Shared, dragged) == null;
    }

    /// <summary>Where a section dropped over another lands, as <see cref="Zone"/> has it; above or below where a
    /// pinned one leaves no room on that side.</summary>
    private static DropZone SectionZone(PageContext ctx, string pageId, Border block, Point at, string dragged)
    {
        var mark = (SectionMark)block.Tag;
        DropZone zone = mark.Run.Added ? HolderZone(block, at) : Zone(block, at);
        return zone is DropZone.Left or DropZone.Right && mark.Full(dragged) && PlacedLines(ctx, pageId, dragged, mark.Head, zone == DropZone.Left, true) == null
            ? mark.Run.Added ? DropZone.Into : at.Y < block.ActualHeight / 2 ? DropZone.Above : DropZone.Below
            : zone;
    }

    /// <summary>Where a section dropped over one that takes sections lands: in it, but for a strip along its edges, which
    /// puts it beside, above or below.</summary>
    private static DropZone HolderZone(Border block, Point at)
    {
        double w = block.ActualWidth, h = block.ActualHeight, side = Math.Min(24, w / 4), end = Math.Min(12, h / 4);
        return at.X < side ? DropZone.Left : at.X > w - side ? DropZone.Right : at.Y < end ? DropZone.Above : at.Y > h - end ? DropZone.Below : DropZone.Into;
    }

    /// <summary>How far across the page a point over a section is, from 0 to 1.</summary>
    private static double Across(Border block, Point at)
    {
        SectionRun run = ((SectionMark)block.Tag).Run;
        return (run.Column + at.X / Math.Max(1, block.ActualWidth)) / run.Columns;
    }

    /// <summary>Whether a section dropped there would move. What becomes of the lines is asked only where a pinned section
    /// may be in the way.</summary>
    private static bool Lands(PageContext ctx, string pageId, string dragged, SectionRun onto, DropZone zone, double across)
    {
        string target = onto.Fields[0].Key;
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun moved = RunOf(runs, dragged);
        if (moved != null && !MayStand(runs, moved, zone == DropZone.Into ? onto.Id : onto.In, onto.Tab))
            return false;
        if (zone == DropZone.Into || !runs.Any(r => r.Held && r.Tab == onto.Tab))
            return true;
        return (zone is DropZone.Left or DropZone.Right
            ? PlacedLines(ctx, pageId, dragged, target, zone == DropZone.Left, true)
            : StackedLines(ctx, pageId, dragged, target, zone == DropZone.Above, across)) != null;
    }

    /// <summary>Whether a section may go to the lines of another one (<paramref name="holder"/>, null: of the page): not to
    /// another tab, nor into itself, and neither out of nor into one that keeps what is in it.</summary>
    private static bool MayStand(List<SectionRun> runs, SectionRun moved, string holder, string tab)
    {
        if (moved.Tab != tab)
            return false;
        if (moved.In == holder)
            return true;
        SectionRun to = holder == null ? null : runs.FirstOrDefault(r => r.Added && r.Id == holder && r.Tab == tab);
        return Keepers(runs, SchemaPage.HolderOf(runs, moved)).SequenceEqual(Keepers(runs, to)) && (to == null || !SchemaPage.Whole(runs, moved).Contains(to));
    }

    /// <summary>Of a section and those around it, the ones that keep what is in them, from the inside out.</summary>
    private static List<SectionRun> Keepers(List<SectionRun> runs, SectionRun run)
    {
        var keepers = new List<SectionRun>();
        for (SectionRun at = run; at != null; at = SchemaPage.HolderOf(runs, at))
            if (at.KeepsFields)
                keepers.Add(at);
        return keepers;
    }

    private static bool MayStandBy(List<SectionRun> runs, SectionRun moved, SectionRun other) => MayStand(runs, moved, other.In, other.Tab);

    /// <summary>What stands in a section without fields that stays, pinned or added by the user: a word that says so,
    /// which takes a dropped field.</summary>
    internal static FrameworkElement EmptySection(PageContext ctx, Setting stub)
    {
        var line = new SolidColorBrush(Theme.Line);
        var box = new Border
        {
            Tag = stub.Key,
            Child = Ui.Note(Text.T(stub.SectionAdded ? "cust.emptyAdded" : "cust.emptySection")),
            Padding = new Thickness(6, 4, 6, 4),
            Margin = new Thickness(0, 2, 0, 2),
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = line,
            Background = Brushes.Transparent,
            AllowDrop = true
        };
        box.DragOver += (s, e) =>
        {
            if (Dragged(ctx, e.Data, SectionFormat) != null)
                return;
            bool field = Dragged(ctx, e.Data, FieldFormat) != null;
            e.Effects = field ? DragDropEffects.Move : DragDropEffects.None;
            if (field)
                box.BorderBrush = new SolidColorBrush(Theme.Accent);
            e.Handled = true;
        };
        box.DragLeave += (s, e) => box.BorderBrush = line;
        box.Drop += (s, e) => box.BorderBrush = line;
        return box;
    }

    /// <summary>An empty cell of a line of fields: a dropped field goes there, and nothing else moves. Its menu gives the
    /// line's fields all of the width. <paramref name="mate"/>: a field on that line.</summary>
    internal static FrameworkElement EmptyCell(PageContext ctx, string pageId, string mate, int cell)
    {
        var line = new SolidColorBrush(Theme.Line);
        var box = new Border
        {
            Margin = new Thickness(0, 2, 0, 2),
            // Something can still be dropped on it where the fields beside it need most of the width.
            MinWidth = 40,
            MinHeight = 24,
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = line,
            Background = Brushes.Transparent,
            Opacity = 0.6,
            ToolTip = Text.T("cust.emptyCell"),
            AllowDrop = true
        };
        void Show(bool over)
        {
            box.BorderBrush = over ? new SolidColorBrush(Theme.Accent) : line;
            box.BorderThickness = new Thickness(over ? 2 : 1);
            box.Opacity = over ? 1 : 0.6;
        }
        AttachMenu(ctx, box, menu => menu.Items.Add(Item(Text.T("cust.closeGap"), () =>
        {
            CloseGaps(ctx, pageId, mate);
            Commit(ctx, pageId);
        })));
        box.DragOver += (s, e) =>
        {
            // A section on its way: the section this line is in shows where it would go.
            if (Dragged(ctx, e.Data, SectionFormat) != null)
                return;
            bool field = Dragged(ctx, e.Data, FieldFormat) != null;
            e.Effects = field ? DragDropEffects.Move : DragDropEffects.None;
            Show(field);
            e.Handled = true;
        };
        box.DragLeave += (s, e) => Show(false);
        box.Drop += (s, e) =>
        {
            Show(false);
            string dragged = Dragged(ctx, e.Data, FieldFormat);
            if (dragged == null)
                return;
            e.Handled = true;
            if (PlaceInCell(ctx, pageId, dragged, mate, cell))
                Commit(ctx, pageId);
        };
        return box;
    }

    /// <summary>An empty column beside a section that keeps its width: a dropped section goes there, that one itself too.</summary>
    internal static FrameworkElement EmptyColumn(PageContext ctx, List<SectionRun> line, int column, string pageId)
    {
        var plain = new SolidColorBrush(Theme.Line);
        TextBlock note = Ui.Note(Text.T("cust.emptyColumn"));
        note.VerticalAlignment = VerticalAlignment.Center;
        note.TextAlignment = TextAlignment.Center;
        var box = new Border
        {
            Child = note,
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = plain,
            Background = Brushes.Transparent,
            AllowDrop = true
        };
        box.DragOver += (s, e) =>
        {
            bool section = Dragged(ctx, e.Data, SectionFormat) != null;
            e.Effects = section ? DragDropEffects.Move : DragDropEffects.None;
            box.BorderBrush = section ? new SolidColorBrush(Theme.Accent) : plain;
            e.Handled = true;
        };
        box.DragLeave += (s, e) => box.BorderBrush = plain;
        box.Drop += (s, e) =>
        {
            box.BorderBrush = plain;
            e.Handled = true;
            string section = Dragged(ctx, e.Data, SectionFormat);
            if (section == null)
                return;
            var others = line.Where(r => r.Fields[0].Key != section).ToList();
            bool moved;
            if (others.Count == 0)
            {
                ctx.Layout.SetSection(pageId, line[0].Tab, line[0].Id, "column", column > 0 ? column : null);
                moved = true;
            }
            else
            {
                SectionRun next = others.FirstOrDefault(r => r.Column > column);
                moved = PlaceSection(ctx, pageId, section, (next ?? others[others.Count - 1]).Fields[0].Key, next != null, true);
            }
            if (moved)
                Commit(ctx, pageId);
        };
        return box;
    }

    private static List<SectionRun> RunsOn(PageContext ctx, string pageId) => SchemaPage.Runs(FieldsOn(ctx.Spec, pageId));

    private static SectionRun RunOf(List<SectionRun> runs, string key) => runs.FirstOrDefault(r => r.Fields.Any(f => f.Key == key));

    /// <summary>The sections line by line: those that stand side by side together.</summary>
    private static List<List<SectionRun>> SectionLines(IEnumerable<SectionRun> runs)
    {
        var lines = new List<List<SectionRun>>();
        int line = -1;
        foreach (SectionRun run in runs)
        {
            if (lines.Count == 0 || run.Line != line)
                lines.Add([]);
            line = run.Line;
            lines[lines.Count - 1].Add(run);
        }
        return lines;
    }

    /// <summary>The page's sections as text, to tell whether a move changed them: lines, the columns of each ("|"),
    /// the sections under another one ("/"), and the section each line is in.</summary>
    private static string Shape(IEnumerable<List<SectionRun>> lines) =>
        string.Join("\n", lines.Select(l => $"{l[0].In}>" + string.Concat(l.Select((r, i) =>
            (i == 0 ? "" : r.Under ? "/" : "|") + string.Join(",", r.Fields.Select(f => f.Key))))));

    /// <summary>The lines as the page draws them: the first section of a line is under none, and a line of one
    /// column, where no section keeps room for more, is sections one under the other, each a line of its own.</summary>
    private static List<List<SectionRun>> Normal(IEnumerable<List<SectionRun>> lines)
    {
        var normal = new List<List<SectionRun>>();
        foreach (List<SectionRun> line in lines.Where(l => l.Count > 0))
        {
            line[0].Under = false;
            if (line.Count(r => !r.Under) > 1 || line.Any(r => r.Half || (r.Held && r.Columns > 1)))
            {
                normal.Add(line);
                continue;
            }
            foreach (SectionRun run in line)
            {
                run.Under = false;
                normal.Add([run]);
            }
        }
        return normal;
    }

    /// <summary>The lines without a section. A section that stood under it heads its column then; the section
    /// itself is under none until it is put somewhere.</summary>
    private static List<List<SectionRun>> Without(List<SectionRun> runs, SectionRun moved)
    {
        int at = runs.IndexOf(moved);
        if (!moved.Under && at + 1 < runs.Count && runs[at + 1].Line == moved.Line)
            runs[at + 1].Under = false;
        moved.Under = false;
        return SectionLines(runs.Where(r => r != moved));
    }

    /// <summary>The lines as the page would have them after a move: the pinned sections in their places and the others
    /// around them. Null when that is how the page is already (<paramref name="was"/>, its <see cref="Shape"/> before the
    /// move), or when a pinned one would not keep its place. Nothing is written.</summary>
    private static List<List<SectionRun>> Settled(PageContext ctx, string pageId, string was, List<List<SectionRun>> lines)
    {
        // The lines before the move say where a section pinned on its line is.
        List<List<SectionRun>> before = SectionLines(RunsOn(ctx, pageId));
        foreach (SectionRun run in lines.SelectMany(l => l).Where(r => r.Pin == PinnedSection.Here && r.At == null))
            run.At = before.Where(l => l[0].SharesSpace(run)).ToList().FindIndex(l => RunOf(l, run.Fields[0].Key) != null);
        if (!lines.All(SchemaPage.Holds))
            return null;
        foreach (List<SectionRun> line in lines)
            KeepWidth(line);
        lines = Normal(lines).GroupBy(l => (l[0].Tab, l[0].In)).SelectMany(space => SchemaPage.Arrange(space.ToList())).ToList();
        return Shape(lines) == was ? null : lines;
    }

    /// <summary>Writes the page's sections as these lines have them, once <see cref="Settled"/>. False when nothing
    /// moved.</summary>
    private static bool WriteSections(PageContext ctx, string pageId, string was, List<List<SectionRun>> lines) =>
        WriteSettled(ctx, pageId, Settled(ctx, pageId, was, lines));

    /// <summary>Writes lines that are <see cref="Settled"/>: an order for every field, and for every section the line it
    /// shares (a row named after the line's first field) or none, and whether it stands under the one before it there.
    /// False for null.</summary>
    private static bool WriteSettled(PageContext ctx, string pageId, List<List<SectionRun>> lines)
    {
        if (lines == null)
            return false;
        List<SectionRun> before = RunsOn(ctx, pageId);
        HoldPlaces(ctx, pageId, before);
        KeepSections(ctx, before, null);
        int order = 0;
        foreach (List<SectionRun> line in lines)
            WriteLine(ctx, pageId, line);
        foreach (SectionRun run in SchemaPage.Reading(lines.SelectMany(l => l).ToList()))
            foreach (Setting field in run.Fields)
                if (field.Stub)
                    ctx.Layout.SetSection(pageId, run.Tab, run.Id, "order", order++ * 10);
                else
                    ctx.Layout.SetField(field.Key, "order", order++ * 10);
        return true;
    }

    /// <summary>Sections that stood beside others and have nothing beside them now keep half the width, on their side.</summary>
    private static void KeepWidth(List<SectionRun> line)
    {
        if (line.Count(r => !r.Under) > 1 || line.Any(r => r.Held && r.Columns > 1))
            return;
        foreach (SectionRun run in line.Where(r => r.Columns > 1))
        {
            run.Half = true;
            run.Column = Math.Min(run.Column, 1);
        }
    }

    /// <summary>Writes the row of a line's sections, which of them stand under another one and the section the line is in. A section on a line of
    /// its own gets <c>""</c> where the project declares a row for it, which would put it beside others.</summary>
    private static void WriteLine(PageContext ctx, string pageId, List<SectionRun> line)
    {
        string row = line.Count > 1 ? $"row-{line[0].Fields[0].Key}" : null;
        foreach (SectionRun run in line.Where(r => r.Id != null))
        {
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "row", row ?? OwnLine(ctx, pageId, run.Tab, run.Id));
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "in", InEntry(ctx, pageId, run.Tab, run.Id, run.In));
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "under", run.Under ? true : null);
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "half", run.Half ? true : null);
            if (!run.Held)
                ctx.Layout.SetSection(pageId, run.Tab, run.Id, "column", run.Half && run.Column > 0 ? run.Column : null);
        }
    }

    // What the layout file says for the section another one stands in, null for the page itself: nothing where the project
    // has it so, "" for the page against a section the project puts it into. With a line or a pin of the user's it names the
    // section all the same: without it, those are from before the project had it so, and were on the page.
    private static string InEntry(PageContext ctx, string pageId, string tab, string id, string holder)
    {
        if (holder != ctx.Spec.DeclaredInsideOf(id, pageId, tab))
            return holder ?? "";
        LayoutSection its = ctx.Layout.SectionOf(pageId, tab, id);
        return its?.Row != null || Array.IndexOf(PinnedSection.Places, its?.Pin?.Trim().ToLowerInvariant()) >= 0 ? holder : null;
    }

    // What the layout file says for a section on a line of its own: "" against a row the project declares, else nothing.
    private static string OwnLine(PageContext ctx, string pageId, string tab, string id) =>
        ctx.Spec.DeclaredRowOf(id, pageId, tab) != null ? "" : null;

    /// <summary>Puts a section (by its first field) before or after another. Beside it: on that section's line, in a
    /// column of its own left or right of that one's. Above or below it: on a line of its own, above or below the
    /// whole line the other is on. Where a pinned section keeps that place, it goes beside that one instead, into a
    /// column there. The fields before the page's first heading stay on top. False when nothing moved.</summary>
    public static bool PlaceSection(PageContext ctx, string pageId, string head, string target, bool before, bool beside) =>
        WriteSettled(ctx, pageId, PlacedLines(ctx, pageId, head, target, before, beside));

    /// <summary>The lines after <see cref="PlaceSection"/>, or null when nothing would move. Nothing is written.
    /// <paramref name="across"/>: how far across the page it was dropped, from 0 to 1, which picks the column beside a
    /// pinned section.</summary>
    private static List<List<SectionRun>> PlacedLines(PageContext ctx, string pageId, string head, string target, bool before, bool beside, double? across = null)
    {
        if (pageId == Messages)
            return null;
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun moved = RunOf(runs, head), onto = RunOf(runs, target);
        // Each tab has its own sections: one stays on its tab. A pinned one stays altogether.
        if (moved == null || onto == null || moved == onto || moved.Title == null || moved.Held || !MayStandBy(runs, moved, onto))
            return null;
        string was = Shape(SectionLines(runs));

        // Each try starts from the page as it is, for it changes the sections it moves.
        List<List<SectionRun>> Try(Func<List<List<SectionRun>>, int, bool> put)
        {
            runs = RunsOn(ctx, pageId);
            (moved, onto) = (RunOf(runs, head), RunOf(runs, target));
            List<List<SectionRun>> lines = Without(runs, moved);
            moved.In = onto.In;
            return put(lines, lines.FindIndex(l => l.Contains(onto))) ? Settled(ctx, pageId, was, lines) : null;
        }

        if (beside && onto.Title != null)
            return Try((lines, at) => Besides(lines[at], moved, onto, before));

        // Below the fields without a heading, whichever side was asked for.
        before = before && onto.Title != null;
        // The pinned line next to that side, which would come to stand between the two.
        int Next(List<List<SectionRun>> lines, int at)
        {
            int next = before ? at - 1 : at + 1;
            return next >= 0 && next < lines.Count && lines[next][0].SharesSpace(moved) && SchemaPage.PinOf(lines[next]) != null ? next : -1;
        }
        bool Reached(List<List<SectionRun>> lines, bool close)
        {
            if (lines == null)
                return false;
            int by = lines.FindIndex(l => l.Contains(moved)) - lines.FindIndex(l => l.Contains(onto));
            return close ? by == (before ? -1 : 1) : before ? by < 0 : by > 0;
        }

        bool held = false, pinned = false;
        int count = 0, from = 0;
        List<List<SectionRun>> plain = Try((lines, at) =>
        {
            (pinned, held, count, from) = (SchemaPage.PinOf(lines[at]) != null, Next(lines, at) >= 0, lines.Count, at);
            lines.Insert(before ? at : at + 1, [moved]);
            return true;
        });
        if (Reached(plain, held))
            return plain;
        // From above a pinned line to right below it: the section after it takes the line that gets free.
        if (pinned && !before)
            for (int i = from + 2; i <= count; i++)
            {
                List<List<SectionRun>> filled = Try((lines, at) =>
                {
                    lines.Insert(i, [moved]);
                    return true;
                });
                if (Reached(filled, true))
                    return filled;
            }
        // The pinned line cannot make room: beside the pinned section, then.
        return !held && !(pinned && before) ? null
            : Try((lines, at) => Docks(lines[pinned && before ? at : Next(lines, at)], moved, pinned && before ? onto : null, across));
    }

    /// <summary>Puts a section on another one's line, in a column of its own beside the whole column that one is in. Where
    /// pinned sections leave no room for one more, on top of the next column on that side, or in an empty one. False when
    /// there is none.</summary>
    private static bool Besides(List<SectionRun> line, SectionRun moved, SectionRun onto, bool before)
    {
        int first = line.IndexOf(onto), end = first + 1;
        while (first > 0 && line[first].Under)
            first--;
        while (end < line.Count && line[end].Under)
            end++;
        line.Insert(before ? first : end, moved);
        if (SchemaPage.Holds(line))
            return true;
        line.Remove(moved);
        int next = before ? first - 1 : end;
        while (next > 0 && next < line.Count && line[next].Under)
            next--;
        return (next >= 0 && next < line.Count && Tops(line, moved, next)) || Joins(line, moved);
    }

    /// <summary>Puts a section on top of a column of a line, by that column's first section. False, and nothing changed,
    /// where a pinned one below it would go down.</summary>
    private static bool Tops(List<SectionRun> line, SectionRun moved, int first)
    {
        SectionRun top = line[first];
        line.Insert(first, moved);
        top.Under = true;
        if (SchemaPage.Holds(line))
            return true;
        line.RemoveAt(first);
        top.Under = false;
        return false;
    }

    /// <summary>Puts a section on a pinned line: into the column nearest to where it was dropped, else to
    /// <paramref name="onto"/> or to the side it stood on; on top of the sections there, for the pinned ones stay. False
    /// when no column takes it.</summary>
    private static bool Docks(List<SectionRun> line, SectionRun moved, SectionRun onto, double? across)
    {
        int columns = line.Max(r => r.Columns);
        double? wanted = across * columns - 0.5 ?? onto?.Column ?? (moved.Columns > 1 ? moved.Column : null);
        // With no wish, an empty column comes first.
        foreach (int column in Enumerable.Range(0, columns).OrderBy(c => wanted is double w ? Math.Abs(c - w) : line.Any(r => r.Column == c) ? 1 : 0))
        {
            int first = line.FindIndex(r => r.Column == column);
            if (first >= 0 && Tops(line, moved, first))
                return true;
            if (first >= 0)
                continue;
            int at = line.FindIndex(r => r.Column > column);
            line.Insert(at < 0 ? line.Count : at, moved);
            if (SchemaPage.Holds(line))
                return true;
            line.Remove(moved);
        }
        return false;
    }

    /// <summary>Puts a section on a line, in a column of its own at the end or, where pinned sections there leave no room at
    /// the end, in the last empty one. False, and nothing changed, when there is none.</summary>
    private static bool Joins(List<SectionRun> line, SectionRun moved)
    {
        // One of half the width on the right has its room on the left.
        if (line.All(r => !r.Held && r.Column == 1 && r.Columns == 2))
        {
            line.Insert(0, moved);
            return true;
        }
        for (int i = line.Count; i >= 0; i--)
        {
            if (i < line.Count && line[i].Under)
                continue;
            line.Insert(i, moved);
            if (SchemaPage.Holds(line))
                return true;
            line.RemoveAt(i);
        }
        return false;
    }

    /// <summary>Puts a section (by its first field) above or under another in that one's column, where that one
    /// stands beside others on its line; elsewhere above or below the other's line, as <see cref="PlaceSection"/>
    /// does. False when nothing moved.</summary>
    public static bool StackSection(PageContext ctx, string pageId, string head, string target, bool before) =>
        WriteSettled(ctx, pageId, StackedLines(ctx, pageId, head, target, before));

    /// <summary>The lines after <see cref="StackSection"/>, or null when nothing would move. Nothing is written.
    /// <paramref name="across"/> as <see cref="PlacedLines(PageContext, string, string, string, bool, bool, double?)"/> has
    /// it.</summary>
    private static List<List<SectionRun>> StackedLines(PageContext ctx, string pageId, string head, string target, bool before, double? across = null)
    {
        if (pageId == Messages)
            return null;
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun moved = RunOf(runs, head), onto = RunOf(runs, target);
        if (moved == null || onto == null || moved == onto || moved.Title == null || moved.Held || !MayStandBy(runs, moved, onto))
            return null;
        if (onto.Title == null || onto.Columns < 2)
            return PlacedLines(ctx, pageId, head, target, before, false, across);
        string was = Shape(SectionLines(runs));
        List<List<SectionRun>> lines = Without(runs, moved);
        moved.In = onto.In;
        List<SectionRun> line = lines.First(l => l.Contains(onto));
        int at = line.IndexOf(onto);
        if (before)
        {
            moved.Under = onto.Under;
            onto.Under = true;
            line.Insert(at, moved);
        }
        else
        {
            moved.Under = true;
            line.Insert(at + 1, moved);
        }
        // Not above a pinned section, which would go down.
        return SchemaPage.Holds(line) ? Settled(ctx, pageId, was, lines) : PlacedLines(ctx, pageId, head, target, before, false, across);
    }

    /// <summary>The lines after a section moved one line up or down: out of the line it shares, to just above or
    /// below it, or past the next line. Null when there is nowhere to go.</summary>
    private static List<List<SectionRun>> Stepped(List<SectionRun> runs, SectionRun moved, int by)
    {
        if (moved == null || moved.Title == null || moved.Held)
            return null;
        List<List<SectionRun>> lines = SectionLines(runs);
        int at = lines.FindIndex(l => l.Contains(moved));
        if (lines[at].Count > 1)
        {
            // A pinned line stays: out of it a section goes to the side that has room for one more line.
            string pin = SchemaPage.PinOf(lines[at]);
            if (pin != null && by < 0 != (pin == PinnedSection.Bottom))
                return null;
            lines = Without(runs, moved);
            lines.Insert(by < 0 ? at : at + 1, [moved]);
            return lines;
        }
        int to = at + by;
        // Past a pinned section, which stays, to the next that can make room.
        while (to >= 0 && to < lines.Count && SchemaPage.PinOf(lines[to]) != null && lines[to][0].SharesSpace(moved))
            to += by;
        if (to < 0 || to >= lines.Count || lines[to][0].Title == null || !lines[to][0].SharesSpace(moved))
            return null;
        lines.RemoveAt(at);
        lines.Insert(to, [moved]);
        return lines;
    }

    /// <summary>Moves a section (by its first field) one line up (<paramref name="by"/> -1) or down (1): out of the
    /// line it shares, or past the next line. False when nothing moved.</summary>
    public static bool StepSection(PageContext ctx, string pageId, string head, int by)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        string was = Shape(SectionLines(runs));
        List<List<SectionRun>> lines = Stepped(runs, RunOf(runs, head), by);
        return lines != null && WriteSections(ctx, pageId, was, lines);
    }

    /// <summary>The lines after a section went to the end of the line above its own, in a column of its own there,
    /// or (<paramref name="alone"/>) out of the line it shares to one of its own below. Null when that cannot
    /// be.</summary>
    private static List<List<SectionRun>> Sided(List<SectionRun> runs, SectionRun moved, bool alone)
    {
        if (moved == null || moved.Title == null || moved.Held)
            return null;
        List<List<SectionRun>> lines = SectionLines(runs);
        int at = lines.FindIndex(l => l.Contains(moved));
        if (alone)
        {
            if (lines[at].Count < 2)
                return null;
            lines = Without(runs, moved);
            lines.Insert(at + 1, [moved]);
            return lines;
        }
        if (at == 0 || lines[at - 1][0].Title == null || !lines[at - 1][0].SharesSpace(moved))
            return null;
        lines = Without(runs, moved);
        return Joins(lines[at - 1], moved) ? lines : null;
    }

    /// <summary>Puts a section beside the one above (<paramref name="alone"/>: back on a line of its own).</summary>
    public static bool SideSection(PageContext ctx, string pageId, string head, bool alone)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        string was = Shape(SectionLines(runs));
        List<List<SectionRun>> lines = Sided(runs, RunOf(runs, head), alone);
        return lines != null && WriteSections(ctx, pageId, was, lines);
    }

    /// <summary>Gives a section half the width of its line, whatever stands beside it, or the whole line: out of the one
    /// it shares then. False when nothing changed; a pinned one stays as it is.</summary>
    public static bool HalveSection(PageContext ctx, string pageId, string head, bool half)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun run = RunOf(runs, head);
        if (run?.Title == null || run.Held || half == run.Columns > 1)
            return false;
        if (half || run.Shared.Count == 1)
        {
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "half", half ? true : null);
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "column", null);
            return true;
        }
        string was = Shape(SectionLines(runs));
        // The first of a column by itself goes above the others, any other below the line.
        bool above = run.Shared[0] == run && run.Shared.Count(r => !r.Under) == 1;
        List<List<SectionRun>> lines = SectionLines(runs);
        int at = lines.FindIndex(l => l.Contains(run));
        lines = Without(runs, run);
        lines.Insert(above ? at : at + 1, [run]);
        (run.Half, run.Column, run.Columns) = (false, 0, 1);
        return WriteSections(ctx, pageId, was, lines);
    }

    /// <summary>Moves a section with all its fields to the end of another page, or of a tab
    /// (<paramref name="targetTab"/> null: the one the project's declaration puts its fields on there). Where that tab
    /// has a section of its name, the fields go to the end of that one, so no heading shows twice. The fields keep the
    /// rows they share; the section leaves the line it stood on.</summary>
    public static bool MoveSectionToPage(PageContext ctx, string pageId, string head, string targetPage, string targetTab = null)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun moved = RunOf(runs, head);
        if (moved == null || moved.Title == null || moved.Held || !FitsWhole(runs, moved, targetPage) || (targetPage == pageId && (targetTab == null || targetTab == moved.Tab))
            || Keepers(runs, SchemaPage.HolderOf(runs, moved)).Count > 0)
            return false;
        if (moved.Added)
        {
            MoveAdded(ctx, pageId, runs, moved, targetPage, targetTab);
            return true;
        }
        HoldPlaces(ctx, pageId, runs);
        LeaveLine(ctx, pageId, runs, moved);
        // A heading the layout file keeps goes along (a window that names its language), and so does the bond to its
        // fields, to the tab the section lands on there.
        string title = ctx.Layout.SectionOf(pageId, moved.Tab, moved.Id)?.Title;
        string tab = targetTab ?? ctx.Spec.TabOf?.Invoke(moved.Fields[0].Key, targetPage);
        var there = FieldsOn(ctx.Spec, targetPage).Where(s => !moved.Fields.Contains(s)).ToList();
        int last = there.FindLastIndex(s => s.SectionId == moved.Id && s.TabId == tab);
        ctx.Layout.ResetSection(pageId, moved.Tab, moved.Id);
        // A section of that name there keeps its own heading and its place.
        if (last < 0)
        {
            if (title != null)
                ctx.Layout.SetSection(targetPage, tab, moved.Id, "title", title);
            // At the end of the page, on a line of its own, whatever row the project declares for it there.
            ctx.Layout.SetSection(targetPage, tab, moved.Id, "row", OwnLine(ctx, targetPage, tab, moved.Id));
            ctx.Layout.SetSection(targetPage, tab, moved.Id, "in", InEntry(ctx, targetPage, tab, moved.Id, null));
            ctx.Layout.SetSection(targetPage, tab, moved.Id, "half", moved.Columns > 1 ? true : null);
        }
        bool keeps = moved.KeepsFields || (last >= 0 && there[last].SectionKeepsFields);
        bool keptThere = ctx.Spec.KeptSections.Any(k => k.Is(moved.Id, targetPage, tab));
        ctx.Layout.SetSection(targetPage, tab, moved.Id, "keepFields", keeps == keptThere ? null : (JToken)keeps);
        there.InsertRange(last < 0 ? there.Count : last + 1, moved.Fields);
        foreach (Setting field in moved.Fields)
            PutOn(ctx, field, targetPage, tab);
        KeepEmptied(ctx, targetPage, there.Select(s => s.Key).ToList(), null, false);
        return true;
    }

    /// <summary>Whether a section, with all that is in it, can go to a page.</summary>
    private static bool FitsWhole(List<SectionRun> runs, SectionRun run, string pageId) =>
        SchemaPage.Whole(runs, run).SelectMany(r => r.Fields).All(f => Fits(f, pageId));

    /// <summary>Moves a section the user added to the end of another page or tab, with the fields and the sections in it as
    /// they stand there. Of a section whose name that tab has already, the fields go to the end of that one; so does what is
    /// in one the project puts others into on both.</summary>
    private static void MoveAdded(PageContext ctx, string pageId, List<SectionRun> runs, SectionRun moved, string targetPage, string targetTab)
    {
        var whole = SchemaPage.Whole(runs, moved).ToList();
        HoldPlaces(ctx, pageId, runs);
        KeepSections(ctx, runs, null);
        LeaveLine(ctx, pageId, runs, moved);
        // The lines in it go along, those too that the project declares for this page.
        foreach (List<SectionRun> line in SectionLines(runs).Where(l => !l.Contains(moved) && l.All(whole.Contains)))
            WriteLine(ctx, pageId, line);
        Setting first = whole.SelectMany(r => r.Fields).FirstOrDefault(f => !f.Stub);
        string tab = targetTab ?? ctx.Spec.TabOf?.Invoke((first ?? moved.Fields[0]).Key, targetPage);
        var fields = new HashSet<Setting>(whole.SelectMany(r => r.Fields));
        var there = FieldsOn(ctx.Spec, targetPage).Where(s => !fields.Contains(s)).ToList();
        List<SectionRun> others = SchemaPage.Runs(there);
        var keys = there.Select(s => s.Key).ToList();
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var arriving = new Dictionary<string, SectionRun>(StringComparer.Ordinal);
        foreach (SectionRun run in whole)
        {
            bool joins = !run.Added || others.Any(r => r.Given && r.Tab == tab && r.Id == run.Id);
            int last = joins ? there.FindLastIndex(s => s.SectionId == run.Id && s.TabId == tab) : -1;
            string id = names[run.Id] = joins ? run.Id : FreeId(ctx, targetPage, tab, run.Id, others);
            if (last < 0)
            {
                ctx.Layout.CopySection(pageId, run.Tab, run.Id, targetPage, tab, id);
                ctx.Layout.SetSection(targetPage, tab, id, "in", InEntry(ctx, targetPage, tab, id, run == moved ? null : names[run.In]));
                if (run.Added)
                    ctx.Layout.SetSection(targetPage, tab, id, "added", ctx.Spec.DeclaredHolder(id, targetPage, tab) ? null : true);
                if (id != run.Id && ctx.Layout.SectionOf(targetPage, tab, id)?.Title == null)
                    ctx.Layout.SetSection(targetPage, tab, id, "title", run.Title);
            }
            if (run == moved && !joins)
            {
                // On a line of its own there, whatever row the project declares for it.
                ctx.Layout.SetSection(targetPage, tab, id, "row", OwnLine(ctx, targetPage, tab, id));
                foreach (string property in new[] { "under", "column" })
                    ctx.Layout.SetSection(targetPage, tab, id, property, null);
                ctx.Layout.SetSection(targetPage, tab, id, "half", moved.Columns > 1 ? true : null);
            }
            bool keeps = run.KeepsFields || (last >= 0 && there[last].SectionKeepsFields);
            bool keptThere = ctx.Spec.KeptSections.Any(k => k.Is(run.Id, targetPage, tab));
            ctx.Layout.SetSection(targetPage, tab, id, "keepFields", keeps == keptThere ? null : (JToken)keeps);
            int at = last < 0 ? keys.Count : keys.IndexOf(there[last].Key) + 1;
            foreach (Setting field in run.Fields)
            {
                string key = field.Key;
                if (field.Stub && !joins)
                {
                    key = Resolve.PlaceKey(targetPage, tab, id);
                    arriving[key] = new SectionRun { Id = id, Tab = tab };
                }
                else if (field.Stub)
                    continue;
                else
                {
                    PutOn(ctx, field, targetPage, tab);
                    if (id != run.Id)
                        ctx.Layout.SetField(key, "section", id);
                }
                keys.Insert(at++, key);
            }
        }
        KeepEmptied(ctx, targetPage, keys, null, false, null, arriving);
        foreach (SectionRun run in whole)
            ctx.Layout.ResetSection(pageId, run.Tab, run.Id);
    }

    /// <summary>Pins a section (by its first field) to the top or the bottom of its page or to the line it is on
    /// (<see cref="PinnedSection.Places"/>), or lets go of it (<paramref name="pin"/> null). Only this section is pinned:
    /// those beside it go along to an end of the page, but stay free to leave, and its column and its width remain. Beside a
    /// section pinned elsewhere it leaves the line for that end by itself. A section without fields that only the pin
    /// kept goes when it is let go of. False when nothing changed. The file is not written here.</summary>
    public static bool PinSection(PageContext ctx, string pageId, string head, string pin)
    {
        List<SectionRun> runs = RunsOn(ctx, pageId);
        SectionRun run = RunOf(runs, head);
        if (run == null || run.Title == null || !Resolve.TakesPins(pageId) || run.Pin == pin || (pin != null && Array.IndexOf(PinnedSection.Places, pin) < 0))
            return false;
        // In another section it is at no end of the page.
        if (run.In != null && pin != null && pin != PinnedSection.Here)
            return false;
        List<List<SectionRun>> lines = SectionLines(runs.Where(r => r.SharesSpace(run)));
        int at = lines.FindIndex(l => l.Contains(run));
        string was = run.Pin, others = SchemaPage.PinOf(lines[at].Where(r => r != run).ToList());
        if (pin != null && pin != PinnedSection.Here && others != null && others != pin)
        {
            string shape = Shape(SectionLines(runs));
            List<List<SectionRun>> left = Without(runs, run);
            left.Insert(left.FindIndex(l => l[0].SharesSpace(run)), [run]);
            (run.Pin, run.At, run.Column, run.Columns, run.Depth) = (pin, null, Math.Min(run.Column, 1), 2, 0);
            WriteSections(ctx, pageId, shape, left);
        }
        ctx.Layout.SetSection(pageId, run.Tab, run.Id, "pin", pin == ctx.Spec.DeclaredPinOf(run.Id, pageId, run.Tab) ? null : pin ?? PinnedSection.Loose);
        ctx.Layout.SetSection(pageId, run.Tab, run.Id, "at", pin == PinnedSection.Here ? at : null);
        ctx.Layout.SetSection(pageId, run.Tab, run.Id, "in", InEntry(ctx, pageId, run.Tab, run.Id, run.In));
        HoldColumn(ctx, pageId, run, pin != null);
        if (pin != null)
            return true;
        if (!run.Added)
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "order", null);
        // Its width stays with nothing beside it.
        run.Pin = null;
        KeepWidth(lines[at]);
        WriteLine(ctx, pageId, lines[at]);
        // Let go of, a section pinned where it is stays there until it is moved.
        if (was == PinnedSection.Here)
        {
            HoldPlaces(ctx, pageId, runs);
            KeepSections(ctx, runs, null);
            int order = 0;
            foreach (Setting field in SchemaPage.Reading(runs).SelectMany(r => r.Fields))
            {
                if (!field.Stub)
                    ctx.Layout.SetField(field.Key, "order", order * 10);
                else if (RunOf(runs, field.Key) is SectionRun kept && (kept != run || kept.Added))
                    ctx.Layout.SetSection(pageId, kept.Tab, kept.Id, "order", order * 10);
                order++;
            }
        }
        return true;
    }

    /// <summary>The picture of half the width: a frame with its left half filled.</summary>
    private static FrameworkElement HalfIcon(Brush brush) => new Border
    {
        Width = 13,
        Height = 11,
        CornerRadius = new CornerRadius(2),
        BorderThickness = new Thickness(1),
        BorderBrush = brush,
        Child = new Border { Width = 5, HorizontalAlignment = HorizontalAlignment.Left, Background = brush }
    };

    /// <summary>A section's heading in the customise mode: a grip to drag the whole section by, and its menu
    /// (rename, move to a page, up and down, beside the section above, pin, reset).</summary>
    public static FrameworkElement WrapHeading(PageContext ctx, SectionRun run, TextBlock title, string pageId)
    {
        string head = run.Fields[0].Key;
        Thickness margin = title.Margin;
        title.Margin = new Thickness(0);
        title.VerticalAlignment = VerticalAlignment.Center;
        var grip = new TextBlock
        {
            Text = "⋮⋮",
            FontSize = 12,
            Foreground = Theme.SubFg,
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.SizeAll
        };
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        // A pinned section, or one beside it, cannot be dragged: no grip.
        if (!run.Held)
            line.Children.Add(grip);
        line.Children.Add(title);
        // In the corner, half the width and a box that binds the fields to the section, as the menu's entries do, and the pin.
        var corner = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, -3, -2, -3), VerticalAlignment = VerticalAlignment.Center };
        var header = new DockPanel();
        DockPanel.SetDock(corner, Dock.Right);
        header.Children.Add(corner);
        header.Children.Add(line);
        // The heading keeps its height: the frame's padding is taken off the gap above and below it.
        var box = new NamedFrame
        {
            Child = header,
            Margin = new Thickness(0, Math.Max(0, margin.Top - 3), 0, Math.Max(0, margin.Bottom - 3)),
            Padding = new Thickness(6, 3, 6, 3),
            CornerRadius = new CornerRadius(6),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            Focusable = true,
            ToolTip = Text.T(run.Held ? "cust.held.section" : "cust.drag.section")
        };
        System.Windows.Automation.AutomationProperties.SetName(box, run.Title);

        void Rename()
        {
            string name = Prompt(box, Text.T("cust.rename.section", run.Title), Text.T("cust.title"), run.Title);
            if (name == null || !NamesGoTo(ctx, box, name, out OwnLanguage own))
                return;
            NameSection(ctx, own, pageId, run.Tab, run.Id, name);
            Commit(ctx, pageId, own);
        }
        void Step(int by)
        {
            if (!StepSection(ctx, pageId, head, by))
                return;
            _focusSection = head;
            Commit(ctx, pageId);
        }
        void Side(bool alone)
        {
            if (!SideSection(ctx, pageId, head, alone))
                return;
            _focusSection = head;
            Commit(ctx, pageId);
        }

        // Pinned, the section keeps its place whatever is moved around it, with fields or without: where it is by the pin
        // in its corner, at an end of the page by its menu. A click on what it is pinned by lets go.
        string pinned = run.Pin;
        void Pin(string place)
        {
            if (!PinSection(ctx, pageId, head, place))
                return;
            _focusSection = head;
            Commit(ctx, pageId);
        }
        if (Resolve.TakesPins(pageId))
        {
            string says = Text.T(pinned switch
            {
                null => "cust.pin.here",
                PinnedSection.Top => "cust.pinned.top",
                PinnedSection.Bottom => "cust.pinned.bottom",
                _ => "cust.pinned.here"
            });
            Button pin = Ui.IconButton(Icons.Pin, Icons.Font, says);
            pin.Width = pin.Height = 20;
            pin.FontSize = 11;
            pin.Foreground = pinned == null ? Theme.SubFg : new SolidColorBrush(Theme.AccentText);
            pin.Template = Ui.ButtonTemplate(pinned == null ? Colors.Transparent : Theme.AccentSoft, Theme.Hover, Colors.Transparent, Ui.ControlRadius, new Thickness(0));
            pin.Click += (s, e) => Pin(pinned == null ? PinnedSection.Here : null);
            corner.Children.Add(pin);
        }
        // Its fields stay in it, and no other field joins it; the section still moves as a whole. Written only where
        // it differs from what the extension declares.
        void Keep()
        {
            bool declared = ctx.Spec.KeptSections.Any(k => k.Is(run.Id, pageId, run.Tab));
            ctx.Layout.SetSection(pageId, run.Tab, run.Id, "keepFields", !run.KeepsFields == declared ? null : (JToken)!run.KeepsFields);
            _focusSection = head;
            Commit(ctx, pageId);
        }
        var bond = new CheckBox
        {
            IsChecked = run.KeepsFields,
            ToolTip = Text.T("cust.kept.tip"),
            Template = Ui.CheckTemplate(),
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 0, 7, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        System.Windows.Automation.AutomationProperties.SetName(bond, Text.T("cust.keepFields"));
        bond.Click += (s, e) => Keep();
        corner.Children.Insert(0, bond);
        // Half the width, as the menu's entry; a pinned section keeps the width it has.
        void Halve()
        {
            if (!HalveSection(ctx, pageId, head, run.Columns < 2))
                return;
            _focusSection = head;
            Commit(ctx, pageId);
        }
        bool narrow = run.Columns > 1;
        Button width = Ui.IconButton(null, null, Text.T("cust.half"));
        width.Content = HalfIcon(narrow ? new SolidColorBrush(Theme.AccentText) : Theme.SubFg);
        width.Width = width.Height = 20;
        width.Margin = new Thickness(0, 0, 6, 0);
        width.Template = Ui.ButtonTemplate(narrow ? Theme.AccentSoft : Colors.Transparent, Theme.Hover, Colors.Transparent, Ui.ControlRadius, new Thickness(0));
        width.Click += (s, e) => Halve();
        if (run.Held)
        {
            width.IsEnabled = false;
            width.ToolTip = Text.T("cust.half.held");
            ToolTipService.SetShowOnDisabled(width, true);
        }
        corner.Children.Insert(0, width);
        // Into a section the user added, a new one around it, or out of the one it stands in.
        MenuItem IntoMenu(List<SectionRun> runs, SectionRun mine)
        {
            void Done(bool moved)
            {
                if (!moved)
                    return;
                _focusSection = head;
                Commit(ctx, pageId);
            }
            var into = new MenuItem { Header = Text.T("cust.moveToSection"), IsEnabled = !mine.Held };
            var whole = new HashSet<SectionRun>(SchemaPage.Whole(runs, mine));
            foreach (SectionRun other in SchemaPage.Reading(runs).Where(r => r.Added && r.Tab == mine.Tab && !whole.Contains(r)))
            {
                string holder = other.Fields[0].Key;
                MenuItem entry = Item(other.Title, () => Done(PutSectionInto(ctx, pageId, head, holder)));
                entry.IsEnabled = other.Id != mine.In && MayStand(runs, mine, other.Id, other.Tab);
                into.Items.Add(entry);
            }
            if (into.Items.Count > 0)
                into.Items.Add(new Separator());
            if (SchemaPage.HolderOf(runs, mine) is SectionRun around)
            {
                MenuItem leave = Item(Text.T("cust.outOfSection", around.Title), () => Done(TakeSectionOut(ctx, pageId, head)));
                leave.IsEnabled = MayStandBy(runs, mine, around);
                into.Items.Add(leave);
            }
            into.Items.Add(Item(Text.T("cust.newSection"), () =>
            {
                string name = AskSectionName(ctx, box, pageId, mine.Tab, Text.T("cust.newSection.title", mine.Title), Text.T("cust.newSection.around", mine.Title));
                Done(name != null && PutSectionInNew(ctx, pageId, head, name));
            }));
            return into;
        }
        void Fill(ContextMenu menu)
        {
            List<SectionRun> runs = RunsOn(ctx, pageId);
            SectionRun mine = RunOf(runs, head);
            MenuItem rename = Item(Text.T("cust.rename"), Rename);
            rename.InputGestureText = "F2";
            menu.Items.Add(rename);
            menu.Items.Add(StyleMenu(run.Style, style =>
            {
                ctx.Layout.SetSection(pageId, run.Tab, run.Id, "style", StyleOverride(style, ctx.Spec.DeclaredStyleOf(run.Id, pageId, run.Tab)));
                _focusSection = head;
                Commit(ctx, pageId);
            }));
            var move = new MenuItem { Header = Text.T("cust.moveTo") };
            AddPages(ctx, move, pageId, run.Tab, mine == null ? run.Fields : SchemaPage.Whole(runs, mine).SelectMany(r => r.Fields).ToList(), (page, tab) =>
            {
                if (MoveSectionToPage(ctx, pageId, head, page, tab))
                    CommitTo(ctx, page, tab);
            });
            move.IsEnabled = mine != null && !mine.Held && Keepers(runs, SchemaPage.HolderOf(runs, mine)).Count == 0;
            menu.Items.Add(move);
            if (mine != null && Resolve.TakesPins(pageId))
            {
                menu.Items.Add(IntoMenu(runs, mine));
                // Right below this one; on a free spot of the page, the same entry puts it where the click was.
                menu.Items.Add(Item(Text.T("cust.newEmptySection"), () => NewEmptySection(ctx, pageId, run.Tab, box, head, false, false, head)));
            }
            MenuItem up = Item(Text.T("cust.moveUp"), () => Step(-1));
            up.IsEnabled = Stepped(runs, mine, -1) != null;
            up.InputGestureText = "Alt+↑";
            MenuItem down = Item(Text.T("cust.moveDown"), () => Step(1));
            down.IsEnabled = Stepped(runs, mine, 1) != null;
            down.InputGestureText = "Alt+↓";
            menu.Items.Add(up);
            menu.Items.Add(down);
            MenuItem beside = Item(Text.T("cust.section.beside"), () => Side(false));
            beside.IsEnabled = Sided(runs, mine, false) != null;
            MenuItem alone = Item(Text.T("cust.section.ownLine"), () => Side(true));
            alone.IsEnabled = Sided(runs, mine, true) != null;
            menu.Items.Add(beside);
            menu.Items.Add(alone);
            MenuItem half = Item(Text.T("cust.half"), Halve);
            half.IsCheckable = true;
            half.IsChecked = mine?.Columns > 1;
            half.IsEnabled = mine != null && !mine.Held;
            menu.Items.Add(half);
            MenuItem swap = SwapMenu();
            foreach (SectionRun two in SchemaPage.Reading(runs).Where(r => MaySwap(runs, mine, r)))
                swap.Items.Add(Item(two.Title, () =>
                {
                    if (!SwapSections(ctx, pageId, head, two.Fields[0].Key))
                        return;
                    _focusSection = head;
                    Commit(ctx, pageId);
                }));
            swap.IsEnabled = swap.Items.Count > 0;
            menu.Items.Add(swap);
            if (Resolve.TakesPins(pageId) && run.In == null)
                foreach (string place in new[] { PinnedSection.Top, PinnedSection.Bottom })
                {
                    MenuItem entry = Item(Text.T(place == PinnedSection.Top ? "cust.pin.top" : "cust.pin.bottom"), () => Pin(place == pinned ? null : place));
                    entry.IsCheckable = true;
                    entry.IsChecked = place == pinned;
                    menu.Items.Add(entry);
                }
            MenuItem keep = Item(Text.T("cust.keepFields"), Keep);
            keep.IsCheckable = true;
            keep.IsChecked = run.KeepsFields;
            menu.Items.Add(keep);
            if (run.Added)
            {
                // The mode frames every section, so the entry says which window it is about.
                MenuItem frame = Item(Text.T("cust.frame"), () =>
                {
                    ctx.Layout.SetSection(pageId, run.Tab, run.Id, "frame", run.Framed ? null : true);
                    _focusSection = head;
                    Commit(ctx, pageId);
                });
                frame.IsCheckable = true;
                frame.IsChecked = run.Framed;
                menu.Items.Add(frame);
            }
            menu.Items.Add(new Separator());
            if (run.Added && !run.Given)
            {
                // The extension declares nothing for it to go back to: it goes, once nothing is in it.
                MenuItem delete = Item(Text.T("cust.deleteSection"), () =>
                {
                    if (!DeleteSection(ctx, pageId, head))
                        return;
                    OwnLanguage own = ctx.Spec.OwnLanguage;
                    own?.SetText("sections", run.Id, null);
                    Commit(ctx, pageId, own);
                });
                delete.IsEnabled = mine != null && IsEmpty(runs, mine);
                if (!delete.IsEnabled)
                {
                    delete.ToolTip = Text.T("cust.deleteSection.full");
                    ToolTipService.SetShowOnDisabled(delete, true);
                }
                menu.Items.Add(delete);
                return;
            }
            // The heading the user's own language has for the section goes with what the layout file says about it.
            MenuItem reset = Item(Text.T("cust.resetSection"), () =>
            {
                OwnLanguage own = ctx.Spec.OwnLanguage;
                ctx.Layout.ResetSection(pageId, run.Tab, run.Id);
                own?.SetText("sections", run.Id, null);
                Commit(ctx, pageId, own);
            });
            reset.IsEnabled = ctx.Layout.SectionOf(pageId, run.Tab, run.Id) != null || ctx.Spec.OwnLanguage?.Text("sections", run.Id) != null;
            menu.Items.Add(reset);
        }
        AttachMenu(ctx, box, Fill);
        box.KeyDown += (s, e) =>
        {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.F2 && Keyboard.Modifiers == ModifierKeys.None)
            {
                e.Handled = true;
                Rename();
                return;
            }
            if ((Keyboard.Modifiers & ModifierKeys.Alt) == 0 || (key != Key.Up && key != Key.Down))
                return;
            Step(key == Key.Up ? -1 : 1);
            e.Handled = true;
        };
        if (head == _focusSection)
        {
            _focusSection = null;
            box.Loaded += (s, e) => box.Focus();
        }

        Point? pressed = null;
        box.PreviewMouseLeftButtonDown += (s, e) =>
        {
            // The box and the pin in the corner take their clicks themselves.
            if (corner.IsMouseOver)
                return;
            if (e.ClickCount == 2)
            {
                pressed = null;
                e.Handled = true;
                box.Dispatcher.BeginInvoke(new Action(Rename));
                return;
            }
            pressed = e.GetPosition(box);
        };
        box.PreviewMouseMove += (s, e) =>
        {
            if (pressed == null || e.LeftButton != MouseButtonState.Pressed || run.Held)
                return;
            Vector delta = e.GetPosition(box) - pressed.Value;
            if (Math.Abs(delta.X) < 6 && Math.Abs(delta.Y) < 6)
                return;
            pressed = null;
            DragDrop.DoDragDrop(box, DragData(ctx, SectionFormat, head), DragDropEffects.Move);
        };
        box.PreviewMouseLeftButtonUp += (s, e) => pressed = null;
        return box;
    }

    /// <summary>A section with its fields in the customise mode, in a light frame that shows what belongs to it: what
    /// a dragged section is dropped on. An accent edge shows where it would go: left or right of this one on the same
    /// line, above or under it (in its column where it stands beside others, else on a line of its own); all of its edge,
    /// that it goes into this one. The drop itself is taken by the page (see AcceptDrops).</summary>
    public static FrameworkElement WrapSection(PageContext ctx, SectionRun run, Panel content)
    {
        string head = run.Fields[0].Key;
        // The room above the heading goes outside the frame, so the heading sits at the frame's top.
        double above = 0;
        if (content.Children.Count > 0 && content.Children[0] is NamedFrame heading)
        {
            above = heading.Margin.Top;
            heading.Margin = new Thickness(heading.Margin.Left, 0, heading.Margin.Right, heading.Margin.Bottom);
        }
        var room = new Thickness(6, 4, 6, 6);
        var block = new Border
        {
            Tag = new SectionMark { Head = head, Run = run },
            Child = content,
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, above, 0, 0),
            AllowDrop = true
        };
        // The edge a drop would go to is thicker and in the accent colour; the padding gives back what it takes, so
        // nothing inside moves.
        void Edge(Thickness edge)
        {
            bool plain = edge == new Thickness(1);
            block.BorderBrush = new SolidColorBrush(plain ? Theme.Line : Theme.Accent);
            block.BorderThickness = edge;
            block.Padding = new Thickness(room.Left + 1 - edge.Left, room.Top + 1 - edge.Top, room.Right + 1 - edge.Right, room.Bottom + 1 - edge.Bottom);
        }
        void Plain() => Edge(new Thickness(1));
        Plain();
        // Where the drag was last and what a drop there does: asked again only once it is elsewhere.
        (string Over, DropZone Zone, bool Upper, int Across) last = default;
        (DropZone Zone, bool Lands) drop = default;
        block.DragOver += (s, e) =>
        {
            string over = Dragged(ctx, e.Data, SectionFormat);
            if (over == null)
                // A field: the page takes it.
                return;
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
            if (over == head)
            {
                Plain();
                return;
            }
            if (Swapping(e))
            {
                List<SectionRun> runs = RunsOn(ctx, PageOf(run.Fields[0]));
                bool may = MaySwap(runs, RunOf(runs, over), RunOf(runs, head));
                e.Effects = may ? DragDropEffects.Move : DragDropEffects.None;
                Edge(new Thickness(may ? 3 : 1));
                return;
            }
            Point point = e.GetPosition(block);
            double across = Across(block, point);
            (string, DropZone, bool, int) now = (over, run.Added ? HolderZone(block, point) : Zone(block, point), point.Y < block.ActualHeight / 2, (int)(across * 24));
            if (now != last)
            {
                last = now;
                string pageId = PageOf(run.Fields[0]);
                DropZone there = SectionZone(ctx, pageId, block, point, over);
                drop = (there, Lands(ctx, pageId, over, run, there, across));
            }
            if (!drop.Lands)
            {
                e.Effects = DragDropEffects.None;
                Plain();
                return;
            }
            switch (drop.Zone)
            {
                case DropZone.Left:
                    Edge(new Thickness(4, 1, 1, 1));
                    break;
                case DropZone.Right:
                    Edge(new Thickness(1, 1, 4, 1));
                    break;
                case DropZone.Above:
                    Edge(new Thickness(1, 4, 1, 1));
                    break;
                case DropZone.Into:
                    Edge(new Thickness(3));
                    break;
                default:
                    Edge(new Thickness(1, 1, 1, 4));
                    break;
            }
        };
        block.DragLeave += (s, e) => Plain();
        block.Drop += (s, e) => Plain();
        return block;
    }

    /// <summary>The frame of the section under a point of the page.</summary>
    private static Border SectionAt(Panel page, Point at)
    {
        Border found = null;
        VisualTreeHelper.HitTest(page, null, result =>
        {
            for (DependencyObject d = result.VisualHit; d != null && d != page; d = VisualTreeHelper.GetParent(d))
                if (d is Border b && b.Tag is SectionMark)
                {
                    found = b;
                    return HitTestResultBehavior.Stop;
                }
            return HitTestResultBehavior.Continue;
        }, new PointHitTestParameters(at));
        return found;
    }

    /// <summary>The frames of a page's sections in reading order, those side by side included.</summary>
    private static IEnumerable<Border> Blocks(Panel panel)
    {
        foreach (UIElement child in panel.Children)
        {
            if (child is Border b && b.Tag is SectionMark)
                yield return b;
            else if (child is Grid || (child is DockPanel column && Equals(column.Tag, SchemaPage.ColumnTag)))
                foreach (Border nested in Blocks((Panel)child))
                    yield return nested;
        }
    }

    // ---- The names the user gives ---------------------------------------------------------------------

    private static string Clean(string name) => string.IsNullOrWhiteSpace(name) ? null : name.Trim();

    /// <summary>Whether the window keeps languages of the user's own: it has a settings file to keep them next to,
    /// and does not name its language itself (it offers no other then, and the names stay in the layout file).</summary>
    private static bool KeepsLanguages(WindowSpec spec) => string.IsNullOrEmpty(spec.Language) && !string.IsNullOrEmpty(spec.SettingsPath);

    /// <summary>Where a name given in the mode is kept: the user's own language the window is in, or one made now
    /// and named by the user, which the window then switches to. <paramref name="own"/> null: the layout file
    /// keeps it (a window that names its language; an empty name, which only takes one back). False when the user
    /// gave up naming the language: nothing is renamed then.</summary>
    private static bool NamesGoTo(PageContext ctx, FrameworkElement owner, string name, out OwnLanguage own)
    {
        own = KeepsLanguages(ctx.Spec) ? ctx.Spec.OwnLanguage : null;
        if (own != null || !KeepsLanguages(ctx.Spec) || Clean(name) == null)
            return true;
        own = NewLanguage(ctx, owner, Text.T("cust.lang.first", CurrentLanguage(ctx)), null, takeExisting: true);
        return own != null;
    }

    /// <summary>A field's label: into the user's own language, or the layout file (see <see cref="NamesGoTo"/>).
    /// Empty takes the name back. A name the layout file kept from before would stay on top, so it goes.</summary>
    public static void NameField(PageContext ctx, OwnLanguage own, string key, string name)
    {
        ctx.Layout.SetField(key, "label", own != null ? null : (JToken)Clean(name));
        own?.SetLabel(key, Clean(name));
    }

    /// <summary>A page's title: into the user's own language, or the layout file (see <see cref="NamesGoTo"/>).
    /// Empty takes the name back; a title the layout file kept from before goes.</summary>
    public static void NamePage(PageContext ctx, OwnLanguage own, string id, string name)
    {
        ctx.Layout.SetPage(id, "title", own != null ? null : (JToken)Clean(name));
        own?.SetText("pages", id, Clean(name));
    }

    /// <summary>The heading of a group of pages in the rail: into the user's own language, or the layout file (see
    /// <see cref="NamesGoTo"/>). Empty takes the name back; a name the layout file kept from before goes.</summary>
    public static void NameGroup(PageContext ctx, OwnLanguage own, string id, string name)
    {
        ctx.Layout.SetGroup(id, "title", own != null ? null : (JToken)Clean(name));
        own?.SetText("groups", id, Clean(name));
    }

    /// <summary>A section's heading, by the name the extension declared: in the user's own language for every
    /// section of that name, in the layout file for the one on this page.</summary>
    public static void NameSection(PageContext ctx, OwnLanguage own, string pageId, string id, string name) => NameSection(ctx, own, pageId, null, id, name);

    /// <summary>A section's heading, by the name the extension declared: in the user's own language for every
    /// section of that name, in the layout file for the one on this tab of the page (<paramref name="tab"/> null:
    /// a page without tabs).</summary>
    public static void NameSection(PageContext ctx, OwnLanguage own, string pageId, string tab, string id, string name)
    {
        ctx.Layout.SetSection(pageId, tab, id, "title", own != null ? null : (JToken)Clean(name));
        own?.SetText("sections", id, Clean(name));
    }

    /// <summary>The name of the language the window is in, as the picker shows it.</summary>
    private static string CurrentLanguage(PageContext ctx) =>
        ctx.Spec.OwnLanguage?.Name ?? LanguageName(ctx.Spec.Conventions?.Lang?.Code ?? "en");

    /// <summary>Whether a language of that name is offered already (another than <paramref name="except"/>).</summary>
    private static bool Taken(PageContext ctx, string name, OwnLanguage except)
    {
        string slug = OwnLanguage.SlugOf(name);
        return ctx.Spec.OwnLanguages.Any(o => o != except && (o.Slug == slug || string.Equals(o.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            || ctx.Spec.Languages.Where(c => !c.StartsWith(OwnLanguage.CodePrefix, StringComparison.Ordinal))
                .Any(c => string.Equals(LanguageName(c), name.Trim(), StringComparison.CurrentCultureIgnoreCase));
    }

    private static void Say(string text) =>
        MessageBox.Show(text, Text.T("cust.layoutFailed.title"), MessageBoxButton.OK, MessageBoxImage.Warning);

    /// <summary>Asks for the name of a language of the user's own and makes it, laid over the language the window
    /// is in, with <paramref name="copy"/> as its first texts; the layout then names it as the window's language.
    /// Not written yet (Commit does). <paramref name="takeExisting"/>: the name of one that is there picks that
    /// one. Null when the user gave up.</summary>
    private static OwnLanguage NewLanguage(PageContext ctx, FrameworkElement owner, string note, JObject copy, bool takeExisting)
    {
        string name = ctx.Spec.OwnLanguage != null ? $"{ctx.Spec.OwnLanguage.Name} 2" : Text.T("cust.lang.suggest", CurrentLanguage(ctx));
        while (true)
        {
            name = Prompt(owner, Text.T("cust.lang.title"), Text.T("cust.lang.name"), name, note);
            if (name == null)
                return null;
            name = name.Trim();
            string slug = OwnLanguage.SlugOf(name);
            if (slug == null)
                continue;
            OwnLanguage existing = ctx.Spec.OwnLanguages.FirstOrDefault(o => o.Slug == slug);
            if (existing != null && takeExisting)
            {
                ctx.Layout.Language = existing.Code;
                return existing;
            }
            var made = OwnLanguage.Create(ctx.Spec.SettingsPath, name, ctx.Spec.Conventions?.Lang?.Code ?? "en", copy, ctx.Spec.FilesBeside);
            if (made == null)
                return null;
            if (Taken(ctx, name, null) || System.IO.File.Exists(made.Path))
            {
                Say(Text.T("cust.lang.taken", name));
                continue;
            }
            ctx.Layout.Language = made.Code;
            return made;
        }
    }

    /// <summary>The language picker's menu in the customise bar: a new language of the user's own (a copy of the
    /// one the window is in), and for the one it is in another name, its file, or its end.</summary>
    private static void LanguageMenu(PageContext ctx, ComboBox picker)
    {
        OwnLanguage own = ctx.Spec.OwnLanguage;
        picker.ToolTip = Text.T("cust.language.tip");
        string Title(string key) => Text.T(key).TrimEnd('…', '.', ' ');
        var menu = new ContextMenu();
        menu.Items.Add(Item(Text.T("cust.lang.new"), () =>
        {
            OwnLanguage made = NewLanguage(ctx, picker, Text.T("cust.lang.copy", CurrentLanguage(ctx)), own?.Root, takeExisting: false);
            if (made != null)
                Commit(ctx, null, made);
        }));
        MenuItem rename = Item(Text.T("cust.lang.rename"), () =>
        {
            string name = own.Name;
            while (true)
            {
                name = Prompt(picker, Title("cust.lang.rename"), Text.T("cust.lang.name"), name);
                if (name == null)
                    return;
                if (OwnLanguage.SlugOf(name) == null)
                    continue;
                if (!Taken(ctx, name, own))
                    break;
                Say(Text.T("cust.lang.taken", name.Trim()));
            }
            try
            {
                if (!own.Rename(name.Trim()))
                {
                    Say(Text.T("cust.lang.taken", name.Trim()));
                    return;
                }
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                Say(Text.T("cust.lang.failed", ex.Message));
                return;
            }
            ctx.Layout.Language = own.Code;
            Commit(ctx, null);
        });
        MenuItem open = Item(Text.T("cust.lang.open"), () => Web.OpenUrl(own.Path, ctx.Log, ctx.Spec.LogPrefix));
        MenuItem delete = Item(Text.T("cust.lang.delete"), () =>
        {
            string back = Conventions.Match(own.Base, ctx.Spec.Languages.Where(c => !c.StartsWith(OwnLanguage.CodePrefix, StringComparison.Ordinal))) ?? "en";
            if (MessageBox.Show(Text.T("cust.lang.delete.confirm", own.Name, LanguageName(back)), Title("cust.lang.delete"),
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                own.Delete();
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                Say(Text.T("cust.lang.failed", ex.Message));
                return;
            }
            ctx.Layout.Language = back == "en" ? null : back;
            Commit(ctx, null);
        });
        foreach (MenuItem item in new[] { rename, open, delete })
        {
            item.IsEnabled = own != null;
            menu.Items.Add(item);
        }
        picker.ContextMenu = menu;
    }

    /// <summary>The Messages page in the customise mode: one line per template, in groups, each draggable and
    /// with the field menu, so messages can be reordered, renamed and hidden like any other field.</summary>
    public static UIElement MessagesPage(PageContext ctx)
    {
        StackPanel page = Ui.PageStack();
        page.Children.Add(Ui.Note(Text.T("cust.messages.note")));
        string group = null;
        var templates = ctx.Spec.ResolvedSettings.Where(IsMessage).OrderBy(s => s.Order).ToList();
        foreach (Setting setting in templates)
        {
            string mine = setting.Group ?? Text.T("cust.messages.group");
            if (mine != group)
            {
                group = mine;
                page.Children.Add(Ui.Section(group, false));
            }
            string text = (ctx.Settings?[setting.Key]?.Type == JTokenType.String ? (string)ctx.Settings[setting.Key] : "") ?? "";
            text = text.Replace("\r", " ").Replace("\n", " ").Trim();
            var line = new DockPanel();
            var label = new TextBlock { Text = setting.Label ?? setting.Key, FontSize = 13, Foreground = Theme.LabelFg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), MinWidth = 180 };
            var value = new TextBlock { Text = text, FontSize = 12, Foreground = Theme.MutedFg, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            DockPanel.SetDock(label, Dock.Left);
            line.Children.Add(label);
            line.Children.Add(value);
            FrameworkElement card = Wrap(ctx, setting, line, "messages");
            FieldStack.MarkField(card);
            page.Children.Add(card);
        }
        if (templates.Count == 0)
            page.Children.Add(Ui.Note(Text.T("cust.noTemplates")));
        ScrollViewer scroll = Ui.Scroll(page);
        AcceptDrops(ctx, scroll, page, Messages);
        return scroll;
    }

    // ---- Rail --------------------------------------------------------------------------------------

    /// <summary>A page's rail entry in the customise mode: its menu (rename, icon, hide, move to a group, up and
    /// down, reset), F2 or a double click to rename it, Alt+Up and Alt+Down to move it, a drag to reorder, and
    /// drops of fields and sections from other pages; none of it for About. <paramref name="topPages"/>: the pages
    /// above the foot of the rail, in their order.</summary>
    public static void AttachRail(PageContext ctx, PageSpec page, Border item, Func<List<PageSpec>> topPages)
    {
        // About stays as the project declares it.
        if (page.Id == Resolve.AboutId)
            return;
        if (page.Hidden)
            item.Opacity = 0.5;
        item.AllowDrop = true;
        item.ToolTip = Text.T("cust.page.tip", page.Title);

        var menu = new ContextMenu();
        // Also by a double click and by F2.
        void Rename()
        {
            string name = Prompt(item, Text.T("cust.rename.page", page.Title), Text.T("cust.title"), page.Title);
            if (name == null || !NamesGoTo(ctx, item, name, out OwnLanguage own))
                return;
            NamePage(ctx, own, page.Id, name);
            Commit(ctx, page.Id, own);
        }
        MenuItem rename = Item(Text.T("cust.rename"), Rename);
        rename.InputGestureText = "F2";
        menu.Items.Add(rename);
        menu.Items.Add(Item(Text.T("cust.changeIcon"), () =>
        {
            string icon = Prompt(item, Text.T("cust.iconFor", page.Title), Text.T("cust.iconHelp"), page.Glyph);
            if (icon == null)
                return;
            ctx.Layout.SetPage(page.Id, "icon", icon.Trim().Length == 0 ? null : (JToken)icon.Trim());
            Commit(ctx, page.Id);
        }));
        MenuItem hide = Item(page.Hidden ? Text.T("cust.show") : Text.T("cust.hide"), () =>
        {
            ctx.Layout.SetPage(page.Id, "hidden", page.Hidden ? null : (JToken)true);
            Commit(ctx, page.Hidden ? page.Id : null);
        });
        menu.Items.Add(hide);
        // In a window that groups its pages: into another group (behind its last page), or out of every group (to
        // just below the group it was in). The pages at the foot of the rail are in no group.
        if (!page.Bottom && ctx.Spec.RailGroups.Count > 0)
        {
            var into = new MenuItem { Header = Text.T("cust.moveToGroup") };
            foreach (PageGroup group in ctx.Spec.RailGroups)
            {
                string groupId = group.Id;
                MenuItem entry = Item(group.Title, () => MoveToGroup(ctx, page, groupId, topPages()));
                entry.IsEnabled = page.Group != groupId;
                into.Items.Add(entry);
            }
            into.Items.Add(new Separator());
            MenuItem none = Item(Text.T("cust.noGroup"), () => MoveToGroup(ctx, page, null, topPages()));
            none.IsEnabled = page.Group != null;
            into.Items.Add(none);
            menu.Items.Add(into);
        }
        // Without the mouse (the rail's items take the keyboard, see Rail.Item): the Menu key opens this menu, and
        // Move up and Move down, also Alt+Up and Alt+Down, do what dragging a page does.
        void Move(int by)
        {
            if (page.Bottom)
                return;
            List<PageSpec> pages = topPages();
            var order = pages.Select(p => p.Id).ToList();
            int at = order.IndexOf(page.Id), to = at + by;
            if (at < 0)
                return;
            PageSpec next = to >= 0 && to < pages.Count ? pages[to] : null;
            if (next == null && page.Group == null)
                return;
            if (next?.Group != page.Group)
            {
                // A group's heading or end between the page and the next one that way: the step takes the page
                // across it, out of its group or into the one on the other side, and leaves it where it is.
                WriteOrder(ctx, order);
                SetGroup(ctx, page, page.Group != null ? null : next.Group);
            }
            else
                WriteOrder(ctx, MovePage(order, page.Id, order[to]));
            _focusPage = page.Id;
            Commit(ctx, page.Id);
        }
        List<string> top = page.Bottom ? [] : topPages().Select(p => p.Id).ToList();
        MenuItem up = Item(Text.T("cust.moveUp"), () => Move(-1));
        up.IsEnabled = top.IndexOf(page.Id) > 0 || (top.Count > 0 && page.Group != null);
        up.InputGestureText = "Alt+↑";
        MenuItem down = Item(Text.T("cust.moveDown"), () => Move(1));
        down.IsEnabled = top.IndexOf(page.Id) >= 0 && (top.IndexOf(page.Id) < top.Count - 1 || page.Group != null);
        down.InputGestureText = "Alt+↓";
        menu.Items.Add(up);
        menu.Items.Add(down);
        menu.Items.Add(new Separator());
        MenuItem reset = Item(Text.T("cust.resetPage"), () =>
        {
            OwnLanguage own = ctx.Spec.OwnLanguage;
            ctx.Layout.ResetPage(page.Id);
            own?.SetText("pages", page.Id, null);
            Commit(ctx, page.Id, own);
        });
        reset.IsEnabled = ctx.Layout.Page(page.Id) != null || ctx.Spec.OwnLanguage?.Text("pages", page.Id) != null;
        menu.Items.Add(reset);
        item.ContextMenu = menu;
        item.KeyDown += (s, e) =>
        {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.F2 && Keyboard.Modifiers == ModifierKeys.None)
            {
                e.Handled = true;
                Rename();
                return;
            }
            if ((Keyboard.Modifiers & ModifierKeys.Alt) == 0 || (key != Key.Up && key != Key.Down))
                return;
            Move(key == Key.Up ? -1 : 1);
            e.Handled = true;
        };
        if (page.Id == _focusPage)
        {
            _focusPage = null;
            item.Loaded += (s, e) => item.Focus();
        }

        Point? pressed = null;
        item.PreviewMouseLeftButtonDown += (s, e) =>
        {
            pressed = e.GetPosition(item);
            // The second click of a double click: the first one has shown the page.
            if (e.ClickCount == 2)
            {
                pressed = null;
                item.Dispatcher.BeginInvoke(new Action(Rename));
            }
        };
        item.PreviewMouseMove += (s, e) =>
        {
            if (pressed == null || e.LeftButton != MouseButtonState.Pressed || page.Bottom)
                return;
            Vector delta = e.GetPosition(item) - pressed.Value;
            if (Math.Abs(delta.X) < 6 && Math.Abs(delta.Y) < 6)
                return;
            pressed = null;
            DragDrop.DoDragDrop(item, DragData(ctx, PageFormat, page.Id), DragDropEffects.Move);
        };
        item.PreviewMouseLeftButtonUp += (s, e) => pressed = null;
        // A field this page can take: one of this window's, not a message template (those stay on Messages), and
        // not already here. The drop checks it again; DragOver alone does not stop every drop.
        Setting FieldFor(DragEventArgs e)
        {
            string key = Dragged(ctx, e.Data, FieldFormat);
            if (key == null || PagesForFields(ctx).All(p => p.Id != page.Id))
                return null;
            Setting setting = ctx.Spec.ResolvedSettings.FirstOrDefault(x => x.Key == key);
            if (setting == null || IsMessage(setting) || !Fits(setting, page.Id) || setting.Page == page.Id || Stays(setting))
                return null;
            return setting;
        }
        // A whole section of another page, where a field could go.
        string SectionFor(DragEventArgs e)
        {
            string head = Dragged(ctx, e.Data, SectionFormat);
            if (head == null || PagesForFields(ctx).All(p => p.Id != page.Id))
                return null;
            Setting first = ctx.Spec.ResolvedSettings.FirstOrDefault(x => x.Key == head);
            if (first == null || first.Page == page.Id)
                return null;
            List<SectionRun> runs = RunsOn(ctx, first.Page);
            return RunOf(runs, head) is SectionRun run && !run.Held && FitsWhole(runs, run, page.Id) && Keepers(runs, SchemaPage.HolderOf(runs, run)).Count == 0 ? head : null;
        }
        item.DragOver += (s, e) =>
        {
            bool ok = (Dragged(ctx, e.Data, PageFormat) != null && !page.Bottom) || FieldFor(e) != null || SectionFor(e) != null;
            e.Effects = ok ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        };
        item.Drop += (s, e) =>
        {
            e.Handled = true;
            if (e.Data.GetDataPresent(FieldFormat))
            {
                Setting setting = FieldFor(e);
                if (setting == null)
                    return;
                MoveToPage(ctx, setting, page.Id);
            }
            else if (e.Data.GetDataPresent(SectionFormat))
            {
                string head = SectionFor(e);
                string from = head == null ? null : ctx.Spec.ResolvedSettings.First(x => x.Key == head).Page;
                if (head != null && MoveSectionToPage(ctx, from, head, page.Id))
                    Commit(ctx, page.Id);
            }
            else if (e.Data.GetDataPresent(PageFormat))
            {
                string dragged = Dragged(ctx, e.Data, PageFormat);
                if (dragged == null || dragged == page.Id || page.Bottom)
                    return;
                List<PageSpec> pages = topPages();
                WriteOrder(ctx, MovePage(pages.Select(p => p.Id).ToList(), dragged, page.Id));
                // Dropped on a page of a group, it joins that group; on a page in none, it leaves its own.
                PageSpec moved = pages.FirstOrDefault(p => p.Id == dragged);
                if (moved != null && moved.Group != page.Group)
                    SetGroup(ctx, moved, page.Group);
                Commit(ctx, dragged);
            }
            e.Handled = true;
        };
    }

    // ---- The groups of pages in the rail ---------------------------------------------------------------

    /// <summary>A group's heading in the customise mode: its menu renames it (an empty name gives the declared one
    /// back), and a page dropped on it joins the group as its first page.</summary>
    public static void AttachGroup(PageContext ctx, PageGroup group, Border heading, Func<List<PageSpec>> topPages)
    {
        heading.AllowDrop = true;
        heading.ToolTip = Text.T("cust.group.tip", group.Title);
        var menu = new ContextMenu();
        menu.Items.Add(Item(Text.T("cust.rename"), () =>
        {
            string name = Prompt(heading, Text.T("cust.rename.group", group.Title), Text.T("cust.title"), group.Title);
            if (name == null || !NamesGoTo(ctx, heading, name, out OwnLanguage own))
                return;
            NameGroup(ctx, own, group.Id, name);
            Commit(ctx, null, own);
        }));
        MenuItem reset = Item(Text.T("cust.resetGroup"), () =>
        {
            OwnLanguage own = ctx.Spec.OwnLanguage;
            NameGroup(ctx, own, group.Id, null);
            Commit(ctx, null, own);
        });
        reset.IsEnabled = ctx.Layout.Group(group.Id)?.Title != null || ctx.Spec.OwnLanguage?.Text("groups", group.Id) != null;
        menu.Items.Add(reset);
        heading.ContextMenu = menu;
        heading.DragOver += (s, e) =>
        {
            e.Effects = Dragged(ctx, e.Data, PageFormat) != null ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        };
        heading.Drop += (s, e) =>
        {
            e.Handled = true;
            string dragged = Dragged(ctx, e.Data, PageFormat);
            List<PageSpec> pages = topPages();
            PageSpec page = dragged == null ? null : pages.FirstOrDefault(p => p.Id == dragged);
            if (page != null)
                MoveToGroup(ctx, page, group.Id, pages, first: true);
        };
    }

    /// <summary>What a move writes as a page's group (<c>pages.&lt;id&gt;.group</c>): nothing (null, which takes the
    /// layout's own word away) where the window declares the page there already, else the group's id, or "" for
    /// out of every group.</summary>
    public static JToken GroupOverride(string group, string declared) => group == declared ? null : (JToken)(group ?? "");

    private static void SetGroup(PageContext ctx, PageSpec page, string group)
        => ctx.Layout.SetPage(page.Id, "group", GroupOverride(group, page.DeclaredGroup));

    /// <summary>The rail's order, written for every page above the foot, as a drag writes it: with it the order the
    /// customise mode shows is the one the next resolve starts from, groups and all.</summary>
    private static void WriteOrder(PageContext ctx, List<string> order)
    {
        for (int i = 0; i < order.Count; i++)
            ctx.Layout.SetPage(order[i], "order", i * 10);
    }

    /// <summary>Moves a page into a group, behind its last page (<paramref name="first"/>: in front of its first), or
    /// out of every group (null), to just below the group it was in.</summary>
    private static void MoveToGroup(PageContext ctx, PageSpec page, string group, List<PageSpec> pages, bool first = false)
    {
        if (group == page.Group && !first)
            return;
        var order = pages.Select(p => p.Id).ToList();
        var beside = pages.Where(p => p.Id != page.Id && p.Group != null && p.Group == (group ?? page.Group)).Select(p => p.Id).ToList();
        if (beside.Count > 0)
        {
            order.Remove(page.Id);
            bool before = first && group != null;
            order.Insert(order.IndexOf(before ? beside[0] : beside[beside.Count - 1]) + (before ? 0 : 1), page.Id);
        }
        WriteOrder(ctx, order);
        SetGroup(ctx, page, group);
        _focusPage = page.Id;
        Commit(ctx, page.Id);
    }

    /// <summary>The rail's order after a page is dropped on another: the dragged page takes the target's place,
    /// after it when it came from above, before it when it came from below (as a dropped field does). Always in
    /// front of the target, a page dragged down one place would stay where it was, and none could become the last.</summary>
    public static List<string> MovePage(List<string> order, string dragged, string target)
    {
        var moved = new List<string>(order);
        int from = moved.IndexOf(dragged);
        moved.Remove(dragged);
        int at = moved.IndexOf(target);
        moved.Insert(at < 0 ? moved.Count : from >= 0 && from <= at ? at + 1 : at, dragged);
        return moved;
    }

    // ---- The bar under the header ------------------------------------------------------------------

    /// <summary>A small label to the left of a control, on one line with it.</summary>
    private static FrameworkElement Beside(string label, FrameworkElement control, double gapBefore)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = Theme.SubFg,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(gapBefore, 0, 6, 0)
        });
        row.Children.Add(control);
        return row;
    }

    /// <summary>The window's size in the bar, width and height as it is now: the size it opens with next time, since
    /// it keeps the one it closes with. A size typed in (Enter, or leaving the box) it takes at once; the arrow gives
    /// it the size the project declares, and the layout file keeps none.</summary>
    private static FrameworkElement SizeControl(PageContext ctx)
    {
        TextBox Box(string name)
        {
            var box = new TextBox { Width = 52, FontSize = 11, ToolTip = Text.T("cust.size.tip") };
            Ui.StyleInput(box);
            box.Height = 24;
            Ui.DigitsOnly(box);
            System.Windows.Automation.AutomationProperties.SetName(box, name);
            return box;
        }
        TextBox width = Box(Text.T("cust.size.width")), height = Box(Text.T("cust.size.height"));
        // A fixed width is the project's; the box only shows it.
        width.IsEnabled = !ctx.Spec.FixedWidth;
        var times = new TextBlock { Text = "×", Foreground = Theme.SubFg, Margin = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center };
        int declaredWidth = (int)Math.Round(ctx.Spec.Width), declaredHeight = (int)Math.Round(ctx.Spec.Height);
        Button reset = Ui.IconButton(Icons.Reset, Icons.Font, Text.T("cust.size.reset", declaredWidth, declaredHeight));
        reset.Margin = new Thickness(2, 0, 0, 0);
        reset.Foreground = Theme.LabelFg;
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(width);
        row.Children.Add(times);
        row.Children.Add(height);
        row.Children.Add(reset);

        Window window = null;
        Size Now() => window.WindowState == WindowState.Normal ? new Size(window.ActualWidth, window.ActualHeight) : window.RestoreBounds.Size;
        void Show()
        {
            if (window == null)
                return;
            Size now = Now();
            if (now.IsEmpty)
                return;
            if (!width.IsKeyboardFocused)
                width.Text = Math.Round(now.Width).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!height.IsKeyboardFocused)
                height.Text = Math.Round(now.Height).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        void Resize(double w, double h)
        {
            if (window.WindowState != WindowState.Normal)
                window.WindowState = WindowState.Normal;
            Size room = Shell.ScreenRoom();
            window.Width = Math.Max(window.MinWidth, Math.Min(w, Math.Min(room.Width, window.MaxWidth)));
            window.Height = Math.Max(window.MinHeight, Math.Min(h, room.Height));
        }
        void Take()
        {
            if (window == null)
                return;
            // Only a size that differs: a maximized window passed through by Tab stays maximized.
            Size now = Now();
            if (int.TryParse(width.Text.Trim(), out int w) && int.TryParse(height.Text.Trim(), out int h) && w > 0 && h > 0
                && (w != Math.Round(now.Width) || h != Math.Round(now.Height)))
                Resize(w, h);
            Show();
        }
        SizeChangedEventHandler changed = (s, e) => Show();
        // The bar is built anew with every change in the mode: the old one lets go of the window.
        row.Loaded += (s, e) =>
        {
            window = Window.GetWindow(row);
            if (window == null)
                return;
            window.SizeChanged -= changed;
            window.SizeChanged += changed;
            Show();
        };
        row.Unloaded += (s, e) =>
        {
            if (window != null)
                window.SizeChanged -= changed;
        };
        foreach (TextBox box in new[] { width, height })
        {
            box.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Enter)
                    return;
                e.Handled = true;
                Take();
            };
            box.LostKeyboardFocus += (s, e) => Take();
        }
        reset.Click += (s, e) =>
        {
            if (window == null)
                return;
            Resize(declaredWidth, declaredHeight);
            ctx.Layout.WindowSize = null;
            ctx.Layout.WindowMaximized = false;
            try
            {
                ctx.Layout.Save();
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                ctx.Log?.Warn($"{ctx.Spec.LogPrefix} {LayoutFile.FileName} not written (the window's size): {ex.Message}");
            }
            Show();
        };
        return Beside(Text.T("cust.size"), row, 0);
    }

    /// <summary>The swatch beside the accent box shows the colour the window takes for the box's text: a code or a
    /// name ("red") as itself, an empty box as the default blue, and what is no solid colour (a code with an
    /// alpha, a typo) as the accent in use, since that text is not taken.</summary>
    public static SolidColorBrush AccentSwatch(string text) =>
        new(Colours.TryParseSolid(text, out Color colour) ? colour : string.IsNullOrWhiteSpace(text) ? Theme.DefaultAccent : Theme.Accent);

    /// <summary>The customise mode's bar under the header: the accent, the language, the help-lines switch, the
    /// count of changes, and buttons to take back the last change, reset the layout, export and import the settings (where given), open the
    /// layout file and finish (<paramref name="done"/>).</summary>
    public static FrameworkElement Bar(PageContext ctx, Action done, Action exportSettings = null, Action importSettings = null)
    {
        var text = new TextBlock
        {
            FontSize = 11,
            Foreground = Theme.LabelFg,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0)
        };
        void DrawText()
        {
            int n = ctx.Layout.ChangeCount;
            text.Text = Text.T("cust.bar") + (n == 0 ? Text.T("cust.changes.none") : n == 1 ? Text.T("cust.changes.one") : Text.T("cust.changes.many", n));
        }
        DrawText();

        var accentFields = new Fields(ctx.Parts, new JObject { ["accent"] = ctx.Layout.Accent }, new JObject { ["accent"] = "" }, ctx.OpenUrl);
        FrameworkElement accent = accentFields.ColourField(Text.T("cust.accent"), "accent", Text.T("cust.accent.tip"), labelled: false, swatchOf: AccentSwatch);
        if (ctx.Parts.Boxes.TryGetValue("accent", out TextBox accentBox))
        {
            // Not a setting; never saved into the host's file.
            accentBox.Tag = null;
            // A hex code is seven characters; the bar is one row.
            accentBox.Width = 76;
            Fields fields = accentFields;
            // The picker writes into the box while it is open, and the box never had the focus then: the colour
            // is taken once the picker has closed, when typing pauses, on Enter and on leaving the box.
            var settle = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            void CommitAccent()
            {
                if (fields != null && fields.PickerOpen)
                {
                    settle.Stop();
                    settle.Start();
                    return;
                }
                settle.Stop();
                string hex = accentBox.Text.Trim();
                if (hex == (ctx.Layout.Accent ?? ""))
                    return;
                if (hex.Length > 0 && !Colours.TryParseSolid(hex, out _))
                    return;
                ctx.Layout.Accent = hex;
                Commit(ctx, null);
            }
            settle.Tick += (s, e) => CommitAccent();
            accentBox.TextChanged += (s, e) => { settle.Stop(); settle.Start(); };
            // Leaving the box by a click on a button: taking the colour builds the window again, and the button
            // under the pointer would be gone before the click is done (a click on Done or Export was lost). The
            // click comes first; the colour follows once the window is the active one again (a dialog the button
            // opened has closed).
            void AfterClick()
            {
                var owner = Window.GetWindow(accentBox);
                if (owner != null && !owner.IsActive && owner.IsVisible)
                {
                    var later = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
                    later.Tick += (s, e) => { later.Stop(); AfterClick(); };
                    later.Start();
                    return;
                }
                CommitAccent();
            }
            accentBox.LostFocus += (s, e) =>
            {
                var owner = Window.GetWindow(accentBox);
                if (owner == null || Mouse.LeftButton != MouseButtonState.Pressed)
                {
                    CommitAccent();
                    return;
                }
                settle.Stop();
                MouseButtonEventHandler released = null;
                released = (s2, e2) =>
                {
                    owner.PreviewMouseLeftButtonUp -= released;
                    owner.Dispatcher.BeginInvoke(new Action(AfterClick), System.Windows.Threading.DispatcherPriority.ContextIdle);
                };
                owner.PreviewMouseLeftButtonUp += released;
            };
            accentBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) CommitAccent(); };
            ctx.Parts.Boxes.Remove("accent");
        }

        ComboBox language = LanguagePicker(ctx.Spec, ctx.Layout, () => Commit(ctx, null));
        if (language != null && KeepsLanguages(ctx.Spec))
            LanguageMenu(ctx, language);

        // The help of every field as a line under it instead of in its tooltip; the window is built again with it.
        // A switch of its own on the hint's line: the top row is full with the colour, the language and the buttons.
        var helpLines = new CheckBox
        {
            Content = Text.T("cust.helpLines"),
            IsChecked = ctx.Layout.HelpLines,
            ToolTip = Text.T("cust.helpLines.tip"),
            Template = Ui.SwitchTemplate(),
            Foreground = Theme.LabelFg,
            FontSize = 11,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 16, 0)
        };
        System.Windows.Automation.AutomationProperties.SetName(helpLines, Text.T("cust.helpLines"));
        helpLines.Click += (s, e) =>
        {
            ctx.Layout.HelpLines = helpLines.IsChecked == true;
            Commit(ctx, null);
        };

        // Icon buttons like the footer's: the texts are their tooltips, so the bar stays one row wide.
        Button undo = Ui.IconButton(Icons.Undo, Icons.Font, Text.T("cust.undo"));
        if (History(ctx).Count == 0)
        {
            undo.IsEnabled = false;
            ToolTipService.SetShowOnDisabled(undo, true);
            undo.ToolTip = $"{Text.T("cust.undo")}\n{Text.T("cust.undo.none")}";
        }
        undo.Click += (s, e) => Undo(ctx);
        // The arrow of the footer's Reset all: the undo button has the one that turns back.
        Button reset = Ui.IconButton(Icons.Reset, Icons.Font, Text.T("cust.resetLayout"));
        // Nothing to take back: the button says so by being greyed, instead of doing nothing when clicked.
        if (ctx.Layout.ChangeCount == 0)
        {
            reset.IsEnabled = false;
            ToolTipService.SetShowOnDisabled(reset, true);
            reset.ToolTip = $"{Text.T("cust.resetLayout")}\n{Text.T("cust.changes.none")}";
        }
        reset.Click += (s, e) =>
        {
            if (ctx.Layout.ChangeCount == 0)
                return;
            if (MessageBox.Show(Text.T("cust.resetLayout.confirm"), Text.T("cust.resetLayout"),
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            ctx.Layout.ResetLayout();
            Commit(ctx, null);
        };
        Button open = Ui.IconButton(Icons.Open, Icons.Font, $"{Text.T("cust.openFile")}\n{ctx.Layout.Path}");
        open.Click += (s, e) => Web.OpenUrl(ctx.Layout.Path, ctx.Log, ctx.Spec.LogPrefix);
        Button export = Ui.IconButton(Icons.Export, Icons.Font, $"{Text.T("cust.export")}: {Text.T("cust.export.tip")}");
        export.Click += (s, e) => exportSettings?.Invoke();
        Button import = Ui.IconButton(Icons.Import, Icons.Font, $"{Text.T("cust.import")}: {Text.T("cust.import.tip")}");
        import.Click += (s, e) => importSettings?.Invoke();
        Button finish = Ui.TextButton(Text.T("btn.done"), true);
        finish.Margin = new Thickness(8, 0, 0, 0);
        finish.Click += (s, e) => done();

        // One row: the colour and the language on the left, the buttons on the right (wrapping under them
        // when the window is narrow), and the hint as one line of its own underneath, over the full width.
        var choices = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        choices.Children.Add(Beside(Text.T("cust.accent"), accent, 0));
        if (language != null)
            choices.Children.Add(Beside(Text.T("cust.language"), language, 12));
        var controls = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        foreach (Button button in new[] { undo, reset, export, import, open })
        {
            button.Margin = new Thickness(1, 0, 1, 0);
            button.Foreground = Theme.LabelFg;
        }
        controls.Children.Add(undo);
        controls.Children.Add(reset);
        if (exportSettings != null)
            controls.Children.Add(export);
        if (importSettings != null)
            controls.Children.Add(import);
        controls.Children.Add(open);
        controls.Children.Add(finish);

        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(controls, 1);
        top.Children.Add(choices);
        top.Children.Add(controls);
        // Under the row: the help switch, the window's size, then the hint with the count of changes, wrapping beside
        // them.
        var second = new DockPanel { Margin = new Thickness(0, 8, 0, 0), LastChildFill = true };
        DockPanel.SetDock(helpLines, Dock.Left);
        second.Children.Add(helpLines);
        FrameworkElement size = SizeControl(ctx);
        size.Margin = new Thickness(0, 0, 16, 0);
        DockPanel.SetDock(size, Dock.Left);
        second.Children.Add(size);
        text.Margin = new Thickness(0);
        text.VerticalAlignment = VerticalAlignment.Center;
        second.Children.Add(text);
        var panel = new StackPanel();
        panel.Children.Add(top);
        panel.Children.Add(second);

        return new Border
        {
            Padding = new Thickness(16, 10, 14, 10),
            BorderThickness = new Thickness(0, 0, 0, 1),
            BorderBrush = new SolidColorBrush(Theme.Accent),
            Background = new SolidColorBrush(Theme.AccentSoft),
            Child = panel
        };
    }

    // ---- Helpers -----------------------------------------------------------------------------------

    /// <summary>The languages the window offers, or null when there is only English to pick.</summary>
    public static ComboBox LanguagePicker(WindowSpec spec, LayoutFile layout, Action changed)
    {
        // A game that names its window's language has no picker: what the user picked would not apply.
        if (spec.Languages == null || spec.Languages.Count < 2 || !string.IsNullOrEmpty(spec.Language))
            return null;
        string[] codes = spec.Languages.ToArray();
        // A language of the user's own by the name the user gave it, after the others.
        bool Own(string code) => code.StartsWith(OwnLanguage.CodePrefix, StringComparison.Ordinal);
        string[] names = codes.Select(c => Own(c) ? spec.OwnLanguages.FirstOrDefault(o => o.Code == c)?.Name ?? c : LanguageName(c)).ToArray();
        ComboBox language = Ui.PlainCombo(Text.T("cust.language"), names);
        // The language the window is in: the layout file's code as Entry.Prepare takes it ("pt-br" is pt-BR).
        string Current() => codes.FirstOrDefault(c => Own(c) && string.Equals(c, layout.Language, StringComparison.OrdinalIgnoreCase))
            ?? Conventions.Match(layout.Language, codes.Where(c => !Own(c))) ?? "en";
        language.SelectedIndex = Math.Max(0, Array.IndexOf(codes, Current()));
        // As wide as the longest name in the font the window gives the combo ("Português (Brasil)" was cut at a
        // fixed 110 px): the text and what the combo keeps beside it (8 px before, 26 for the arrow, the border),
        // at least the 110 px it always had, at most 220.
        language.Width = 110;
        language.Loaded += (s, e) =>
        {
            var typeface = new Typeface(language.FontFamily, language.FontStyle, language.FontWeight, language.FontStretch);
            double dip = VisualTreeHelper.GetDpi(language).PixelsPerDip;
            double longest = names.Max(name => new FormattedText(name, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, language.FontSize, Brushes.Black, dip).Width);
            language.Width = Math.Max(110, Math.Min(220, Math.Ceiling(longest) + 8 + 26 + 4));
        };
        language.SelectionChanged += (s, e) =>
        {
            string code = language.SelectedIndex >= 0 ? codes[language.SelectedIndex] : "en";
            if (code == Current())
                return;
            layout.Language = code == "en" ? null : code;
            changed();
        };
        return language;
    }

    /// <summary>A language by its own name ("Deutsch", "Español"); the code where Windows does not know it.</summary>
    public static string LanguageName(string code)
    {
        try
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo(code);
            string name = culture.NativeName;
            bool unknown = string.IsNullOrEmpty(name) || culture.ThreeLetterISOLanguageName == "ivl" || culture.EnglishName.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase);
            return unknown ? code : culture.TextInfo.ToTitleCase(name);
        }
        catch (ArgumentException)
        {
            return code;
        }
    }

    /// <summary>Writes the layout file, before it the user's own language when a name went into it, keeps how they
    /// were for the undo, and builds the window again on the given page (null: the one in front).</summary>
    private static void Commit(PageContext ctx, string pageId, OwnLanguage own = null)
    {
        if (pageId == Messages)
            pageId = "messages";
        CustomizeHistory history = History(ctx);
        string before = ctx.Layout.Saved;
        try
        {
            own?.Save();
        }
        catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
        {
            history.Settle();
            Say(Text.T("cust.lang.failed", ex.Message));
            return;
        }
        try
        {
            ctx.Layout.Save();
        }
        catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
        {
            history.Settle();
            MessageBox.Show(Text.T("cust.layoutFailed.text", ex.Message), Text.T("cust.layoutFailed.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        history.Add(before, ctx.Layout.Saved, ctx.PageInFront?.Invoke() ?? pageId);
        ctx.Reopen?.Invoke(pageId);
    }

    /// <summary>The customise mode's undo, begun the first time the mode asks for it: with the files of the user's
    /// own languages where the window keeps them.</summary>
    private static CustomizeHistory History(PageContext ctx) =>
        ctx.Spec.History ??= CustomizeHistory.Begin(KeepsLanguages(ctx.Spec) ? ctx.Layout.Folder : null);

    /// <summary>How many changes of the customise mode <see cref="Undo"/> can take back.</summary>
    public static int UndoCount(PageContext ctx) => ctx.Spec?.History?.Count ?? 0;

    /// <summary>Takes back the customise mode's last change (Ctrl+Z, the undo button of its bar): the layout file
    /// and the files of the user's own languages as they were before it, a whole reset of the layout too. The
    /// window is built again on the page that was in front when the change was made. False where there is nothing
    /// to take back, or the files could not be written (the user is told why).</summary>
    public static bool Undo(PageContext ctx)
    {
        CustomizeHistory history = ctx.Spec?.History;
        CustomizeHistory.Step step = history?.Last;
        if (step == null)
            return false;
        try
        {
            history.PutBack(step);
            ctx.Layout.Restore(step.Layout);
        }
        catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
        {
            history.Settle();
            MessageBox.Show(Text.T("cust.layoutFailed.text", ex.Message), Text.T("cust.layoutFailed.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        history.DropLast();
        history.Settle();
        ctx.Reopen?.Invoke(step.Page);
        return true;
    }

    private static MenuItem Item(string header, Action click)
    {
        var item = new MenuItem { Header = header };
        item.Click += (s, e) => click();
        return item;
    }

    /// <summary>A small input dialog in the window's look, with a note above the box where one is given. Null
    /// when cancelled.</summary>
    public static string Prompt(FrameworkElement owner, string title, string label, string current, string note = null)
    {
        var box = new TextBox { Text = current ?? "", MinWidth = 320 };
        Ui.StyleInput(box);
        Button ok = Ui.TextButton(Text.T("btn.ok"), true);
        Button cancel = Ui.TextButton(Text.T("btn.cancel"), false);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        var body = new StackPanel { Margin = new Thickness(16) };
        if (!string.IsNullOrEmpty(note))
        {
            TextBlock said = Ui.Note(note);
            said.MaxWidth = 340;
            said.HorizontalAlignment = HorizontalAlignment.Left;
            said.Margin = new Thickness(0, 0, 0, 12);
            body.Children.Add(said);
        }
        body.Children.Add(Ui.Labeled(label, box));
        body.Children.Add(buttons);
        var dialog = new Window
        {
            Title = title,
            Content = body,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(owner),
            Background = new SolidColorBrush(Theme.ContentBg),
            FontSize = 13,
            ShowInTaskbar = false
        };
        bool accepted = false;
        ok.Click += (s, e) => { accepted = true; dialog.Close(); };
        cancel.Click += (s, e) => dialog.Close();
        box.KeyDown += (s, e) =>
        {
            if (e.Key == Key.Enter)
            {
                accepted = true;
                dialog.Close();
            }
            else if (e.Key == Key.Escape)
                dialog.Close();
        };
        dialog.Loaded += (s, e) => { box.Focus(); box.SelectAll(); };
        dialog.ShowDialog();
        return accepted ? box.Text : null;
    }
}
