using System.Collections;
using UnityEngine;

/// <summary>
/// Porte ronde blindée (laboratoire → -9). Scellée : E affiche un message. Une fois déverrouillée
/// depuis la console (VaultConsole), elle recule puis roule sur le côté, en grondant.
/// Le GameObject porteur est le battant (avec ses verrous et soudures en enfants).
/// </summary>
public class VaultDoor : MonoBehaviour, IInteractable
{
    [TextArea] public string sealedMessage = "La porte est scellée.";
    public Vector3 slide = new Vector3(0f, 0f, 3.2f);   // déplacement final (monde)
    public float backOff = 0.35f;                         // recul avant de rouler
    public float duration = 5f;
    public AudioClip rumble;

    public bool IsOpen { get; private set; }
    bool _moving;

    public string GetInteractText() => IsOpen ? "" : "Examiner la porte scellée";

    public void Interact()
    {
        if (IsOpen || _moving) return;
        HudMessage.Show(sealedMessage, 4f);
    }

    public void Open()
    {
        if (IsOpen || _moving) return;
        StartCoroutine(Roll());
    }

    IEnumerator Roll()
    {
        _moving = true;
        if (rumble != null) AudioSource.PlayClipAtPoint(rumble, transform.position);
        var start = transform.position;
        var back = -transform.up * backOff; // l'axe du cylindre (up local) pointe vers la pièce
        float t = 0f;
        while (t < 1f) // recul
        {
            t += Time.deltaTime / (duration * 0.3f);
            transform.position = start + back * Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        var mid = transform.position;
        var rot0 = transform.rotation;
        float roll = slide.magnitude / 1.35f * Mathf.Rad2Deg; // roule sur sa tranche
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / (duration * 0.7f);
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.position = mid + slide * k;
            transform.rotation = Quaternion.AngleAxis(roll * k, transform.up) * rot0;
            yield return null;
        }
        IsOpen = true;
        _moving = false;
    }
}
