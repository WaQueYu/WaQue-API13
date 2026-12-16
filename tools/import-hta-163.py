import hashlib, json, pathlib, zipfile, io
r=pathlib.Path.cwd()
sha=lambda b:hashlib.sha256(b).hexdigest()
incoming=r/'incoming/hta-163.zip'
data=incoming.read_bytes()
assert len(data)==544192 and sha(data)=='5612e1778e82c292c800920be7eccadcac114c49536a945893e8c2168e8d60f3'
with zipfile.ZipFile(io.BytesIO(data)) as z:
    assert z.testzip() is None and len(z.namelist())==len(set(z.namelist()))==13
    m=json.loads(z.read('HuntTrainAssistant.json').decode('utf-8-sig'))
    assert (m['Name'],m['InternalName'],m['AssemblyVersion'],m['DalamudApiLevel'])==('HuntTrainAssistant','HuntTrainAssistant','1.0.2.163',13)
    assert sha(z.read('HuntTrainAssistant.dll'))=='f2042e63c8c5437c5e0dd7b9910a695aac0c14b28110e79c1c86abee256bb5c2'
index_path=r/'repo.json'; index=json.loads(index_path.read_text(encoding='utf-8-sig'))
ids=[i for i,x in enumerate(index) if x['InternalName']=='HuntTrainAssistant'];assert len(ids)==1
i=ids[0];old=index[i].copy();assert old['AssemblyVersion']=='1.0.2.162' and old['DalamudApiLevel']==13
prev=r/'packages/HuntTrainAssistant/1.0.2.162/latest.zip'
assert sha(prev.read_bytes())=='4ab20203b4b50bc846186076b927d36a74a6f6dbb1876b7caff8d637b334f464'
assert old['DownloadLinkUpdate'].endswith(prev.relative_to(r).as_posix())
path=r/'packages/HuntTrainAssistant/1.0.2.163/latest.zip'
if path.exists():assert path.read_bytes()==data
url='https://raw.githubusercontent.com/WaQueYu/WaQue-API13/main/'+path.relative_to(r).as_posix()
change='TW08 v1.0.2.163：主頁與設定頁重構。\n・修復地圖、聊天與其他設定、通知、觸發器折疊選單。\n・整合自動跟隨車頭及自動狩獵設定，移除手動 ID 表單與獨立 HUD。\n・主頁集中即時狀態、目的地、統計、單一開始／停止按鈕及精簡車頭管理。\n・保留原有設定相容性及 .162 核心功能；522 個既有非 UI 方法 IL 一致。\n・離線編譯 0 錯誤／0 警告，22 組 C# 程序通過；實機 UI 待驗收。\n・保留 .162 回退版本。'
index[i]={**old,'AssemblyVersion':'1.0.2.163','Changelog':change,'DownloadLinkInstall':url,'DownloadLinkUpdate':url,'DownloadLinkTesting':url}
original=json.loads(index_path.read_text(encoding='utf-8-sig'))
assert len(index)==len(original) and all(x==y for j,(x,y) in enumerate(zip(index,original)) if j!=i)
readme=r/'README.md'; lines=readme.read_text(encoding='utf-8').splitlines(keepends=True)
replacement='HuntTrainAssistant TW08（1.0.2.163 / API13）：主頁與設定頁重構候選，保留 .162 核心功能。離線驗證通過，遊戲實機驗收待完成；保留 1.0.2.162 供回退。上游再散布授權尚未確認。\n'
assert sum(line.startswith('HuntTrainAssistant TW08（') for line in lines)==1
path.parent.mkdir(parents=True,exist_ok=True)
if not path.exists():path.write_bytes(data)
index_path.write_text(json.dumps(index,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
readme.write_text(''.join(replacement if line.startswith('HuntTrainAssistant TW08（') else line for line in lines),encoding='utf-8')
incoming.unlink()
print('Prepared HTA 1.0.2.163:',url,'; retained previous package; other plugin rows unchanged')
