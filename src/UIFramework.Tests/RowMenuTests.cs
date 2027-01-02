using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>The right-click menu of the rows of a list shown as a table.</summary>
    public class RowMenuTests
    {
        private static void Sta(Action body)
        {
            Exception failure = null;
            var thread = new Thread(() => { try { body(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private static readonly List<SettingColumn> Columns = new List<SettingColumn>
        {
            new SettingColumn { Key = "on", Kind = "bool", Label = "On" }, new SettingColumn { Key = "q", Kind = "text", Label = "Question" },
            new SettingColumn { Key = "a", Kind = "string", Label = "Answer" }, new SettingColumn { Key = "n", Kind = "int", Label = "Seen", ReadOnly = true }
        };

        private static JArray Rows(int count) => new JArray(Enumerable.Range(1, count).Select(i => new JObject { ["on"] = true, ["q"] = "Q" + i, ["a"] = "A" + i, ["n"] = i }));

        private static string Left(ListTable table) => string.Join(" ", table.Value.Select(r => (string)r["q"]));

        private static IEnumerable<T> In<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                foreach (T found in In<T>(VisualTreeHelper.GetChild(root, i)))
                    yield return found;
        }

        private static void Settle(DispatcherObject on)
        {
            var frame = new DispatcherFrame();
            on.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }

        /// <summary>Called with every change the table of the test tells of; each test has a thread of its own.</summary>
        [ThreadStatic] private static Action _heard;

        /// <summary>A table in an open window, off the screen, and the number of changes it told of.</summary>
        private static void Open(Action<ListTable, DataGrid, Func<int>> body, int rows = 5, bool fixedRows = false) => Sta(() =>
        {
            int told = 0;
            var table = new ListTable("Questions", Columns, null, () => { told++; _heard?.Invoke(); }, fixedRows);
            table.Set(Rows(rows));
            var window = new Window { Width = 700, Height = 600, Content = table.Element, ShowInTaskbar = false, ShowActivated = false, Left = -20000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual };
            window.Show();
            try
            {
                Settle(window);
                body(table, In<DataGrid>(window).Single(), () => told);
            }
            finally { window.Close(); }
        });

        private static FrameworkElement Cell(DataGrid grid, int row, int column)
        {
            grid.UpdateLayout();
            return grid.Columns[column].GetCellContent(grid.Items[row]);
        }

        private static TextBox Type(DataGrid grid, int row, string text)
        {
            grid.SelectedItem = grid.Items[row];
            grid.CurrentCell = new DataGridCellInfo(grid.Items[row], grid.Columns[3]);
            Assert.True(grid.BeginEdit());
            var box = (TextBox)Cell(grid, row, 3);
            box.Focus();
            box.Text = text;
            return box;
        }

        /// <summary>A right-click on an element, or the Menu key with the focus on it: the menu WPF opens then, null for none.
        /// It is not opened, as it would be at the mouse of whoever runs the tests.</summary>
        private static ContextMenu RightClick(UIElement on, bool byKey = false)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            double at = byKey ? -1 : 3;
            var opening = (ContextMenuEventArgs)Activator.CreateInstance(typeof(ContextMenuEventArgs), any, null, new object[] { on, true, at, at }, null);
            on.RaiseEvent(opening);
            object target = typeof(ContextMenuEventArgs).GetProperty("TargetElement", any).GetValue(opening);
            return opening.Handled ? null : (target as FrameworkElement)?.ContextMenu;
        }

        private static string Entries(ContextMenu menu) => string.Join(" | ", menu.Items.Cast<object>().Select(i => i is MenuItem item ? item.Header as string : "-"));

        private static void Choose(ContextMenu menu, string header)
        {
            menu.Items.OfType<MenuItem>().Single(i => i.Header as string == header).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Settle(menu);
        }

        private static string One => Text.T("list.remove");

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, false)]
        [InlineData(2, false)]
        [InlineData(3, false)]
        [InlineData(4, false)]
        [InlineData(1, true)]
        public void It_removes_the_row_it_opens_on(int column, bool byKey) => Open((table, grid, told) =>
        {
            // Another row was picked before.
            grid.SelectedItem = grid.Items[3];
            FrameworkElement at = Cell(grid, 1, column);
            ContextMenu menu = RightClick(byKey ? In<CheckBox>(at).Single() : at, byKey);
            Assert.Equal(One, Entries(menu));
            Assert.Same(grid.Items[1], Assert.Single(grid.SelectedItems.Cast<object>()));
            Assert.Same(at, Cell(grid, 1, column));             // no edit begun
            Choose(menu, One);
            Assert.Equal("Q1 Q3 Q4 Q5", Left(table));
            Assert.Equal(1, told());
            Assert.Contains("4", table.CountText);
        });

        [Fact]
        public void It_removes_all_picked_rows_where_it_opens_on_one_of_them() => Open((table, grid, told) =>
        {
            void Pick(params int[] rows)
            {
                grid.UnselectAll();
                foreach (int row in rows)
                    grid.SelectedItems.Add(grid.Items[row]);
            }
            Pick(0, 2, 3);
            ContextMenu menu = RightClick(Cell(grid, 2, 2));
            Assert.Equal(Text.T("list.removeMany", 3), Entries(menu));
            // Beside them it is about the one row alone.
            menu = RightClick(Cell(grid, 1, 2));
            Assert.Equal(One, Entries(menu));
            Assert.Equal(0, told());
            Pick(0, 2, 3);
            Choose(RightClick(Cell(grid, 3, 2)), Text.T("list.removeMany", 3));
            Assert.Equal("Q2 Q5", Left(table));
            Assert.Equal(1, told());
        });

        [Fact]
        public void It_takes_the_row_it_opens_on_while_others_are_out_of_sight() => Open((table, grid, told) =>
        {
            table.RowFilter = row => (int)row["n"] % 2 == 1;
            Choose(RightClick(Cell(grid, 1, 2)), One);
            Assert.Equal("Q1 Q2 Q4 Q5", Left(table));
            table.SearchText = "Q5";
            Choose(RightClick(Cell(grid, 0, 2)), One);
            Assert.Equal("Q1 Q2 Q4", Left(table));
        });

        [Fact]
        public void What_is_typed_in_another_row_stays() => Open((table, grid, told) =>
        {
            TextBox box = Type(grid, 0, "typed");
            ContextMenu menu = RightClick(Cell(grid, 2, 2));
            // The menu alone changes nothing: the cell is still being typed in, and Esc takes that back.
            Assert.Equal(0, told());
            Assert.Same(box, Cell(grid, 0, 3));
            Choose(menu, One);
            Assert.Equal("Q1 Q2 Q4 Q5", Left(table));
            Assert.Equal("typed", (string)table.Value[0]["a"]);

            // Typed on in the same cell, also where the grid has ended its edit and the box is still open.
            box = Type(grid, 0, "more");
            grid.CommitEdit(DataGridEditingUnit.Row, true);
            Settle(grid);
            if (Cell(grid, 0, 3) is TextBox open)
            {
                open.Focus();
                open.Text = "and more";
            }
            else
                Type(grid, 0, "and more");
            Choose(RightClick(Cell(grid, 1, 2)), One);
            Assert.Equal("Q1 Q4 Q5", Left(table));
            Assert.Equal("and more", (string)table.Value[0]["a"]);
        });

        [Fact]
        public void What_is_typed_in_a_row_that_is_not_picked_stays() => Open((table, grid, told) =>
        {
            Type(grid, 0, "typed");
            // Taken out of the picked rows with Ctrl while its cell is open.
            grid.SelectedItems.Add(grid.Items[1]);
            grid.SelectedItems.Add(grid.Items[2]);
            grid.SelectedItems.Remove(grid.Items[0]);
            Choose(RightClick(Cell(grid, 1, 2)), Text.T("list.removeMany", 2));
            Assert.Equal("Q1 Q4 Q5", Left(table));
            Assert.Equal("typed", (string)table.Value[0]["a"]);
        });

        [Fact]
        public void A_table_one_cannot_change_picks_nothing() => Open((table, grid, told) =>
        {
            table.Element.IsEnabled = false;
            RightClick(Cell(grid, 2, 2));
            Assert.Empty(grid.SelectedItems);
        });

        [Fact]
        public void A_cell_being_typed_in_offers_what_a_text_box_does_too() => Open((table, grid, told) =>
        {
            TextBox box = Type(grid, 1, "typed");
            // The mouse is over a part of the box, not the box itself.
            foreach (UIElement on in new UIElement[] { box, In<ScrollViewer>(box).First() })
            {
                ContextMenu menu = RightClick(on);
                List<MenuItem> offered = menu.Items.OfType<MenuItem>().ToList();
                Assert.Equal(new ICommand[] { ApplicationCommands.Cut, ApplicationCommands.Copy, ApplicationCommands.Paste, null }, offered.Select(i => i.Command));
                Assert.All(offered.Take(3), i => Assert.Same(box, i.CommandTarget));
                // In the window's language, as the row's entry is.
                Assert.Equal(string.Join(" | ", Text.T("edit.cut"), Text.T("edit.copy"), Text.T("edit.paste"), "-", One), Entries(menu));
                // Still being typed in.
                Assert.Same(box, Cell(grid, 1, 3));
            }
            // What was typed is a change of its own before the row goes, so undo has it to bring back.
            var states = new List<string>();
            _heard = () => states.Add(string.Join(" ", table.Peek.Select(r => (string)r["a"])));
            Choose(RightClick(box), One);
            Assert.Equal(new[] { "A1 typed A3 A4 A5", "A1 A3 A4 A5" }, states);
        });

        [Fact]
        public void There_is_none_beside_the_rows_and_none_with_fixed_rows()
        {
            Open((table, grid, told) =>
            {
                Assert.Null(RightClick(In<DataGridColumnHeader>(grid).First(h => h.Content as string == "Question")));
                Assert.Null(RightClick((ScrollViewer)grid.Template.FindName("DG_ScrollViewer", grid)));
                Assert.NotNull(RightClick(Cell(grid, 0, 2)));
            });
            Open((table, grid, told) =>
            {
                Assert.Null(RightClick(Cell(grid, 0, 2)));
                Assert.Null(Type(grid, 0, "typed").ContextMenu);        // the box's own, as everywhere
            }, fixedRows: true);
        }
    }
}
