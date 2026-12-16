import hashlib, json, pathlib, zipfile, io
r=pathlib.Path.cwd()
sha=lambda b:hashlib.sha256(b).hexdigest()
incoming_dir=r/'incoming'
expected_sha='fe136f2294525d33c517143fece469a71bd66932109a73f0f1cff6d7597e3a4a'
candidates=[p for p in incoming_dir.glob('*.zip') if p.stat().st_size==816527 and sha(p.read_bytes())==expected_sha]
assert len(candidates)>=1, 'No uploaded .164 package with the approved SHA-256 was found'
incoming=next((p for p in candidates if p.name=='hta-164.zip'), candidates[0])
data=incoming.read_bytes()
assert len(data)==816527 and sha(data)==expected_sha
with zipfile.ZipFile(io.BytesIO(data)) as z:
    assert z.testzip() is None and len(z.namelist())==len(set(z.namelist()))==15
    names=set(z.namelist())
    assert {'HuntTrainAssistant.dll','HuntTrainAssistant.json','PluginUI/Assets/hta-banner.png','PluginUI/Assets/hta-emblem.png'} <= names
    m=json.loads(z.read('HuntTrainAssistant.json').decode('utf-8-sig'))
    assert (m['Name'],m['InternalName'],m['AssemblyVersion'],m['DalamudApiLevel'])==('HuntTrainAssistant','HuntTrainAssistant','1.0.2.164',13)
    assert sha(z.read('HuntTrainAssistant.dll'))=='ce89c1022824c8c471eccbf30537ee2a98c2f73da04f4418ebbc01571ce11b43'
index_path=r/'repo.json'; index=json.loads(index_path.read_text(encoding='utf-8-sig'))
ids=[i for i,x in enumerate(index) if x['InternalName']=='HuntTrainAssistant'];assert len(ids)==1
i=ids[0];old=index[i].copy();assert old['AssemblyVersion']=='1.0.2.163' and old['DalamudApiLevel']==13
prev=r/'packages/HuntTrainAssistant/1.0.2.163/latest.zip'
assert sha(prev.read_bytes())=='5612e1778e82c292c800920be7eccadcac114c49536a945893e8c2168e8d60f3'
assert old['DownloadLinkUpdate'].endswith(prev.relative_to(r).as_posix())
path=r/'packages/HuntTrainAssistant/1.0.2.164/latest.zip'
if path.exists():assert path.read_bytes()==data
url='https://raw.githubusercontent.com/WaQueYu/WaQue-API13/main/'+path.relative_to(r).as_posix()
change='TW08 v1.0.2.164：主頁與設定頁視覺重構候選。\n・採用深藍黑背景、金色邊框標題、主頁狀態卡、目的地與即時狀態分欄、三項統計卡及大型操作按鈕。\n・設定頁採頂部導覽、左側分類按鈕與右側設定面板。\n・加入城堡橫幅及鳳凰徽章素材；缺少資源時安全退回文字介面。\n・保留 .163 導航、分流、戰鬥、設定及相依性；524 個既有非 UI 方法 IL/欄位一致。\n・離線編譯 0 錯誤／0 警告；UI 互動 22/22、核心回歸 216/216、其他程序 20/20。實機畫面待驗收。\n・保留 .163 回退版本。'
index[i]={**old,'AssemblyVersion':'1.0.2.164','Changelog':change,'DownloadLinkInstall':url,'DownloadLinkUpdate':url,'DownloadLinkTesting':url}
original=json.loads(index_path.read_text(encoding='utf-8-sig'))
assert len(index)==len(original) and all(x==y for j,(x,y) in enumerate(zip(index,original)) if j!=i)
readme=r/'README.md'; lines=readme.read_text(encoding='utf-8').splitlines(keepends=True)
replacement='HuntTrainAssistant TW08（1.0.2.164 / API13）：主頁與設定頁視覺重構候選。離線驗證通過，遊戲實機驗收待完成；保留 1.0.2.163 供回退。\n'
assert sum(line.startswith('HuntTrainAssistant TW08（') for line in lines)==1
path.parent.mkdir(parents=True,exist_ok=True)
if not path.exists():path.write_bytes(data)
index_path.write_text(json.dumps(index,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
readme.write_text(''.join((replacement if line.startswith('HuntTrainAssistant TW08（') else line for line in lines)),encoding='utf-8')
for uploaded in candidates:
    uploaded.unlink()
print('Prepared HTA 1.0.2.164:',url,'; retained .163 rollback; other plugin rows unchanged')
