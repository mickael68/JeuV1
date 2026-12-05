using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Chargement des zones de la map (scènes additives « Zone_… », produites par le générateur).
/// La scène Main garde le joueur, les systèmes, les volumes d'étage, les escaliers et l'ascenseur ;
/// chaque zone est chargée quand le joueur passe à moins de « loadDistance » de ses limites.
/// Au-delà de « unloadDistance », elle est désactivée (son état est gardé : objets ramassés, portes, pompes…),
/// ou vraiment déchargée si « unloadFarZones » est coché (l'état est alors perdu : pas encore de sauvegarde d'état).
/// Si le joueur se trouve dans (ou tout près d') une zone pas encore chargée, il est figé le temps du chargement.
/// </summary>
public class ZoneStreamer : MonoBehaviour
{
    [System.Serializable]
    public class Zone
    {
        public string scene;
        public Bounds bounds;
        [Tooltip("Morceaux éloignés de la zone (ex. chambres de l'easter egg du -10).")]
        public Bounds[] extra;
    }

    public Zone[] zones;
    public float loadDistance = 14f;
    public float unloadDistance = 24f;
    [Tooltip("Distance aux limites d'une zone non chargée sous laquelle le joueur est figé.")]
    public float holdDistance = 2f;
    public float checkInterval = 0.25f;
    [Tooltip("Décharger les zones lointaines au lieu de les désactiver (libère la mémoire, mais remet la zone à zéro).")]
    public bool unloadFarZones = false;
    [Tooltip("Journal des chargements dans la console.")]
    public bool verbose = true;

    public static ZoneStreamer Instance { get; private set; }
    /// Vrai tant qu'une zone où se trouve le joueur est en cours de chargement (déplacements suspendus).
    public static bool Holding => Instance != null && Instance._hold;

    private readonly HashSet<string> _loading = new HashSet<string>();
    private readonly HashSet<string> _unloading = new HashSet<string>();
    private bool _hold;
    private float _timer;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        var p = PlayerController.Instance;
        if (p != null) LoadNowAt(p.transform.position);
    }

    private static bool IsLoaded(string scene)
    {
        var s = SceneManager.GetSceneByName(scene);
        return s.IsValid() && s.isLoaded;
    }

    private readonly HashSet<string> _inactive = new HashSet<string>();

    /// Active ou désactive les objets racines d'une zone chargée.
    private void SetZoneActive(string scene, bool active)
    {
        if (active ? !_inactive.Remove(scene) : !_inactive.Add(scene)) return;
        var s = SceneManager.GetSceneByName(scene);
        if (!s.IsValid() || !s.isLoaded) return;
        foreach (var go in s.GetRootGameObjects()) go.SetActive(active);
    }

    /// Zone chargée et active (le sol est là).
    private bool IsReady(string scene) => IsLoaded(scene) && !_inactive.Contains(scene);

    private float Distance(Zone z, Vector3 p)
    {
        float d = z.bounds.SqrDistance(p);
        if (z.extra != null) foreach (var e in z.extra) d = Mathf.Min(d, e.SqrDistance(p));
        return Mathf.Sqrt(d);
    }

    /// Charge tout de suite (fin de l'image) les zones proches de « position » : à appeler avant une téléportation.
    public void LoadNowAt(Vector3 position)
    {
        if (zones == null) return;
        foreach (var z in zones)
        {
            if (Distance(z, position) > loadDistance) continue;
            if (IsLoaded(z.scene)) { SetZoneActive(z.scene, true); continue; }
            if (_loading.Contains(z.scene) || _unloading.Contains(z.scene)) continue;
            _loading.Add(z.scene);
            SceneManager.LoadScene(z.scene, LoadSceneMode.Additive);
        }
        UpdateHold(position);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        _loading.Remove(s.name);
        _inactive.Remove(s.name);
        // Sécurité : une zone ne doit jamais être chargée deux fois (murs superposés qui scintillent)
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var other = SceneManager.GetSceneAt(i);
            if (other == s || other.name != s.name || !other.isLoaded) continue;
            Debug.LogWarning($"[Zones] {s.name} chargée en double : la copie est déchargée.");
            SceneManager.UnloadSceneAsync(s);
            return;
        }
        if (verbose) Debug.Log($"[Zones] {s.name} chargée.");
    }

    private void UpdateHold(Vector3 p)
    {
        _hold = false;
        foreach (var z in zones)
            if (Distance(z, p) < holdDistance && !IsReady(z.scene)) { _hold = true; break; }
    }

    private void Update()
    {
        var player = PlayerController.Instance;
        if (player == null || zones == null) return;
        var p = player.transform.position;
        UpdateHold(p);

        _timer += Time.unscaledDeltaTime;
        if (_timer < checkInterval && !_hold) return;
        _timer = 0f;

        foreach (var z in zones)
        {
            float d = Distance(z, p);
            bool loaded = IsLoaded(z.scene);
            if (d < loadDistance && loaded) SetZoneActive(z.scene, true);
            else if (d < loadDistance && !_loading.Contains(z.scene) && !_unloading.Contains(z.scene))
            {
                _loading.Add(z.scene);
                var op = SceneManager.LoadSceneAsync(z.scene, LoadSceneMode.Additive);
                if (op == null) _loading.Remove(z.scene);
            }
            else if (d > unloadDistance && loaded && !unloadFarZones) SetZoneActive(z.scene, false);
            else if (d > unloadDistance && loaded && !_loading.Contains(z.scene) && !_unloading.Contains(z.scene))
            {
                _inactive.Remove(z.scene);
                _unloading.Add(z.scene);
                var name = z.scene;
                var op = SceneManager.UnloadSceneAsync(name);
                if (op == null) _unloading.Remove(name);
                else op.completed += _ => _unloading.Remove(name);
            }
        }
    }
}
