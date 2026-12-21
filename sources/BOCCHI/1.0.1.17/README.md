# BOCCHI 新月島助手 1.0.1.17

2026-12-21 台服 API13 導航候選版，待實機驗收。保留原作者 Faye 及上游授權。1.0.1.17 修正返城待機時導航在目標附近停下，導致全自動關閉的問題。保留原待機點、乙太石互動距離及接管保護。

[上游完整來源](https://github.com/cycleapple/BOCCHI/tree/4b6f54d3d89c78bd672dd5554c4f3b7bede70c23) 與 [Ocelot](https://github.com/OhKannaDuh/Ocelot/tree/07297de9533c41e98c0b56a91af28335726b0bba) 搭配本目錄所有變更構成本版來源。source-overlay.json 內的 modifiedSource 是每個變更檔的全文。使用 Git、Python 3.12、.NET SDK 9.0.321、Dalamud API13 開發組件，在此目錄執行以下指令。DALAMUD_HOME 指向 API13 組件目錄。

```bash
git -c core.autocrlf=false clone --no-checkout https://github.com/cycleapple/BOCCHI.git src
git -C src -c core.autocrlf=false checkout --detach 4b6f54d3d89c78bd672dd5554c4f3b7bede70c23
git -C src -c core.autocrlf=false submodule update --init Ocelot
python apply.py src
python qualify-lock.py src
cd src
dotnet restore BOCCHI/BOCCHI.csproj --locked-mode --force --no-http-cache --source https://api.nuget.org/v3/index.json -p:Platform=x64 -p:PlatformTarget=x64 -p:EnableWindowsTargeting=true "-p:DalamudLibPath=$DALAMUD_HOME" --verbosity minimal
dotnet build BOCCHI/BOCCHI.csproj -p:Version=1.0.1.17 -p:AssemblyVersion=1.0.1.17 --no-restore -c Release -p:PlatformTarget=x64 -p:Platform=x64 -p:EnableWindowsTargeting=true "-p:DalamudLibPath=$DALAMUD_HOME" --nologo
```

成品使用 BOCCHI/bin/x64/Release，排除 PDB 和巢狀 ZIP，附帶 AGPL 與 Ocelot MIT 授權。插件清單使用組件版本 1.0.1.17、本頁連結及上述候選說明，公開更新說明見 repo.json。


自訂移動鍵沿用遊戲設定，設定無法讀取時沿用 WASDQE。手把左搖桿採 30 單位門檻。外部停航或控制權不明時停止重試，無法從路點辨識完全相同的外部路線。基地右側待機點距水晶約 3.19 碼，抵達時須距水晶 3.8 碼內且距待機點不超過 0.95 碼。若基地待機導航已在指定點附近停止，且同層、同側、距離不超過 2.5 碼，原地等下一場，不重送移位，不認定已可互動。保留 FT5／CE38 與 FT8 路線。手把、實際地形、傳送與多插件接管待實機確認。

source-overlay.json 的 version、compiled、published 與舊驗證欄位描述最初套用的基準。此版以 candidateVersion、上述建置參數及實際組件版本為準。

只有服務中斷、基地未到位、任務中斷或無可用路線等異常停止時，才在文件/BOCCHI/Diagnostics 保存最近 600 行，輪替最近五份帶有自動診斷標記的檔案。手動匯出及舊版文件根目錄紀錄不清理。
