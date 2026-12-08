using UnityEngine;

/// <summary>
/// Feu de balisage (haut d'antenne) : la lumière et la lampe rougeoyante s'allument brièvement à intervalle régulier.
/// </summary>
public class BeaconBlink : MonoBehaviour
{
    public Light beaconLight;
    public Renderer lamp;
    [Tooltip("Durée d'un cycle (s).")] public float period = 1.6f;
    [Tooltip("Part du cycle où le feu est allumé.")] [Range(0.05f, 1f)] public float onFraction = 0.25f;
    public Color onColor = new Color(1f, 0.08f, 0.04f);
    public float onEmission = 4f;

    float _intensity, _offset;
    MaterialPropertyBlock _mpb;

    void Awake()
    {
        if (beaconLight != null) _intensity = beaconLight.intensity;
        _offset = Random.value * period;
        _mpb = new MaterialPropertyBlock();
    }

    void Update()
    {
        bool on = Mathf.Repeat(Time.time + _offset, period) < period * onFraction;
        if (beaconLight != null) beaconLight.intensity = on ? _intensity : 0f;
        if (lamp != null)
        {
            _mpb ??= new MaterialPropertyBlock();   // perdu après une recompilation en cours de jeu
            lamp.GetPropertyBlock(_mpb);
            _mpb.SetColor("_EmissionColor", on ? onColor * onEmission : onColor * 0.05f);
            lamp.SetPropertyBlock(_mpb);
        }
    }
}
