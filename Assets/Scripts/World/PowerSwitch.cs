using UnityEngine;

/// Levier du groupe électrogène.
public class PowerSwitch : MonoBehaviour, IInteractable
{
    [Tooltip("Manette qui bascule (optionnelle).")]
    public Transform lever;
    public AudioClip startClip;
    [TextArea] public string startMessage = "Le groupe électrogène tousse, cale… puis démarre. Les néons s'allument un à un.";

    public string GetInteractText() => PowerGrid.On ? "Le groupe électrogène tourne" : "Relancer le groupe électrogène";

    public void Interact()
    {
        if (PowerGrid.On) return;
        PowerGrid.Set(true);
        HudMessage.Show(startMessage, 4f);
        if (lever != null) lever.localRotation *= Quaternion.Euler(-70f, 0f, 0f);
        if (startClip != null) AudioSource.PlayClipAtPoint(startClip, transform.position);
        var hum = GetComponent<AudioSource>();
        if (hum != null) hum.Play();
    }
}
