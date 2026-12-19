# BOCCHI 新月島助手 1.0.1.10

2026-12-20 台服 API13 導航候選版，待實機驗收。保留原作者 Faye 及上游授權。1.0.1.10 新月島南部。基地待機移至回城面向水晶右側，外部停航讓出控制，避免重走相同卡點。調整 FT8 路線、傳送成本、CE 進圈與上坐騎時機。

[上游完整來源](https://github.com/cycleapple/BOCCHI/tree/4b6f54d3d89c78bd672dd5554c4f3b7bede70c23) 與 [Ocelot](https://github.com/OhKannaDuh/Ocelot/tree/07297de9533c41e98c0b56a91af28335726b0bba) 搭配本目錄所有變更構成本版來源。source-overlay.json 內的 modifiedSource 是每個變更檔的全文。使用 Git、Python 3.12、.NET SDK 9.0.321、Dalamud API13 開發組件，在此目錄執行以下指令。DALAMUD_HOME 指向 API13 組件目錄。

```bash
git -c core.autocrlf=false clone --no-checkout https://github.com/cycleapple/BOCCHI.git src
git -C src -c core.autocrlf=false checkout --detach 4b6f54d3d89c78bd672dd5554c4f3b7bede70c23
git -C src -c core.autocrlf=false submodule update --init Ocelot
python apply.py src
python qualify-lock.py src
cd src
dotnet restore BOCCHI/BOCCHI.csproj --locked-mode --force --no-http-cache --source https://api.nuget.org/v3/index.json -p:Platform=x64 -p:PlatformTarget=x64 -p:EnableWindowsTargeting=true "-p:DalamudLibPath=$DALAMUD_HOME" --verbosity minimal
dotnet build BOCCHI/BOCCHI.csproj -p:Version=1.0.1.10 -p:AssemblyVersion=1.0.1.10 --no-restore -c Release -p:PlatformTarget=x64 -p:Platform=x64 -p:EnableWindowsTargeting=true "-p:DalamudLibPath=$DALAMUD_HOME" --nologo
```

成品使用 BOCCHI/bin/x64/Release，排除 PDB 和巢狀 ZIP，附帶 AGPL 與 Ocelot MIT 授權。插件清單使用組件版本 1.0.1.10、本頁連結及上述候選說明，公開更新說明見 repo.json。


基地以回城落點面向水晶界定右側。待實機確認畫面方向、FT8 緩彎、手動接管與 CE 進圈。
