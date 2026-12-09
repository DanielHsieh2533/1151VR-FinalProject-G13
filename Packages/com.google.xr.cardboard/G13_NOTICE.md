# G13 修改說明（斷電太空站 Escape）

這是 Google Cardboard XR Plugin for Unity **v1.36.0**
（https://github.com/googlevr/cardboard-xr-plugin ，Apache License 2.0，見 LICENSE.md）的內嵌副本。

為什麼內嵌、不用 git URL 安裝：官方的 git URL 安裝方式要求每台電腦都裝好 git 並加進 PATH，
組員只用 GitHub Desktop 的話很可能沒有，套件抓不到會讓整個專案編譯失敗。

和原版的差異（劉承勳，2026-12）：
- 刪除 `Runtime/iOS/`（64 MB 的 iOS 靜態函式庫）。本專案只打包 Android，**不能打包 iOS**
- 刪除 `Samples~/` 和 package.json 裡的 samples 設定
- 刪除 `.github/`、`.allstar/`
- 其他檔案未修改

要升級時：下載新版、照上面同樣刪掉 iOS 和範例，整個資料夾換掉即可。
