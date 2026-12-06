using System.Collections;
using UnityEngine;

/// <summary>
/// Porte battante : le GameObject est la charnière (pivot), le battant est un enfant avec un collider.
/// E pour ouvrir / fermer. La porte s'ouvre toujours du côté opposé au joueur.
/// </summary>
public class Door : MonoBehaviour, IInteractable
{
    [Tooltip("Angle d'ouverture en degrés.")]
    public float openAngle = 100f;
    [Tooltip("Durée de l'animation (secondes).")]
    public float duration = 0.6f;
    public bool locked;
    [Tooltip("Si renseigné : la porte s'ouvre avec la clé (ItemData.keyId) correspondante de l'inventaire.")]
    public string requiredKeyId;
    [TextArea] public string lockedMessage = "C'est fermé à clé.";
    public string displayName = "la porte";
    [Tooltip("0 : s'ouvre à l'opposé du joueur ; 1 ou -1 : toujours du même côté (pièces étroites).")]
    public int openTowards;
    [Tooltip("Lecteur de badge : ne fonctionne qu'une fois le courant rétabli (PowerGrid).")]
    public bool requiresPower;
    [Tooltip("Ouverte au lancement (angle positif ou négatif).")]
    public float startAngle;

    [Header("Sons (optionnels)")]
    public AudioClip openClip;
    public AudioClip closeClip;

    private Quaternion _closed;
    private float _current;
    private Coroutine _anim;
    private AudioSource _audio;

    public bool IsOpen => Mathf.Abs(_current) > 1f;

    // Battant (pour vérifier qu'il ne traverse pas un mur en s'ouvrant)
    private BoxCollider _leaf;
    private Vector3 _leafCenter, _leafHalf;   // centre dans le repère de la charnière, demi-taille (réduite) en monde
    private Quaternion _leafRot;
    private static readonly Collider[] _hits = new Collider[16];

    private void Awake()
    {
        _closed = transform.localRotation;
        _leaf = GetComponentInChildren<BoxCollider>();
        if (_leaf != null)
        {
            var lt = _leaf.transform;
            _leafCenter = transform.InverseTransformPoint(lt.TransformPoint(_leaf.center));
            _leafRot = Quaternion.Inverse(transform.rotation) * lt.rotation;
            var size = Vector3.Scale(_leaf.size, lt.lossyScale);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            // Réduit : les bords frôlent le chambranle et le sol, l'épaisseur ne compte pas
            float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            _leafHalf = new Vector3(Shrink(size.x, thin), Shrink(size.y, thin), Shrink(size.z, thin));
        }
    }

    private static float Shrink(float s, float thin) => s <= thin + 1e-4f ? s * 0.25f : Mathf.Max(0.01f, s * 0.5f - 0.07f);

    private void Start()
    {
        if (Mathf.Abs(startAngle) > 0.01f)
        {
            Physics.SyncTransforms();
            _current = FreeAngle(startAngle);   // entrouverte, mais jamais dans un mur
            transform.localRotation = _closed * Quaternion.Euler(0f, _current, 0f);
        }
    }

    /// Rotation du battant (monde) pour un angle d'ouverture donné.
    private Quaternion HingeRotation(float angle) =>
        (transform.parent != null ? transform.parent.rotation : Quaternion.identity) * _closed * Quaternion.Euler(0f, angle, 0f);

    private bool Blocked(float angle)
    {
        var rot = HingeRotation(angle);
        var center = transform.position + rot * Vector3.Scale(transform.lossyScale, _leafCenter);
        int n = Physics.OverlapBoxNonAlloc(center, _leafHalf, _hits, rot * _leafRot, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = _hits[i];
            if (h.transform.IsChildOf(transform)) continue;                            // le battant lui-même
            if (h is CharacterController) continue;                                    // le joueur, les créatures
            if (h.attachedRigidbody != null && !h.attachedRigidbody.isKinematic) continue; // objets qu'on pousse
            return true;
        }
        return false;
    }

    /// Angle le plus grand (jusqu'à "target") que le battant peut atteindre sans entrer dans un mur ou un meuble.
    private float FreeAngle(float target)
    {
        if (_leaf == null) return target;
        float sign = Mathf.Sign(target), max = Mathf.Abs(target), last = 0f;
        const float step = 3f;
        for (float a = step; a <= max + 0.01f; a += step)
        {
            if (Blocked(sign * Mathf.Min(a, max))) return sign * Mathf.Max(0f, last - 2f);
            last = Mathf.Min(a, max);
        }
        return target;
    }

    public string GetInteractText()
    {
        if (locked) return displayName + " (verrouillée)";
        return (IsOpen ? "Fermer " : "Ouvrir ") + displayName;
    }

    public void Interact()
    {
        if (locked)
        {
            if (requiresPower && !PowerGrid.On && !DevMode.Enabled)
            {
                HudMessage.Show("Le lecteur de badge est éteint : il n'y a plus de courant.", 2.5f);
                return;
            }
            if (requiresPower && PowerGrid.On && string.IsNullOrEmpty(requiredKeyId))
            {
                locked = false; // lecteur sans badge : s'ouvre dès que le courant revient
            }
            else if (DevMode.Enabled)
            {
                locked = false;
                HudMessage.Show("[Dev] Déverrouillé sans clé.", 2f);
            }
            else if (!string.IsNullOrEmpty(requiredKeyId) && Inventory.Instance != null && Inventory.Instance.HasKey(requiredKeyId))
            {
                locked = false;
                HudMessage.Show("Déverrouillé.", 2f);
            }
            else
            {
                HudMessage.Show(lockedMessage, 2.5f);
                return;
            }
        }

        float target = 0f;
        if (!IsOpen)
        {
            // S'ouvre à l'opposé du joueur. Le battant part de la charnière vers +X local :
            // un angle positif le fait pivoter vers -Z local, un angle négatif vers +Z.
            var player = Camera.main != null ? Camera.main.transform : null;
            Vector3 normal = (transform.parent != null ? transform.parent.rotation : Quaternion.identity) * _closed * Vector3.forward;
            float side = player != null ? Vector3.Dot(player.position - transform.position, normal) : 1f;
            target = openTowards != 0 ? openTowards * openAngle : side > 0f ? openAngle : -openAngle;
            // Pas au travers des murs : on s'arrête contre l'obstacle ; s'il est trop proche, on essaie l'autre sens
            float free = FreeAngle(target);
            if (openTowards == 0 && Mathf.Abs(free) < 60f)
            {
                float other = FreeAngle(-target);
                if (Mathf.Abs(other) > Mathf.Abs(free)) free = other;
            }
            target = free;
            if (Mathf.Abs(target) < 8f)
            {
                HudMessage.Show("Quelque chose bloque " + displayName + ".", 2f);
                return;
            }
        }

        Play(target != 0f ? openClip : closeClip);
        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(Rotate(target));
    }

    public void Unlock() => locked = false;

    private IEnumerator Rotate(float target)
    {
        float from = _current, t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            _current = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t));
            transform.localRotation = _closed * Quaternion.Euler(0f, _current, 0f);
            yield return null;
        }
        _anim = null;
    }

    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        if (_audio == null)
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f;
            _audio.maxDistance = 15f;
        }
        _audio.PlayOneShot(clip);
    }
}
