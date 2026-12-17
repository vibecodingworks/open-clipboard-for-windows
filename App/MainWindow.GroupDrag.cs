using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using OpenClipboard.Core;

namespace OpenClipboard;

public partial class MainWindow
{
    private Button? hoverTab;
    private ScrollViewer? edgeStrip;
    private Point edgePoint;
    private int edgeDirection;
    private DispatcherTimer? edgeTimer;
    private DispatcherOperation? leavingStrip;

    // The visible order can omit All, Pinned and built-in filters. Anchor
    // to the adjacent visible group, accounting for removal of the source.
    internal static int GroupMoveIndex(ClipGroup[] all, ClipGroup[] visible, string key, int slot)
    {
        int from = Array.FindIndex(visible, g => g.Key == key);
        if (from < 0 || slot < 0 || slot > visible.Length || slot == from || slot == from + 1) return -1;
        return Array.IndexOf(all, visible[slot < from ? slot : slot - 1]);
    }

    internal int ShowGroupInsertion(ScrollViewer strip, Point point)
    {
        bool side = strip == SideScroll;
        var tabs = side ? SideTabs : Tabs;
        double position = side ? point.Y : point.X;
        int low = 0, high = tabs.Children.Count;
        if (high == 0 || high != visibleGroups.Length) return -1;
        double Start(Button button)
        {
            var p = button.TranslatePoint(new Point(), strip);
            return side ? p.Y : p.X;
        }
        double Size(Button button) => side ? button.ActualHeight : button.ActualWidth;
        while (low < high)
        {
            int mid = low + (high - low) / 2;
            var button = (Button)tabs.Children[mid];
            if (position < Start(button) + Size(button) / 2) high = mid;
            else low = mid + 1;
        }

        bool last = low == tabs.Children.Count;
        var neighbor = (Button)tabs.Children[last ? low - 1 : low];
        double boundary = Start(neighbor) + (last ? Size(neighbor) : 0);
        double length = side ? strip.ViewportHeight : strip.ViewportWidth;
        double at = Math.Max(0, Math.Min(length - 3, boundary - 1.5));
        var anchor = strip.TranslatePoint(side ? new Point(3, at) : new Point(at, 3), GroupGuide);
        Canvas.SetLeft(GroupLine, anchor.X);
        Canvas.SetTop(GroupLine, anchor.Y);
        GroupLine.Width = side ? Math.Max(0, strip.ViewportWidth - 6) : 3;
        GroupLine.Height = side ? 3 : Math.Max(0, strip.ViewportHeight - 6);
        GroupLine.Visibility = Visibility.Visible;
        return low;
    }

    private void HighlightGroup(Button? tab)
    {
        if (tab == hoverTab) return;
        if (hoverTab != null && (string)hoverTab.Tag != filter)
        {
            hoverTab.ClearValue(BackgroundProperty);
            hoverTab.SetResourceReference(ForegroundProperty, "Secondary");
        }
        hoverTab = tab;
        if (tab == null) return;
        tab.SetResourceReference(BackgroundProperty, "AccentSoft");
        tab.SetResourceReference(ForegroundProperty, "Accent");
    }

    private Button? GroupUnder(ScrollViewer strip, Point point)
    {
        var tab = Ancestor<Button>(strip.InputHitTest(point));
        return tab != null && tab.Parent == (strip == SideScroll ? SideTabs : Tabs) ? tab : null;
    }

    internal bool ProposeGroupMove(string key, ScrollViewer strip, Point point, bool commit)
    {
        int slot = ShowGroupInsertion(strip, point);
        if (slot < 0) return false;
        if (commit)
        {
            int index = GroupMoveIndex(groups, visibleGroups, key, slot);
            if (index >= 0) MoveGroup(key, index);
        }
        return true;
    }

    private void GroupDragOver(object sender, DragEventArgs e) => HandleGroupDrop((ScrollViewer)sender, e, false);

    private void GroupDrop(object sender, DragEventArgs e)
    {
        try { HandleGroupDrop((ScrollViewer)sender, e, true); }
        finally { ResetDrop(); EndExternal(); }
    }

    private void HandleGroupDrop(ScrollViewer strip, DragEventArgs e, bool commit)
    {
        e.Handled = true;
        e.Effects = DragDropEffects.None;
        var point = e.GetPosition(strip);
        if (exiting || writing || choosingFile || Page.Content != null ||
            point.X < 0 || point.Y < 0 || point.X >= strip.ViewportWidth || point.Y >= strip.ViewportHeight)
        { ResetDrop(); EndExternal(); return; }
        if (!commit) WatchGroupEdge(strip, point);

        if (draggedTab != null)
        {
            if ((e.AllowedEffects & DragDropEffects.Move) != 0 && ProposeGroupMove(draggedTab, strip, point, commit))
                e.Effects = DragDropEffects.Move;
            return;
        }

        var tab = GroupUnder(strip, point);
        if (tab == null || Array.Find(visibleGroups, g => g.Key == (string)tab.Tag) is not { } group)
        { HighlightGroup(null); EndExternal(); return; }
        if (draggedRows != null)
        {
            bool allowed = group.CanAdd && (e.AllowedEffects & DragDropEffects.Copy) != 0;
            HighlightGroup(allowed ? tab : null);
            if (!allowed) return;
            e.Effects = DragDropEffects.Copy;
            if (commit) ApplyMembership(draggedRows, group.Key, true);
        }
        else if (commit) ExternalDrop(e, group, false);
        else HighlightGroup(ExternalHover(e, group, false) ? tab : null);
    }

    private void GroupDragLeave(object sender, DragEventArgs e)
    {
        // WPF also raises Leave/Enter while crossing a button's children.
        // Keep the edge dwell time across those transitions.
        HighlightGroup(null);
        GroupLine.Visibility = Visibility.Collapsed;
        EndExternal();
        leavingStrip?.Abort();
        leavingStrip = Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(ResetDrop));
    }

    internal void ResetDrop()
    {
        leavingStrip?.Abort();
        leavingStrip = null;
        edgeTimer?.Stop();
        edgeStrip = null;
        edgeDirection = 0;
        HighlightGroup(null);
        GroupLine.Visibility = Visibility.Collapsed;
    }

    // Pause briefly when entering an edge. Scroll even if the mouse remains
    // still, and recompute the insertion mark from the newly arranged tabs.
    internal void WatchGroupEdge(ScrollViewer strip, Point point)
    {
        leavingStrip?.Abort();
        leavingStrip = null;
        edgePoint = point;
        bool side = strip == SideScroll;
        double at = side ? point.Y : point.X;
        double end = side ? strip.ViewportHeight : strip.ViewportWidth;
        double offset = side ? strip.VerticalOffset : strip.HorizontalOffset;
        double limit = side ? strip.ScrollableHeight : strip.ScrollableWidth;
        int direction = at < 16 && offset > 0 ? -1 : at > end - 16 && offset < limit ? 1 : 0;
        if (strip == edgeStrip && direction == edgeDirection) return;
        edgeTimer?.Stop();
        edgeStrip = strip;
        edgeDirection = direction;
        if (direction == 0) return;
        if (edgeTimer == null)
        {
            edgeTimer = new DispatcherTimer(DispatcherPriority.Input, Dispatcher);
            edgeTimer.Tick += ScrollGroupEdge;
        }
        edgeTimer.Interval = TimeSpan.FromMilliseconds(250);
        edgeTimer.Start();
    }

    private void ScrollGroupEdge(object? sender, EventArgs e)
    {
        if (edgeStrip is not { IsVisible: true } strip || exiting || Page.Content != null)
        { ResetDrop(); return; }
        WatchGroupEdge(strip, edgePoint);
        if (edgeDirection == 0) return;
        edgeTimer!.Interval = TimeSpan.FromMilliseconds(40);
        double step = 12 * edgeDirection;
        if (strip == SideScroll) strip.ScrollToVerticalOffset(strip.VerticalOffset + step);
        else strip.ScrollToHorizontalOffset(strip.HorizontalOffset + step);
    }

    private void RefreshGroupEdge(ScrollViewer strip)
    {
        if (edgeStrip != strip || !strip.IsVisible) return;
        if (GroupLine.Visibility == Visibility.Visible) { ShowGroupInsertion(strip, edgePoint); return; }
        var tab = GroupUnder(strip, edgePoint);
        if (tab == hoverTab) return;
        HighlightGroup(draggedRows != null && tab != null && Array.Exists(visibleGroups,
            group => group.CanAdd && group.Key == (string)tab.Tag) ? tab : null);
    }
}
