using UnityEngine;

/// <summary>
/// Volume (trigger) qui affiche un message une seule fois quand le joueur y entre (Sous-sol 0 : « Coupez ! »).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class StageCue : MonoBehaviour
{
    [TextArea] public string message;
    public float duration = 4f;
    public AudioClip clip;

    private bool _done;

    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (_done || !other.CompareTag("Player")) return;
        _done = true;
        if (!string.IsNullOrEmpty(message)) HudMessage.Show(message, duration);
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.7f);
    }
}
