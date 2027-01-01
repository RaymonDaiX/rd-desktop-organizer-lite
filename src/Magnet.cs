using System;
using System.Collections.Generic;

namespace GridDesk;

[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
internal readonly record struct Box(int L,int T,int R,int B);

internal static class Magnet
{
    public static Box Snap(Box moving, Box work, IEnumerable<Box> peers, int gap, int threshold)
    {
        if (threshold < 0) return moving;

        int dx = 0, dy = 0;
        long bestX = long.MaxValue, bestY = long.MaxValue;

        void TryX(long delta)
        {
            long distance = Math.Abs(delta);
            if (distance <= threshold && distance < bestX)
            {
                bestX = distance;
                dx = (int)delta;
            }
        }

        void TryY(long delta)
        {
            long distance = Math.Abs(delta);
            if (distance <= threshold && distance < bestY)
            {
                bestY = distance;
                dy = (int)delta;
            }
        }

        TryX((long)work.L + gap - moving.L);
        TryX((long)work.R - gap - moving.R);
        TryY((long)work.T + gap - moving.T);
        TryY((long)work.B - gap - moving.B);

        if (peers is not null)
        {
            foreach (Box peer in peers)
            {
                int reach=gap+threshold;
                if(moving.T<=peer.B+reach && moving.B>=peer.T-reach)
                {
                    TryX((long)peer.R + gap - moving.L);
                    TryX((long)peer.L - gap - moving.R);
                    TryX((long)peer.L - moving.L);
                    TryX((long)peer.R - moving.R);
                }
                if(moving.L<=peer.R+reach && moving.R>=peer.L-reach)
                {
                    TryY((long)peer.B + gap - moving.T);
                    TryY((long)peer.T - gap - moving.B);
                    TryY((long)peer.T - moving.T);
                    TryY((long)peer.B - moving.B);
                }
            }
        }

        return moving with
        {
            L = moving.L + dx,
            R = moving.R + dx,
            T = moving.T + dy,
            B = moving.B + dy
        };
    }
}

// Pure physical-pixel drag math shared by direct header dragging and regression tests.
internal static class DragBox
{
    public static Box Move(Box start, int dx, int dy) =>
        new(start.L + dx, start.T + dy, start.R + dx, start.B + dy);

    public static Box Compute(Box start, int startX, int startY, int currentX, int currentY,
        bool snap, Box work, IEnumerable<Box> peers, int gap, int threshold)
    {
        var proposed = Move(start, currentX - startX, currentY - startY);
        return snap ? Magnet.Snap(proposed, work, peers, gap, threshold) : proposed;
    }

    // dpiScale is physical pixels per DIP: 1.0 at 100%, 1.25 at 125%, 1.5 at 150%, 2.0 at 200%.
    public static (double X, double Y) ToDip(int physicalX, int physicalY, double dpiScaleX, double dpiScaleY)
    {
        if (!(dpiScaleX > 0)) dpiScaleX = 1;
        if (!(dpiScaleY > 0)) dpiScaleY = 1;
        return (physicalX / dpiScaleX, physicalY / dpiScaleY);
    }
}
