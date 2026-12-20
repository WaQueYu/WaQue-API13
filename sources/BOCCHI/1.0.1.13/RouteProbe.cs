using System;
using System.Threading;
using System.Threading.Tasks;
using Ocelot.IPC;
using BOCCHI.Enums;
using ECommons.DalamudServices;
using System.Collections.Generic;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal sealed class RouteProbe : IDisposable
{
    private readonly List<(Vector3 Start, Vector3 End)> legs = new();
    private readonly List<float> costs = new();
    private bool blocked;
    private readonly CancellationTokenSource timeout = new(1200);
    private readonly Aethernet entrance;
    private Task<List<Vector3>>? pending;
    private readonly Vector3 origin;
    private readonly Vector3 target;
    private readonly Aethernet shard;

    public RouteProbe(Vector3 player, Vector3 goal, AethernetData entry, AethernetData exit)
    {
        entrance = entry.Aethernet;
        origin = player;
        target = goal;
        shard = exit.Aethernet;
        legs.Add((player, goal));
        legs.Add((BOCCHI.Data.ZoneData.StartingLocations[1252], goal));
        legs.Add((exit.Destination, goal));
        legs.Add((player, entry.Position));
    }

    public bool Poll(VNavmesh nav)
    {
        if (timeout.IsCancellationRequested)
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
                var end = leg.End;
                if (costs.Count == 3 && path.Count > 0 && Vector3.Distance(path[^1],end) <= AethernetData.DISTANCE)
                    end = path[^1];
                var length = RouteGeometry.Length(leg.Start, path, end);
                if (!RouteGeometry.HasMeshEnd(leg.Start,path,leg.End,costs.Count==3) || !float.IsFinite(length))
                {
                    blocked = true;
                    RouteTrace.Write($"估算排除未連通路段 {leg.Start} → {leg.End}");
                    costs.Add(float.PositiveInfinity);
                }
                else costs.Add(length + RouteGeometry.TurnCost(leg.Start, path));
                pending = null;
                if (costs.Count == legs.Count)
                    return true;
            }

            var next = legs[costs.Count];
            var duplicate = legs.IndexOf(next);
            if (duplicate < costs.Count && costs.Count != 3)
            {
                costs.Add(costs[duplicate]);
                pending = null;
                return costs.Count == legs.Count;
            }
            pending = nav.PathfindCancelable(next.Start, next.End, false, timeout.Token);
            _ = pending.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            return false;
        }
        catch (Exception ex)
        {
            Svc.Log.Debug($"路線估算失敗，沿用原規則 {ex.Message}");
            return true;
        }
    }

    public void Dispose()
    {
        if (pending is { IsCompleted: false })
            timeout.Cancel();
        timeout.Dispose();
    }

    public bool Matches(Vector3 player, Vector3 goal, AethernetData entry, AethernetData exit)
    {
        return (costs.Count == legs.Count || blocked) && entrance == entry.Aethernet && shard == exit.Aethernet
            && Vector3.Distance(player, origin) <= 2 && RouteGeometry.Nearby(goal, target);
    }

    // On timeout only unknown legs fall back to distance. A rejected leg stays excluded.
    private float Cost(int i) => i < costs.Count ? costs[i] : Vector3.Distance(legs[i].Start, legs[i].End);
    public float Direct => Cost(0);
    public float FromBase => Cost(1);
    public float FromShard => Cost(2);
    public float ToShard => Cost(3);
}

