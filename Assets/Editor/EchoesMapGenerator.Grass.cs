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

    static Material FlowerMat(string name, Color a, Color b, Color c, Color d, Color center)
    {
        var m = GrassMat(name, new Color(0.07f, 0.12f, 0.05f), new Color(0.22f, 0.36f, 0.12f), new Color(0.3f, 0.36f, 0.15f), 0f, 0.15f);
        if (m == null) return null;
        m.SetColor("_PetalA", a); m.SetColor("_PetalB", b); m.SetColor("_PetalC", c); m.SetColor("_PetalD", d);
        m.SetColor("_CenterColor", center);
        m.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Fleurs du parc : pleins massifs et plates-bandes (une petite grille par massif), taches de fleurs sauvages dans la pelouse.
    static void PlantFlowers(Transform ext, float gy, Material lawn)
    {
        var soil = Mat("Massif_Terre", new Color(0.3f, 0.24f, 0.18f));
        var garden = FlowerMat("Fleurs_Massifs", new Color(0.85f, 0.12f, 0.14f), new Color(0.98f, 0.78f, 0.12f),
            new Color(0.55f, 0.28f, 0.78f), new Color(0.95f, 0.55f, 0.7f), new Color(0.98f, 0.82f, 0.2f));
        var root = Child(ext, "Fleurs");
        int beds = 0, flowers = 0;
        foreach (var mr in ext.GetComponentsInChildren<MeshRenderer>())
        {
            if (mr.sharedMaterial != soil) continue;
            var b = mr.bounds;
            var gf = PlantGrass(root, $"Fleurs_{mr.name}_{beds + 1}", Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z), gy, soil, garden,
                0.14f, 1, 0.34f, true, null, true, mr.transform);
            if (gf == null) continue;
            gf.heightVariation = 0.3f; gf.drawDistance = 40f; gf.fullDensityDistance = 18f;
            beds++; foreach (var h in gf.heights) if (h != 0) flowers++;
        }
        var wild = FlowerMat("Fleurs_Sauvages", new Color(0.95f, 0.95f, 0.92f), new Color(0.98f, 0.85f, 0.15f),
            new Color(0.75f, 0.65f, 0.9f), new Color(0.97f, 0.97f, 0.95f), new Color(0.95f, 0.75f, 0.15f));
        var w = PlantGrass(root, "Fleurs_Sauvages", Rect.MinMaxRect(-GroundX, GroundZ0, GroundX, GroundZ1), gy, lawn, wild, 0.5f, 1, 0.36f, true,
            p => Mathf.PerlinNoise(p.x * 0.09f + 11.3f, p.y * 0.09f + 5.7f) > 0.66f, false, ext);
        if (w != null) { w.drawDistance = 35f; w.fullDensityDistance = 14f; }
        Debug.Log($"[EchoesMap] Fleurs : {beds} massifs ({flowers} fleurs), taches de fleurs sauvages dans la pelouse.");
    }

    /// Sème l'herbe partout où le sol visible (premier obstacle sous le rayon) porte le matériau ground.
    /// yRef : hauteur du sol attendue ; ce qui dépasse de plus de 1,5 m (feuillage, lampadaires, toits) ne bloque pas le rayon.
    static GrassField PlantGrass(Transform parent, string name, Rect area, float yRef, Material ground, Material grass,
        float cell, int clumpsPerCell, float bladeHeight, bool flowers = false, System.Func<Vector2, bool> keep = null, bool quiet = false, Transform scan = null)
    {
        if (grass == null || ground == null) return null;
        // Décors plats sans collision (massifs, plates-bandes, dalles…) : collision provisoire pour que les rayons les voient
        var temp = new System.Collections.Generic.List<MeshCollider>();
        foreach (var mr in (scan != null ? scan : parent).GetComponentsInChildren<MeshRenderer>())
        {
            if (mr.GetComponent<Collider>() != null) continue;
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
                if (keep != null && !keep(new Vector2(from.x, from.z))) continue;
                if (!Physics.Raycast(from, Vector3.down, out var h, depth, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (h.normal.y < 0.75f) continue;
                var r = h.collider.GetComponent<Renderer>();
                if (r == null || r.sharedMaterial != ground) continue;
                ys[z * nx + x] = h.point.y;
                lo = Mathf.Min(lo, h.point.y); hi = Mathf.Max(hi, h.point.y);
                hits++;
            }
        // Bords (allées, massifs, bancs) : les touffes tombent n'importe où dans leur case et leurs brins penchent.
        // Une case voisine d'un trou n'est gardée que si ses quatre coins, élargis de la marge, sont aussi de la pelouse.
        bool Ground(float px, float pz)
        {
            if (!Physics.Raycast(new Vector3(px, yTop, pz), Vector3.down, out var g, depth, ~0, QueryTriggerInteraction.Ignore)) return false;
            var gr = g.collider.GetComponent<Renderer>();
            return g.normal.y >= 0.75f && gr != null && gr.sharedMaterial == ground;
        }
        float reach = cell * 0.5f + (flowers ? 0.04f : 0.2f);
        var drop = new System.Collections.Generic.List<int>();
        for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                if (float.IsNaN(ys[z * nx + x])) continue;
                bool edge = false;
                for (int dz = -1; dz <= 1 && !edge; dz++)
                    for (int dx = -1; dx <= 1 && !edge; dx++)
                    {
                        int xx = x + dx, zz = z + dz;
                        if (xx < 0 || zz < 0 || xx >= nx || zz >= nz) continue;
                        if (float.IsNaN(ys[zz * nx + xx])) edge = true;
                    }
                if (!edge) continue;
                float cxp = area.xMin + (x + 0.5f) * cell, czp = area.yMin + (z + 0.5f) * cell;
                if (!Ground(cxp - reach, czp - reach) || !Ground(cxp + reach, czp - reach) || !Ground(cxp - reach, czp + reach) || !Ground(cxp + reach, czp + reach)
                    || !Ground(cxp - reach, czp) || !Ground(cxp + reach, czp) || !Ground(cxp, czp - reach) || !Ground(cxp, czp + reach))
                    drop.Add(z * nx + x);
            }
        foreach (int i in drop) { ys[i] = float.NaN; hits--; }

        foreach (var mc in temp) Object.DestroyImmediate(mc);
        if (hits == 0) { if (quiet) return null; Debug.LogWarning($"[EchoesMap] Herbe « {name} » : aucun sol « {ground.name} » trouvé."); return null; }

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
        gf.flowers = flowers;
        gf.seed = name.GetHashCode();
        if (!quiet) Debug.Log($"[EchoesMap] Herbe « {name} » : {hits} cases de {cell} m ({hits * clumpsPerCell} touffes).");
        return gf;
    }
}
