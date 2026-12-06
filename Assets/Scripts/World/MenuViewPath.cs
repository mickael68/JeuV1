using UnityEngine;

/// <summary>
/// Trajet de la caméra du menu principal autour de la résidence (posé par le générateur dans la zone extérieure) :
/// arc de cercle autour de "target", en va-et-vient lent.
/// </summary>
public class MenuViewPath : MonoBehaviour
{
    [Tooltip("Point regardé (milieu de la façade).")] public Vector3 target;
    [Tooltip("Centre de l'arc décrit par la caméra.")] public Vector3 center;
    public float radius = 40f;
    [Tooltip("Hauteur de la caméra (monde).")] public float height = 20f;
    [Tooltip("Direction du milieu de l'arc, en degrés (0 = +x, 90 = +z).")] public float baseAngle;
    [Tooltip("Ouverture totale de l'arc (degrés).")] public float arc = 60f;
    [Tooltip("Durée d'un aller-retour (s).")] public float period = 120f;

    public Pose PoseAt(float t)
    {
        float u = Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(1f, period));
        float a = (baseAngle + u * arc * 0.5f) * Mathf.Deg2Rad;
        var pos = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
        pos.y = height + Mathf.Sin(t * 0.31f) * 0.5f;   // léger flottement, comme une prise de vue de drone
        var look = target + new Vector3(Mathf.Sin(t * 0.17f) * 0.8f, 0f, 0f);
        return new Pose(pos, Quaternion.LookRotation(look - pos));
    }
}
