using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Échelle : zone (déclencheur) devant les barreaux. Dedans, le joueur ne tombe plus :
/// face à l'échelle, avancer = monter, reculer = descendre (regarder vers le bas en avançant = descendre aussi).
/// Gauche / droite pour se décaler et prendre pied sur un palier.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Ladder : MonoBehaviour
{
    [Tooltip("Direction (monde) de l'échelle vers la paroi : le joueur lui fait face pour grimper.")]
    public Vector3 toWall = Vector3.forward;
    public float climbSpeed = 2.2f;

    static readonly List<Ladder> Inside = new List<Ladder>();
    static bool _hintShown;

    /// Échelle où se trouve le joueur (null sinon).
    public static Ladder Current
    {
        get
        {
            for (int i = Inside.Count - 1; i >= 0; i--)
                if (Inside[i] == null || !Inside[i].isActiveAndEnabled) Inside.RemoveAt(i); else return Inside[i];
            return null;
        }
    }

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || Inside.Contains(this)) return;
        Inside.Add(this);
        if (!_hintShown)
        {
            _hintShown = true;
            HudMessage.Show("Échelle : face aux barreaux, avancer pour monter, reculer pour descendre.", 4f);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) Inside.Remove(this);
    }

    private void OnDisable() => Inside.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Inside.Clear(); _hintShown = false; }
}
