using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>2.13.0: a note with a label of its own folds. The label is a heading, the text stays hidden until the
    /// heading is clicked or Enter or Space is pressed on it, and a screen reader meets a button that expands and
    /// collapses. A note without a label stands open as before.</summary>
    public class NoteFoldTests
    {
        private static void Sta(System.Action body)
        {
            System.Exception failure = null;
            var thread = new Thread(() => { try { body(); } catch (System.Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) throw failure;
        }

        private const string Schema1 = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settings"": [
            { ""key"": ""howTo"", ""kind"": ""note"", ""label"": ""How do I make a webhook?"", ""help"": ""1. Open the channel's settings.\n2. Copy the URL from https://example.org/hooks."" },
            { ""key"": ""plain"", ""kind"": ""note"", ""help"": ""A note as it always was."" } ] }";

        private static FrameworkElement Rendered(string key)
        {
            WindowSpec spec;
            try
            {
                var schema = Schema.Parse(Schema1);
                spec = Entry.SpecFor(schema, null);
                Entry.Prepare(spec, schema);
            }
            finally { Text.Use(Conventions.Default.Lang); }
            var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), null, null);
            return SchemaPage.Render(ctx, spec.ResolvedSettings.First(s => s.Key == key));
        }

        private static TextBlock Body(NoteFold fold) => (TextBlock)fold.Children[1];

        [Fact]
        public void ANoteWithALabelStartsFolded() => Sta(() =>
        {
            var fold = Assert.IsType<NoteFold>(Rendered("howTo"));
            Assert.False(fold.IsOpen);
            Assert.Equal(Visibility.Collapsed, Body(fold).Visibility);
            Assert.Equal("How do I make a webhook?", AutomationProperties.GetName(fold.Head));
            // The text keeps its links once it is open.
            Assert.Contains(Body(fold).Inlines, i => i is System.Windows.Documents.Hyperlink);
        });

        [Fact]
        public void AClickOpensAndClosesIt() => Sta(() =>
        {
            var fold = (NoteFold)Rendered("howTo");
            fold.Head.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            Assert.True(fold.IsOpen);
            Assert.Equal(Visibility.Visible, Body(fold).Visibility);
            fold.Head.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            Assert.False(fold.IsOpen);
        });

        [Fact]
        public void AScreenReaderCanExpandAndCollapseIt() => Sta(() =>
        {
            var fold = (NoteFold)Rendered("howTo");
            var peer = UIElementAutomationPeer.CreatePeerForElement(fold.Head);
            Assert.Equal(AutomationControlType.Button, peer.GetAutomationControlType());
            var pattern = Assert.IsAssignableFrom<IExpandCollapseProvider>(peer.GetPattern(PatternInterface.ExpandCollapse));
            Assert.Equal(ExpandCollapseState.Collapsed, pattern.ExpandCollapseState);
            pattern.Expand();
            Assert.True(fold.IsOpen);
            Assert.Equal(ExpandCollapseState.Expanded, pattern.ExpandCollapseState);
            pattern.Collapse();
            Assert.False(fold.IsOpen);
        });

        [Fact]
        public void ANoteWithoutALabelStandsOpen() => Sta(() =>
        {
            var note = Assert.IsType<TextBlock>(Rendered("plain"));
            Assert.Equal(Visibility.Visible, note.Visibility);
            Assert.Equal("A note as it always was.", string.Concat(note.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text)));
        });
    }
}
