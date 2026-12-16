import hashlib, json, pathlib, zipfile, io
r=pathlib.Path.cwd()
sha=lambda b:hashlib.sha256(b).hexdigest()
incoming=r/'incoming/hta-162.zip'
data=incoming.read_bytes()
assert len(data)==542513 and sha(data)=='4ab20203b4b50bc846186076b927d36a74a6f6dbb1876b7caff8d637b334f464'
with zipfile.ZipFile(io.BytesIO(data)) as z:
    assert z.testzip() is None and len(z.namelist())==len(set(z.namelist()))==13
    m=json.loads(z.read('HuntTrainAssistant.json').decode('utf-8-sig'))
    assert (m['InternalName'],m['AssemblyVersion'],m['DalamudApiLevel'])==('HuntTrainAssistant','1.0.2.162',13)
    assert sha(z.read('HuntTrainAssistant.dll'))=='489e9fd5957cce2feef685015d9b47d235fe3854ec3ad8b6003f0a864c1a839b'
index_path=r/'repo.json'; index=json.loads(index_path.read_text(encoding='utf-8-sig'))
ids=[i for i,x in enumerate(index) if x['InternalName']=='HuntTrainAssistant'];assert len(ids)==1
i=ids[0];old=index[i].copy();assert old['AssemblyVersion']=='1.0.2.161' and old['DalamudApiLevel']==13
prev=r/'packages/HuntTrainAssistant/1.0.2.161/latest.zip'
assert sha(prev.read_bytes())=='144c26079d4d4224d02516940ccbf703a32de7888ca17128e246fb925876ad95'
assert old['DownloadLinkUpdate'].endswith(prev.relative_to(r).as_posix())
path=r/'packages/HuntTrainAssistant/1.0.2.162/latest.zip';path.parent.mkdir(parents=True,exist_ok=True)
if path.exists():assert path.read_bytes()==data
else:path.write_bytes(data)
url='https://raw.githubusercontent.com/WaQueYu/WaQue-API13/main/'+path.relative_to(r).as_posix()
change='TW08 v1.0.2.162：導航穩定性、分流語意及 UI 整合候選。\n・新增其他插件導航占用提醒，不強制接管。\n・改善導航停止誤判、空中意外進戰、停滯及反覆移動判斷。\n・支援明確的車長轉分流語句，保留分流雙重核對與手動接管。\n・改善 YesAlready 狀態判斷，保留 .161 地形修正及交戰保護。\n・合併主頁、HUD、設定頁美化；編譯 0 錯誤／0 警告，21 組離線程序通過，核心 212/212；實機待驗收。\n・保留 .161 回退版本。'
index[i]={**old,'AssemblyVersion':'1.0.2.162','Changelog':change,'DownloadLinkInstall':url,'DownloadLinkUpdate':url,'DownloadLinkTesting':url}
original=json.loads(index_path.read_text(encoding='utf-8-sig'))
assert len(index)==len(original) and all(x==y for j,(x,y) in enumerate(zip(index,original)) if j!=i)
index_path.write_text(json.dumps(index,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
readme=r/'README.md'; lines=readme.read_text(encoding='utf-8').splitlines(keepends=True)
replacement='HuntTrainAssistant TW08（1.0.2.162 / API13）：導航穩定性、分流語意及 UI 整合候選。離線驗證通過，遊戲實機驗收待完成；保留 1.0.2.161 供回退。上游再散布授權尚未確認。\n'
assert sum(line.startswith('HuntTrainAssistant TW08（') for line in lines)==1
readme.write_text(''.join(replacement if line.startswith('HuntTrainAssistant TW08（') else line for line in lines),encoding='utf-8')
incoming.unlink()
print('Prepared HTA 1.0.2.162:',url,'; retained previous package; other plugin rows unchanged')
