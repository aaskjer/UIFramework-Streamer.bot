using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>What both forms of a list say and offer under their rows: the text of a list without rows, the count,
    /// and the button that puts the default rows back.</summary>
    internal static class ListFooter
    {
        public static string EmptyText(bool fixedRows, JArray defaults) =>
            fixedRows ? Text.T("list.fixed.empty") : defaults != null && defaults.Count > 0 ? Text.T("list.emptyDefaults") : Text.T("list.empty");

        /// <summary>How many rows there are and how many of them are filled in; while a search hides some, how many
        /// it shows.</summary>
        public static void ShowCount(TextBlock count, bool fixedRows, int shown, int rows, int filled)
        {
            count.Text = shown != rows
                ? Text.T("list.count.shown", shown, rows)
                : rows == filled
                    ? (filled == 1 ? Text.T("list.count.one") : Text.T("list.count.many", filled))
                    : Text.T("list.count.filled", filled, rows);
            count.ToolTip = fixedRows ? null : Text.T("list.count.tip");
        }

        /// <summary>The button that puts the default rows back, once the user said yes.</summary>
        public static Button RestoreButton(string label, Action restore)
        {
            var button = Ui.TextButton(Text.T("list.restore"), false);
            button.ToolTip = Text.T("list.restore.tip");
            AutomationProperties.SetName(button, Text.T("list.restoreOf", label));
            button.Click += (sender, e) =>
            {
                if (MessageBox.Show(Text.T("list.restore.confirm", label), Text.T("list.restore"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    restore();
            };
            return button;
        }
    }
}
