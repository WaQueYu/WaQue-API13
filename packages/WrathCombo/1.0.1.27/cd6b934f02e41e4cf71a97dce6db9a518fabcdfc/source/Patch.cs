using System;
using System.Linq;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.IO;
class Patch {
 static void Check(bool x,string s){if(!x)throw new Exception(s);}
 static TypeDefinition CopyType(TypeDefinition src,ModuleDefinition dst) {
  var t=new TypeDefinition(src.Namespace,src.Name,src.Attributes,dst.TypeSystem.Object);dst.Types.Add(t);
  var fs=new Dictionary<string,FieldDefinition>();var ms=new Dictionary<string,MethodDefinition>();
  foreach(var f in src.Fields){var n=new FieldDefinition(f.Name,f.Attributes,dst.ImportReference(f.FieldType));t.Fields.Add(n);fs.Add(f.FullName,n);}
  foreach(var m in src.Methods){var n=new MethodDefinition(m.Name,m.Attributes,dst.ImportReference(m.ReturnType));foreach(var p in m.Parameters)n.Parameters.Add(new ParameterDefinition(p.Name,p.Attributes,dst.ImportReference(p.ParameterType)));t.Methods.Add(n);ms.Add(m.FullName,n);}
  foreach(var m in src.Methods){var n=ms[m.FullName];n.Body.InitLocals=m.Body.InitLocals;n.Body.MaxStackSize=m.Body.MaxStackSize;foreach(var v in m.Body.Variables)n.Body.Variables.Add(new VariableDefinition(dst.ImportReference(v.VariableType)));var map=new Dictionary<Instruction,Instruction>();foreach(var i in m.Body.Instructions){var j=Instruction.Create(OpCodes.Nop);j.OpCode=i.OpCode;map.Add(i,j);n.Body.Instructions.Add(j);}foreach(var i in m.Body.Instructions){map[i].Operand=i.Operand switch{null=>null,Instruction x=>map[x],Instruction[] xs=>xs.Select(x=>map[x]).ToArray(),VariableDefinition v=>n.Body.Variables[v.Index],ParameterDefinition p=>n.Parameters[p.Index],FieldReference f when fs.ContainsKey(f.FullName)=>fs[f.FullName],MethodReference r when ms.ContainsKey(r.FullName)=>ms[r.FullName],FieldReference f=>dst.ImportReference(f),MethodReference r=>dst.ImportReference(r),TypeReference r=>dst.ImportReference(r),_=>i.Operand};}Check(m.Body.ExceptionHandlers.Count==0,"Unexpected EH in helper");}
  return t;
 }
 static string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
 static void Main(string[] args){
  if(args[0]=="extract"){using var a=AssemblyDefinition.ReadAssembly(args[1]);using var f=AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("TW03Extracted",new Version(1,0)),"TW03Extracted",ModuleKind.Dll);CopyType(a.MainModule.GetType("WrathCombo.AutoRotation.TW_LBProtection"),f.MainModule);f.Write(args[2]);return;}
  Check(Hash(args[0])=="35eda56266c3a8d35ce87bd94c017b28e6be176652f2076fe6fe53075e8be04d","Unexpected base DLL hash");
  using var a2=AssemblyDefinition.ReadAssembly(args[0]);using var h=AssemblyDefinition.ReadAssembly(args[1]);var mod=a2.MainModule;var guard=CopyType(h.MainModule.GetType("WrathCombo.AutoRotation.TW_LBProtection"),mod);var observe=guard.Methods.Single(x=>x.Name=="Observe");var hold=guard.Methods.Single(x=>x.Name=="Hold");
  var aw=mod.GetType("WrathCombo.Data.ActionWatching").Methods.Single(x=>x.Name=="ReceiveActionEffectDetour");var run=mod.GetType("WrathCombo.AutoRotation.AutoRotationController").Methods.Single(x=>x.Name=="Run");
  var effectStart=aw.Body.Instructions.Single(i=>i.Offset==0x451);Check(effectStart.OpCode==OpCodes.Ldloc_1 && effectStart.Next.Operand is MethodReference em && em.Name=="set_LastAction","Effect anchor mismatch");
  var seq=(FieldReference)aw.Body.Instructions.Single(i=>i.Offset==0x526).Operand;
  var ai=aw.Body.GetILProcessor();
  Check(!aw.Body.Instructions.Any(i=>i.Operand==effectStart),"Unexpected jump to original effect anchor");
  var getLog=(MethodReference)aw.Body.Instructions.Single(i=>i.Offset==0x553).Operand;
  var log=mod.GetMemberReferences().OfType<MethodReference>().Single(x=>x.DeclaringType.FullName=="Dalamud.Plugin.Services.IPluginLog" && x.Name=="Information" && x.Parameters.Count==2 && x.Parameters[0].ParameterType.FullName=="System.String" && x.Parameters[1].ParameterType.FullName=="System.Object[]");
  var duration=guard.Methods.Single(x=>x.Name=="DurationMs");
  foreach(var i in new[]{Instruction.Create(OpCodes.Ldloc_1),Instruction.Create(OpCodes.Ldloc_2),Instruction.Create(OpCodes.Ldloc_3),Instruction.Create(OpCodes.Ldloc,aw.Body.Variables[4]),Instruction.Create(OpCodes.Ldarg_3),Instruction.Create(OpCodes.Ldfld,seq),Instruction.Create(OpCodes.Call,observe),Instruction.Create(OpCodes.Brfalse,effectStart),Instruction.Create(OpCodes.Call,getLog),Instruction.Create(OpCodes.Ldstr,"[TW03_LB] PvE LB confirmed | ActionId={ActionId} | ReferenceHoldMs={HoldMs}"),Instruction.Create(OpCodes.Ldc_I4_2),Instruction.Create(OpCodes.Newarr,mod.TypeSystem.Object),Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Ldloc_1),Instruction.Create(OpCodes.Box,mod.TypeSystem.UInt32),Instruction.Create(OpCodes.Stelem_Ref),Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Ldloc_1),Instruction.Create(OpCodes.Call,duration),Instruction.Create(OpCodes.Box,mod.TypeSystem.Int32),Instruction.Create(OpCodes.Stelem_Ref),Instruction.Create(OpCodes.Callvirt,log)})ai.InsertBefore(effectStart,i);
  var gate=run.Body.Instructions.Single(i=>i.Offset==0x29);var br=run.Body.Instructions.Single(i=>i.Offset==0x26);Check(br.Operand==gate&&br.OpCode==OpCodes.Brfalse_S,"Run anchor mismatch");
  MethodReference RefAt(int n)=>(MethodReference)run.Body.Instructions.Single(i=>i.Offset==n).Operand;
  var getPlayer=RefAt(0x1d5);var getCast=RefAt(0x1e1);var getAM=RefAt(0x290);var lockField=(FieldReference)run.Body.Instructions.Single(i=>i.Offset==0x295).Operand;
  var getId=(MethodReference)aw.Body.Instructions.Single(i=>i.Offset==0x36).Operand;
  var tick=(MethodReference)aw.Body.Instructions.Single(i=>i.Offset==0x2b).Operand;
  var pl=new VariableDefinition(getPlayer.ReturnType);var am=new VariableDefinition(getAM.ReturnType);run.Body.Variables.Add(pl);run.Body.Variables.Add(am);
  var ri=run.Body.GetILProcessor();var pvalid=Instruction.Create(OpCodes.Call,getAM);var avalid=Instruction.Create(OpCodes.Ldloc,pl);
  var prefix=new[]{Instruction.Create(OpCodes.Call,getPlayer),Instruction.Create(OpCodes.Stloc,pl),Instruction.Create(OpCodes.Ldloc,pl),Instruction.Create(OpCodes.Brtrue,pvalid),Instruction.Create(OpCodes.Ret),pvalid,Instruction.Create(OpCodes.Stloc,am),Instruction.Create(OpCodes.Ldloc,am),Instruction.Create(OpCodes.Brtrue,avalid),Instruction.Create(OpCodes.Ret),avalid,Instruction.Create(OpCodes.Callvirt,getCast),Instruction.Create(OpCodes.Ldloc,am),Instruction.Create(OpCodes.Ldfld,lockField),Instruction.Create(OpCodes.Call,tick),Instruction.Create(OpCodes.Ldloc,pl),Instruction.Create(OpCodes.Callvirt,getId),Instruction.Create(OpCodes.Call,hold),Instruction.Create(OpCodes.Brfalse,gate),Instruction.Create(OpCodes.Ret)};
  foreach(var i in prefix)ri.InsertBefore(gate,i);br.Operand=prefix[0];
  aw.Body.MaxStackSize=Math.Max(aw.Body.MaxStackSize,8);run.Body.MaxStackSize=Math.Max(run.Body.MaxStackSize,8);
  a2.Write(args[2]);Console.WriteLine("Base SHA256: "+Hash(args[0]));Console.WriteLine("Patched SHA256: "+Hash(args[2]));Console.WriteLine("Patched Run and local ReceiveActionEffectDetour; added managed LB helper type (3 methods, 5 fields).");
 }
}
