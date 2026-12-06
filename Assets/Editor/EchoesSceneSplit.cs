using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Découpage de la map générée en scènes additives (Assets/Scenes/Zones/Zone_….unity).
/// Main garde : joueur, systèmes, UI, volumes d'étage (FloorZone), escaliers, ascenseur, conduit, NavMesh.
/// Chaque étage (et l'extérieur) part dans sa propre scène ; ZoneStreamer les charge selon la position du joueur.
/// Les références d'une zone vers une autre ne survivent pas à l'enregistrement : elles sont traitées ici
/// (surveillants rangés avec leur étage, caméras CCTV retrouvées par leur nom) et les autres sont signalées.
/// </summary>
public static class EchoesSceneSplit
{
    public const string ZoneFolder = "Assets/Scenes/Zones";
    // Blocs qui restent dans Main (ils relient plusieurs étages et sont légers)
    static readonly string[] KeepInMain = { "Cages_Escalier", "Conduit_Aeration", "Ascenseur", "Acteurs", "Zones_Etages" };

    static bool Kept(Transform block) => KeepInMain.Any(k => block.name.StartsWith(k));

    static string ZoneName(Transform block)
    {
        var n = block.name;
        int i = n.IndexOf("  [");
        if (i > 0) n = n.Substring(0, i);
        foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        return "Zone_" + n.Replace(' ', '_');
    }

    /// Bloc (enfant direct de la racine) qui contient t, ou null si t est hors de la racine.
    static Transform BlockOf(Transform root, Transform t)
    {
        for (; t != null; t = t.parent)
            if (t.parent == root) return t;
        return null;
    }

    public static void Split(Transform root, Scene main)
    {
        EnsureFolder(ZoneFolder);
        Physics.SyncTransforms();   // sinon les colliders déplacés/copiés gardent des bornes périmées (à l'origine)
        var blocks = root.Cast<Transform>().Where(b => !Kept(b)).ToList();

        // 1) Volumes d'étage (et leur point d'arrivée du mode dev) : dans Main, pour le mode dev et l'ambiance
        var zonesRoot = new GameObject("Zones_Etages").transform;
        zonesRoot.SetParent(root, false);
        foreach (var b in blocks)
            foreach (var fz in b.GetComponentsInChildren<FloorZone>(true))
            {
                fz.transform.SetParent(zonesRoot, true);
                if (fz.devSpawn != null && BlockOf(root, fz.devSpawn) != null && !Kept(BlockOf(root, fz.devSpawn)))
                    fz.devSpawn.SetParent(fz.transform, true);
            }

        // 2) Surveillants : rangés avec l'étage de leur ronde
        foreach (var kept in root.Cast<Transform>().Where(Kept).ToList())
            foreach (Transform actor in kept.Cast<Transform>().ToList())
            {
                var targets = new HashSet<Transform>();
                foreach (var comp in actor.GetComponentsInChildren<Component>(true))
                    foreach (var tgt in SceneRefs(comp))
                    {
                        var b = BlockOf(root, tgt);
                        if (b != null && !Kept(b)) targets.Add(b);
                    }
                if (targets.Count == 1) actor.SetParent(targets.First(), true);
            }

        // 3) Caméras CCTV : chaque système garde le nom de ses caméras ; celles d'une autre zone sont retrouvées en jeu
        foreach (var cctv in root.GetComponentsInChildren<CctvSystem>(true))
        {
            var cams = cctv.cameras ?? new Camera[0];
            cctv.cameraNames = cams.Select(c => c != null ? c.gameObject.name : "").ToArray();
            var own = BlockOf(root, cctv.transform);
            for (int i = 0; i < cams.Length; i++)
                if (cams[i] != null && BlockOf(root, cams[i].transform) != own) cams[i] = null;
            EditorUtility.SetDirty(cctv);
        }

        // 4) Contrôle : toute autre référence entre zones serait perdue à l'enregistrement
        int lost = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var sb = BlockOf(root, t);
            var src = sb == null || Kept(sb) ? null : sb;
            foreach (var comp in t.GetComponents<Component>())
                foreach (var tgt in SceneRefs(comp))
                {
                    var db = BlockOf(root, tgt);
                    var dst = db == null || Kept(db) ? null : db;
                    if (src == dst) continue;
                    if (lost++ < 30) Debug.LogWarning($"[Zones] Référence perdue : {comp.GetType().Name} sur {t.name} ({(src ? src.name : "Main")}) → {tgt.name} ({(dst ? dst.name : "Main")})");
                }
        }

        // 5) Limites de chaque zone, puis une scène par bloc
        var streamerGo = GameObject.Find("Chargeur_Zones") ?? new GameObject("Chargeur_Zones");
        SceneManager.MoveGameObjectToScene(streamerGo, main);
        if (!streamerGo.TryGetComponent<ZoneStreamer>(out var streamer)) streamer = streamerGo.AddComponent<ZoneStreamer>();
        var zones = new List<ZoneStreamer.Zone>();
        var paths = new List<string>();
        foreach (var b in blocks)
        {
            var name = ZoneName(b);
            var path = $"{ZoneFolder}/{name}.unity";
            var main3 = BoundsOf(b, out var far);
            zones.Add(new ZoneStreamer.Zone { scene = name, bounds = main3, extra = far });
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            b.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(b.gameObject, s);
            EditorSceneManager.SaveScene(s, path);
            paths.Add(path);
            Debug.Log($"[Zones] {name} : {zones[zones.Count - 1].bounds.min} → {zones[zones.Count - 1].bounds.max}");
        }
        SceneManager.SetActiveScene(main);
        streamer.zones = zones.ToArray();
        EditorUtility.SetDirty(streamer);

        // Anciennes zones qui n'existent plus
        foreach (var f in Directory.GetFiles(ZoneFolder, "*.unity"))
        {
            var p = f.Replace('\\', '/');
            if (!paths.Contains(p)) AssetDatabase.DeleteAsset(p);
        }

        // Build : Main, puis les zones (chargées par nom)
        var list = EditorBuildSettings.scenes.Where(e => !e.path.StartsWith(ZoneFolder + "/")).ToList();
        list.AddRange(paths.Select(p => new EditorBuildSettingsScene(p, true)));
        EditorBuildSettings.scenes = list.ToArray();

        Debug.Log($"[Zones] {paths.Count} zones enregistrées dans {ZoneFolder}" + (lost > 0 ? $" — {lost} référence(s) entre zones perdue(s), voir les avertissements." : "."));
    }

    /// Objets de la scène référencés par un composant (hors assets).
    static IEnumerable<Transform> SceneRefs(Component comp)
    {
        if (comp == null || comp is Transform) yield break;
        var it = new SerializedObject(comp).GetIterator();
        while (it.Next(true))
        {
            if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
            var o = it.objectReferenceValue;
            if (o == null || EditorUtility.IsPersistent(o)) continue;
            var t = o is Component c ? c.transform : o is GameObject g ? g.transform : null;
            if (t != null) yield return t;
        }
    }

    /// Limites d'une zone : une boîte principale (la masse de la zone) et des boîtes pour les morceaux éloignés
    /// (ex. les chambres de l'easter egg du -10), regroupés quand ils sont à moins de 10 m les uns des autres.
    /// Les maillages comptent même désactivés (leurs limites sont recalculées depuis le maillage).
    static Bounds BoundsOf(Transform b, out Bounds[] extra)
    {
        var parts = new List<(Bounds bounds, Transform t)>();
        foreach (var mf in b.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.GetComponent<Renderer>() != null) parts.Add((WorldBounds(mf.transform.localToWorldMatrix, mf.sharedMesh.bounds), mf.transform));
        foreach (var r in b.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.sharedMesh != null) parts.Add((WorldBounds(r.transform.localToWorldMatrix, r.sharedMesh.bounds), r.transform));
        foreach (var c in b.GetComponentsInChildren<Collider>(true))
            if (c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy) parts.Add((c.bounds, c.transform));
        foreach (var t in b.GetComponentsInChildren<Terrain>(true))
            if (t.terrainData != null) parts.Add((new Bounds(t.GetPosition() + t.terrainData.size * 0.5f, t.terrainData.size), t.transform));
        extra = new Bounds[0];
        if (parts.Count == 0) return new Bounds(b.position, Vector3.one);

        Vector3 lo, hi;
        {
            float P(System.Func<Vector3, float> axis, float q)
            {
                var v = parts.Select(p => axis(p.bounds.center)).OrderBy(x => x).ToList();
                return v[Mathf.Clamp(Mathf.RoundToInt(q * (v.Count - 1)), 0, v.Count - 1)];
            }
            const float margin = 30f;
            lo = new Vector3(P(v => v.x, 0.01f), P(v => v.y, 0.01f), P(v => v.z, 0.01f)) - Vector3.one * margin;
            hi = new Vector3(P(v => v.x, 0.99f), P(v => v.y, 0.99f), P(v => v.z, 0.99f)) + Vector3.one * margin;
        }
        var core = new Bounds(); core.SetMinMax(lo, hi);

        bool any = false;
        var bounds = new Bounds(b.position, Vector3.zero);
        var clusters = new List<Bounds>();
        foreach (var (pb, t) in parts)
        {
            if (pb.Intersects(core)) { if (!any) { bounds = pb; any = true; } else bounds.Encapsulate(pb); continue; }
            int k = clusters.FindIndex(c => { var g = c; g.Expand(20f); return g.Intersects(pb); });
            if (k < 0) clusters.Add(pb);
            else { var c = clusters[k]; c.Encapsulate(pb); clusters[k] = c; }
        }
        // Fusion des groupes qui se touchent après coup
        for (bool merged = true; merged;)
        {
            merged = false;
            for (int i = 0; i < clusters.Count && !merged; i++)
                for (int j = i + 1; j < clusters.Count && !merged; j++)
                {
                    var g = clusters[i]; g.Expand(20f);
                    if (!g.Intersects(clusters[j])) continue;
                    var c = clusters[i]; c.Encapsulate(clusters[j]); clusters[i] = c; clusters.RemoveAt(j); merged = true;
                }
        }
        // Débris minuscules (< 8 m³) : le joueur ne peut pas y être, pas de boîte (sinon ils feraient charger la zone à tort)
        clusters.RemoveAll(c => c.size.x * c.size.y * c.size.z < 8f);
        foreach (var c in clusters)
        {
            var who = string.Join(", ", parts.Where(p => c.Intersects(p.Item1)).Take(3).Select(p => p.Item2.name));
            Debug.Log($"[Zones] {b.name} : morceau éloigné {c.min} → {c.max} ({who})");
        }
        extra = clusters.ToArray();
        return bounds;
    }

    static Bounds WorldBounds(Matrix4x4 m, Bounds local)
    {
        var c = local.center; var e = local.extents;
        var w = new Bounds(m.MultiplyPoint3x4(c), Vector3.zero);
        for (int i = 0; i < 8; i++)
            w.Encapsulate(m.MultiplyPoint3x4(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
        return w;
    }

    static string PathOf(Transform t, Transform stop)
    {
        var s = t.name;
        for (var p = t.parent; p != null && p != stop; p = p.parent) s = p.name + "/" + s;
        return s;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    /// Ouvre toutes les zones dans l'éditeur (en plus de Main), pour voir et capturer toute la map.
    [MenuItem("The Echoes Below/Ouvrir toutes les zones")]
    public static void OpenAllZones()
    {
        if (!AssetDatabase.IsValidFolder(ZoneFolder)) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { ZoneFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var s = SceneManager.GetSceneByPath(path);
            if (!s.IsValid() || !s.isLoaded) EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }
        var main = SceneManager.GetSceneByPath("Assets/Scenes/Main.unity");
        if (main.IsValid()) SceneManager.SetActiveScene(main);
    }
}
