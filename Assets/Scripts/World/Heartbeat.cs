using UnityEngine;

/// <summary>
/// Battement : l'objet gonfle deux fois de suite (« boum-boum ») puis se relâche, et une lumière pulse avec lui.
/// Sert au cœur du -9 et aux poches organiques.
/// </summary>
public class Heartbeat : MonoBehaviour
{
    public float bpm = 38f;
    public float amplitude = 0.06f;
    public Light glow;
    public float glowMin = 0.2f, glowMax = 1.2f;
    public float phase;

    Vector3 _base;

    private void Awake() => _base = transform.localScale;

    private void Update()
    {
        float t = Mathf.Repeat(Time.time * bpm / 60f + phase, 1f);
        // deux pics rapprochés, puis repos
        float beat = Mathf.Exp(-Mathf.Pow((t - 0.08f) / 0.05f, 2f)) + 0.7f * Mathf.Exp(-Mathf.Pow((t - 0.26f) / 0.06f, 2f));
        transform.localScale = _base * (1f + amplitude * beat);
        if (glow != null) glow.intensity = Mathf.Lerp(glowMin, glowMax, beat);
    }
}
