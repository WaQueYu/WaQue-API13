using System;using System.Linq;using System.Collections.Generic;using System.Security.Cryptography;using System.IO;using Mono.Cecil;using Mono.Cecil.Cil;
class P {
 static void C(bool ok,string s){if(!ok)throw new Exception(s);}
 static string H(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
 static void Main(string[] a){C(H(a[0])=="556351db782b3b1bb950b360fa8b1547e0828671e778a2feeb19e98baf648603","TW03 base mismatch");using var asm=AssemblyDefinition.ReadAssembly(a[0]);var mod=asm.MainModule;var m=mod.GetType("WrathCombo.AutoRotation.AutoRotationController").Methods.Single(x=>x.Name=="ProcessAutoActions");var il=m.Body.Instructions;var success=il.Single(i=>i.Offset==0x1d3);var loop=il.Single(i=>i.Offset==0x1d8);C(success.OpCode==OpCodes.Ldc_I4_0&&success.Next.OpCode==OpCodes.Stloc_S&&success.Next.Next.OpCode==OpCodes.Leave_S,"success anchor mismatch");C(il.Single(i=>i.Offset==0x1d1).Operand==loop,"DPS failure anchor mismatch");success.OpCode=OpCodes.Ldc_I4_1;
 foreach(var name in new[]{"AutomateHealing","AutomateTanking"}){var call=il.Single(i=>i.Operand is MethodReference r&&r.Name==name);var pop=call.Next;var branch=pop.Next;C(pop.OpCode==OpCodes.Pop&&branch.OpCode==OpCodes.Br_S&&branch.Operand==loop,"branch anchor mismatch "+name);pop.OpCode=OpCodes.Brfalse_S;pop.Operand=loop;branch.Operand=success;}
 // Normalize version metadata; same managed identity name, no dependency edits.
 var old=asm.Name.Version;asm.Name.Version=new Version(1,0,1,28);
 foreach(var attr in asm.CustomAttributes){if(attr.AttributeType.FullName is "System.Reflection.AssemblyFileVersionAttribute" or "System.Reflection.AssemblyInformationalVersionAttribute"){if(attr.ConstructorArguments.Count==1&&attr.ConstructorArguments[0].Value is string s&&s.StartsWith("1.0.1.25")){attr.ConstructorArguments[0]=new CustomAttributeArgument(mod.TypeSystem.String,"1.0.1.28"+s.Substring(8));}}}
 asm.Write(a[1]);Console.WriteLine($"AssemblyVersion {old} -> {asm.Name.Version}; SHA256 {H(a[1])}");}
}
