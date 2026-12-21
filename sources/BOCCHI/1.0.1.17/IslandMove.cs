#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Ocelot.IPC;

using ECommons.DalamudServices;
using System.Collections.Generic;
using System.Numerics;

namespace BOCCHI.Modules.Automator;

internal sealed class IslandMove
{
    private CancellationTokenSource? request;
    private Task<List<Vector3>>? first, last;
    private Vector3 origin, goal;
    private List<Vector3>? submitted;
    private int count;
    private long checkAt;
    private Vector3? blockedNext;
    private int retries;
    private bool cave, ridge, recovering;
    private readonly RouteProgress progress = new();
    public bool Active => recovering || request != null || submitted != null;
    public bool Following => submitted != null;
    public bool Pending => request != null;
    public static bool Manual => MovementInput.Stick.LengthSquared() >= 30f * 30f ||
        (MovementInput.BoundKeys() ?? DefaultKeys());
    private static bool DefaultKeys() => Svc.KeyState[Dalamud.Game.ClientState.Keys.VirtualKey.W] ||
        Svc.KeyState[Dalamud.Game.ClientState.Keys.VirtualKey.A] ||
        Svc.KeyState[Dalamud.Game.ClientState.Keys.VirtualKey.S] ||
        Svc.KeyState[Dalamud.Game.ClientState.Keys.VirtualKey.D] ||
        Svc.KeyState[Dalamud.Game.ClientState.Keys.VirtualKey.Q] ||
        Svc.KeyState[Dalamud.Game.ClientState.Keys.VirtualKey.E];
    private bool Owns(VNavmesh nav)
    {
        if (submitted == null || !nav.IsRunning() || nav.IsSimpleMoveInProgress()) return false;
        var live = nav.GetWaypoints();
        if (live.Count == 0 || live.Count > count) return false;
        int offset = submitted.Count - live.Count;
        for (int i=0; i<live.Count; i++)
            if (live[i] != submitted[offset+i]) return false;
        count = live.Count;
        return true;
    }
    private void Clear()
    {
        request?.Cancel();
        request?.Dispose();
        request = null;
        first = last = null;
    }
    public void Stop(VNavmesh nav) => Release(nav, false);
    private bool Release(VNavmesh nav, bool retry)
    {
        Clear();
        try
        {
            if (submitted == null || !nav.IsReady() || !Owns(nav)) return false;
            nav.Stop();
            return !retry || (!nav.IsRunning() && !nav.IsSimpleMoveInProgress() && nav.IsMovementAllowed() && !Manual);
        }
        catch (Exception ex)
        {
            RouteTrace.Write($"導航已失聯 {ex.GetType().Name}");
            return false;
        }
        finally { submitted = null; recovering = false; blockedNext = null; }
    }
    private static Task<List<Vector3>> Plan(VNavmesh nav, Vector3 a, Vector3 b, CancellationToken token)
    {
        var task = nav.PathfindCancelable(a,b,false,token);
        _ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
        return task;
    }
    private static InvalidOperationException Fail(string reason)
    {
        RouteTrace.Write($"BOCCHI 停止 {reason}");
        return new InvalidOperationException(reason);
    }
    private static bool RidgeMatches(VNavmesh nav)
    {
        foreach (var point in SouthHornRoute.Ridge)
            if (nav.FindNearestPointOnMesh(point,1,2) is not Vector3 q ||
                Vector3.Distance(point,q) > 0.6f) return false;
        return true;
    }
    private static bool CanSubmit(VNavmesh nav) =>
        Svc.ClientState.TerritoryType == 1252 && !Manual && !nav.IsRunning() &&
        !nav.IsSimpleMoveInProgress() && nav.IsMovementAllowed();

    public bool Start(VNavmesh nav, Vector3 p, Vector3 target, uint id = 0)
    {
        if (!CanSubmit(nav))
        {
            Clear();
            recovering = false;
            blockedNext = null;
            throw Fail("手動介入、外部導航或離區");
        }
        try
        {
            if (request == null)
            {
                ridge = false;
                origin = p;
                goal = target;
                cave = SouthHornRoute.CaveStart(id,p,target) && SouthHornRoute.AtExit(p);
                request = new CancellationTokenSource(4500);
                if (cave)
                {
                    var arc = SouthHornRoute.ExitArc;
                    foreach (var point in System.Linq.Enumerable.Concat(arc,SouthHornRoute.Bend))
                        if (nav.FindNearestPointOnMesh(point,1,2) is not Vector3 q || !RouteGeometry.Nearby(q,point))
                            throw Fail("洞口地形不符");
                    first = Plan(nav,arc[^1],SouthHornRoute.Bend[0],request.Token);
                    last = Plan(nav,SouthHornRoute.Bend[^1],id == 1966 ? SouthHornRoute.NorthPass : goal,request.Token);
                }
                else if (SouthHornRoute.RidgeStart(id,p,target) && RidgeMatches(nav))
                {
                    ridge = true;
                    first = Plan(nav,p,SouthHornRoute.Ridge[0],request.Token);
                    last = Plan(nav,SouthHornRoute.Ridge[^1],target,request.Token);
                }
                else first = Plan(nav,p,target,request.Token);
            }
            if (request.IsCancellationRequested || Vector3.Distance(p,origin)>1.5f ||
                (cave && !SouthHornRoute.AtExit(p))) throw Fail("路徑逾時或起點變更");
            if (first == null || !first.IsCompleted || last is { IsCompleted:false }) return false;
            var path = new List<Vector3>(first.GetAwaiter().GetResult());
            var segmentStart = cave ? SouthHornRoute.ExitArc[^1] : origin;
            var segmentEnd = cave ? SouthHornRoute.Bend[0] : ridge ? SouthHornRoute.Ridge[0] : goal;
            if (!RouteGeometry.HasMeshEnd(segmentStart,path,segmentEnd,id==0))
                throw Fail($"事件 {id} 網格未到達 {segmentEnd}，拒絕附加終點");
            if (cave)
            {
                var bend = SouthHornRoute.Bend;
                var arc = SouthHornRoute.ExitArc;
                var tail = last!.GetAwaiter().GetResult();
                if (!RouteGeometry.HasMeshEnd(bend[^1],tail,id == 1966 ? SouthHornRoute.NorthPass : goal) ||
                    !float.IsFinite(RouteGeometry.Length(arc[^1],path,bend[0])) ||
                    !float.IsFinite(RouteGeometry.Length(bend[^1],tail,id == 1966 ? SouthHornRoute.NorthPass : goal)))
                    throw Fail("洞口路徑不完整");
                path.InsertRange(0,arc);
                path.AddRange(bend[1..]);
                path.AddRange(tail);
                if (id == 1966) path.Add(goal);
            }
            if (ridge)
            {
                var arc=SouthHornRoute.Ridge;
                var tail=last!.GetAwaiter().GetResult();
                if (!RouteGeometry.HasMeshEnd(arc[^1],tail,goal) ||
                    !float.IsFinite(RouteGeometry.Length(origin,path,arc[0])) ||
                    !float.IsFinite(RouteGeometry.Length(arc[^1],tail,goal))) throw Fail("FT8 地層不符");
                path.AddRange(arc[1..]);
                path.AddRange(tail);
            }
            if (id == 0 && path.Count > 0 && Vector3.Distance(path[^1],goal) <= 3.75f)
                goal = path[^1];
            if (!float.IsFinite(RouteGeometry.Length(origin,path,goal))) throw Fail("路徑未達目標");
            Clear();
            RouteGeometry.RemoveDuplicates(path);
            if (retries == 0 && (id == 43 || id == 1970))
            {
                int bend = RouteGeometry.BendIndex(id,origin,path,out var mid);
                if (bend >= 0)
                {
                    try
                    {
                        if (nav.FindNearestPointOnMesh(mid,1,2) is Vector3 onMesh &&
                            Vector3.Distance(mid,onMesh)<0.20f && Vector3.Distance(p,origin)<0.4f)
                        {
                            if (id == 1970)
                            {
                                var link = RouteGeometry.EyeExit;
                                if (nav.FindNearestPointOnMesh(link,1,2) is not Vector3 endLink ||
                                    Vector3.Distance(link,endLink) >= 0.20f)
                                    throw new InvalidOperationException("FT9 銜接點網格不符");
                                path[bend+1] = endLink;
                            }
                            RouteTrace.Write($"事件 {id} 網格轉點 {path[bend]} → {onMesh}");
                            path[bend] = onMesh;
                            if (id == 43 && bend==1 && Vector3.Distance(p,path[0])<0.45f) path.RemoveAt(0);
                        }
                    }
                    catch(Exception ex) { RouteTrace.Write($"保留原路線 {ex.GetType().Name}"); }
                }
            }
            if (blockedNext is Vector3 blocked && RouteGeometry.SameExit(origin,path,blocked))
                throw Fail("重算仍指向相同受阻路段，停止重試");
            blockedNext = null;
            if (!CanSubmit(nav)) throw Fail("送出前已由外部接管");
            submitted = new(path);
            count = path.Count;
            var sent = Environment.TickCount64;
            checkAt = sent;
            progress.Reset(sent,p,count);
            nav.MoveTo(path,false);
            RouteTrace.Write($"BOCCHI 下令 {id} 恢復 {retries} 起點 {p} 首段 {string.Join(" → ",submitted.GetRange(0,Math.Min(4,count)))} 終點 {goal}");
            recovering = false;
            return true;
        }
        catch { Clear(); recovering = false; blockedNext = null; throw; }
    }

    internal bool BaseStandby { get; private set; }

    // A stopped path has no reason code. Never restart it or change shared tolerance.
    internal bool TryBaseStandby(VNavmesh nav, Vector3 position)
    {
        if (submitted == null || Pending || recovering || !SouthHornRoute.BaseWaitReached(goal) ||
            !SouthHornRoute.NearBaseStop(position) || Manual || nav.IsRunning() ||
            nav.IsSimpleMoveInProgress() || !nav.IsMovementAllowed()) return false;
        submitted = null;
        BaseStandby = true;
        return true;
    }

    public bool Watch(VNavmesh nav, Vector3 p, uint id, bool paused)
    {
        long now = Environment.TickCount64;
        if (Svc.ClientState.TerritoryType != 1252 || Manual || nav.IsSimpleMoveInProgress() || !nav.IsMovementAllowed())
        {
            Stop(nav);
            throw Fail("手動或外部接管");
        }
        if (paused)
        {
            progress.Reset(now,p,count);
            return false;
        }
        if (recovering || Pending) return Start(nav,p,goal,id);
        if (submitted == null) throw Fail("無本次路徑");
        // A cleared path carries no owner/reason. Never restart a stopped route.
        if (!nav.IsRunning())
        {
            submitted = null;
            throw Fail($"導航已停止，讓出控制 {id} 位置 {p}");
        }
        if (now < checkAt) return false;
        checkAt = now + 250;
        if (!Owns(nav))
        {
            submitted = null;
            throw Fail("路點已由外部替換");
        }
        if (!progress.Stalled(now,p,count,false)) return true;
        var distance = Vector3.Distance(p,goal);
        RouteTrace.Write($"BOCCHI {id} 停滯 {p} 剩餘 {distance:F1} 路點 {count}");
        if (count <= 0 || count > submitted.Count || !RouteProgress.CanRetry(retries,true,Manual,distance))
            throw Fail("已到末點、路線變更或超過重算上限");
        var next = RouteGeometry.Next(p,submitted,submitted.Count-count);
        if (!Release(nav, true)) throw Fail("停航未確認或控制權變更，取消重算");
        blockedNext = next;
        retries++;
        recovering = true;
        return false;
    }
}
