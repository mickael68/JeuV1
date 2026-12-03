using UnityEngine;

/// <summary>
/// Easter egg du -10 : volume juste derrière les murs d'une copie de la chambre. En sortant par la porte,
/// on se retrouve dans le couloir de la réplique, devant la vraie chambre.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class LoopExit : MonoBehaviour
{
    public Transform fromRoom;
    public Transform toRoom;
    public string arrivalMessage;

    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || fromRoom == null || toRoom == null) return;
        if (LoopTeleport.Move(fromRoom, toRoom, 0.05f) && !string.IsNullOrEmpty(arrivalMessage))
            HudMessage.Show(arrivalMessage, 3f);
    }
}
