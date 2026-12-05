using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Préparation du découpage en scènes additives : pour chaque bloc de la map (enfant direct de ECHOES_MAP,
/// ou « persistant » pour ce qui est hors de la racine), compte les objets et liste les références
/// sérialisées qui pointent vers un autre bloc (elles casseraient si les blocs étaient dans des scènes séparées).
/// Rapport écrit dans Captures/analyse_scenes.txt.
/// </summary>
public static class EchoesSceneSplitAnalysis
{
    [MenuItem("The Echoes Below/Analyser les liens entre zones")]
    static void Analyse()
    {
        var scene = SceneManager.GetActiveScene();
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "ECHOES_MAP");
        if (root == null) { Debug.LogError("[Analyse] ECHOES_MAP introuvable : ouvre la scène Main."); return; }

        string Group(Transform t)
        {
            if (t == null) return "?";
            var top = t; Transform child = null;
            while (top.parent != null) { child = top; top = top.parent; }
            if (top != root.transform) return "persistant:" + top.name;
            return child == null ? "ECHOES_MAP" : child.name;
        }
        string Path(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        var objCount = new Dictionary<string, int>();
        var triCount = new Dictionary<string, long>();
        var links = new Dictionary<string, List<string>>(); // "src -> dst | Type.prop" -> exemples
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
        foreach (var t in all)
        {
            var g = Group(t);
            objCount[g] = objCount.TryGetValue(g, out var n) ? n + 1 : 1;
            var mf = t.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                triCount[g] = (triCount.TryGetValue(g, out var c) ? c : 0) + mf.sharedMesh.triangles.Length / 3;
            else if (mf != null && mf.sharedMesh != null)
                triCount[g] = (triCount.TryGetValue(g, out var c2) ? c2 : 0) + (long)mf.sharedMesh.GetIndexCount(0) / 3;

            foreach (var comp in t.GetComponents<Component>())
            {
                if (comp == null || comp is Transform) continue;
                var so = new SerializedObject(comp);
                var it = so.GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var o = it.objectReferenceValue;
                    if (o == null || EditorUtility.IsPersistent(o)) continue; // assets : pas de souci
                    Transform target = o is Component oc ? oc.transform : o is GameObject og ? og.transform : null;
                    if (target == null) continue;
                    var dg = Group(target);
                    if (dg == g) continue;
                    var key = $"{g}  ->  {dg}   [{comp.GetType().Name}.{it.propertyPath}]";
                    if (!links.TryGetValue(key, out var ex)) links[key] = ex = new List<string>();
                    if (ex.Count < 3) ex.Add($"{Path(t)}  =>  {Path(target)}");
                    else if (ex.Count == 3) ex.Add("…");
                }
            }
        }

        var sbOut = new StringBuilder();
        sbOut.AppendLine("=== Blocs (objets, triangles) ===");
        foreach (var kv in objCount.OrderByDescending(k => k.Value))
            sbOut.AppendLine($"{kv.Value,8}  {(triCount.TryGetValue(kv.Key, out var tc) ? tc : 0),10}  {kv.Key}");
        sbOut.AppendLine();
        sbOut.AppendLine("=== Références entre blocs ===");
        foreach (var kv in links.OrderBy(k => k.Key))
        {
            sbOut.AppendLine(kv.Key);
            foreach (var e in kv.Value) sbOut.AppendLine("      " + e);
        }
        Directory.CreateDirectory("Captures");
        File.WriteAllText("Captures/analyse_scenes.txt", sbOut.ToString());
        Debug.Log($"[Analyse] {objCount.Count} blocs, {links.Count} types de liens entre blocs → Captures/analyse_scenes.txt");
    }
}
