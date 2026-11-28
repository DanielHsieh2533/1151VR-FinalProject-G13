# Player / Items（劉承勳）

## 怎麼用

1. 用 Unity 6 打開專案，等腳本編譯完
2. 上方選單 **G13 → 劉承勳 → 1. 建立 Player、KeyCard、DoorTrigger Prefab**
   - 產生 `Prefabs/Player/Player.prefab`、`Prefabs/Items/KeyCard.prefab`、`Prefabs/Items/DoorTrigger.prefab`
3. **G13 → 劉承勳 → 2. 建立測試場景（_SandBox）** → 按 Play
   - 鍵盤滑鼠：WASD 移動、滑鼠看、空白鍵跳、Shift 跑；Esc 放開滑鼠，點畫面重新鎖定
   - PS4 手把：左搖桿移動、右搖桿轉向、✕ 跳、按下左搖桿（L3）跑
   - 直接走到門前 → 左上角顯示「Need key card」
   - 撿起前方發光的藍色卡 → 再走到門前 → 門消失 → 1.5 秒後顯示「Level complete」

## 腳本一覽

| 腳本 | 掛在哪 | 做什麼 |
|---|---|---|
| `PlayerController` | Player 根物件 | 第一人稱移動、視角、跳躍（新版 Input System，支援鍵盤滑鼠＋手把） |
| `PlayerInventory` | Player 根物件 | 記錄有沒有鑰匙卡 |
| `PlayerHealth` | Player 根物件 | 3 顆心、受傷後 1 秒保護、死亡回起點 |
| `KeyCard` | 鑰匙卡（Trigger） | 走過去自動撿起，死掉重來會放回原位 |
| `DoorTrigger` | 門前感應區（Trigger） | 有卡就開門並通知過關，沒卡就提示「需要鑰匙卡」 |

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

**謝竣宇（GameManager）**
- DoorTrigger 的 `On Level Complete` → 接 `GameManager` 的過關函式（進下一關）
- 想由 GameManager 重新載入關卡處理死亡：把 PlayerHealth 的 `Auto Respawn` 關掉，`On Died` 接 GameManager

**張智瑜（ECHO、音效）**
- DoorTrigger 的 `On Locked Attempt (string)` → 接 ECHO 提示框顯示文字（預設「需要鑰匙卡」）
- KeyCard 的 `Pickup Sound` 放撿卡音效；開門音效接 DoorTrigger 的 `On Door Opened`
- ECHO 提示框做好後，把 DoorTrigger 的 `Show Debug Message` 關掉

## 老師發的設備：Cardboard 紙盒＋PS4 手把

- **手把**：電腦用 USB 或藍牙接上就能用；手機用藍牙配對。如果副廠手把沒被 Unity 認成 Gamepad，
  移動和跳躍還有通用搖桿（Joystick）的備用綁定，但右搖桿轉向可能不能用，要實機測過才知道。
  可以到 Window → Analysis → Input Debugger 看手把被認成什麼。
- **Cardboard**：要裝 Google Cardboard XR Plugin（Package Manager → Add package from git URL），
  並切到 Android 平台 build 到手機。這部分照分工是謝竣宇負責的 VR 設定。
- `PlayerController` 偵測到 XR 裝置啟動時，會**自動切成頭部追蹤模式**：
  上下看交給手機陀螺儀，右搖桿只負責左右轉身，左搖桿往「眼睛看的方向」走。
  電腦上沒有 XR 裝置就是一般模式，所以同一個 Prefab 兩邊都能用，不用改程式。
- 接 Cardboard 時，在 Player 的 `PlayerCamera` 加上 **Tracked Pose Driver (Input System)**，
  **Tracking Type 設成 Rotation Only**（Cardboard 沒有位置追蹤；設成 Rotation And Position 的話，
  相機會從眼睛高度 1.6m 掉到地板）。
- 想在電腦上先模擬頭部追蹤模式：勾選 `PlayerController` 的 `Force Head Tracking`。

## 之後要做 VR 時

目前控制器是鍵盤滑鼠／手把。專案還沒裝 XR Interaction Toolkit；裝好後 Player 要換成 XR Origin，
`PlayerInventory`、`PlayerHealth`、`KeyCard`、`DoorTrigger` 都不用改，只要新的玩家物件 Tag 是 `Player`、
掛上 `PlayerInventory` 和 `PlayerHealth`，並且有 CharacterController（或 Rigidbody，否則 Trigger 不會觸發）即可。
