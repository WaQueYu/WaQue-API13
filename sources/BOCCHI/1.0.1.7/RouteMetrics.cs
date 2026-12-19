using System;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal sealed class IdleReturnTimer
{
    private TimeSpan elapsed;
    private bool waiting;

    public void BeginFrame()
    {
        if (!waiting)
            elapsed = TimeSpan.Zero;
        waiting = false;
    }

    public bool Advance(TimeSpan delta, bool away)
    {
        if (!away)
        {
            Reset();
            return false;
        }
        waiting = true;
        elapsed += delta;
        if (elapsed < TimeSpan.FromSeconds(3))
            return false;
        Reset();
        return true;
    }

    public void Reset()
    {
        elapsed = TimeSpan.Zero;
        waiting = false;
    }
}

internal sealed class MovementSample
{
    private long? last;
    private long stationarySince;
    private Vector3 previous;
    private Vector3 anchor;
    private Vector3 start;
    private Vector2 heading;
    private float length;

    public bool Due(long now) => last == null || now - last.Value >= 1000;

    public string Measure(long now, Vector3 point, Vector3 goal)
    {
        var delta = point - previous;
        var step = delta.Length();
        var turn = 0f;
        if (last == null || now - last.Value > 2500 || step > 40)
        {
            start = anchor = point;
            stationarySince = now;
            length = 0;
            heading = default;
        }
        else
        {
            length += step;
            if (Vector3.DistanceSquared(anchor, point) >= 1)
            {
                anchor = point;
                stationarySince = now;
            }
            var horizontal = new Vector2(delta.X, delta.Z);
            if (horizontal.LengthSquared() >= 1)
            {
                var direction = Vector2.Normalize(horizontal);
                if (heading != default)
                    turn = MathF.Acos(Math.Clamp(Vector2.Dot(heading, direction), -1f, 1f)) * 180 / MathF.PI;
                heading = direction;
            }
        }
        last = now;
        previous = point;
        var extra = MathF.Max(0, length - Vector3.Distance(start, point));
        return $"位置 {point} 剩餘直線 {Vector3.Distance(point, goal):F1} 取樣里程 {length:F1} 超出直線 {extra:F1} 轉向 {turn:F0}° 低位移 {(now-stationarySince)/1000}秒";
    }
}
