"""Import only the user-selected exact BMR v0.4.19m notice package."""
import base64,hashlib,io,json,pathlib,zipfile
r=pathlib.Path.cwd();incoming=r/"incoming/bmr-7390"
parts=sorted(incoming.glob("part*"));assert len(parts)==12
data=base64.b64decode(b"".join(p.read_bytes() for p in parts),validate=True)
h=hashlib.sha256(data).hexdigest()
assert h=="be772cfc2e0895007097649385a890078fc694b6ef002af59af9f2db25675b2f"
assert len(data)==6185082
with zipfile.ZipFile(io.BytesIO(data)) as z:
    assert z.testzip() is None and len(z.namelist())==16 and len(set(z.namelist()))==16
    m=json.loads(z.read("BossModReborn.json").decode("utf-8-sig"))
    assert m["InternalName"]=="BossModReborn" and m["AssemblyVersion"]=="7.3.9.0" and m["DalamudApiLevel"]==13
    assert hashlib.sha256(z.read("BossModReborn.dll")).hexdigest()=="ca75cd3eb9d4aa702ed28abc6a0390405a6d6af264bc772a8879dfcaece52f22"
    for n in ["LICENSE-BossModReborn.txt","LICENSE-PInvoke-0.7.124.txt","LICENSE-SharpDX-4.2.0.txt","LICENSE-Validation-2.4.15.txt","THIRD-PARTY-NOTICES.txt"]:assert z.read(n)
path=pathlib.Path("packages/BossModReborn/7.3.9.0")/h/"latest.zip"
path.parent.mkdir(parents=True,exist_ok=True)
if path.exists():assert path.read_bytes()==data
else:path.write_bytes(data)
url="https://raw.githubusercontent.com/WaQueYu/WaQue-API13/main/"+path.as_posix()
index=json.loads((r/"repo.json").read_text())
assert index==[], "Existing public index changed; do not overwrite."
row={k:v for k,v in m.items() if k in ("Name","InternalName","AssemblyVersion","DalamudApiLevel","Author","Description","Punchline","ApplicableVersion","Changelog","LoadRequiredState","LoadSync","CanUnloadAsync","LoadPriority","ImageUrls","IconUrl","AcceptsFeedback","Tags","CategoryTags")}
row.update({"RepoUrl":"https://github.com/WaQueYu/WaQue-API13","DownloadLinkInstall":url,"DownloadLinkUpdate":url,"DownloadLinkTesting":url,"IsHide":False,"IsTestingExclusive":False})
row["Changelog"]="v0.4.19m（7.3.9.0）：原候選 DLL 不變，附第三方授權文件；依使用者指示先上架，再進行遊戲實機驗收。"
(r/"repo.json").write_text(json.dumps([row],ensure_ascii=False,indent=2)+"\n")
readme=(r/"README.md").read_text()
old="目前索引為空，尚未正式上架插件。"
assert old in readme
(r/"README.md").write_text(readme.replace(old,"目前已收錄 BossModReborn v0.4.19m（7.3.9.0），依使用者指示先提供安裝，遊戲實機相容性待驗收。其他插件尚未公開。"))
for p in parts:p.unlink()
print("BMR exact ZIP and public index prepared",h,url)
