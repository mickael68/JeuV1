using UnityEngine;

/// <summary>
/// Personnage présent seulement le jour (6 h – 22 h), comme Claire à l'accueil :
/// la nuit il n'est plus là (invisible, sans collision).
/// </summary>
public class DayPresence : MonoBehaviour
{
    [SerializeField] private bool presentAtNight = false;

    private void Start()
    {
        var tm = FindFirstObjectByType<TimeManager>();
        if (tm == null) return;
        tm.OnNightStarted += () => Show(presentAtNight);
        tm.OnDayStarted += () => Show(!presentAtNight);
        int h = tm.CurrentHour;
        bool night = h >= 22 || h < 6;
        Show(night ? presentAtNight : !presentAtNight);
    }

    private void Show(bool on)
    {
        if (this == null) return;
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = on;
        var a = GetComponentInChildren<Animator>();
        if (a != null) a.enabled = on;
    }
}
