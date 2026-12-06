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

    /// -7 : herbe grise et moussue sous le puits de lumière, sur le disque de terre et la roche autour,
    /// avec des fleurs pâles (blanches, bleutées, mauves) qui ont poussé sans soleil.
    static void PlantCaveForest(Transform parent, Vector3 c, float r, Material rock, Material soil, Transform soilTr)
    {
        if (rock == null) return;
        var root = Child(parent, "Vegetation_Foret");
        float R = r * 0.8f;
        bool Inside(Vector2 p, float noise)
        {
            float d = Vector2.Distance(p, new Vector2(c.x, c.z));
            return d < R * (0.8f + 0.25f * Mathf.PerlinNoise(p.x * 0.25f + 3.1f, p.y * 0.25f + 8.4f)) - noise;
        }
        var area = Rect.MinMaxRect(c.x - R * 1.1f, c.z - R * 1.1f, c.x + R * 1.1f, c.z + R * 1.1f);
        var grass = GrassMat("Herbe_Grotte", new Color(0.05f, 0.07f, 0.05f), new Color(0.3f, 0.38f, 0.26f), new Color(0.36f, 0.38f, 0.3f), 0.35f, 0.04f);
        var g = PlantGrass(root, "Herbe_Foret", area, c.y, rock, grass, 0.42f, 2, 0.24f, false, p => Inside(p, 0f), false, soilTr, soil, 3f);
        if (g != null) { g.drawDistance = 30f; g.fullDensityDistance = 12f; }
        var fl = FlowerMat("Fleurs_Grotte", new Color(0.88f, 0.9f, 0.92f), new Color(0.6f, 0.75f, 0.95f),
            new Color(0.7f, 0.6f, 0.88f), new Color(0.9f, 0.92f, 0.85f), new Color(0.85f, 0.88f, 0.6f));
        if (fl != null)
        {
            fl.SetColor("_BaseColor", new Color(0.06f, 0.08f, 0.06f)); fl.SetColor("_TipColor", new Color(0.26f, 0.34f, 0.24f));
            fl.SetFloat("_WindStrength", 0.04f);
        }
        var f = PlantGrass(root, "Fleurs_Foret", area, c.y, rock, fl, 0.38f, 1, 0.42f, true,
            p => Inside(p, 1f) && Mathf.PerlinNoise(p.x * 0.18f + 2.7f, p.y * 0.18f + 9.1f) > 0.45f, false, soilTr, soil, 3f);
        if (f != null) { f.widthScale = 1.5f; f.drawDistance = 30f; f.fullDensityDistance = 12f; }
    }

    /// -10 : quelques fleurs fanées dans la pelouse morte, couleurs passées, tiges brunes, aucun vent.
    static void PlantDeadFlowers(Transform parent, Rect area, float yRef, Material ground)
    {
        var m = FlowerMat("Fleurs_Fanees", new Color(0.62f, 0.58f, 0.5f), new Color(0.55f, 0.4f, 0.4f),
            new Color(0.58f, 0.5f, 0.3f), new Color(0.38f, 0.08f, 0.07f), new Color(0.3f, 0.24f, 0.15f));
        if (m == null) return;
        m.SetColor("_BaseColor", new Color(0.07f, 0.06f, 0.04f)); m.SetColor("_TipColor", new Color(0.24f, 0.21f, 0.14f));
        m.SetFloat("_WindStrength", 0f); m.SetFloat("_Smoothness", 0.05f);
        var f = PlantGrass(parent, "Fleurs_Fanees", area, yRef, ground, m, 0.5f, 1, 0.32f, true,
            p => Mathf.PerlinNoise(p.x * 0.11f + 4.2f, p.y * 0.11f + 1.9f) > 0.55f);
        if (f != null) { f.widthScale = 1.8f; f.heightVariation = 0.35f; f.drawDistance = 32f; f.fullDensityDistance = 14f; }
    }

    /// Sème l'herbe partout où le sol visible (premier obstacle sous le rayon) porte le matériau ground.
    /// yRef : hauteur du sol attendue ; ce qui dépasse de plus de 1,5 m (feuillage, lampadaires, toits) ne bloque pas le rayon.
    static GrassField PlantGrass(Transform parent, string name, Rect area, float yRef, Material ground, Material grass,
        float cell, int clumpsPerCell, float bladeHeight, bool flowers = false, System.Func<Vector2, bool> keep = null, bool quiet = false, Transform scan = null,
        Material altGround = null, float rayUp = 1.5f)
    {
        if (grass == null || ground == null) return null;
        bool IsGround(Renderer rr) => rr != null && (rr.sharedMaterial == ground || (altGround != null && rr.sharedMaterial == altGround));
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
        float yTop = yRef + rayUp, depth = rayUp + 4.5f;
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
                if (!IsGround(h.collider.GetComponent<Renderer>())) continue;
                ys[z * nx + x] = h.point.y;
                lo = Mathf.Min(lo, h.point.y); hi = Mathf.Max(hi, h.point.y);
                hits++;
            }
        // Bords (allées, massifs, bancs) : les touffes tombent n'importe où dans leur case et leurs brins penchent.
        // Une case voisine d'un trou n'est gardée que si ses quatre coins, élargis de la marge, sont aussi de la pelouse.
        bool Ground(float px, float pz)
        {
            if (!Physics.Raycast(new Vector3(px, yTop, pz), Vector3.down, out var g, depth, ~0, QueryTriggerInteraction.Ignore)) return false;
            return g.normal.y >= 0.75f && IsGround(g.collider.GetComponent<Renderer>());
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
