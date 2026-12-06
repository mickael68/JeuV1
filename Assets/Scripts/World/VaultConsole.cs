using UnityEngine;

/// <summary>
/// Console qui ouvre une porte ronde : il faut le courant, et la clé si requiredKeyId est renseigné
/// (porte du -9 : clé de la direction ; sas bunker ↔ labo : aucune clé, mais seulement depuis le labo).
/// </summary>
public class VaultConsole : MonoBehaviour, IInteractable
{
    public VaultDoor door;
    public string requiredKeyId = "cle_direction";
    [TextArea] public string noKeyMessage = "Une serrure à clé marquée « DIRECTION ». Sans la clé, rien à faire.";
    [TextArea] public string openMessage = "Tu tournes la clé. Une sirène étouffée… Les verrous de la porte ronde se rétractent un à un.";
    [Tooltip("Texte affiché en visant la console.")]
    public string label = "Console de déverrouillage d'urgence";
    public Renderer led;
    public Material ledOn;

    bool _used;

    public string GetInteractText() => _used ? label + " (utilisée)" : label;

    public void Interact()
    {
        if (_used || door == null) return;
        if (!PowerGrid.On && !DevMode.Enabled)
        {
            HudMessage.Show("La console est éteinte : il n'y a pas de courant.", 2.5f);
            return;
        }
        if (!DevMode.Enabled && !string.IsNullOrEmpty(requiredKeyId) && (Inventory.Instance == null || !Inventory.Instance.HasKey(requiredKeyId)))
        {
            HudMessage.Show(noKeyMessage, 3f);
            return;
        }
        _used = true;
        HudMessage.Show(openMessage, 4.5f);
        if (led != null && ledOn != null) led.sharedMaterial = ledOn;
        door.Open();
    }
}
