using UnityEngine;

/// <summary>
/// Sortie du plateau du Sous-sol 0 : en passant la porte, le joueur se retrouve à son point de départ
/// (sa chambre), comme si de rien n'était.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class StageExit : MonoBehaviour
{
    [TextArea] public string arrivalMessage;

    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var player = PlayerController.Instance;
        if (player == null) return;
        player.Teleport(player.SpawnPosition, player.SpawnRotation);
        if (!string.IsNullOrEmpty(arrivalMessage)) HudMessage.Show(arrivalMessage, 4f);
    }
}
