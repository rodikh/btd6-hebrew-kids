// usage: metainspect <dll> refs            -> assembly refs + type refs (grouped by scope)
//        metainspect <dll> type <FullName> -> members of a type defined in the dll
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using var fs = File.OpenRead(args[0]);
using var pe = new PEReader(fs);
var md = pe.GetMetadataReader();
string S(StringHandle h) => md.GetString(h);
if (args[1] == "refs") {
  foreach (var h in md.AssemblyReferences) Console.WriteLine("asmref " + S(md.GetAssemblyReference(h).Name));
  foreach (var h in md.TypeReferences) { var t = md.GetTypeReference(h);
    string scope = t.ResolutionScope.Kind == HandleKind.AssemblyReference ? S(md.GetAssemblyReference((AssemblyReferenceHandle)t.ResolutionScope).Name) : t.ResolutionScope.Kind.ToString();
    if (args.Length < 3 || scope.Contains(args[2])) Console.WriteLine($"typeref [{scope}] {S(t.Namespace)}.{S(t.Name)}"); }
  if (args.Length >= 3) foreach (var h in md.MemberReferences) { var m = md.GetMemberReference(h);
    if (m.Parent.Kind == HandleKind.TypeReference) { var t = md.GetTypeReference((TypeReferenceHandle)m.Parent);
      string scope = t.ResolutionScope.Kind == HandleKind.AssemblyReference ? S(md.GetAssemblyReference((AssemblyReferenceHandle)t.ResolutionScope).Name) : "";
      if (scope.Contains(args[2])) Console.WriteLine($"memberref {S(t.Name)}::{S(m.Name)} ({m.GetKind()})"); } }
} else if (args[1] == "sigs") {
  // print property signature type kind (0x11 valuetype / 0x12 class) + type name for props whose type is a typeref
  foreach (var h in md.TypeDefinitions) { var t = md.GetTypeDefinition(h);
    foreach (var p in t.GetProperties()) { var pd = md.GetPropertyDefinition(p); var br = md.GetBlobReader(pd.Signature);
      br.ReadByte(); br.ReadCompressedInteger(); var kind = br.ReadByte();
      if (kind == 0x11 || kind == 0x12) { var th = br.ReadTypeHandle();
        if (th.Kind == HandleKind.TypeReference) { var tr = md.GetTypeReference((TypeReferenceHandle)th); var nm = S(tr.Name);
          if (args.Length < 3 || nm.Contains(args[2])) Console.WriteLine($"{S(t.Name)}.{S(pd.Name)} : {(kind==0x11?"VALUETYPE":"CLASS")} {S(tr.Namespace)}.{nm}"); } } } }
} else if (args[1] == "type") {
  foreach (var h in md.TypeDefinitions) { var t = md.GetTypeDefinition(h);
    if ($"{S(t.Namespace)}.{S(t.Name)}" != args[2]) continue;
    var bt = t.BaseType; string bn = bt.IsNil ? "" : bt.Kind == HandleKind.TypeReference ? S(md.GetTypeReference((TypeReferenceHandle)bt).Name) : bt.Kind == HandleKind.TypeDefinition ? S(md.GetTypeDefinition((TypeDefinitionHandle)bt).Name) : "spec";
    Console.WriteLine($"type {args[2]} : {bn}  attrs={t.Attributes}");
    foreach (var f in t.GetFields()) Console.WriteLine("  field " + S(md.GetFieldDefinition(f).Name));
    foreach (var p in t.GetProperties()) { var pd = md.GetPropertyDefinition(p); var acc = pd.GetAccessors();
      Console.WriteLine($"  prop {S(pd.Name)} get={!acc.Getter.IsNil} set={!acc.Setter.IsNil}"); }
    foreach (var m in t.GetMethods()) { var mdf = md.GetMethodDefinition(m); var n = S(mdf.Name); if (n.StartsWith("get_")||n.StartsWith("set_")) continue;
      Console.WriteLine($"  method {n} params={mdf.GetParameters().Count} {mdf.Attributes}"); }
  }
}
