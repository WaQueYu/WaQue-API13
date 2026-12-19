using System;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal static class SouthHornRoute
{
    public static readonly Vector3 BaseWait = new(831f, 73.05f, -692.7f);

    // Preserve the current event route until a target is actually near enough
    // to justify replacing it. Compare against the submitted goal, not zero.
    public static bool ShouldRetarget(Vector3 player, Vector3 center, Vector3 target, Vector3 currentGoal)
    {
        return Vector3.Distance(target, currentGoal) > 5f &&
            (Vector3.Distance(player, center) <= 30f || Vector3.Distance(player, target) <= 30f);
    }

    // CY vnavmesh can stop inside its waypoint tolerance. Never treat an
    // arbitrary stopped route as arrival; the observed 1.0.1.6 stops are ~2y away.
    public static bool BaseWaitReached(Vector3 player)
    {
        return Vector3.Distance(player, BaseWait) <= 2.5f;
    }

    public static Vector3? Entry(Vector3 player, Vector3 center, float radius)
    {
        if (!float.IsFinite(radius) || radius < 6 || radius > 60)
            return null;
        var offset = player - center;
        offset.Y = 0;
        if (offset.LengthSquared() <= radius * radius)
            return null;
        return center + Vector3.Normalize(offset) * (radius - 2);
    }
}
