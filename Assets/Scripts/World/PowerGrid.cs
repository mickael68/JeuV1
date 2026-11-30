using UnityEngine;

/// <summary>
/// Courant du bunker (-8) : coupé au départ. Le groupe électrogène (PowerSwitch) le rétablit :
/// les néons s'allument (PoweredLights) et les lecteurs de badge fonctionnent (Door.requiresPower).
/// </summary>
public static class PowerGrid
{
    public static bool On { get; private set; }
    public static event System.Action Changed;

    public static void Set(bool on)
    {
        if (On == on) return;
        On = on;
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { On = false; Changed = null; }
}
