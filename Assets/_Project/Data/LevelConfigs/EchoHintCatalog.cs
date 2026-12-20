using UnityEngine;

// 張智瑜的提示資料；與 Core/LevelConfig 分開，避免修改共用介面。
[CreateAssetMenu(menuName = "SpaceStation/ECHO Hint Catalog")]
public class EchoHintCatalog : ScriptableObject
{
    [TextArea] public string arrival = "ECHO：工程師，你已甦醒。曙光號遭隕石撞擊，請沿走廊前往逃生艙。";
    [TextArea] public string movement = "ECHO：WASD 移動、滑鼠觀察、空白鍵跳躍。先確認前方路線再前進。";
    [TextArea] public string movementGamepad = "ECHO：左搖桿移動、右搖桿觀察，╳ 鍵跳躍、L1 奔跑。先確認前方路線再前進。";
    [TextArea] public string movementVr = "ECHO：轉頭觀察；按住螢幕或推左搖桿前進，╳ 鍵跳躍、右搖桿轉向、OPTIONS 重新置中。";
    [TextArea] public string rock = "ECHO：紅圈出現後很快會有落石，請立即離開預警範圍。";
    [TextArea] public string floor = "ECHO：前方有通電地板，請繞開；跳躍離地時不會受到地板傷害。";
    [TextArea] public string beforeDoor = "ECHO：先找到走廊內的鑰匙卡，走過去即可拾取，再靠近艙門感應區。";
    [TextArea] public string needKeyCard = "ECHO：需要鑰匙卡。請返回走廊尋找發光的卡片，再回到艙門。";
    [TextArea] public string pickedUp = "ECHO：鑰匙卡已取得。請前往艙門，進入感應區即可開門。";
    [TextArea] public string doorOpened = "ECHO：艙門開啟中，請稍候。系統將帶你進入下一區。";
    [TextArea] public string levelTwo = "ECHO：進入第二區。落石區 B 已啟用，通電地板會交替通電，請觀察時機再通過。";
}
