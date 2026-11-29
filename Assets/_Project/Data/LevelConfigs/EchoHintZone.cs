using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class EchoHintZone : MonoBehaviour
{
    public enum Hint { Rock, Floor, BeforeDoor }
    public EchoPresenter presenter;
    public Hint hint;
    bool used;
    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
    void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player") || presenter == null) return;
        used = true;
        if (hint == Hint.Rock) presenter.ShowRockHint();
        else if (hint == Hint.Floor) presenter.ShowFloorHint();
        else presenter.ShowBeforeDoorHint();
    }
}
