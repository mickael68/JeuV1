using UnityEngine;

/// <summary>
/// Son d'ambiance attaché à un niveau : il ne s'entend que si le joueur est à ce niveau (sinon il traverserait
/// les dalles et le terrain, ex. l'ambiance du sous-sol 0 entendue dehors). Fondu à l'entrée et à la sortie.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ZoneSound : MonoBehaviour
{
    public int floor;
    public float fadeSeconds = 1.5f;

    AudioSource _a;
    float _volume;

    void Awake()
    {
        _a = GetComponent<AudioSource>();
        _volume = _a.volume;
        if (!Here()) _a.volume = 0f;
    }

    bool Here() => FloorZone.Current != null && FloorZone.Current.floorNumber == floor;   // niveau inconnu : silence

    void Update()
    {
        float target = Here() ? _volume : 0f;
        _a.volume = Mathf.MoveTowards(_a.volume, target, Time.deltaTime * _volume / Mathf.Max(0.01f, fadeSeconds));
    }
}
