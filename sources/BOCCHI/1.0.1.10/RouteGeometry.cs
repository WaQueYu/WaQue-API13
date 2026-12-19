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

    // Keep every distinct mesh point including vertical steps and off-mesh links.
    public static void RemoveDuplicates(List<Vector3> path)
    {
        int n=0;
        for (int i=0; i<path.Count; i++)
            if (n==0 || path[i]!=path[n-1]) path[n++]=path[i];
        path.RemoveRange(n,path.Count-n);
    }

    public static Vector3 Next(Vector3 p,List<Vector3> path,int start)
    {
        while(start+1<path.Count && Vector3.DistanceSquared(p,path[start])<1) start++;
        return path[start];
    }

    public static bool SameExit(Vector3 p,List<Vector3> path,Vector3 blocked)
    {
        var next=Next(p,path,0);
        return Vector3.DistanceSquared(next,blocked)<1 ||
            Vector3.Dot(Vector3.Normalize(next-p),Vector3.Normalize(blocked-p))>0.985f;
    }

    // Five seconds observed for FT1, expressed in mounted travel distance.
    public static float TransferCost(float approach,float departure) => approach + 75f + departure;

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
            var dot = Vector2.Dot(previous, direction);
            if (dot < -0.5f) penalty += 3f;
            else if (previous != default && dot < 0.26f) penalty += 1f;
            start = point;
            previous = direction;
        }
        return MathF.Min(penalty, 12f);
    }
}
