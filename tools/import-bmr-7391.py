"""Install only the versioned and verified BMR package, preserving every other plugin."""
import base64,hashlib,io,json,pathlib,zipfile
r=pathlib.Path.cwd(); incoming=r/'incoming/bmr-7391'
sha=lambda b:hashlib.sha256(b).hexdigest()
meta=json.loads((incoming/'manifest.json').read_text(encoding='utf8'))
assert meta['version']=='7.3.9.1' and meta['revision']=='v0.4.19n' and meta['run']=='49244947867' and meta['commit']=='929aca97211d4a4d6169529ec151b3d01a205b9e'
parts=[]
for i,p in enumerate(meta['parts']):
    assert p['name']==f'part{i:03d}.b64'
    chunk=(incoming/p['name']).read_bytes()
    assert len(chunk)==p['size'] and sha(chunk)==p['sha256']
    parts.append(chunk)
data=base64.b64decode(b''.join(parts),validate=True)
assert len(data)==meta['archive_bytes'] and sha(data)==meta['archive_sha256']
with zipfile.ZipFile(io.BytesIO(data)) as z:
    assert z.testzip() is None and len(z.namelist())==len(set(z.namelist()))
    assert {n:sha(z.read(n)) for n in z.namelist()}==meta['files']
    m=json.loads(z.read('BossModReborn.json').decode('utf-8-sig'))
    assert m['InternalName']=='BossModReborn' and m['AssemblyVersion']=='7.3.9.1' and m['DalamudApiLevel']==13
    assert sha(z.read('BossModReborn.dll'))==meta['dll_sha256']
    for n in ('LICENSE-BossModReborn.txt','LICENSE-PInvoke-0.7.124.txt','LICENSE-SharpDX-4.2.0.txt','LICENSE-Validation-2.4.15.txt','THIRD-PARTY-NOTICES.txt'): assert z.read(n)
index_path=r/'repo.json'; index=json.loads(index_path.read_text(encoding='utf8'))
matches=[i for i,x in enumerate(index) if x['InternalName']=='BossModReborn'];assert len(matches)==1
i=matches[0];old=index[i].copy();assert old['AssemblyVersion']=='7.3.9.0'
prev=r/'packages/BossModReborn/7.3.9.0/be772cfc2e0895007097649385a890078fc694b6ef002af59af9f2db25675b2f/latest.zip'
assert sha(prev.read_bytes())=='be772cfc2e0895007097649385a890078fc694b6ef002af59af9f2db25675b2f'
assert old['DownloadLinkUpdate'].endswith(prev.relative_to(r).as_posix())
path=r/'packages/BossModReborn/7.3.9.1'/meta['archive_sha256']/'latest.zip'
path.parent.mkdir(parents=True,exist_ok=True)
if path.exists():assert path.read_bytes()==data
else:path.write_bytes(data)
(path.parent/'publication-manifest.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
url='https://raw.githubusercontent.com/WaQueYu/WaQue-API13/main/'+path.relative_to(r).as_posix()
index[i]={**old,'AssemblyVersion':m['AssemblyVersion'],'Description':m['Description'],'Punchline':m['Punchline'],'Changelog':m['Changelog'],'DownloadLinkInstall':url,'DownloadLinkUpdate':url,'DownloadLinkTesting':url}
unchanged=json.loads(index_path.read_text(encoding='utf8'))
assert all(x==y for j,(x,y) in enumerate(zip(index,unchanged)) if j!=i)
index_path.write_text(json.dumps(index,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
readme=r/'README.md'
readme.write_text(readme.read_text(encoding='utf8').replace('BossModReborn v0.4.19m（7.3.9.0）','BossModReborn v0.4.19n（7.3.9.1）'),encoding='utf8')
for p in meta['parts']:(incoming/p['name']).unlink()
(incoming/'manifest.json').unlink()
print('Prepared BMR 7.3.9.1:',url,'; retained previous package; all other plugin rows unchanged')
