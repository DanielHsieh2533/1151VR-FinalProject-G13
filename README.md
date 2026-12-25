# 斷電太空站 Escape

第一人稱 VR 逃脫遊戲。用一般 Android 手機加上 Google Cardboard 就能玩，也可以直接在電腦上操作。

「Unity3D 虛擬實境應用」期末專題，第 13 組。

## 故事

2150 年，軌道研究站「曙光號」遭隕石擊中，全面斷電。你是剛甦醒的工程師，要在 AI 助手 ECHO 的提示下穿過三段走廊，抵達逃生艙。

## 怎麼過關

1. 在走廊裡找到發光的鑰匙卡，走過去就會撿起來。每次重新開始遊戲，位置都不同。
2. 帶著卡走到艙門前，門會自動打開，進入下一關。
3. 打開三道門就逃脫成功。

途中有兩種障礙：

- **落石**：地上先出現紅圈，接著石頭落下，看到紅圈就離開。
- **漏電地板**：通電時踩到會受傷，可以繞開或跳過去。

你有 3 顆心，每次受傷扣 1 顆，之後有 1 秒保護時間。心扣完會回到目前這一關的起點。

| 關卡 | 落石間隔 | 落石區 | 漏電地板 | ECHO 提示 |
|---|---|---|---|---|
| 第一關　教學 | 6 秒 | 1 區 | 2 塊，持續通電 | 有 |
| 第二關　進階 | 4 秒 | 2 區 | 5 塊，每 3 秒切換一次 | 有 |
| 第三關　挑戰 | 2.5 秒 | 2 區 | 8 塊，每 2 秒切換一次 | 無 |

## 操作方式

| 動作 | 鍵盤滑鼠 | PS4 手把 | Cardboard |
|---|---|---|---|
| 移動 | WASD／方向鍵 | 左搖桿／十字鍵 | 按住螢幕，往看的方向走 |
| 轉視角 | 滑鼠 | 右搖桿 | 轉頭 |
| 跳躍 | 空白鍵 | ✕ | 需搭配手把 |
| 奔跑 | 左 Shift | L1 | 需搭配手把 |

建議用 Cardboard 搭配 PS4 手把遊玩。VR 模式下：

- 右搖桿往左右推一次，轉 30 度
- 按 OPTIONS 重新置中
- 選單按鈕用畫面中央的準心對準，再按 ✕、點螢幕，或持續注視約 2 秒

## 遊玩影片

- [功能展示](Assets/_Project/Data/LevelConfigs/Handoff/Video/MichaelChang_Demo_Draft.mp4)（3 分 18 秒）
- [完整通關](Assets/_Project/Data/LevelConfigs/Handoff/Video/MichaelChang_FirstPerson_Playthrough.mp4)（1 分 14 秒）

## 開啟專案

使用 **Unity 6000.6.0f1**。第一次開啟要匯入素材，需要等一段時間。

- **在電腦上玩**：打開 `Assets/_Project/Scenes/00_MainMenu`，按 Play。
- **裝到手機**：先在 Unity Hub 加裝 Android Build Support，再到 Build Profiles 切換成 Android，接上手機後選 Build And Run。需要 Android 8.0 以上；第一次啟動時，要掃描 Cardboard 紙盒上的 QR Code。

## 組員分工

| 組員 | 負責內容 | 主要位置（`Assets/_Project/`） |
|---|---|---|
| 張智瑜 | 故事與 ECHO 提示、音效、關卡難度、展示影片 | `Data`、`Audio` |
| 陳永威 | 走廊場景、主選單、血量介面、VR 介面 | `Scenes`、`Scripts/UI` |
| 劉承勳 | 玩家操作、血量、鑰匙卡與開門判斷、Cardboard | `Scripts/Player` |
| 鄭基廷 | 落石、漏電地板、艙門動畫、電火花特效 | `Scripts/Hazrads` |
| 謝竣宇 | 專案架構、遊戲流程、XR 設定 | `Scripts/Core` |

## 使用素材

- 場景與特效：Worn Sci-Fi Horror Tunnel、Sci Fi Doors、Rocks Stylized、Starfield Space Skybox、Zap VFX
- VR 套件：Google Cardboard XR Plugin

第三方素材與套件的版權屬於原作者，依各自的授權條款使用。
