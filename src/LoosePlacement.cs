using System;
using System.Collections.Generic;
using System.Linq;

namespace GridDesk;

// Pure geometry for loose desktop icons. All rectangles use WPF device-independent pixels.
internal readonly record struct LayoutRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public double CenterX => X + Width / 2;
    public double CenterY => Y + Height / 2;
    public bool Contains(double x, double y) => x >= X && x <= Right && y >= Y && y <= Bottom;
}

internal static class LoosePlacement
{
    public const double IconWidth = 96;
    public const double IconHeight = 94;
    const double Eps = 0.01;

    public static LayoutRect Icon(double x, double y) => new(x, y, IconWidth, IconHeight);

    public static bool Overlaps(LayoutRect a, LayoutRect b) =>
        a.X < b.Right - Eps && a.Right > b.X + Eps &&
        a.Y < b.Bottom - Eps && a.Bottom > b.Y + Eps;

    public static bool Collides(LayoutRect candidate, IEnumerable<LayoutRect> obstacles)
    {
        foreach (var obstacle in obstacles)
            if (Overlaps(candidate, obstacle)) return true;
        return false;
    }

    public static bool Inside(LayoutRect rect, LayoutRect work) =>
        rect.X >= work.X - Eps && rect.Y >= work.Y - Eps &&
        rect.Right <= work.Right + Eps && rect.Bottom <= work.Bottom + Eps;

    public static LayoutRect ClampTo(LayoutRect rect, LayoutRect work)
    {
        double maxX = work.Right - rect.Width;
        double maxY = work.Bottom - rect.Height;
        double x = maxX < work.X ? work.X : Math.Clamp(rect.X, work.X, maxX);
        double y = maxY < work.Y ? work.Y : Math.Clamp(rect.Y, work.Y, maxY);
        return rect with { X = x, Y = y };
    }

    // Returns the nearest non-overlapping top-left position inside work, or null when no free space exists.
    public static LayoutRect? NearestFree(LayoutRect desired, LayoutRect work, IEnumerable<LayoutRect> obstacles)
    {
        if (work.Width + Eps < IconWidth || work.Height + Eps < IconHeight) return null;
        var blocked = obstacles as IReadOnlyList<LayoutRect> ?? obstacles.ToList();
        var start = ClampTo(desired with { Width = IconWidth, Height = IconHeight }, work);
        if (!Collides(start, blocked)) return start;

        double maxX = work.Right - IconWidth;
        double maxY = work.Bottom - IconHeight;
        var rawXs = new List<double> { start.X, work.X, maxX };
        var rawYs = new List<double> { start.Y, work.Y, maxY };
        foreach (var obstacle in blocked)
        {
            rawXs.Add(obstacle.X - IconWidth);
            rawXs.Add(obstacle.Right);
            rawYs.Add(obstacle.Y - IconHeight);
            rawYs.Add(obstacle.Bottom);
        }
        var xs = AxisCandidates(rawXs, work.X, maxX, start.X);
        var ys = AxisCandidates(rawYs, work.Y, maxY, start.Y);
        if (xs.Count == 0 || ys.Count == 0) return null;

        LayoutRect? best = null;
        double bestDistance = double.MaxValue;
        foreach (double x in xs)
        {
            double dx = x - start.X;
            double dx2 = dx * dx;
            if (best is not null && dx2 > bestDistance + 1e-6) break;
            foreach (double y in ys)
            {
                double dy = y - start.Y;
                double distance = dx2 + dy * dy;
                if (best is not null && distance > bestDistance + 1e-6) break;
                var candidate = Icon(x, y);
                if (Collides(candidate, blocked)) continue;
                if (best is null || distance < bestDistance - 1e-6 ||
                    Math.Abs(distance - bestDistance) <= 1e-6 &&
                    (y < best.Value.Y - Eps || Math.Abs(y - best.Value.Y) <= Eps && x < best.Value.X - Eps))
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
        }
        return best;
    }

    // Distinct in-range candidate coordinates ordered by distance from the desired coordinate, letting
    // NearestFree prune farther candidates once a closer free position has been found.
    static List<double> AxisCandidates(List<double> raw, double min, double max, double origin)
    {
        var values = new List<double>(raw.Count);
        foreach (double v in raw)
        {
            if (v < min - Eps || v > max + Eps) continue;
            values.Add(Math.Clamp(v, min, max));
        }
        values.Sort();
        var unique = new List<double>(values.Count);
        foreach (double v in values)
            if (unique.Count == 0 || Math.Abs(v - unique[^1]) > 1e-6) unique.Add(v);
        unique.Sort((a, b) =>
        {
            int byDistance = Math.Abs(a - origin).CompareTo(Math.Abs(b - origin));
            return byDistance != 0 ? byDistance : a.CompareTo(b);
        });
        return unique;
    }

    // Tries the preferred work area first, then other monitors ordered by distance, picking the closest
    // free slot. Returns null only when every monitor is full.
    public static LayoutRect? NearestFreeAnywhere(LayoutRect desired, LayoutRect preferred,
        IReadOnlyList<LayoutRect> areas, IEnumerable<LayoutRect> obstacles)
    {
        var blocked = obstacles as IReadOnlyList<LayoutRect> ?? obstacles.ToList();
        var first = NearestFree(desired, preferred, blocked);
        if (first is not null) return first;
        LayoutRect? best = null;
        double bestDistance = double.MaxValue;
        foreach (var area in areas)
        {
            if (area.Equals(preferred)) continue;
            var candidate = NearestFree(desired, area, blocked);
            if (candidate is null) continue;
            double dx = candidate.Value.CenterX - desired.CenterX;
            double dy = candidate.Value.CenterY - desired.CenterY;
            double distance = dx * dx + dy * dy;
            if (best is null || distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }
        return best;
    }

    // Drop resolution: use the requested spot (clamped to the work area), find the nearest free spot on
    // conflict, and finally revert to the original rectangle when the work area has no space left.
    public static LayoutRect ResolveDrag(LayoutRect desired, LayoutRect work, IEnumerable<LayoutRect> obstacles, LayoutRect fallback) =>
        NearestFree(desired, work, obstacles) ?? fallback;

    public static LayoutRect? AreaAt(IReadOnlyList<LayoutRect> areas, double x, double y)
    {
        foreach (var area in areas)
            if (area.Contains(x, y)) return area;
        return null;
    }

    public static LayoutRect NearestArea(IReadOnlyList<LayoutRect> areas, double x, double y)
    {
        LayoutRect best = areas[0];
        double bestDistance = double.MaxValue;
        foreach (var area in areas)
        {
            double dx = x < area.X ? area.X - x : x > area.Right ? x - area.Right : 0;
            double dy = y < area.Y ? area.Y - y : y > area.Bottom ? y - area.Bottom : 0;
            double distance = dx * dx + dy * dy;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = area;
            }
        }
        return best;
    }

    // Converts a physical monitor work area into WPF logical coordinates relative to the primary work area.
    // This keeps 125/150/200% scaling, taskbar work areas and negative secondary monitors aligned.
    public static LayoutRect MapWorkArea(int physicalX, int physicalY, int physicalWidth, int physicalHeight,
        LayoutRect primaryPhysical, LayoutRect primaryLogical)
    {
        double scaleX = primaryPhysical.Width > 0 ? primaryLogical.Width / primaryPhysical.Width : 1;
        double scaleY = primaryPhysical.Height > 0 ? primaryLogical.Height / primaryPhysical.Height : 1;
        if (!(scaleX > 0)) scaleX = 1;
        if (!(scaleY > 0)) scaleY = 1;
        return new LayoutRect(
            primaryLogical.X + (physicalX - primaryPhysical.X) * scaleX,
            primaryLogical.Y + (physicalY - primaryPhysical.Y) * scaleY,
            physicalWidth * scaleX,
            physicalHeight * scaleY);
    }
}
