using UnityEngine;

/// <summary>
/// Easter egg du -10 : trappe dans la chambre de la réplique. E pour la soulever : on « tombe » dans une copie
/// de la même chambre (même position relative). La dernière copie ramène à la première.
/// Les deux repères sont les centres des chambres (au sol) ; une copie peut être mise à l'échelle.
/// </summary>
public class LoopTrapdoor : MonoBehaviour, IInteractable
{
    public Transform fromRoom;
    public Transform toRoom;
    public string interactText = "Soulever la trappe";
    [Tooltip("Message affiché à l'arrivée (vide : rien).")]
    public string arrivalMessage;
    public AudioClip fallClip;

    public string GetInteractText() => interactText;

    public void Interact()
    {
        if (fromRoom == null || toRoom == null) return;
        if (LoopTeleport.Move(fromRoom, toRoom, 0.35f))
        {
            if (fallClip != null) AudioSource.PlayClipAtPoint(fallClip, toRoom.position, 0.8f);
            if (!string.IsNullOrEmpty(arrivalMessage)) HudMessage.Show(arrivalMessage, 3f);
        }
    }
}

/// Déplacement du joueur d'une chambre à son double, en gardant sa place et son orientation dans la pièce.
public static class LoopTeleport
{
    public static bool Move(Transform from, Transform to, float lift)
    {
        var player = PlayerController.Instance;
        if (player == null) return false;
        var local = from.InverseTransformPoint(player.transform.position);
        var pos = to.TransformPoint(local) + Vector3.up * lift;
        var rot = to.rotation * Quaternion.Inverse(from.rotation) * player.transform.rotation;
        player.Teleport(pos, rot);
        return true;
    }
}
