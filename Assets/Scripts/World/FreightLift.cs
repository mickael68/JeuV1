using System.Collections;
using UnityEngine;

/// <summary>
/// Monte-charge entre le bunker (-8) et le laboratoire : on l'actionne, l'écran s'assombrit,
/// la cabine grince, et on arrive à l'autre bout (destination). Il faut du courant.
/// </summary>
public class FreightLift : MonoBehaviour, IInteractable
{
    public Transform destination;
    public bool requiresPower = true;
    public string label = "Actionner le monte-charge";
    [TextArea] public string travelMessage = "La cabine descend en grinçant…";
    public float travelSeconds = 2.5f;

    static bool _busy;

    public string GetInteractText() => label;

    public void Interact()
    {
        if (_busy) return;
        if (requiresPower && !PowerGrid.On && !DevMode.Enabled)
        {
            HudMessage.Show("Le monte-charge ne répond pas : il n'y a pas de courant.", 2.5f);
            return;
        }
        var p = PlayerController.Instance;
        if (p == null || destination == null) return;
        p.StartCoroutine(Travel(p));
    }

    IEnumerator Travel(PlayerController p)
    {
        _busy = true;
        HudMessage.Show(travelMessage, travelSeconds + 1f);
        // Petites secousses pendant le trajet, puis arrivée
        var cam = Camera.main != null ? Camera.main.transform : null;
        var rest = cam != null ? cam.localPosition : Vector3.zero;
        float t = 0f;
        while (t < travelSeconds)
        {
            t += Time.deltaTime;
            if (cam != null) cam.localPosition = rest + Random.insideUnitSphere * 0.012f;
            yield return null;
        }
        if (cam != null) cam.localPosition = rest;
        p.Teleport(destination.position, destination.rotation);
        _busy = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => _busy = false;
}
