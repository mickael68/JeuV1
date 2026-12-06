using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Casier dans lequel on peut se cacher : E pour entrer (la porte s'ouvre et se referme derrière soi),
/// E, Espace ou avancer pour sortir. Caché, on ne voit plus qu'à travers les fentes d'aération.
/// Placé sur la porte du casier (qui porte le collider visé par l'interaction).
/// </summary>
public class HidingLocker : MonoBehaviour, IInteractable
{
    /// Le joueur est-il caché dans un casier ? (pour les menaces : ne pas le voir, ne pas l'entendre)
    public static bool PlayerHidden { get; private set; }
    public static HidingLocker Current { get; private set; }

    [Tooltip("Charnière de la porte (monde).")]
    public Vector3 hinge;
    [Tooltip("Point au sol au centre du casier (monde).")]
    public Vector3 hidePoint;
    [Tooltip("Direction du regard une fois caché (degrés autour de Y) : vers l'extérieur du casier.")]
    public float facingYaw;
    [Tooltip("Ouverture de la porte quand on entre ou sort (degrés).")]
    public float swingAngle = 85f;
    [Tooltip("Rendus masqués pendant qu'on est dedans (porte, fentes) : on regarde à travers.")]
    public Renderer[] hideWhileInside;
    public AudioClip creakClip;

    public Vector3 HidePoint => hidePoint;
    public float FacingYaw => facingYaw;
    /// Où l'on ressort : devant la porte.
    public Vector3 ExitPoint => hidePoint + Quaternion.Euler(0f, facingYaw, 0f) * Vector3.forward * 0.75f;

    private Quaternion _closedRot;
    private Vector3 _closedPos;
    private Coroutine _swing;
    private AudioSource _audio;

    private void Awake()
    {
        _closedRot = transform.rotation;
        _closedPos = transform.position;
    }

    public string GetInteractText()
    {
        var p = PlayerController.Instance;
        return p != null && p.HiddenIn == this ? "Sortir du casier" : "Se cacher dans le casier";
    }

    public void Interact()
    {
        var p = PlayerController.Instance;
        if (p == null) return;
        if (p.HiddenIn == this) p.StandUp();
        else if (!p.IsSeated) p.HideIn(this);
    }

    public void OnPlayerEnter()
    {
        PlayerHidden = true;
        Current = this;
        Swing(false);
        SlitOverlay.Show(true);
    }

    public void OnPlayerExit()
    {
        if (Current == this) { PlayerHidden = false; Current = null; }
        SlitOverlay.Show(false);
        Swing(true);
    }

    /// Petit battement de porte (ouvre puis referme) ; inside = porte masquée une fois refermée.
    private void Swing(bool visibleAfter)
    {
        if (_swing != null) StopCoroutine(_swing);
        _swing = StartCoroutine(SwingRoutine(visibleAfter));
        PlayCreak();
    }

    private IEnumerator SwingRoutine(bool visibleAfter)
    {
        SetVisible(true);
        const float half = 0.22f;
        for (float t = 0f; t < half * 2f; t += Time.deltaTime)
        {
            float k = t < half ? t / half : 2f - t / half;
            SetAngle(Mathf.SmoothStep(0f, swingAngle, k));
            yield return null;
        }
        SetAngle(0f);
        SetVisible(visibleAfter);
        _swing = null;
    }

    private void SetAngle(float a)
    {
        var q = Quaternion.AngleAxis(-a, Vector3.up);
        transform.SetPositionAndRotation(hinge + q * (_closedPos - hinge), q * _closedRot);
    }

    private void SetVisible(bool v)
    {
        if (hideWhileInside == null) return;
        foreach (var r in hideWhileInside) if (r != null) r.enabled = v;
    }

    private void PlayCreak()
    {
        if (creakClip == null) return;
        if (_audio == null)
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f; _audio.minDistance = 1f; _audio.maxDistance = 12f; _audio.playOnAwake = false;
        }
        _audio.pitch = Random.Range(0.9f, 1.1f);
        _audio.PlayOneShot(creakClip, 0.6f);
    }

    private void OnDisable()
    {
        if (Current == this) { PlayerHidden = false; Current = null; SlitOverlay.Show(false); }
    }

    /// Vue depuis l'intérieur : écran noir percé de trois fentes horizontales, au niveau des yeux.
    private static class SlitOverlay
    {
        private static GameObject _root;

        public static void Show(bool on)
        {
            if (on && _root == null) Build();
            if (_root != null) _root.SetActive(on);
        }

        private static void Build()
        {
            _root = new GameObject("Vue_Casier");
            Object.DontDestroyOnLoad(_root);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10; // sous l'interface (barre d'objets, textes)
            // Fentes : bandes de 6 % de haut, séparées de bandes noires ; tout le reste est noir
            float[] slits = { 0.42f, 0.5f, 0.58f };
            const float h = 0.055f, x0 = 0.24f, x1 = 0.76f;
            float prev = 0f;
            foreach (var c in slits)
            {
                Band(prev, c - h * 0.5f, 0f, 1f);
                Band(c - h * 0.5f, c + h * 0.5f, 0f, x0);
                Band(c - h * 0.5f, c + h * 0.5f, x1, 1f);
                prev = c + h * 0.5f;
            }
            Band(prev, 1f, 0f, 1f);
        }

        private static void Band(float y0, float y1, float x0, float x1)
        {
            var go = new GameObject("Bande", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_root.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(0.01f, 0.01f, 0.01f, 0.985f);
            img.raycastTarget = false;
        }
    }
}
