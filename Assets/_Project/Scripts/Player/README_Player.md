# Player / Items（劉承勳）

## 怎麼用

Prefab 和測試場景都已經在 repo 裡，拉下來就能用：

| 檔案 | 位置 |
|---|---|
| 玩家 | `Prefabs/Player/Player.prefab` |
| 鑰匙卡 | `Prefabs/Items/KeyCard.prefab`（材質 `Art/Materials/KeyCard_Mat.mat`） |
| 艙門感應區 | `Prefabs/Items/DoorTrigger.prefab` |
| 測試場景 | `Scenes/_SandBox/414262272/Sandbox_ChengHsun.unity` |

測試方式：打開 `Sandbox_ChengHsun.unity` → 按 Play（操作方式見下一節）
- 直接走到門前 → 左上角顯示「Need key card」
- 撿起前方發光的藍色卡 → 再走到門前 → 門消失 → 1.5 秒後顯示「Level complete」
  （測試場景沒有 GameManager，所以不會真的換關）

Prefab 壞掉或想重做時：上方選單 **G13 → 劉承勳 → 1.** 會重新產生三個 Prefab，**2.** 會重新產生測試場景。
重跑會覆蓋舊檔，手動調整過的設定會不見。

## 操作方式

三種可以同時插著用，不用切換：

| 動作 | 鍵盤滑鼠 | PS4 手把 | Cardboard（手機 VR） |
|---|---|---|---|
| 移動 | WASD／方向鍵 | 左搖桿／十字鍵 | 按住螢幕＝往看的方向走（或用手把左搖桿） |
| 看 | 滑鼠（Esc 放開游標） | 右搖桿 | 轉頭；手把右搖桿左右推一次轉 30 度 |
| 跳 | 空白鍵 | ✕ | 手把 ✕ |
| 跑 | 左 Shift | L1 或按下左搖桿（L3） | 手把 L1 |
| 重新置中 | — | — | 手把 OPTIONS；每次換關也會自動置中 |

手把用 USB 或藍牙接電腦都可以。接上後沒反應：Unity 上方 **Window → Analysis → Input Debugger**，
看手把有沒有出現在 Devices 底下、是不是「Gamepad」。副廠手把被認成「Joystick」時只有左搖桿能用。

### 在電腦上用 XR 模擬器測 VR

謝竣宇已經設定成「按 Play 自動產生 XR 模擬器」。平常 Player 的 `View Mode` 是 **Auto**，會忽略模擬器、照樣用滑鼠。
要測 VR 時：
1. 選場景裡的 Player → PlayerController → `View Mode` 改成 **Head Tracking**（只在 Play 中改，不要存進場景）
2. 按住**滑鼠右鍵**拖曳轉頭（模擬器的操作），WASD 往頭看的方向走
3. 方向鍵在模擬器裡也會轉頭，所以這個模式下用 WASD 走路就好

## Cardboard（Android 手機 VR）

Google Cardboard XR Plugin 1.36.0 已經**內嵌**在 `Packages/com.google.xr.cardboard`（拿掉了 iOS 部分），
不用另外安裝，也不需要電腦有 git。第一次打開專案時 Unity 會自動下載它需要的 XR Plug-in Management。

**整組只要做一次的設定**（劉承勳做完 commit 就好）：
1. Unity Hub → Installs → 這個版本的齒輪 → Add modules → 勾 **Android Build Support**（含 OpenJDK、SDK & NDK）
2. 上方選單 **G13 → 劉承勳 → 3. 設定 Cardboard（Android）**，照官方 Quickstart 自動設定：
   - Player Settings：橫向、OpenGLES3、最低 Android 8.0（API 26）、IL2CPP、ARM64、需要網路、Activity
   - `Assets/Plugins/Android/` 的 Gradle 範本：加入 AndroidX、protobuf 等相依套件
   - XR Plug-in Management：Android 分頁勾 Cardboard XR Plugin、Initialize XR on Startup
3. 用 GitHub Desktop commit `ProjectSettings/`、`Assets/XR/`、`Assets/Plugins/Android/` 的變更

**打包測試**：
1. 手機開「開發人員選項 → USB 偵錯」，用 USB 接電腦
2. 選單 **G13 → 劉承勳 → 4. 打包 Cardboard 測試 APK**（只包 01_Game，因為 00_MainMenu 還是空的）
3. APK 在專案資料夾的 `Builds/Android/`；傳到手機安裝，或 File → Build Profiles 選手機後 Build And Run
4. 第一次開啟會要你掃 Cardboard 紙盒上的 QR Code；之後畫面上方的齒輪可以重掃、X 可以離開 VR（點螢幕回來）

手機上的 Cardboard 處理在 `Cardboard/CardboardSession.cs`，啟動時自動建立，**不用放進任何場景**。

**VR 模式下看不到的東西**：Screen Space - Overlay 的 Canvas（例如 ECHO 提示框）和 OnGUI 文字在 VR 裡不會顯示，
要改成 World Space Canvas 掛在 PlayerCamera 前面才看得到。

## 腳本一覽

| 腳本 | 掛在哪 | 做什麼 |
|---|---|---|
| `PlayerController` | Player 根物件 | 第一人稱移動、視角、跳躍；鍵盤滑鼠、PS4 手把、VR 頭部追蹤 |
| `PlayerInventory` | Player 根物件 | 記錄有沒有鑰匙卡 |
| `PlayerHealth` | Player 根物件 | 3 顆心、受傷後 1 秒保護、死亡回起點 |
| `KeyCard` | 鑰匙卡（Trigger） | 走過去自動撿起，死掉重來會放回原位 |
| `DoorTrigger` | 門前感應區（Trigger） | 有卡就開門並通知過關，沒卡就提示「需要鑰匙卡」 |
| `Cardboard/CardboardSession` | 自動建立（只在 Android） | Cardboard 的 X／齒輪按鈕、掃 QR Code、重新置中 |
| `Cardboard/Editor/CardboardProjectSetup` | 編輯器選單 | 選單 3.（設定 Cardboard）、4.（打包 APK） |

Player 的 Tag 是 `Player`；CharacterController、PlayerHealth 都在同一個根物件上。

## 其他人怎麼接（不用改我的腳本，在 Inspector 拖就好）

**陳永威（場景）**
- 把 `Player.prefab` 放到走廊起點，**刪掉場景原本的 Main Camera**（Player 自己有相機）
- `KeyCard.prefab` 放在艙門前的位置；`DoorTrigger.prefab` 放在艙門正前方（感應區底部貼地）
- HUD 的 3 顆心：Player → PlayerHealth → `onHealthChanged (int 目前, int 最大)`

**鄭基廷（開門動畫、落石、漏電地板）**
- 艙門的 Animator 拖到 DoorTrigger 的 `Door Animator`，Trigger 參數名稱用 `Open`
- 還沒做好動畫前，可以先把門拖到 `Fallback Door Object`（開門時直接隱藏）
- 落石：`hit.collider.GetComponent<PlayerHealth>().TakeDamage(1);`
- 漏電地板：「跳起來不算」用 `player.GetComponent<PlayerController>().IsGrounded`
- 受傷 1 秒保護已經在 `TakeDamage` 裡處理，不用自己做

**謝竣宇（GameManager）**：已經自動接好，不用設定
- 帶卡開門、動畫播完後，DoorTrigger 會先觸發 `On Level Complete`，再呼叫 `GameManager.Instance.CompleteLevel()`
  - `On Level Complete` 接了別的東西（例如 01_Game 裡張智瑜的測試腳本）也照樣會換關
  - 不想讓這扇門換關時，取消勾選 DoorTrigger 的 `Notify Game Manager`
  - 如果有人在 `On Level Complete` 直接接了 `GameManager.CompleteLevel`，DoorTrigger 就不會再呼叫一次，不會一次跳兩關
- **GameManager 必須在場景裡才會換關**：目前 `00_MainMenu` 和 `01_Game` 都還沒放 `Prefabs/Core/GameManager.prefab`
- 心扣完時，PlayerHealth 會呼叫 `GameManager.Instance.RestartCurrentLevel()`
- 場景裡沒有 GameManager（例如測試場景）時，門只顯示「Level complete」，死掉則在原地回起點

**張智瑜（ECHO、音效）**
- DoorTrigger 的 `On Locked Attempt (string)` → 接 ECHO 提示框顯示文字（預設「需要鑰匙卡」）
- KeyCard 的 `Pickup Sound` 放撿卡音效；開門音效接 DoorTrigger 的 `On Door Opened`
- ECHO 提示框做好後，把 DoorTrigger 的 `Show Debug Message` 關掉

## 為什麼不用 XR Origin

提案寫「之後 Player 要換成 XR Origin」，但本專題的 VR 是 Cardboard（只有頭部轉向、沒有手部控制器），
用 XR Origin 只多一層設定、沒有多的功能。所以改成在 PlayerController 裡直接讀頭盔轉向（`<XRHMD>/centerEyeRotation`，
和 Cardboard 官方範例同一個來源），鍵盤、手把、VR 共用同一個 Player，場景也不用改。
