"""Qualify an isolated Ocelot lock graph from the pinned BOCCHI parent lock.
No upgrades, wildcard versions, hash substitutions, or repository writes.
"""
import hashlib, json, pathlib, sys

root=pathlib.Path(sys.argv[1])
parent_path=root/"BOCCHI/packages.lock.json"
child_path=root/"Ocelot/Ocelot/packages.lock.json"
def blob(data):
    return hashlib.sha1(b"blob "+str(len(data)).encode()+b"\0"+data).hexdigest()
assert blob(parent_path.read_bytes())=="9bcee90fb1594db6c7cd201d0b185e314d8017d9", "unexpected BOCCHI lock"
assert blob(child_path.read_bytes())=="1b52b9cdebe30b31a59b235b5bf5bef6f6f8ef00", "unexpected Ocelot lock"
parent=json.loads(parent_path.read_bytes())
child=json.loads(child_path.read_bytes())
target="net9.0-windows7.0"
assert set(child["dependencies"])=={target}
p=parent["dependencies"][target]
c=child["dependencies"][target]
for name, entry in c.items():
    assert name in p and entry["resolved"]==p[name]["resolved"] and entry["contentHash"]==p[name]["contentHash"], name
fixed={}
def include(name):
    if name in fixed:
        return
    source=p[name]
    assert source.get("contentHash") and source.get("resolved"), name
    entry=dict(c[name] if name in c else source)
    entry["type"]=c[name]["type"] if name in c else "Transitive"
    if "dependencies" in source:
        entry["dependencies"]=dict(source["dependencies"])
    fixed[name]=entry
    for dep in source.get("dependencies", {}):
        include(dep)
for name in c:
    include(name)
assert len(c)==10 and len(fixed)==81, (len(c),len(fixed))
child["dependencies"][target]=dict(sorted(fixed.items(),key=lambda pair:pair[0].casefold()))
child_path.write_text(json.dumps(child,indent=2)+"\n",encoding="utf-8",newline="\n")
print("Ocelot isolated lock graph 10 -> 81, all exact parent-pinned hashes/versions; qualification only.")
