# Player / Items（劉承勳）

## 怎麼用

Prefab 和測試場景都已經在 repo 裡，拉下來就能用：

| 檔案 | 位置 |
|---|---|
| 玩家 | `Prefabs/Player/Player.prefab` |
| 鑰匙卡 | `Prefabs/Items/KeyCard.prefab`（材質 `Art/Materials/KeyCard_Mat.mat`） |
| 艙門感應區 | `Prefabs/Items/DoorTrigger.prefab` |
| 測試場景 | `Scenes/_SandBox/414262272/Sandbox_ChengHsun.unity` |

測試方式：打開 `Sandbox_ChengHsun.unity` → 按 Play
- WASD 移動、滑鼠看、空白鍵跳、Shift 跑；Esc 放開滑鼠，點畫面重新鎖定
- 直接走到門前 → 左上角顯示「Need key card」
- 撿起前方發光的藍色卡 → 再走到門前 → 門消失 → 1.5 秒後顯示「Level complete」
  （測試場景沒有 GameManager，所以不會真的換關）

Prefab 壞掉或想重做時：上方選單 **G13 → 劉承勳 → 1.** 會重新產生三個 Prefab，**2.** 會重新產生測試場景。
重跑會覆蓋舊檔，手動調整過的設定會不見。

## 腳本一覽

| 腳本 | 掛在哪 | 做什麼 |
|---|---|---|
| `PlayerController` | Player 根物件 | 第一人稱移動、視角、跳躍（新版 Input System，目前只支援鍵盤滑鼠） |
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

## 之後要做 VR 時

目前控制器只有鍵盤滑鼠，老師發的 PS4 手把和 Cardboard 之後再接。XR Interaction Toolkit 已由謝竣宇匯入（含 XR Device Simulator）；之後 Player 要換成 XR Origin，
`PlayerInventory`、`PlayerHealth`、`KeyCard`、`DoorTrigger` 都不用改，只要新的玩家物件 Tag 是 `Player`、
掛上 `PlayerInventory` 和 `PlayerHealth`，並且有 CharacterController（或 Rigidbody，否則 Trigger 不會觸發）即可。
