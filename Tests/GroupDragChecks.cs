using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OpenClipboard.Core;
using OpenClipboard.Platform;
using OpenClipboard.UI;

namespace OpenClipboard.Tests;

internal static partial class Program
{
    private static void CheckGroupInsertion(SerialWorker worker, bool screenshots)
    {
        if (screenshots) Directory.CreateDirectory(".build/previews");
        using var store = History.Demo(Examples.Create(DateTime.Now));
        var prefs = store.Settings.Clone();
        prefs.HideExtraGroups = true;
        store.Save(prefs);
        foreach (var label in new[] { "设计参考", "工作记录", "周末出行", "阅读摘录", "待整理", "临时收藏" })
            store.SaveGroup(new ClipGroup(label));
        store.MoveGroup("Color", 2);
        var groups = store.Groups;
        var exposed = groups.Where(g => !g.ExtraFilter && !g.Removed).ToArray();
        Check(groups[2].Key == "Color" && exposed[2].Key != "Color", "hidden filter between visible groups");
        for (int i = 0; i < exposed.Length; i++)
        {
            for (int j = 0; j <= exposed.Length; j++)
            {
                int index = MainWindow.GroupMoveIndex(groups, exposed, exposed[i].Key, j);
                if (i == j || i + 1 == j) Check(index == -1, "both halves of source are no-ops");
                else
                {
                    var expected = exposed.ToList();
                    expected.RemoveAt(i);
                    expected.Insert(j > i ? j - 1 : j, exposed[i]);
                    var actual = groups.ToList();
                    actual.Remove(exposed[i]);
                    actual.Insert(index, exposed[i]);
                    Check(actual.Where(g => !g.ExtraFilter && !g.Removed).SequenceEqual(expected),
                        "visible insertion remains correct with hidden groups");
                }
            }
        }
        Check(MainWindow.GroupMoveIndex(groups, exposed, "Color", 0) == -1 &&
            MainWindow.GroupMoveIndex(groups, exposed, exposed[0].Key, exposed.Length + 1) == -1,
            "ignore obsolete group and stale insertion slot");

        var panel = new MainWindow(store, worker)
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -21000, Top = -21000,
            ShowActivated = false, ShowInTaskbar = false, Width = 460, Height = 535
        };
        panel.Show();
        WaitFor(() => panel.List.Items.Count == 8 && panel.TabStrip.ScrollableWidth > 0, "overflowing tab strip");
        panel.MoveSelection(2, false);
        panel.MoveSelection(-1, true);
        long[] Selection() => panel.SelectionFor((Row)panel.List.SelectedItem);
        var selected = Selection();
        Check(selected.Length == 2, "reverse multi-selection before moving a group");
        void Exercise(bool side)
        {
            var strip = side ? panel.SideScroll : panel.TabStrip;
            var tabs = side ? panel.SideTabs : panel.Tabs;
            double Offset() => side ? strip.VerticalOffset : strip.HorizontalOffset;
            var target = (Button)tabs.Children[2];
            Point At(double fraction) => target.TranslatePoint(new Point(target.ActualWidth * (side ? .5 : fraction),
                target.ActualHeight * (side ? fraction : .5)), strip);
            Check(panel.ShowGroupInsertion(strip, At(.25)) == 2 && panel.GroupLine.IsVisible, "insert before target midpoint");
            var before = side ? Canvas.GetTop(panel.GroupLine) : Canvas.GetLeft(panel.GroupLine);
            Check(panel.ShowGroupInsertion(strip, At(.75)) == 3 &&
                (side ? Canvas.GetTop(panel.GroupLine) : Canvas.GetLeft(panel.GroupLine)) > before &&
                (side ? panel.GroupLine.Height : panel.GroupLine.Width) == 3, "after midpoint moves insertion marker");
            if (side) RenderExample(panel, "group-insertion", screenshots);
            var edge = new Point(strip.ViewportWidth - 6, strip.ViewportHeight - 6);
            panel.WatchGroupEdge(strip, edge);
            panel.ShowGroupInsertion(strip, edge);
            Check(Offset() == 0, "no initial jump at the edge");
            WaitFor(() => Offset() >= 24, "stationary drag continues to scroll");
            panel.WatchGroupEdge(strip, new Point(3, 3));
            WaitFor(() => Offset() == 0, "reverse direction at the other edge");
            panel.WatchGroupEdge(strip, edge);
            panel.ResetDrop();
            var watch = Stopwatch.StartNew();
            WaitFor(() => watch.ElapsedMilliseconds > 300, "pump beyond dwell interval");
            Check(!panel.GroupLine.IsVisible && Offset() == 0 && Selection().SequenceEqual(selected),
                "cancellation removes insertion marker, stops scrolling and keeps selection");

            var moved = (string)((Button)tabs.Children[1]).Tag;
            var anchor = (string)target.Tag;
            Check(panel.ProposeGroupMove(moved, strip, At(.75), true), "commit visible insertion");
            panel.ResetDrop();
            WaitFor(() => (string)((Button)tabs.Children[1]).Tag == anchor &&
                (string)((Button)tabs.Children[2]).Tag == moved, "committed order is visible");
            var plan = store.Groups.Where(g => !g.ExtraFilter && !g.Removed).Select(g => g.Key).ToArray();
            Check(panel.Tabs.Children.Cast<Button>().Select(b => (string)b.Tag).SequenceEqual(plan) &&
                panel.SideTabs.Children.Cast<Button>().Select(b => (string)b.Tag).SequenceEqual(plan) &&
                Selection().SequenceEqual(selected), "one storage order, both navigation views and same selected rows");
        }
        Exercise(false);
        panel.SidebarButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        WaitFor(() => panel.SideScroll.IsVisible && panel.SideScroll.ScrollableHeight > 0, "overflowing side groups");
        Exercise(true);
        panel.Hide();
        panel.Disconnect();
        panel.Close();
    }
}
