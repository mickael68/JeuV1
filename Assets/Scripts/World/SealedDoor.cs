using UnityEngine;

/// <summary>
/// Porte qui ne s'ouvre pas (pas encore) : affiche seulement un message. Ex. : la porte scellée du -8 vers le -9.
/// </summary>
public class SealedDoor : MonoBehaviour, IInteractable
{
    public string label = "Examiner la porte scellée";
    [TextArea] public string message = "La porte est scellée.";

    public string GetInteractText() => label;

    public void Interact() => HudMessage.Show(message, 4f);
}
