namespace GridDesk;

public partial class App
{
    const int HoverExpandDelayMs = 300;
    const int HoverCollapseDelayMs = 600;
    const int HoverPollIntervalMs = 60;
    const int HoverManualDebounceMs = 250;
    const uint HoverGaRoot = 2;

    [StructLayout(LayoutKind.Sequential)]
    struct HoverPoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", EntryPoint = "GetCursorPos")]
    static extern bool HoverGetCursorPos(out HoverPoint point);

    [DllImport("user32.dll", EntryPoint = "WindowFromPoint")]
    static extern IntPtr HoverWindowFromPoint(HoverPoint point);

    [DllImport("user32.dll", EntryPoint = "GetAncestor")]
    static extern IntPtr HoverGetAncestor(IntPtr hwnd, uint flags);

    readonly DispatcherTimer hoverPollTimer = new() { Interval = TimeSpan.FromMilliseconds(HoverPollIntervalMs) };
    Widget? peekWidget;
    Widget? hoverCandidate;
    long hoverCandidateSince, hoverLeaveSince, hoverManualUntil;
    bool hoverReady;
    int hoverHolds;

    bool HoverEnabled => State is { Widgets: true } && CurrentAppearance is { HoverExpand: true };

    void InitHover()
    {
        if (!hoverReady)
        {
            hoverReady = true;
            hoverPollTimer.Tick += (_, _) => HoverPoll();
        }
        EnsureHoverTimer();
    }

    void EnsureHoverTimer()
    {
        if (hoverReady && !hoverPollTimer.IsEnabled)
            hoverPollTimer.Start();
    }

    void HoverPoll()
    {
        if (!HoverEnabled)
        {
            if (peekWidget != null || hoverCandidate != null || hoverLeaveSince != 0 || hoverHolds != 0 || AnyPeekExpanded())
                ClearHover(true);
            return;
        }

        long now = Environment.TickCount64;

        // A peeked widget that was folded, resized to fit, or removed can never stay open.
        if (peekWidget != null && (!widgets.Contains(peekWidget) || !peekWidget.NeedsPeek))
            CollapsePeek();

        Widget? hit = HitWidget();

        if (hoverHolds > 0)
        {
            hoverCandidate = null;
            hoverLeaveSince = 0;
            return;
        }

        if (now < hoverManualUntil)
        {
            hoverCandidate = null;
            return;
        }

        if (peekWidget != null)
        {
            if (hit == peekWidget && peekWidget.NeedsPeek)
            {
                // Still resting on the open widget: keep it open and reset the leave timer.
                hoverLeaveSince = 0;
                hoverCandidate = null;
                return;
            }

            if (hit != null && hit.NeedsPeek)
            {
                // Moved onto another eligible overflow widget: wait for its own dwell timer.
                if (hoverCandidate != hit)
                {
                    hoverCandidate = hit;
                    hoverCandidateSince = now;
                }
                if (hoverLeaveSince == 0)
                    hoverLeaveSince = now;
                if (now - hoverCandidateSince >= HoverExpandDelayMs)
                {
                    hoverCandidate = null;
                    ExpandPeek(hit);
                    return;
                }
                if (now - hoverLeaveSince >= HoverCollapseDelayMs)
                {
                    CollapsePeek();
                    return;
                }
                return;
            }

            // Pointer left for blank desktop, a folded widget, or a widget that fits already.
            hoverCandidate = null;
            if (hoverLeaveSince == 0)
            {
                hoverLeaveSince = now;
                return;
            }
            if (now - hoverLeaveSince >= HoverCollapseDelayMs)
            {
                CollapsePeek();
                hoverLeaveSince = 0;
            }
            return;
        }

        hoverLeaveSince = 0;

        if (hit == null || !hit.NeedsPeek)
        {
            hoverCandidate = null;
            return;
        }

        if (hoverCandidate != hit)
        {
            hoverCandidate = hit;
            hoverCandidateSince = now;
            return;
        }

        if (now - hoverCandidateSince < HoverExpandDelayMs)
            return;

        ExpandPeek(hit);
        hoverCandidate = null;
    }

    Widget? HitWidget()
    {
        if (widgets.Count == 0 || !HoverGetCursorPos(out var point))
            return null;

        IntPtr hit = HoverWindowFromPoint(point);
        if (hit == IntPtr.Zero)
            return null;

        IntPtr root = HoverGetAncestor(hit, HoverGaRoot);
        if (root == IntPtr.Zero)
            root = hit;

        foreach (var w in widgets)
        {
            if (!w.IsVisible || w.WindowState != WindowState.Normal)
                continue;

            IntPtr handle = new WindowInteropHelper(w).Handle;
            if (handle != IntPtr.Zero && handle == root)
                return w;
        }
        return null;
    }

    bool AnyPeekExpanded()
    {
        foreach (var w in widgets)
            if (w.PeekExpanded)
                return true;
        return false;
    }

    void ExpandPeek(Widget target)
    {
        if (peekWidget != null && peekWidget != target)
            CollapsePeek();

        foreach (var w in widgets.ToArray())
        {
            if (w == target || !w.PeekExpanded)
                continue;
            w.PeekExpanded = false;
            if (w.IsLoaded)
                w.Render();
        }

        hoverCandidate = null;
        hoverLeaveSince = 0;
        if (!target.NeedsPeek)
            return;

        peekWidget = target;
        if (!target.PeekExpanded)
        {
            target.PeekExpanded = true;
            if (target.IsLoaded)
                target.Render();
        }
    }

    void CollapsePeek()
    {
        peekWidget = null;
        hoverLeaveSince = 0;

        foreach (var w in widgets.ToArray())
        {
            if (!w.PeekExpanded)
                continue;
            w.PeekExpanded = false;
            if (w.IsLoaded)
                w.Render();
        }
    }

    void ClearHover(bool render)
    {
        peekWidget = null;
        hoverCandidate = null;
        hoverLeaveSince = 0;
        hoverManualUntil = 0;
        hoverHolds = 0;

        foreach (var w in widgets.ToArray())
        {
            if (!w.PeekExpanded)
                continue;
            w.PeekExpanded = false;
            if (render && w.IsLoaded)
                w.Render();
        }
    }

    internal void HoverEnter(Widget? widget)
    {
        if (widget == null)
            return;
        EnsureHoverTimer();
    }

    internal void HoverLeave(Widget? widget)
    {
        EnsureHoverTimer();
    }

    internal void HoverHold()
    {
        if (State is not { Widgets: true })
            return;

        hoverHolds++;
        hoverCandidate = null;
        hoverLeaveSince = 0;
        EnsureHoverTimer();
    }

    internal void HoverRelease()
    {
        if (hoverHolds > 0)
            hoverHolds--;

        if (State is not { Widgets: true })
        {
            hoverHolds = 0;
            hoverCandidate = null;
            hoverLeaveSince = 0;
            return;
        }

        if (hoverHolds == 0)
        {
            hoverCandidate = null;
            hoverLeaveSince = 0;
            EnsureHoverTimer();
        }
    }

    internal void HoverManualToggle(Widget? widget)
    {
        if (State is not { Widgets: true })
            return;

        if (widget != null && (widget.PeekExpanded || peekWidget == widget))
        {
            widget.PeekExpanded = false;
            if (peekWidget == widget)
                peekWidget = null;
            hoverLeaveSince = 0;
        }

        hoverCandidate = null;
        hoverManualUntil = Environment.TickCount64 + HoverManualDebounceMs;
        EnsureHoverTimer();
    }

    internal void SyncHover()
    {
        if (!HoverEnabled)
        {
            ResetHover(true);
            return;
        }
        EnsureHoverTimer();
    }

    internal void ResetHover(bool restore)
    {
        ClearHover(restore);
        if (!restore)
            hoverPollTimer.Stop();
    }
}
