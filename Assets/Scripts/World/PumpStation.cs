using System.Collections;
using UnityEngine;

/// <summary>
/// Pupitre des pompes de relevage (-8,5, les drains). Il faut le courant du groupe électrogène (PowerGrid).
/// Une fois lancé : l'eau du secteur noyé baisse, puis la vanne qui barre le collecteur remonte.
/// </summary>
public class PumpStation : MonoBehaviour, IInteractable
{
    [Tooltip("Surfaces d'eau du secteur noyé, abaissées de « drop ».")]
    public Transform[] waters;
    [Tooltip("Volumes d'eau du secteur noyé : leur surface baisse avec l'eau.")]
    public WaterVolume[] volumes;
    public float drop = 1.3f;
    public float drainDuration = 7f;

    [Tooltip("Vanne qui barre le collecteur : elle remonte de « gateLift » quand l'eau est partie.")]
    public Transform gate;
    public float gateLift = 2.6f;
    public float gateDuration = 3.5f;

    [Tooltip("Manette qui bascule (optionnelle).")]
    public Transform lever;
    [Tooltip("Sons optionnels : pompes (boucle, sur ce pupitre) et vanne.")]
    public AudioSource pumpHum;
    public AudioClip gateClip;

    [TextArea] public string noPowerMessage = "Le pupitre est mort. Pas de courant.";
    [TextArea] public string startMessage = "Les pompes démarrent dans un grondement. Quelque part, l'eau se met à descendre.";
    [TextArea] public string gateMessage = "Un claquement métallique au bout du collecteur : la vanne remonte.";

    public bool Started { get; private set; }

    public string GetInteractText() => Started ? "Les pompes tournent" : "Lancer les pompes de relevage";

    public void Interact()
    {
        if (Started) return;
        if (!PowerGrid.On) { HudMessage.Show(noPowerMessage, 3f); return; }
        Started = true;
        HudMessage.Show(startMessage, 4f);
        if (lever != null) lever.localRotation *= Quaternion.Euler(-70f, 0f, 0f);
        if (pumpHum != null) pumpHum.Play();
        StartCoroutine(Drain());
    }

    IEnumerator Drain()
    {
        var start = new float[waters.Length];
        for (int i = 0; i < waters.Length; i++) start[i] = waters[i] != null ? waters[i].position.y : 0f;
        var surf = new float[volumes.Length];
        for (int i = 0; i < volumes.Length; i++) surf[i] = volumes[i] != null ? volumes[i].surfaceY : 0f;
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / drainDuration);
            float k = Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < waters.Length; i++)
                if (waters[i] != null) { var p = waters[i].position; p.y = start[i] - drop * k; waters[i].position = p; }
            for (int i = 0; i < volumes.Length; i++)
                if (volumes[i] != null) volumes[i].surfaceY = surf[i] - drop * k;
            yield return null;
        }
        if (gate == null) yield break;
        HudMessage.Show(gateMessage, 3f);
        if (gateClip != null) AudioSource.PlayClipAtPoint(gateClip, gate.position);
        var g0 = gate.position;
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / gateDuration);
            gate.position = g0 + Vector3.up * (gateLift * Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
    }
}
