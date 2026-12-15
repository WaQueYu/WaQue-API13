using System.Reflection;
using System.Runtime.Loader;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MA = Mono.Cecil.MethodAttributes;
using FA = Mono.Cecil.FieldAttributes;
using TA = Mono.Cecil.TypeAttributes;

var patched = AssemblyDefinition.ReadAssembly(args[0]);
var po = patched.MainModule.GetType("WrathCombo.CustomComboNS.WrathOpener")!;
var enumName = "WrathCombo.Combos.PvE.Enums.OpenerState";
var helpers = new[] { "ProgressOpener", "TW_ClearPending", "TW_OnOpenerSent", "TW_OnOpenerEffect", "TW_OpenerHold", "TW_TimeoutMs", "TW_IsExpectedAction", "RevertInterruptedCasts", "TW05_RecordVprRetry", "TW05_MatchesSequence" }
    .Select(n => po.Methods.Single(m => m.Name == n)).ToArray();

using var fixture = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("WrathUniversalOpenerFixture", new Version(1, 0)), "WrathUniversalOpenerFixture", ModuleKind.Dll);
var m = fixture.MainModule;
var opener = new TypeDefinition("Fixture", "Opener", TA.Public | TA.Class, m.TypeSystem.Object); m.Types.Add(opener);
var vpr = new TypeDefinition("Fixture", "VPR", TA.Public | TA.Class, opener); m.Types.Add(vpr);
var drk = new TypeDefinition("Fixture", "DRK", TA.Public | TA.Class, opener); m.Types.Add(drk);
var other = new TypeDefinition("Fixture", "OtherJob", TA.Public | TA.Class, opener); m.Types.Add(other);
var actionWatching = new TypeDefinition("Fixture", "ActionWatching", TA.Public | TA.Abstract | TA.Sealed, m.TypeSystem.Object); m.Types.Add(actionWatching);
var config = new TypeDefinition("Fixture", "Config", TA.Public | TA.Class, m.TypeSystem.Object); m.Types.Add(config);
var service = new TypeDefinition("Fixture", "Service", TA.Public | TA.Abstract | TA.Sealed, m.TypeSystem.Object); m.Types.Add(service);
var customFunctions = new TypeDefinition("Fixture", "CustomComboFunctions", TA.Public | TA.Abstract | TA.Sealed, m.TypeSystem.Object); m.Types.Add(customFunctions);

FieldDefinition AddField(TypeDefinition t, string name, TypeReference type, bool isStatic = false)
{
    var f = new FieldDefinition(name, FA.Public | (isStatic ? FA.Static : 0), type); t.Fields.Add(f); return f;
}
var state = AddField(opener, "State", m.TypeSystem.Int32);
var step = AddField(opener, "Step", m.TypeSystem.Int32);
var action = AddField(opener, "Action", m.TypeSystem.UInt32);
var previous = AddField(opener, "PreviousAction", m.TypeSystem.UInt32);
var actions = AddField(opener, "Actions", m.ImportReference(typeof(List<uint>)));
var upgrades = AddField(opener, "Upgrades", m.ImportReference(typeof(List<int>)));
var current = AddField(opener, "Current", opener, true);
var pendingAction = AddField(opener, "_twPendingAction", m.TypeSystem.UInt32);
var pendingSequence = AddField(opener, "_twPendingSequence", m.TypeSystem.UInt16);
var pendingStep = AddField(opener, "_twPendingStep", m.TypeSystem.Int32);
var lastTick = AddField(opener, "_twLastRequestTick", m.TypeSystem.Int64);
var retries = AddField(opener, "_tw05Retries", new ArrayType(m.TypeSystem.UInt16));
var retryCount = AddField(opener, "_tw05RetryCount", m.TypeSystem.Int32);
var sinceMs = AddField(actionWatching, "SinceLastActionMs", m.TypeSystem.Double, true);
var timeoutField = AddField(config, "OpenerTimeout", m.TypeSystem.Single);
var configInstance = AddField(service, "Configuration", config, true);

MethodDefinition AddMethod(TypeDefinition t, string name, TypeReference ret, bool isStatic, params TypeReference[] pars)
{
    var md = new MethodDefinition(name, MA.Public | MA.HideBySig | (isStatic ? MA.Static : 0), ret);
    for (int i = 0; i < pars.Length; i++) md.Parameters.Add(new ParameterDefinition("p" + i, Mono.Cecil.ParameterAttributes.None, pars[i]));
    t.Methods.Add(md); return md;
}
void Body(MethodDefinition md, Action<ILProcessor> build, int maxStack = 8)
{
    md.Body.Instructions.Clear(); md.Body.Variables.Clear(); md.Body.ExceptionHandlers.Clear(); md.Body.InitLocals = true; md.Body.MaxStackSize = maxStack; build(md.Body.GetILProcessor());
}
var getState = AddMethod(opener, "get_CurrentState", m.TypeSystem.Int32, false);
var setState = AddMethod(opener, "set_CurrentState", m.TypeSystem.Void, false, m.TypeSystem.Int32);
var getStep = AddMethod(opener, "get_OpenerStep", m.TypeSystem.Int32, false);
var setStep = AddMethod(opener, "set_OpenerStep", m.TypeSystem.Void, false, m.TypeSystem.Int32);
var getActions = AddMethod(opener, "get_OpenerActions", m.ImportReference(typeof(List<uint>)), false);
var getUpgrades = AddMethod(opener, "get_AllowUpgradeSteps", m.ImportReference(typeof(List<int>)), false);
var getAction = AddMethod(opener, "get_CurrentOpenerAction", m.TypeSystem.UInt32, false);
var setAction = AddMethod(opener, "set_CurrentOpenerAction", m.TypeSystem.Void, false, m.TypeSystem.UInt32);
var getPrevious = AddMethod(opener, "get_PreviousOpenerAction", m.TypeSystem.UInt32, false);
var setPrevious = AddMethod(opener, "set_PreviousOpenerAction", m.TypeSystem.Void, false, m.TypeSystem.UInt32);
var getCurrent = AddMethod(opener, "get_CurrentOpener", opener, true);
var actionWatchingGet = AddMethod(actionWatching, "get_TimeSinceLastAction", m.ImportReference(typeof(TimeSpan)), true);
var serviceGet = AddMethod(service, "get_Configuration", config, true);
var originalHook = AddMethod(customFunctions, "OriginalHook", m.TypeSystem.UInt32, true, m.TypeSystem.UInt32);

Body(getState, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, state); il.Emit(OpCodes.Ret); });
Body(setState, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Stfld, state); il.Emit(OpCodes.Ret); });
Body(getStep, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, step); il.Emit(OpCodes.Ret); });
Body(setStep, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Stfld, step); il.Emit(OpCodes.Ret); });
Body(getActions, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, actions); il.Emit(OpCodes.Ret); });
Body(getUpgrades, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, upgrades); il.Emit(OpCodes.Ret); });
Body(getAction, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, action); il.Emit(OpCodes.Ret); });
Body(setAction, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Stfld, action); il.Emit(OpCodes.Ret); });
Body(getPrevious, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, previous); il.Emit(OpCodes.Ret); });
Body(setPrevious, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Stfld, previous); il.Emit(OpCodes.Ret); });
Body(getCurrent, il => { il.Emit(OpCodes.Ldsfld, current); il.Emit(OpCodes.Ret); });
var fromMs = m.ImportReference(typeof(TimeSpan).GetMethod(nameof(TimeSpan.FromMilliseconds), new[] { typeof(double) })!);
Body(actionWatchingGet, il => { il.Emit(OpCodes.Ldsfld, sinceMs); il.Emit(OpCodes.Call, fromMs); il.Emit(OpCodes.Ret); });
Body(serviceGet, il => { il.Emit(OpCodes.Ldsfld, configInstance); il.Emit(OpCodes.Ret); });
Body(originalHook, il => { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldc_I4, 100000); il.Emit(OpCodes.Add); il.Emit(OpCodes.Ret); });

var methods = new Dictionary<string, MethodDefinition>();
foreach (var src in helpers)
{
    var ret = MapType(src.ReturnType);
    var dest = AddMethod(opener, src.Name, ret, src.IsStatic, src.Parameters.Select(p => MapType(p.ParameterType)).ToArray());
    methods[src.Name] = dest;
}
var getTick = m.ImportReference(typeof(Environment).GetProperty(nameof(Environment.TickCount64))!.GetMethod!);
var getTicks = m.ImportReference(typeof(TimeSpan).GetProperty(nameof(TimeSpan.Ticks))!.GetMethod!);
var listIntContains = m.ImportReference(typeof(List<int>).GetMethod(nameof(List<int>.Contains), new[] { typeof(int) })!);
var listUIntCount = m.ImportReference(typeof(List<uint>).GetProperty(nameof(List<uint>.Count))!.GetMethod!);
var listUIntItem = m.ImportReference(typeof(List<uint>).GetProperty("Item")!.GetMethod!);

TypeReference MapType(TypeReference t)
{
    if (t is ArrayType ar) return new ArrayType(MapType(ar.ElementType));
    if (t.FullName == po.FullName) return opener;
    if (t.FullName == enumName) return m.TypeSystem.Int32;
    if (t.FullName == "System.TimeSpan") return m.ImportReference(typeof(TimeSpan));
    if (t.FullName == "System.Collections.Generic.List`1<System.UInt32>") return m.ImportReference(typeof(List<uint>));
    if (t.FullName == "System.Collections.Generic.List`1<System.Int32>") return m.ImportReference(typeof(List<int>));
    return t.MetadataType switch
    {
        MetadataType.Void => m.TypeSystem.Void, MetadataType.Boolean => m.TypeSystem.Boolean, MetadataType.Byte => m.TypeSystem.Byte,
        MetadataType.UInt16 => m.TypeSystem.UInt16, MetadataType.UInt32 => m.TypeSystem.UInt32, MetadataType.Int32 => m.TypeSystem.Int32,
        MetadataType.Int64 => m.TypeSystem.Int64, MetadataType.Single => m.TypeSystem.Single, MetadataType.Double => m.TypeSystem.Double,
        _ => throw new Exception("Unmapped type: " + t.FullName)
    };
}
FieldReference MapField(FieldReference f)
{
    if (f.Name.StartsWith("_tw")) return opener.Fields.Single(x => x.Name == f.Name);
    if (f.Name == "OpenerTimeout") return timeoutField;
    throw new Exception("Unmapped field: " + f.FullName);
}
MethodReference ImportExact(MethodReference mr)
{
    var imported = m.ImportReference(mr);
    if (imported.FullName != mr.FullName) throw new Exception("Import changed signature: " + mr.FullName);
    return imported;
}
MethodReference MapMethod(MethodReference mr)
{
    if (mr.DeclaringType.FullName == po.FullName && methods.TryGetValue(mr.Name, out var own)) return own;
    if (mr.DeclaringType.FullName == po.FullName) return mr.Name switch
    {
        "get_CurrentState" => getState, "set_CurrentState" => setState,
        "get_OpenerStep" => getStep, "set_OpenerStep" => setStep,
        "get_OpenerActions" => getActions, "get_AllowUpgradeSteps" => getUpgrades,
        "get_CurrentOpenerAction" => getAction, "set_CurrentOpenerAction" => setAction,
        "get_PreviousOpenerAction" => getPrevious, "set_PreviousOpenerAction" => setPrevious,
        "get_CurrentOpener" => getCurrent,
        _ => throw new Exception("Unmapped opener method: " + mr.FullName)
    };
    if (mr.Name == "get_TimeSinceLastAction") return actionWatchingGet;
    if (mr.Name == "get_Configuration") return serviceGet;
    if (mr.Name == "OriginalHook") return originalHook;
    if (mr.Name == "get_TickCount64") return getTick;
    if (mr.Name == "get_Ticks") return getTicks;
    if (mr.Name == "Contains" && mr.DeclaringType.FullName.Contains("List`1<System.Int32>")) return ImportExact(mr);
    if (mr.Name == "get_Count" && mr.DeclaringType.FullName.Contains("List`1<System.UInt32>")) return ImportExact(mr);
    if (mr.Name == "get_Item" && mr.DeclaringType.FullName.Contains("List`1<System.UInt32>")) return ImportExact(mr);
    throw new Exception("Unmapped method: " + mr.FullName);
}
foreach (var src in helpers)
{
    var dest = methods[src.Name];
    dest.Body.InitLocals = src.Body.InitLocals; dest.Body.MaxStackSize = Math.Max(src.Body.MaxStackSize, 8);
    foreach (var v in src.Body.Variables) dest.Body.Variables.Add(new VariableDefinition(MapType(v.VariableType)));
    var map = src.Body.Instructions.ToDictionary(i => i, _ => Instruction.Create(OpCodes.Nop));
    foreach (var ins in src.Body.Instructions)
    {
        var d = map[ins]; d.OpCode = ins.OpCode;
        d.Operand = ins.Operand switch
        {
            null => null,
            Instruction br => map[br],
            Instruction[] brs => brs.Select(x => map[x]).ToArray(),
            FieldReference f => MapField(f),
            MethodReference mr => MapMethod(mr),
            TypeReference tr => MapType(tr),
            VariableDefinition v => dest.Body.Variables[v.Index],
            ParameterDefinition p => dest.Parameters[p.Index],
            _ => ins.Operand
        };
        dest.Body.Instructions.Add(d);
    }
}

foreach (var t in new[] { opener, vpr, drk, other })
{
    var ctor = new MethodDefinition(".ctor", MA.Public | MA.HideBySig | MA.SpecialName | MA.RTSpecialName, m.TypeSystem.Void); t.Methods.Add(ctor);
    var il = ctor.Body.GetILProcessor();
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Call, t == opener ? m.ImportReference(typeof(object).GetConstructor(Type.EmptyTypes)!) : opener.Methods.Single(x => x.IsConstructor));
    il.Emit(OpCodes.Ret);
}
var configCtor = new MethodDefinition(".ctor", MA.Public | MA.HideBySig | MA.SpecialName | MA.RTSpecialName, m.TypeSystem.Void); config.Methods.Add(configCtor);
var configCtorIl = configCtor.Body.GetILProcessor(); configCtorIl.Emit(OpCodes.Ldarg_0); configCtorIl.Emit(OpCodes.Call, m.ImportReference(typeof(object).GetConstructor(Type.EmptyTypes)!)); configCtorIl.Emit(OpCodes.Ret);

using var stream = new MemoryStream(); fixture.Write(stream);
var loaded = AssemblyLoadContext.Default.LoadFromStream(new MemoryStream(stream.ToArray()));
var ot = loaded.GetType("Fixture.Opener")!; var vt = loaded.GetType("Fixture.VPR")!; var dt = loaded.GetType("Fixture.DRK")!; var jt = loaded.GetType("Fixture.OtherJob")!;
var at = loaded.GetType("Fixture.ActionWatching")!; var st = loaded.GetType("Fixture.Service")!; var ct = loaded.GetType("Fixture.Config")!;
int passes = 0;
void Assert(bool ok, string label) { if (!ok) throw new Exception("FAIL " + label); Console.WriteLine("PASS " + label); passes++; }
void Set(string n, object? value, object? target = null) => (target?.GetType() ?? ot).GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!.SetValue(target, value);
object? Get(string n, object? target = null) => (target?.GetType() ?? ot).GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!.GetValue(target);
void StaticSet(Type t, string n, object? value) => t.GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, value);
object? StaticGet(Type t, string n) => t.GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null);
object? Call(object? target, string n, params object[] a) { var mi = (target?.GetType() ?? ot).GetMethod(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!; return mi.Invoke(mi.IsStatic ? null : target, a); }
object Make(Type t) => Activator.CreateInstance(t)!;
void Begin(object obj, uint expected = 500, int stepValue = 2)
{
    Set("Current", obj);
    Set("State", 1, obj); Set("Step", stepValue, obj); Set("Action", expected, obj); Set("PreviousAction", 400u, obj);
    Set("Actions", new List<uint> { 0, 500, 501, 502, 503, 504, 505, 506 }, obj);
    Set("Upgrades", new List<int>(), obj);
    Call(obj, "TW_ClearPending");
    StaticSet(at, "SinceLastActionMs", 0d);
}
void Sent(object obj, uint id, ushort seq, byte type = 1) => Call(obj, "TW_OnOpenerSent", id, seq, type);
void Effect(uint id, ushort seq) => Call(null, "TW_OnOpenerEffect", false, id, seq);
bool Hold(object obj) => (bool)Call(obj, "TW_OpenerHold")!;

StaticSet(st, "Configuration", Make(ct)); Set("OpenerTimeout", 3f, StaticGet(st, "Configuration"));
foreach (var (type, label) in new[] { (vt, "VPR"), (dt, "DRK"), (jt, "Other job") })
{
    var obj = Make(type); Begin(obj); Sent(obj, 500, 42);
    Assert((uint)Get("_twPendingAction", obj)! == 500 && (int)Get("Step", obj)! == 2, label + ": request waits for effect, no early step advance");
    Assert(Hold(obj), label + ": pending request blocks next combo output");
    Effect(501, 42); Assert((int)Get("Step", obj)! == 2, label + ": wrong action ignored");
    Effect(500, 41); Assert((int)Get("Step", obj)! == 2, label + ": wrong SourceSequence ignored");
    Effect(500, 42); Assert((int)Get("Step", obj)! == 3, label + ": matching effect advances exactly once");
    Effect(500, 42); Assert((int)Get("Step", obj)! == 3, label + ": duplicate effect ignored");
    Assert(Hold(obj), label + ": 600 ms action-lock pacing retained after confirmation");
    Set("_twLastRequestTick", Environment.TickCount64 - 650, obj); Assert(!Hold(obj), label + ": pacing releases after 600 ms");
}

// A request that is not the current opener step cannot create pending state; effects without a request are ignored.
{
    var obj = Make(dt); Begin(obj); Sent(obj, 999, 55);
    Assert((uint)Get("_twPendingAction", obj)! == 0 && (int)Get("Step", obj)! == 2 && !Hold(obj), "unexpected Action request does not alter opener state");
    Effect(500, 55); Assert((int)Get("Step", obj)! == 2, "effect without a pending request cannot advance the opener");
}

// Cast-time jobs: request timestamp is extended by the pending cast duration.
{
    var obj = Make(jt); Begin(obj); StaticSet(at, "SinceLastActionMs", -2500d); Sent(obj, 500, 77);
    var now = Environment.TickCount64; var tick = (long)Get("_twLastRequestTick", obj)!;
    Assert(tick >= now + 2400, "cast-time request timeout starts after the cast, not at cast start");
    Assert(Hold(obj), "long cast remains held while awaiting its effect");
    Set("_twLastRequestTick", Environment.TickCount64, obj); Effect(500, 77);
    Assert((int)Get("Step", obj)! == 3, "cast completion effect advances the opener");
    Assert(Hold(obj), "post-cast animation-lock pacing is applied");
}

// Cast-time timeout begins after cast completion, not when the cast was first requested.
{
    var obj = Make(jt); Begin(obj); StaticSet(at, "SinceLastActionMs", -2500d); Sent(obj, 500, 78);
    Set("_twLastRequestTick", Environment.TickCount64 - 3100, obj);
    Assert(!Hold(obj) && (int)Get("State", obj)! == 4, "long cast still receives the full configured timeout after cast end");
}

// Configured timeout is used; a missing effect safely exits the opener and ignores late packets.
{
    var obj = Make(dt); Begin(obj); Sent(obj, 500, 88); Set("_twLastRequestTick", Environment.TickCount64 - 3100, obj);
    Assert(!Hold(obj) && (int)Get("State", obj)! == 4 && (uint)Get("_twPendingAction", obj)! == 0, "missing effect fails safely after configured 3 s timeout");
    Effect(500, 88); Assert((int)Get("Step", obj)! == 2, "late effect after failure cannot advance a stale opener");
}

// Effect callback itself also enforces timeout and step identity (not just the next combo tick).
{
    var obj = Make(dt); Begin(obj); Sent(obj, 500, 89); Set("_twLastRequestTick", Environment.TickCount64 - 3100, obj);
    Effect(500, 89); Assert((int)Get("State", obj)! == 4 && (uint)Get("_twPendingAction", obj)! == 0 && (int)Get("Step", obj)! == 2, "late matching effect fails safely instead of advancing");
}
{
    var obj = Make(dt); Begin(obj); Sent(obj, 500, 91); Set("Step", 3, obj);
    Effect(500, 91); Assert((int)Get("State", obj)! == 4 && (uint)Get("_twPendingAction", obj)! == 0, "effect for a changed opener step is rejected");
}

// Item/non-Action requests retain legacy send-based progression and pacing.
{
    var obj = Make(jt); Begin(obj); Sent(obj, 500, 90, 13);
    Assert((int)Get("Step", obj)! == 3, "non-Action item step keeps legacy send progression");
    Assert(Hold(obj), "item progression also respects action-lock pacing");
}

{
    var obj = Make(jt); Begin(obj); Sent(obj, 999, 92, 13);
    Assert((int)Get("Step", obj)! == 2 && !Hold(obj), "unexpected item request does not progress or pace the opener");
}

// Configured timeout has a 1.5 s safety floor.
{
    var cfg = StaticGet(st, "Configuration"); Set("OpenerTimeout", 1f, cfg);
    Assert((long)Call(null, "TW_TimeoutMs")! == 1500L, "timeout floor is enforced for very low configuration values");
    Set("OpenerTimeout", 3f, cfg);
}

// Upgraded action hooks are accepted only for configured upgrade steps.
{
    var obj = Make(jt); Begin(obj, 200); Set("Actions", new List<uint> { 0, 200, 201, 202 }, obj); Set("Upgrades", new List<int> { 2 }, obj);
    Sent(obj, 100200, 101); Assert((uint)Get("_twPendingAction", obj)! == 100200, "allowed OriginalHook upgrade is tracked");
    Effect(100200, 101); Assert((int)Get("Step", obj)! == 3, "allowed upgraded action effect advances the correct step");
}

// Step drift and interrupted casts must fail without replaying a stale step.
{
    var obj = Make(dt); Begin(obj); Sent(obj, 500, 102); Set("Step", 3, obj);
    Assert(!Hold(obj) && (int)Get("State", obj)! == 4, "unexpected opener-step change fails safely");
}
{
    var obj = Make(dt); Begin(obj); Sent(obj, 500, 103); Call(null, "RevertInterruptedCasts", 500u);
    Assert((int)Get("State", obj)! == 4 && (uint)Get("_twPendingAction", obj)! == 0, "interrupted cast clears pending and returns to normal rotation");
}

// Reset clears all sequence identity and timing state.
{
    var obj = Make(vt); Begin(obj); Sent(obj, 500, 104); Call(obj, "TW_ClearPending");
    Assert((uint)Get("_twPendingAction", obj)! == 0 && (long)Get("_twLastRequestTick", obj)! == 0 && !Hold(obj), "reset clears pending action and pacing state");
}

// TW05 VPR retry replay: accept only an actually observed sequence for the same pending step.
foreach(var id in new uint[]{34637,34644}) {
 var obj=Make(vt); Begin(obj,id); Set("Actions",new List<uint>{0,id,501,502},obj);
 Sent(obj,id,16974); var tick=(long)Get("_twLastRequestTick",obj)!;
 Sent(obj,id,16975); Sent(obj,id,16976); Sent(obj,id,16976);
 Assert((int)Get("_tw05RetryCount",obj)! ==2,$"VPR {id}: distinct retries recorded");
 Assert((long)Get("_twLastRequestTick",obj)! ==tick,$"VPR {id}: original timeout unchanged");
 Effect(id,16977); Assert((int)Get("Step",obj)! ==2,$"VPR {id}: unobserved sequence rejected");
 Effect(999,16976); Assert((int)Get("Step",obj)! ==2,$"VPR {id}: unrelated effect rejected");
 Effect(id,16976); Assert((int)Get("Step",obj)! ==3,$"VPR {id}: later observed confirmation advances");
 Effect(id,16974); Assert((int)Get("Step",obj)! ==3,$"VPR {id}: original late confirmation ignored");
 Begin(obj,id); Sent(obj,id,200); Effect(id,16976); Assert((int)Get("Step",obj)! ==2,$"VPR {id}: previous attempt cleared");
 Sent(obj,id,201); Set("_twLastRequestTick",Environment.TickCount64-3100,obj); Effect(id,201); Assert((int)Get("State",obj)! ==4,$"VPR {id}: retry does not extend timeout");
}
{
 var obj=Make(dt);Begin(obj);Sent(obj,500,100);Sent(obj,500,101);Effect(500,101);Assert((int)Get("Step",obj)! ==2,"Other job unchanged retry handling");Effect(500,100);Assert((int)Get("Step",obj)! ==3,"Other job original sequence accepted");
}
{
 var obj=Make(vt); Begin(obj,34644); Set("Actions",new List<uint>{0,34644,34644,502},obj); Sent(obj,34644,65535);Sent(obj,34644,0);Effect(34644,65535);Assert((int)Get("Step",obj)! ==3,"VPR first request remains valid after retry; rollover accepted");Sent(obj,34644,1);Effect(34644,0);Assert((int)Get("Step",obj)! ==3,"VPR repeated action next step rejects prior retry");Effect(34644,1);Assert((int)Get("Step",obj)! ==4,"VPR repeated action next step advances with current sequence");
}
{
 var obj=Make(vt);Begin(obj,34637);Set("Actions",new List<uint>{0,34637,501,502},obj);Sent(obj,34637,300);for(ushort seq=301;seq<370;seq++)Sent(obj,34637,seq);Assert((int)Get("_tw05RetryCount",obj)! ==64,"VPR retry storage is bounded");Effect(34637,369);Assert((int)Get("Step",obj)! ==2,"VPR overflow does not accept untracked sequence");Effect(34637,364);Assert((int)Get("Step",obj)! ==3,"VPR last tracked sequence accepted");
}
Console.WriteLine($"TOTAL {passes}/{passes}; actual emitted helper IL executed against VPR, DRK and non-VPR fixtures.");
