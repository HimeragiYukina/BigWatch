[English](README.md) · [简体中文](README.zh-Hans.md) · **繁體中文**

# Big Watch

[安裝](#安裝) · [操作](#抬腕就能看的五個頁面) · [外觀](#打造自己的手錶) · [紀錄](#運動紀錄儲存在本機) · [建置](#從原始碼建置)

![Big Watch 運動手錶與遊戲中的錶面特寫](docs/images/zh-Hant/00-Big-Watch.png)

一路走來，已經走了幾步？在《Big Walk》裡按住 **G** 抬起左手腕，捲動滑鼠滾輪，錶冠就會跟著轉。你可以看看這趟路爬升了多少，也能翻回昨天的運動紀錄。放開按鍵，手臂就會自然垂下。

## 安裝

**[前往 Nexus Mods 下載 Big Watch 0.4.11](https://www.nexusmods.com/bigwalk/mods/65?tab=files)** · Windows x64 · BepInEx 6 IL2CPP · 僅在本機執行

已在 Windows x64、《Big Walk》1.6.0 及 [BepInExPack IL2CPP](https://thunderstore.io/c/big-walk/p/BepInEx/BepInExPack_IL2CPP/) 6.0.755 上測試。想戴錶的玩家自行安裝即可，隊友無須安裝。

1. 安裝適用於 Unity IL2CPP x64 的 BepInEx 6，啟動一次遊戲後離開。
2. 在 Nexus Mods 的 **Main files** 下方點選 **Manual download**（手動下載）。
3. 將 `BigWatch-0.4.11-win-x64.zip` 解壓縮到遊戲目錄或目前使用的模組設定檔目錄，合併同名的 `BepInEx` 資料夾。確認外掛位於 `BepInEx/plugins/BigWatch/BigWatch.dll`。
4. 重新啟動遊戲並進入房間，雙手空著時按住 **G**。第一次抬腕會播放最長一秒的開機動畫。
5. 放開 **G**，按 **F8** 開啟「Big Watch 設定」，預覽變更後點選「套用」。

GitHub 的 **Download ZIP** 下載的是原始碼。如需自行製作安裝包，請參閱[從原始碼建置](#從原始碼建置)。

## 沿途紀錄

放下手腕後，手錶仍會記錄步數、距離、累計爬升及活動時間。抬腕看總覽，就知道離今天的目標還差多少。將滾輪向下捲一格，切到「本次健行」就能看到這趟路走了多遠、走得多快。

<p align="center">
  <a href="docs/images/zh-Hant/01-in-game-150.png"><img src="docs/images/zh-Hant/01-in-game-150.png" width="49%" alt="珊瑚色手錶，150% 完整遊戲畫面"></a>
  <a href="docs/images/zh-Hant/02-in-game-125.png"><img src="docs/images/zh-Hant/02-in-game-125.png" width="49%" alt="同一視角的白天實拍，手錶大小為 125%"></a>
</p>

## 抬腕就能看的五個頁面

![總覽、本次健行、熱量消耗、運動紀錄與長期成就，使用範例資料](docs/images/zh-Hant/03-watch-pages.png)

| 預設操作 | 功能 |
| --- | --- |
| 按住 **G** | 抬腕。也可以在「操作」中改成按一下切換。 |
| 滾輪向下 / 向上 | 下一頁 / 上一頁。放下手腕後會記住目前頁面。 |
| 在運動紀錄頁按滑鼠中鍵 | 捲動滾輪選日期，再按一次恢復翻頁。 |
| 抬腕時按 **1** 到 **5** | 依序切換外圈、中圈、左下、右下、內圈的顯示項目。 |
| **F8** 或 **Esc → Big Watch 設定** | 開啟設定和即時預覽。 |

總覽顯示今天的目標進度。「本次健行」記錄距離、步數、活動時間、速度和步頻。「熱量消耗」分別列出步行、跑步和爬升的佔比。最後兩頁可以回顧每日紀錄，查看從走滿 100 步到累計完成馬拉松距離的六項成就。

拿著物品、指向、揮手、打字或開啟選單時，抬腕會暫停。若手錶沒有出現，先放下手上的物品並關閉選單。介面會跟著遊戲切換繁體中文或簡體中文，其他語言則顯示英文。

## 打造自己的手錶

![午夜、珊瑚、薄荷、海洋、奶油白五款配色](docs/images/zh-Hant/05-watch-colours.png)

可以套用預設配色，也可以分別調整錶面、錶殼、錶帶、錶冠及三圈的顏色。拖曳預覽中的手錶就能旋轉查看。在「佩戴」中調整大小（60%–160%）、抬腕距離及傾角，按「套用」儲存。

想調出實拍圖中的效果，可以選擇「珊瑚」配色，在「佩戴」裡將抬腕距離設為 38 cm，傾角設為 0°。左圖為 150%（174 mm），右圖為 125%（145 mm），預設大小為 100%（116 mm）。毫米數代表遊戲內的錶殼寬度，不含錶冠。[比較錶殼大小](docs/images/zh-Hant/04-watch-sizes.png) · [查看配色介面](docs/images/zh-Hant/07-appearance.png)

想讓步數顯示在錶面中央？先按 **1** 讓外圈改用其他項目，再按 **5** 切換到步數。切換時會略過已使用的項目，秒數只有內圈可選。

## 運動紀錄儲存在本機

「本機累計」彙整你在各個房間的活動。自己當房主時，還會依存檔分開記錄。切換到「目前存檔」只會改變顯示範圍，兩份進度各自保留。加入別人的房間時只累計到本機。[查看紀錄頁面](docs/images/zh-Hant/12-records.png)

- 個人設定儲存在 `BepInEx/config/io.github.himeragiyukina.bigwatch.cfg`。
- 每日統計和成就日期儲存在 `BepInEx/config/BigWatch/history.json`。切換模組設定檔前，建議備份這個資料夾。
- 移除模組時，先離開遊戲，再移除 `BepInEx/plugins/BigWatch/`。留下設定和紀錄檔，之後重新安裝就能繼續累計。

計步會優先讀取腳部動作，必要時依步長估算，並以 **≈** 標示。熱量只反映遊戲角色的估計消耗。五頁拼圖及設定截圖使用範例資料。

## 從原始碼建置

使用 Windows、PowerShell 7 及含 .NET 6 目標套件的 .NET SDK。測試專案使用 .NET 9。先透過 BepInEx 啟動一次遊戲，產生 `interop` 目錄，再從存放庫根目錄執行下列命令。請將預留文字換成本機的 BepInEx 目錄。

```powershell
./build.ps1 -BepDir 'PATH_TO_BEPINEX'
dotnet run --project tests/Tests.csproj -c Release
```

安裝包會存放在 `dist/`，只包含 BigWatch 外掛及授權條款。遊戲組件與載入器會留在本機。

## 授權

[MIT](LICENSE) · HimeragiYukina。Big Watch 是非官方模組。《Big Walk》及截圖中的遊戲美術歸各自權利人所有。
