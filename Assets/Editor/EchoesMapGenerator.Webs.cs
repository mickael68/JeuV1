using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Toiles d'araignée (textures dessinées, Assets/Textures/Toiles) : toiles de coin (plafond et sol), nappes le long des arêtes
/// mur-plafond, toiles pleines en travers des passages étroits et lambeaux qui pendent du plafond. Placées par lancers de rayons, donc dans n'importe quelle pièce, y compris le conduit.
/// </summary>
public static partial class EchoesMapGenerator
{
    const string WebFolder = "Assets/Textures/Toiles";

    /// Combien de toiles de chaque forme : de plus en plus nombreuses, sales et longues en descendant.
    struct WebProfile
    {
        public int corners, floorCorners, edges, strands, full;
        public float dirty;   // part des toiles de coin chargées de poussière
        public float deep;    // 0 = toiles fines et courtes ; 1 = lambeaux longs, vieilles toiles
        public bool duct;
    }

    static readonly Dictionary<int, WebProfile> WebProfiles = new Dictionary<int, WebProfile>
    {
        { 0,  new WebProfile { corners = 50,  floorCorners = 10, edges = 20, strands = 25, full = 0,  dirty = 0f,    deep = 0f } },
        { -1, new WebProfile { corners = 90,  floorCorners = 25, edges = 40, strands = 45, full = 4,  dirty = 0.15f, deep = 0.35f } },
        { -2, new WebProfile { corners = 140, floorCorners = 45, edges = 70, strands = 80, full = 10, dirty = 0.5f,  deep = 0.7f } },
    };
    static readonly WebProfile DuctWebs = new WebProfile { corners = 220, floorCorners = 60, edges = 35, strands = 140, full = 25, dirty = 0.7f, deep = 1f, duct = true };

    static (Vector3, Vector3)? _webView, _fullWebView;
    static int[] _webCount;   // coins, coins au sol, bords, lambeaux, pleines

    static void SpinWebs(Transform mapRoot)
    {
        Physics.SyncTransforms();
        _webCount = new int[5];
        foreach (int n in new[] { 0, -1, -2 })
        {
            if (!_levels.TryGetValue(n, out var L) || L.root == null) continue;
            if (!TryWorldBounds(L.root, out var b)) continue;
            _webView = null; _fullWebView = null;
            SpinWebsIn(Child(L.props, "Toiles_Araignee"), b, L.y, L.y + L.h, WebProfiles[n]);
            if (n == -1 && _webView.HasValue) // vue de contrôle : une toile de coin vue depuis la pièce
            {
                var (c, inward) = _webView.Value;
                var eye = new Vector3(c.x, L.y, c.z) + inward * 1.8f;
                CaveView(L, "Vue_Toile_Araignee", eye, new Vector3(c.x, eye.y, c.z));
            }
        }
        var duct = mapRoot.Find("Conduit_Aeration_Labyrinthe (-2 -> -3)");
        if (duct != null)
        {
            var b = new Bounds(new Vector3(DuctX0 + DuctNI * DuctCell * 0.5f, DuctY + DuctH * 0.5f, DuctZ0 + DuctNJ * DuctCell * 0.5f),
                new Vector3(DuctNI * DuctCell, DuctH, DuctNJ * DuctCell));
            _fullWebView = null;
            SpinWebsIn(Child(duct, "Toiles_Araignee"), b, DuctY, DuctY + DuctH, DuctWebs);
            if (_fullWebView.HasValue) // vue de contrôle : une toile qui barre le passage
            {
                var holder = new LevelDef { number = -2, y = DuctY, h = DuctH, root = duct, props = duct.Find("Props") ?? Child(duct, "Props"), markers = duct.Find("Marqueurs") ?? Child(duct, "Marqueurs") };
                var (c, along) = _fullWebView.Value;
                var eye = new Vector3(c.x, DuctY, c.z) - along * 1.3f;
                CaveView(holder, "Vue_Toile_Pleine", eye, new Vector3(c.x, DuctY, c.z));
            }
        }
        int total = 0; foreach (var k in _webCount) total += k;
        Debug.Log($"[EchoesMap] Toiles d'araignée : {total} posées — {_webCount[0]} coins, {_webCount[1]} coins au sol, {_webCount[2]} bords de plafond, " +
                  $"{_webCount[3]} lambeaux, {_webCount[4]} en travers des passages (0, -1, -2 et conduit d'aération).");
    }

    static bool Hit(Vector3 from, Vector3 dir, float dist, out RaycastHit h) =>
        Physics.Raycast(from, dir, out h, dist, ~0, QueryTriggerInteraction.Ignore);
    static bool Hit(Vector3 from, Vector3 dir, float dist) =>
        Physics.Raycast(from, dir, dist, ~0, QueryTriggerInteraction.Ignore);
    static bool Solid(Vector3 p, float r) => Physics.CheckSphere(p, r, ~0, QueryTriggerInteraction.Ignore);

    static bool FarFrom(List<Vector3> placed, Vector3 c, float minDist)
    {
        float m = minDist * minDist;
        foreach (var q in placed) if ((q - c).sqrMagnitude < m) return false;
        return true;
    }

    static GameObject WebQuad(Transform parent, string name, Material m, Vector3 pos, Quaternion rot, Vector3 scale)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(parent, false);
        q.transform.SetPositionAndRotation(pos, rot);
        q.transform.localScale = scale;
        var r = q.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return q;
    }

    /// Pose les toiles d'une zone, chaque forme là où une araignée la tisserait :
    /// coins du plafond et du sol (triangles), arêtes mur-plafond (nappes inclinées), passages étroits (toile pleine), lambeaux sous le plafond.
    static void SpinWebsIn(Transform parent, Bounds area, float floorY, float ceilY, WebProfile P)
    {
        Material[] Mats(string id, int n) { var a = new Material[n]; for (int k = 0; k < n; k++) a[k] = WebMat($"{id}_{k + 1}"); return a; }
        var corner = Mats("Toile_Coin", 3); var dirty = Mats("Toile_Coin_Sale", 2); var strand = Mats("Toile_Lambeau", 2);
        var edge = Mats("Toile_Bord", 2); var full = Mats("Toile_Pleine", 2);
        if (corner[0] == null) return;
        if (dirty[0] == null) dirty = corner;
        var tri = WebTriangleMesh();
        var placed = new List<Vector3>();
        bool duct = P.duct;
        float probe = duct ? 0.25f : 0.45f, reach = duct ? 1.1f : 2.2f;
        float spacing = Mathf.Lerp(0.9f, 0.6f, P.deep);   // plus bas, les toiles se serrent

        // --- Coins (plafond puis sol) : triangle tendu entre deux murs et le plafond (ou le sol)
        for (int pass = 0; pass < 2; pass++)
        {
            bool floor = pass == 1;
            int want = floor ? P.floorCorners : P.corners, got = 0;
            Vector3 vert = floor ? Vector3.down : Vector3.up;
            for (int tries = 0; tries < want * 30 && got < want; tries++)
            {
                var p = new Vector3(Rand(area.min.x, area.max.x), floor ? floorY + probe : ceilY - probe, Rand(area.min.z, area.max.z));
                if (Solid(p, 0.12f)) continue;                                                     // dans un mur
                if (!Hit(p, vert, probe + 0.8f, out var v) || (floor ? v.normal.y < 0.8f : v.normal.y > -0.8f)) continue;
                float dx = _rng.NextDouble() < 0.5 ? -1f : 1f, dz = _rng.NextDouble() < 0.5 ? -1f : 1f;
                if (!Hit(p, new Vector3(dx, 0, 0), reach, out var hx) || Mathf.Abs(hx.normal.x) < 0.9f) continue;
                if (!Hit(p, new Vector3(0, 0, dz), reach, out var hz) || Mathf.Abs(hz.normal.z) < 0.9f) continue;
                var c = new Vector3(hx.point.x, v.point.y, hz.point.z);
                // le coin existe vraiment : les deux murs se prolongent jusqu'à lui
                float off = floor ? 0.1f : -0.1f;
                if (!Hit(new Vector3(c.x - dx * 0.15f, c.y + off, c.z - dz * 0.6f), new Vector3(dx, 0, 0), 0.3f)) continue;
                if (!Hit(new Vector3(c.x - dx * 0.6f, c.y + off, c.z - dz * 0.15f), new Vector3(0, 0, dz), 0.3f)) continue;
                if (!FarFrom(placed, c, spacing)) continue;
                float s = duct ? Rand(0.28f, 0.55f) : Rand(0.35f, 0.8f + 0.3f * P.deep);
                if (floor) s *= 0.7f;                                                               // au sol : petites toiles basses
                s = Mathf.Min(s, (ceilY - floorY) * 0.45f);
                var A = c - new Vector3(dx * s, 0f, 0f);
                var B = c - new Vector3(0f, 0f, dz * s);
                var D = c - vert * s;
                var xa = (B - A).normalized; var mid = (A + B) * 0.5f; var ya = (D - mid).normalized;
                var go = new GameObject(floor ? "Toile_Coin_Sol" : "Toile_Coin");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(mid, Quaternion.LookRotation(Vector3.Cross(xa, ya), ya));
                go.transform.localScale = Vector3.one * (B - A).magnitude;
                go.AddComponent<MeshFilter>().sharedMesh = tri;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _rng.NextDouble() < (floor ? Mathf.Max(P.dirty, 0.5f) : P.dirty) ? dirty[_rng.Next(dirty.Length)] : corner[_rng.Next(3)];
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (!floor && _webView == null) _webView = (c, new Vector3(-dx, 0f, -dz).normalized);
                placed.Add(c); got++;
            }
            _webCount[floor ? 1 : 0] += got;
        }

        // --- Arêtes mur-plafond : nappe inclinée à 45°, accrochée en haut du mur et au plafond
        var dirs4 = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        int ne = 0;
        for (int tries = 0; tries < P.edges * 30 && ne < P.edges && edge[0] != null; tries++)
        {
            var p = new Vector3(Rand(area.min.x, area.max.x), ceilY - probe, Rand(area.min.z, area.max.z));
            if (Solid(p, 0.12f)) continue;
            if (!Hit(p, Vector3.up, probe + 0.8f, out var up) || up.normal.y > -0.8f) continue;
            var dir = dirs4[_rng.Next(4)];
            if (!Hit(p, dir, reach, out var w) || Vector3.Dot(w.normal, -dir) < 0.9f) continue;
            var n = -dir; var along = Vector3.Cross(n, Vector3.up).normalized;
            var e = new Vector3(w.point.x, up.point.y, w.point.z);   // l'arête
            float d = duct ? Rand(0.06f, 0.12f) : Rand(0.15f, 0.3f + 0.15f * P.deep);
            float a = duct ? Rand(0.25f, 0.5f) : Rand(0.3f, 0.7f + 0.3f * P.deep);
            // le mur monte jusqu'au plafond et se prolonge sur toute la largeur de la nappe
            bool ok = true;
            foreach (float t in new[] { -a, 0f, a })
            {
                var q = e + along * t + n * 0.12f;
                if (!Hit(q - Vector3.up * 0.06f, -n, 0.25f) || !Hit(q + n * d * 0.8f - Vector3.up * 0.05f, Vector3.up, 0.2f)) { ok = false; break; }
            }
            if (!ok || !FarFrom(placed, e, spacing)) continue;
            var ya = (n + Vector3.up).normalized;
            var center = e + (n * d - Vector3.up * d) * 0.5f;
            WebQuad(parent, "Toile_Bord", edge[_rng.Next(edge.Length)], center,
                Quaternion.LookRotation(Vector3.Cross(along, ya), ya), new Vector3(2f * a, d * 1.4142f, 1f));
            placed.Add(e); ne++;
        }
        _webCount[2] += ne;

        // --- Passages étroits : une toile pleine barre le chemin, d'un mur à l'autre et du sol au plafond
        var fullPlaced = new List<Vector3>();
        int nf = 0;
        float side = duct ? 1.1f : 1.0f, open = duct ? 0.9f : 1.5f;
        for (int tries = 0; tries < P.full * 60 && nf < P.full && full[0] != null; tries++)
        {
            float y = duct ? floorY + DuctH * 0.5f : floorY + 1.2f;
            var p = new Vector3(Rand(area.min.x, area.max.x), y, Rand(area.min.z, area.max.z));
            if (Solid(p, 0.15f)) continue;
            bool alongX = _rng.NextDouble() < 0.5;
            var sideDir = alongX ? Vector3.forward : Vector3.right;   // murs de part et d'autre
            var runDir = alongX ? Vector3.right : Vector3.forward;    // sens du passage
            if (!Hit(p, sideDir, side, out var s1) || !Hit(p, -sideDir, side, out var s2)) continue;
            if (Vector3.Dot(s1.normal, -sideDir) < 0.9f || Vector3.Dot(s2.normal, sideDir) < 0.9f) continue;
            if (Hit(p, runDir, open) || Hit(p, -runDir, open)) continue;                     // le passage est dégagé devant et derrière
            if (!Hit(p, Vector3.down, 3f, out var fl) || !Hit(p, Vector3.up, 4f, out var cl)) continue;
            float width = (s1.point - s2.point).magnitude, height = cl.point.y - fl.point.y;
            if (height < 0.5f || height > (duct ? 1.6f : 3.2f)) continue;
            var c = (s1.point + s2.point) * 0.5f; c.y = (fl.point.y + cl.point.y) * 0.5f;
            if (!FarFrom(fullPlaced, c, duct ? 5f : 8f) || !FarFrom(placed, c, 0.5f)) continue;
            var rot = Quaternion.LookRotation(runDir, Vector3.up) * Quaternion.Euler(Rand(-8f, 8f), Rand(-10f, 10f), 0f);
            WebQuad(parent, "Toile_Pleine", full[_rng.Next(full.Length)], c, rot, new Vector3(width * 0.99f, height * 0.99f, 1f));
            if (_fullWebView == null) _fullWebView = (c, runDir);
            fullPlaced.Add(c); placed.Add(c); nf++;
        }
        _webCount[4] += nf;

        // --- Lambeaux : sous le plafond, de préférence près d'un mur (là où la poussière s'accroche)
        int ns = 0;
        for (int tries = 0; tries < P.strands * 20 && ns < P.strands; tries++)
        {
            var p = new Vector3(Rand(area.min.x, area.max.x), ceilY - probe, Rand(area.min.z, area.max.z));
            if (Solid(p, 0.12f)) continue;
            if (!Hit(p, Vector3.up, probe + 0.8f, out var up) || up.normal.y > -0.8f) continue;
            if (!duct)   // loin des murs : rare
            {
                bool wall = false;
                foreach (var d in dirs4) if (Hit(p, d, 1.2f)) { wall = true; break; }
                if (!wall && _rng.NextDouble() < 0.8) continue;
            }
            float len = duct ? Rand(0.18f, 0.42f + 0.1f * P.deep) : Rand(0.3f, 0.6f + 0.5f * P.deep);
            var top = up.point - Vector3.up * 0.01f;
            var m = strand[_rng.Next(2)];
            if (m == null) break;
            float yaw = Rand(0f, 180f);
            for (int k = 0; k < 2; k++) // deux plans croisés : la mèche a du volume
                WebQuad(parent, "Toile_Lambeau", m, top - Vector3.up * (len * 0.5f), Quaternion.Euler(0f, yaw + k * 90f, 0f),
                    new Vector3(len * Rand(0.6f, 0.9f), len, 1f));
            ns++;
        }
        _webCount[3] += ns;
    }

    /// Triangle équilatéral de côté 1, base sur l'axe X, sommet vers +Y ; UV = la toile de coin dessinée.
    static Mesh WebTriangleMesh()
    {
        string path = $"{MatFolder}/Toile_Triangle.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        m = new Mesh { name = "Toile_Triangle" };
        m.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0f, 0.866f, 0f) };
        m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.866f) };
        m.triangles = new[] { 0, 2, 1 };
        m.normals = new[] { Vector3.back, Vector3.back, Vector3.back };
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// Soie : transparente, visible des deux côtés, légèrement translucide à la lumière de la lampe.
    static Material WebMat(string id)
    {
        string texPath = $"{WebFolder}/{id}.png";
        if (!System.IO.File.Exists(texPath)) return null;
        if (AssetImporter.GetAtPath(texPath) is TextureImporter ti && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp))
        {
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (tex == null || shader == null) return null;
        string path = $"{MatFolder}/Toile_{id}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(0.55f, 0.54f, 0.5f, 0.8f));   // soie grise et poussiéreuse : pas de reflets blancs qui passent pour des lampes
        mat.SetFloat("_Smoothness", 0f);
        // Sinon URP garde les reflets même là où la texture est transparente : la marque devient une vitre grise
        mat.SetFloat("_BlendModePreserveSpecular", 0f); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.SetFloat("_SpecularHighlights", 0f); mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        mat.SetFloat("_EnvironmentReflections", 0f); mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true;
        mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
