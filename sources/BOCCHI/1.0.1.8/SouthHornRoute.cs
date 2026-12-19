using System;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal static class SouthHornRoute
{
    public static readonly Vector3 BaseWait = new(827.6f, 73.09f, -692.4f);

    public static bool Landed(Vector3 player, Vector3 shard) =>
        Vector3.Distance(player, shard) <= 15f;

    public static bool CaveStart(uint id, Vector3 player, Vector3 goal) =>
        Vector3.Distance(player, new(-354.6f,100,-120.7f)) <= 6 &&
        ((id == 1966 && Vector3.Distance(goal,new(-223.1f,107,36)) <= 1) ||
         (id == 38 && Vector3.Distance(goal,new(-409,92,58)) <= 2));

    // 1252 NVMD 22/3. Keep the dynamic mesh prefix around the crystal.
    public static readonly Vector3[] Bend = {
        new(-416,100,-127), new(-431,100.11f,-117), new(-438,100.22f,-106),
        new(-439,101.68f,-98), new(-436,101.59f,-85), new(-429,105.05f,-62),
        new(-422,101.39f,-33), new(-421,98.64f,-19), new(-408,98.39f,-7)
    };
    public static readonly Vector3 NorthPass = new(-249,107.53f,14);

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
