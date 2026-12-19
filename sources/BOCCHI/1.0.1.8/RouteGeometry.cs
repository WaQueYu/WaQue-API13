using System;
using System.Collections.Generic;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal static class RouteGeometry
{
    public static bool Nearby(Vector3 point, Vector3 anchor)
    {
        var delta = point - anchor;
        return delta.X * delta.X + delta.Z * delta.Z <= 1f && MathF.Abs(delta.Y) <= 2f;
    }

    public static float Length(Vector3 start, List<Vector3> path, Vector3 goal)
    {
        if (path.Count == 0 || !Nearby(path[^1], goal))
            return float.NaN;

        float length = 0;
        foreach (var point in path)
        {
            length += Vector3.Distance(start, point);
            start = point;
        }
        return length;
    }

    public static float TurnCost(Vector3 start, List<Vector3> path)
    {
        // Penalize sharp changes only when comparing routes. Keep every mesh waypoint.
        float penalty = 0;
        Vector2 previous = default;
        foreach (var point in path)
        {
            var step = new Vector2(point.X - start.X, point.Z - start.Z);
            if (step.LengthSquared() < 1f)
                continue;
            var direction = Vector2.Normalize(step);
            if (Vector2.Dot(previous, direction) < -0.5f)
                penalty += 3f;
            start = point;
            previous = direction;
        }
        return MathF.Min(penalty, 12f);
    }
}
