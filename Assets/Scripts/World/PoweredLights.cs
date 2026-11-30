using System.Collections;
using UnityEngine;

/// Éclairage alimenté par le groupe : éteint (tubes sombres) tant qu'il n'y a pas de courant.
public class PoweredLights : MonoBehaviour
{
    public Light[] lights;
    public Renderer[] tubes;
    public Material onMat, offMat;
    [Tooltip("Lumières de secours (rouges) éteintes quand le courant revient.")]
    public Light[] emergency;

    private void OnEnable()
    {
        PowerGrid.Changed += OnChanged;
        Apply(PowerGrid.On, false);
    }

    private void OnDisable() => PowerGrid.Changed -= OnChanged;

    void OnChanged() { if (isActiveAndEnabled) StartCoroutine(TurnOn()); }

    IEnumerator TurnOn()
    {
        // Les néons s'allument les uns après les autres, avec un clignotement
        for (int i = 0; i < Count; i++)
        {
            yield return new WaitForSeconds(Random.Range(0.05f, 0.35f));
            SetOne(i, true); yield return new WaitForSeconds(0.06f);
            SetOne(i, false); yield return new WaitForSeconds(0.08f);
            SetOne(i, PowerGrid.On);
        }
        if (emergency != null) foreach (var e in emergency) if (e != null) e.enabled = !PowerGrid.On;
    }

    void Apply(bool on, bool _)
    {
        for (int i = 0; i < Count; i++) SetOne(i, on);
        if (emergency != null) foreach (var e in emergency) if (e != null) e.enabled = !on;
    }

    int Count => Mathf.Max(lights != null ? lights.Length : 0, tubes != null ? tubes.Length : 0);

    void SetOne(int i, bool on)
    {
        if (lights != null && i < lights.Length && lights[i] != null) lights[i].enabled = on;
        if (tubes != null && i < tubes.Length && tubes[i] != null) tubes[i].sharedMaterial = on ? onMat : offMat;
    }
}
