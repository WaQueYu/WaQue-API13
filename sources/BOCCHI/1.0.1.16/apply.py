#!/usr/bin/env python3
"""Apply the reviewed BOCCHI source changes to the exact clean CY checkout."""
import hashlib, json, pathlib, subprocess, sys
if len(sys.argv) != 2:
    raise SystemExit("usage: python apply.py <clean CY BOCCHI checkout>")
root=pathlib.Path(sys.argv[1]).resolve()
bundle=json.loads(pathlib.Path(__file__).with_name("source-overlay.json").read_text(encoding="utf-8"))
def git(*args):
    return subprocess.check_output(["git","-C",str(root),*args])
def blob(data):
    return hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()
if git("rev-parse","HEAD").decode().strip()!=bundle["ref"]:
    raise SystemExit("Wrong CY source commit")
if git("status","--porcelain","--untracked-files=no").strip():
    raise SystemExit("Tracked working tree must be clean")
sub=git("ls-tree","HEAD","Ocelot").decode().split()
if len(sub)<3 or sub[0]!="160000" or sub[2]!=bundle["ocelot"]:
    raise SystemExit("Unexpected Ocelot pin")
if not (root/"Ocelot"/".git").exists():
    raise SystemExit("Ocelot submodule is not initialized")
if git("-C","Ocelot","rev-parse","HEAD").decode().strip()!=bundle["ocelot"]:
    raise SystemExit("Wrong checked-out Ocelot commit")
if git("-C","Ocelot","status","--porcelain").strip():
    raise SystemExit("Ocelot working tree must be clean")
for e in bundle["sourceFiles"]:
    p=root/e["path"]
    if e["path"].startswith("Ocelot/"):
        original=git("-C","Ocelot","show","HEAD:"+e["path"][len("Ocelot/"):])
    else:
        original=git("show","HEAD:"+e["path"])
    if blob(original)!=e["originalBlob"] or p.read_bytes()!=original:
        raise SystemExit("Source mismatch (use clean LF checkout): "+e["path"])
for e in bundle["sourceFiles"]:
    (root/e["path"]).write_bytes(e["modifiedSource"].encode("utf-8"))
print("Applied reviewed BOCCHI source changes; not a build or game validation.")

for name in ("IslandMove.cs", "RouteProbe.cs", "RouteGeometry.cs", "RouteTrace.cs", "RetargetGate.cs", "RouteMetrics.cs", "SouthHornRoute.cs"):
    target = root / "BOCCHI/Modules/Automator" / name
    with target.open("xb") as output:
        output.write(pathlib.Path(__file__).with_name(name).read_bytes())
