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
