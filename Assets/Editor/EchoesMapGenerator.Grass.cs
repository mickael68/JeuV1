using UnityEditor;
using UnityEngine;

/// <summary>
/// Herbe : on sonde le sol d'une zone (rayons vers le bas) et on note où l'on tombe sur la pelouse.
/// La grille obtenue va dans un GrassField, qui dessine les touffes en jeu.
/// </summary>
public static partial class EchoesMapGenerator
{
    static Material GrassMat(string name, Color baseC, Color tip, Color dry, float dryAmount, float wind)
    {
        var shader = Shader.Find("TheEchoesBelow/Grass");
        if (shader == null) return null;
        string path = $"{MatFolder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.enableInstancing = true;
        m.SetColor("_BaseColor", baseC);
        m.SetColor("_TipColor", tip);
        m.SetColor("_DryColor", dry);
        m.SetFloat("_DryAmount", dryAmount);
        m.SetFloat("_WindStrength", wind);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Sème l'herbe partout où le sol visible (premier obstacle sous le rayon) porte le matériau ground.
    /// yRef : hauteur du sol attendue ; ce qui dépasse de plus de 1,5 m (feuillage, lampadaires, toits) ne bloque pas le rayon.
    static GrassField PlantGrass(Transform parent, string name, Rect area, float yRef, Material ground, Material grass,
        float cell, int clumpsPerCell, float bladeHeight)
    {
        if (grass == null || ground == null) return null;
        // Décors plats sans collision (massifs, plates-bandes, dalles…) : collision provisoire pour que les rayons les voient
        var temp = new System.Collections.Generic.List<MeshCollider>();
        foreach (var mr in parent.GetComponentsInChildren<MeshRenderer>())
        {
            if (mr.sharedMaterial == ground || mr.GetComponent<Collider>() != null) continue;
            var rb = mr.bounds;
            if (rb.size.y > 0.6f || rb.max.y > yRef + 0.6f || rb.min.y < yRef - 1f) continue;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var mc = mr.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            temp.Add(mc);
        }
        Physics.SyncTransforms();
        float yTop = yRef + 1.5f, depth = 6f;
        int nx = Mathf.CeilToInt(area.width / cell), nz = Mathf.CeilToInt(area.height / cell);
        var ys = new float[nx * nz];
        float lo = float.MaxValue, hi = float.MinValue;
        int hits = 0;
        for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                ys[z * nx + x] = float.NaN;
                var from = new Vector3(area.xMin + (x + 0.5f) * cell, yTop, area.yMin + (z + 0.5f) * cell);
                if (!Physics.Raycast(from, Vector3.down, out var h, depth, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (h.normal.y < 0.75f) continue;
                var r = h.collider.GetComponent<Renderer>();
                if (r == null || r.sharedMaterial != ground) continue;
                ys[z * nx + x] = h.point.y;
                lo = Mathf.Min(lo, h.point.y); hi = Mathf.Max(hi, h.point.y);
                hits++;
            }
        foreach (var mc in temp) Object.DestroyImmediate(mc);
        if (hits == 0) { Debug.LogWarning($"[EchoesMap] Herbe « {name} » : aucun sol « {ground.name} » trouvé."); return null; }

        float step = Mathf.Max(0.01f, (hi - lo) / 254f);
        var bytes = new byte[nx * nz];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = float.IsNaN(ys[i]) ? (byte)0 : (byte)(1 + Mathf.Clamp(Mathf.RoundToInt((ys[i] - lo) / step), 0, 254));

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var gf = go.AddComponent<GrassField>();
        gf.origin = new Vector3(area.xMin, lo - 0.02f, area.yMin);   // un peu enfoncé : pas de pied qui flotte
        gf.cell = cell; gf.nx = nx; gf.nz = nz; gf.heightStep = step;
        gf.heights = bytes;
        gf.material = grass;
        gf.clumpsPerCell = clumpsPerCell;
        gf.bladeHeight = bladeHeight;
        gf.seed = name.GetHashCode();
        Debug.Log($"[EchoesMap] Herbe « {name} » : {hits} cases de {cell} m ({hits * clumpsPerCell} touffes).");
        return gf;
    }
}
