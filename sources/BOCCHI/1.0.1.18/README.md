# BOCCHI 新月島助手 1.0.1.18

AGPL-3.0-or-later。`source.zip` 是此版安裝檔的完整對應原始碼（含 Ocelot，MIT）。

- 基準：[cycleapple/BOCCHI](https://github.com/cycleapple/BOCCHI/tree/4b6f54d3d89c78bd672dd5554c4f3b7bede70c23)，原作者 [OhKannaDuh/BOCCHI](https://github.com/OhKannaDuh/BOCCHI)。
- 選場計分與戰鬥站位數值參考 OhKannaDuh/BOCCHI 5.1.0.3。
- 自動修理、魔法甕推估與輔助職業練等參考 [ffxiv-tc-port/BOCCHI](https://github.com/ffxiv-tc-port/BOCCHI/tree/cd4d27fdf3dbd32fc862ca6778dde95becb7667c)。

## 建置

.NET SDK 9.0.321，自備 Dalamud API13 組件並設定 `DALAMUD_HOME`：

```
dotnet build BOCCHI/BOCCHI/BOCCHI.csproj -c Release -p:Platform=x64 -p:PlatformTarget=x64 -p:EnableWindowsTargeting=true -p:RestoreLockedMode=true "-p:DalamudLibPath=$DALAMUD_HOME/"
```

成品在 `BOCCHI/BOCCHI/bin/x64/Release`。已通過離線測試，遊戲內待驗收，可回退至 1.0.1.17。
