using System;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal static class SouthHornRoute
{
    private static readonly Vector3 CampCrystal = new(830.75f, 72.98f, -695.98f);
    public static readonly Vector3 BaseWait = CampCrystal + new Vector3(0.75f, 0.10f, -3.10f);

    public static bool InCamp(Vector3 p) => Vector3.Distance(p,CampCrystal) <= 32f;
    // A field route already priced the return using mesh costs. Do not veto
    // that decision with the straight-line estimate used by manual returns.
    internal static bool NeedReturn(bool planned, Vector3 position, bool cheaper) =>
        planned ? !InCamp(position) : cheaper;

    internal struct Landing
    {
        private Vector3 anchor;
        private long? since;
        internal bool Ready(Vector3 p, bool eligible, long now)
        {
            if (!eligible || !float.IsFinite(p.LengthSquared()))
            {
                since = null;
                return false;
            }
            if (!since.HasValue || Vector3.Distance(p,anchor) > 0.25f)
            {
                since = now;
                anchor = p;
            }
            return now - since.Value >= 450;
        }
        internal bool CampReady(Vector3 p, bool busy, long now) =>
            Ready(p, !busy && InCamp(p), now);
    }

    internal static bool EncounterValid(bool inactive, bool registering, bool current) =>
        !inactive && (registering || current);

    public static readonly Vector3[] Ridge = {
        new(-582,93.95f,282), new(-591,97.5f,282), new(-596,98,286), new(-596,98.19f,292)
    };
    public static bool RidgeStart(uint id, Vector3 p, Vector3 goal) =>
        id == 1969 && Vector3.Distance(p,new(-384,97.2f,278.1f)) <= 6 &&
        Vector3.Distance(goal,new(-589.1f,97,333)) <= 1;

    public static bool Landed(Vector3 player, Vector3 shard) =>
        Vector3.Distance(player, shard) <= 15f;

    public static bool CaveStart(uint id, Vector3 player, Vector3 goal) =>
        Vector3.Distance(player, new(-354.6f,100,-120.7f)) <= 6 &&
        ((id == 1966 && Vector3.Distance(goal,new(-223.1f,107,36)) <= 1) ||
         (id == 38 && Vector3.Distance(goal,new(-409,92,58)) <= 2));

    public static bool BaseShift(Vector3 player, Vector3 crystal) =>
        Vector3.Distance(player, crystal) <= 30f && !BaseWaitReached(player);

    // Keep the first leg away from the crystal, even with 2.5y waypoint tolerance.
    public static readonly Vector3[] ExitArc = {
        new(-352,100,-128), new(-361,99.91f,-130), new(-370,100,-128)
    };
    public static bool AtExit(Vector3 p) =>
        p.X >= -355.5f && p.X <= -353.6f && MathF.Abs(p.Y-100) < 1 &&
        p.Z >= -121.6f && p.Z <= -119.7f;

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
        return Vector3.Distance(player, BaseWait) <= 0.95f &&
               Vector3.Distance(player, CampCrystal) <= 3.8f;
    }

    // Idle only. Reuse the existing 2.5y no-retry distance. Never infer shard interaction.
    internal static bool NearBaseStop(Vector3 p) =>
        Vector3.Distance(p,BaseWait) <= 2.5f && MathF.Abs(p.Y-BaseWait.Y) <= 0.95f &&
        Vector3.Dot(p-CampCrystal,BaseWait-CampCrystal) > 0;

    internal static bool HoldBaseStop(Vector3 p, Vector3 stop) =>
        NearBaseStop(p) && Vector3.Distance(p,stop) <= 0.95f;

    public static Vector3? Entry(Vector3 player, Vector3 center, float radius, float tolerance = 1f)
    {
        if (!float.IsFinite(radius) || radius < 6 || radius > 60)
            return null;
        var offset = player - center;
        offset.Y = 0;
        if (offset.LengthSquared() <= radius * radius)
            return null;
        return center + Vector3.Normalize(offset) * (radius - Math.Clamp(tolerance + 1f,2f,4f));
    }
}
