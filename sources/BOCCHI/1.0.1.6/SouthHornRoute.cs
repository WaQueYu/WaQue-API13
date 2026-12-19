using System;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal static class SouthHornRoute
{
    public static readonly Vector3 BaseWait = new(831f, 73.05f, -692.7f);

    // Limit detours to the two approaches reproduced from shard landings.
    public static Vector3? Approach(uint id, Vector3 player)
    {
        if (id == 1966 && Vector3.Distance(player, new(-354.6f, 100, -120.7f)) <= 14)
            return new Vector3(-255.41f, 107.39f, 17.76f);
        if (id == 1969 && Vector3.Distance(player, new(-384, 97.2f, 278.1f)) <= 14)
            return new Vector3(-598.75f, 98, 287.75f);
        return null;
    }

    public static bool KeepApproach(uint id, float remaining)
    {
        return id is 1966 or 1969 && remaining > 30;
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
