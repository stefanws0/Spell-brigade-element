using Mono.Cecil; using System.Linq; using System.Collections.Generic;
var bad = new HashSet<string>();
foreach (var f in System.IO.Directory.GetFiles(args[0], "*.dll")) {
  ModuleDefinition m; try { m = ModuleDefinition.ReadModule(f); } catch { continue; }
  foreach (var t in m.GetTypes()) foreach (var md in t.Methods) {
    if (!md.HasBody) continue;
    try { if (md.Body.Instructions.Any(i => i.Operand is MethodReference r && r.Name == "GetPinnableReference" && r.DeclaringType.FullName.StartsWith("Il2CppSystem."))) bad.Add(md.DeclaringType.FullName + "::" + md.Name); } catch {}
  }
}
// transitive closure inside the interop
var calls = new Dictionary<string, HashSet<string>>();
foreach (var f in System.IO.Directory.GetFiles(args[0], "*.dll")) {
  ModuleDefinition m; try { m = ModuleDefinition.ReadModule(f); } catch { continue; }
  foreach (var t in m.GetTypes()) foreach (var md in t.Methods) { if (!md.HasBody) continue;
    var k = md.DeclaringType.FullName + "::" + md.Name;
    if (!calls.TryGetValue(k, out var set)) calls[k] = set = new HashSet<string>();
    try { foreach (var i in md.Body.Instructions) if (i.Operand is MethodReference r) set.Add(r.DeclaringType.FullName.Split('<')[0] + "::" + r.Name); } catch {} }
}
bool changed = true;
while (changed) { changed = false; foreach (var kv in calls) if (!bad.Contains(kv.Key) && kv.Value.Any(bad.Contains)) { bad.Add(kv.Key); changed = true; } }
var mine = ModuleDefinition.ReadModule(args[1]);
var used = new HashSet<string>();
foreach (var t in mine.GetTypes()) foreach (var md in t.Methods) if (md.HasBody) foreach (var i in md.Body.Instructions)
  if (i.Operand is MethodReference r) used.Add(r.DeclaringType.FullName.Split('<')[0] + "::" + r.Name);
System.Console.WriteLine("broken interop methods: " + bad.Count);
foreach (var u in used.Where(u => bad.Contains(u)).OrderBy(x => x)) System.Console.WriteLine("USED BROKEN: " + u);
