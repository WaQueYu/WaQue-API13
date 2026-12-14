"""Publish only the pinned user-selected AnoMech v0.72 archive."""
import hashlib, io, json, pathlib, zipfile
root = pathlib.Path.cwd()
incoming = root / "incoming/anomech-v072.zip"
sha = lambda b: hashlib.sha256(b).hexdigest()
raw = incoming.read_bytes()
assert sha(raw) == "e895d8577768309bbea89653af116632fd22f8f1c752775e63d46554720ecbb5"
with zipfile.ZipFile(io.BytesIO(raw)) as z:
    assert sorted(z.namelist()) == ["latest.zip", "publication-evidence.json", "source.zip"]
    assert z.testzip() is None
    install, source, report = (z.read(n) for n in ["latest.zip", "source.zip", "publication-evidence.json"])
assert sha(install) == "fb30dd56fc0bf7466a20b7543cfa4c5f411028207b174e594e4ea5738a56ba79"
assert sha(source) == "3d26839b18122d0e173ce6e11504f2783327883704f5b65610ef1959cbd7b7be"
with zipfile.ZipFile(io.BytesIO(install)) as z:
    assert len(z.namelist()) == len(set(z.namelist())) == 12 and z.testzip() is None
    assert sha(z.read("AnoMech.dll")) == "62d99390afcfd322f5594cd786d274fb60a9989cd8e196f02ce3c67a834cf66c"
    m = json.loads(z.read("AnoMech.json").decode("utf-8-sig"))
    assert (m["InternalName"], m["AssemblyVersion"], m["DalamudApiLevel"]) == ("AnoMech", "0.5.2.73", 13)
    for n in ["LICENSE-AnoMech.txt", "LICENSE-NAudio.txt", "LICENSE-NVorbis.txt", "THIRD-PARTY-NOTICES.txt"]:
        assert z.read(n)
with zipfile.ZipFile(io.BytesIO(source)) as z:
    assert z.testzip() is None
    assert sha(z.read("Source/LICENSE.md")) == "8486a10c4393cee1c25392769ddd3b2d6c242d6ec7928e1414efff7dfb2f07ef"
    assert b"0.5.2.73" in z.read("Source/AnoMech/AnoMech.csproj")
    assert z.read("Build/V072_OFFLINE_BUILD_CONFIGURATION.txt")
folder = root / "packages/AnoMech/0.5.2.73"
folder.mkdir(parents=True, exist_ok=True)
for name, data in [("latest.zip", install), ("source.zip", source), ("publication-evidence.json", report)]:
    p = folder / name
    if p.exists(): assert p.read_bytes() == data
    else: p.write_bytes(data)
url = "https://raw.githubusercontent.com/WaQueYu/WaQue-API13/main/packages/AnoMech/0.5.2.73/"
row = {k:v for k,v in m.items() if k in ("Name","InternalName","AssemblyVersion","DalamudApiLevel","Author","Description","Punchline","ApplicableVersion","Changelog","LoadRequiredState","LoadSync","CanUnloadAsync","LoadPriority","IconUrl","Tags","CategoryTags")}
row.update({"RepoUrl":"https://github.com/WaQueYu/WaQue-API13/tree/main/packages/AnoMech/0.5.2.73", "DownloadLinkInstall":url+"latest.zip","DownloadLinkUpdate":url+"latest.zip","DownloadLinkTesting":url+"latest.zip","IsHide":False,"IsTestingExclusive":False,"AcceptsFeedback":False})
row["Changelog"] += "｜原始 DLL 不變；附 AGPL 對應原始碼與依賴授權。遊戲內驗收待完成。"
index_path = root / "repo.json"
rows = json.loads(index_path.read_text(encoding="utf-8"))
existing = [x for x in rows if x["InternalName"] == "AnoMech"]
assert not existing or existing == [row], "Unexpected AnoMech entry; no replacement or downgrade."
if not existing: rows.append(row)
index_path.write_text(json.dumps(rows, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
readme = root / "README.md"
old = readme.read_text(encoding="utf-8")
note = "\n\nAnoMech v0.72（0.5.2.73 / API13）：[安裝成品與 AGPL 對應原始碼](https://github.com/WaQueYu/WaQue-API13/tree/main/packages/AnoMech/0.5.2.73)，實機驗收待完成。"
if note not in old: readme.write_text(old.rstrip()+note+"\n", encoding="utf-8")
incoming.unlink()
print("Exact selected AnoMech package and corresponding source prepared.")
