using System;
using System.Threading.Tasks;
using Ocelot.IPC;
using BOCCHI.Enums;
using ECommons.DalamudServices;
using System.Collections.Generic;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal sealed class RouteProbe
{
    private readonly List<(Vector3 Start, Vector3 End)> legs = new();
    private readonly List<float> costs = new();
    private readonly long started = Environment.TickCount64;
    private Task<List<Vector3>>? pending;
    private readonly Vector3 origin;
    private readonly Vector3 target;
    private readonly Aethernet shard;

    public RouteProbe(Vector3 player, Vector3 goal, AethernetData entry, AethernetData exit)
    {
        origin = player;
        target = goal;
        shard = exit.Aethernet;
        legs.Add((player, goal));
        legs.Add((Aethernet.BaseCamp.GetData().Destination, goal));
        legs.Add((exit.Destination, goal));
        legs.Add((player, entry.Destination));
    }

    public bool Poll(VNavmesh nav)
    {
        if (Environment.TickCount64 - started > 1200)
        {
            RouteTrace.Write("路線估算逾時，改用距離");
            return true;
        }

        try
        {
            if (pending != null)
            {
                if (!pending.IsCompleted)
                    return false;
                if (!pending.IsCompletedSuccessfully)
                    return true;
                var leg = legs[costs.Count];
                var path = pending.Result;
                var length = RouteGeometry.Length(leg.Start, path, leg.End);
                if (!float.IsFinite(length))
                    return true;
                costs.Add(length + RouteGeometry.TurnCost(leg.Start, path));
                if (costs.Count == legs.Count)
                    return true;
            }

            var next = legs[costs.Count];
            var duplicate = legs.IndexOf(next);
            if (duplicate < costs.Count)
            {
                costs.Add(costs[duplicate]);
                pending = null;
                return costs.Count == legs.Count;
            }
            pending = nav.Pathfind(next.Start, next.End, false);
            _ = pending.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            return false;
        }
        catch (Exception ex)
        {
            Svc.Log.Debug($"路線估算失敗，沿用原規則 {ex.Message}");
            return true;
        }
    }

    public bool Matches(Vector3 player, Vector3 goal, AethernetData exit)
    {
        return costs.Count == legs.Count && shard == exit.Aethernet
            && Vector3.Distance(player, origin) <= 2 && RouteGeometry.Nearby(goal, target);
    }

    public float Direct => costs[0];
    public float FromBase => costs[1];
    public float FromShard => costs[2];
    public float ToShard => costs[3];
}
