using System;
using System.Collections.Generic;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal static class RouteGeometry
{
    // Match only the recorded 1252 corridors. Never skip a height link.
    internal static readonly Vector3 EyeExit = new(-159,76.43f,491);
    internal static int BendIndex(uint id, Vector3 start, List<Vector3> path, out Vector3 candidate)
    {
        candidate = default;
        if (id == 43 && Vector3.Distance(start,new(-169.1f,6.6f,-609.4f)) <= 0.85f)
        {
            int i = path.Count > 0 && Vector3.Distance(path[0],start)<0.45f ? 1 : 0;
            if (path.Count>i+1 && Vector3.Distance(path[i],new(-171.75f,6.5f,-607.75f))<0.15f &&
                Vector3.Distance(path[i+1],new(-175.51f,6.75f,-607.24f))<0.15f)
            {
                candidate = new(-171.5f,6.63f,-607f);
                return i;
            }
        }
        if (id == 1970)
            for (int i=1;i+2<path.Count;i++)
                if (Vector3.Distance(path[i-1],new(-209.5f,80.5f,443.75f))<0.15f &&
                    Vector3.Distance(path[i],new(-196.25f,74.5f,473f))<0.15f &&
                    Vector3.Distance(path[i+1],new(-168.5f,76f,489f))<0.15f &&
                    Vector3.Distance(path[i+2],new(-71,70.56f,557))<1.2f)
                {
                    candidate = new(-184f,74.42f,472f);
                    return i;
                }
        return -1;
    }

    public static bool Nearby(Vector3 point, Vector3 anchor)
    {
        var delta = point - anchor;
        return delta.X * delta.X + delta.Z * delta.Z <= 1f && MathF.Abs(delta.Y) <= 2f;
    }

    // CY PathfindMesh appends the requested target even on partial paths.
    // Validate Detour's last point before accepting a segment or scoring it.
    public static bool HasMeshEnd(Vector3 start, List<Vector3> path, Vector3 goal, bool interaction = false)
    {
        if (path.Count == 0) return false;
        int n = path.Count;
        if (path[^1] == goal)
        {
            if (n == 1) return Nearby(start,goal);
            // A straight path includes its start. Do not assume polygon-centre paths use this format.
            if (Nearby(path[0],start)) n--;
        }
        var end = path[n-1];
        return Nearby(end,goal) || (interaction && Vector3.Distance(end,goal) <= 3.8f);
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
        // A different height on the same heading does not prove a different exit.
        var a = new Vector2(next.X-p.X,next.Z-p.Z);
        var b = new Vector2(blocked.X-p.X,blocked.Z-p.Z);
        return a.LengthSquared()<1 || b.LengthSquared()<1 || Vector2.DistanceSquared(a,b)<1 ||
            Vector2.Dot(Vector2.Normalize(a),Vector2.Normalize(b))>0.985f;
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
