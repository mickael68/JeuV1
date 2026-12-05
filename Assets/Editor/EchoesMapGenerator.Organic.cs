// Niveau -9 : l'expérience. Derrière la porte ronde du laboratoire, un réseau plus petit que le -7 mais vaste,
// dont les parois ne sont plus de la roche : lisses, humides, veinées, elles respirent (shader Organic).
// Même générateur que les grottes (champ 3D + surface), avec sa propre grille et son propre matériau.

using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    // Grille du -9 : juste derrière le mur est du laboratoire (x = 140), sous et autour de la porte ronde
    const float OrgX0 = 140.2f, OrgY0 = -132f, OrgZ0 = -138f;
    const int OrgNX = 241, OrgNY = 75, OrgNZ = 241;      // 120 × 37 × 120 m
    const float VaultDoorZ = -76f;                         // axe de la porte ronde (ligne VaultRow du plan du labo)

    static Material OrganicMaterial()
    {
        var shader = Shader.Find("TheEchoesBelow/Organic");
        if (shader == null) return Mat("Organique", new Color(0.4f, 0.15f, 0.13f), 0.8f);
        string path = $"{MatFolder}/Organique.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void BuildOrganicLevel(LevelDef L)
    {
        float y0 = L.y; // sol du labo (porte ronde) = -100
        var mat = OrganicMaterial();
        UseCaveGrid(OrgX0, OrgY0, OrgZ0, OrgNX, OrgNY, OrgNZ, MatFolder + "/CaveMeshes9.asset",
            (x, y, z, p) => (x == 0 && Mathf.Abs(p.z - VaultDoorZ) < 1.5f && p.y > -100f + VaultCY - 1.5f && p.y < -100f + VaultCY + 1.5f) || (y == 0 && HelixRing(p)), mat, 4);
        _helixShapes = null; _helixPts = null;
        L.xMid = OrgX0 + (OrgNX - 1) * CaveStep * 0.5f; L.halfX = (OrgNX - 1) * CaveStep * 0.5f;
        L.zMin = OrgZ0; L.zMax = OrgZ0 + (OrgNZ - 1) * CaveStep;
        L.y = OrgY0; L.h = (OrgNY - 1) * CaveStep;
        _caveShapes = new List<CaveShape>();

        // 1) Chambres : l'antichambre derrière la porte, puis un réseau de poches arrondies
        var nodes = new List<CaveNode> { new CaveNode { c = new Vector3(164f, -102.5f, -72f), radii = new Vector3(7f, 5f, 7f), role = CaveRole.Entree } };
        for (int tries = 0; tries < 4000 && nodes.Count < 22; tries++)
        {
            var p = new Vector3(Rand(170f, 250f), Rand(-122f, -105f), Rand(-128f, -28f));
            bool ok = true;
            foreach (var n in nodes) if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(n.c.x, n.c.z)) < 18f) { ok = false; break; }
            if (!ok) continue;
            float r = Rand(5.5f, 10f);
            nodes.Add(new CaveNode { c = p, radii = new Vector3(r * Rand(0.95f, 1.25f), r * Rand(0.7f, 0.9f), r * Rand(0.95f, 1.25f)) });
        }
        var order = new List<int>();
        for (int i = 1; i < nodes.Count; i++) order.Add(i);
        order.Sort((a, b) => Vector3.Distance(nodes[b].c, nodes[0].c).CompareTo(Vector3.Distance(nodes[a].c, nodes[0].c)));
        int heart = order[0];
        nodes[heart].role = CaveRole.Coeur; nodes[heart].radii = new Vector3(15f, 11f, 15f);
        if (order.Count > 6)
        {
            nodes[order[2]].role = CaveRole.Lac; nodes[order[2]].radii = new Vector3(11f, 6f, 10f);
            nodes[order[order.Count - 2]].role = CaveRole.Camp;     // l'expédition n'est pas allée bien loin
            nodes[order[4]].role = CaveRole.Foret;                  // le « nid » : poches lumineuses
        }
        if (order.Count > 9)
        {
            // Salles organiques : la cage thoracique (longue nef d'os), la couveuse (cocons), le labo englouti
            nodes[order[1]].role = CaveRole.Cotes; nodes[order[1]].radii = new Vector3(13f, 6.5f, 6.5f);
            nodes[order[6]].role = CaveRole.Couveuse; nodes[order[6]].radii = new Vector3(10f, 7f, 10f);
            nodes[order[8]].role = CaveRole.Engloutie; nodes[order[8]].radii = new Vector3(8.5f, 5f, 8.5f);
        }

        // 2) Galeries : arbre couvrant + quelques boucles, un ou deux boyaux
        var edges = new List<CaveEdge>();
        var inTree = new HashSet<int> { 0 };
        while (inTree.Count < nodes.Count)
        {
            int bi = -1, bj = -1; float bd = float.MaxValue;
            foreach (int i in inTree)
                for (int j = 0; j < nodes.Count; j++)
                {
                    if (inTree.Contains(j)) continue;
                    float d = CaveDist(nodes[i].c, nodes[j].c);
                    if (d < bd) { bd = d; bi = i; bj = j; }
                }
            edges.Add(new CaveEdge { a = bi, b = bj });
            inTree.Add(bj);
        }
        int extraCount = 0;
        for (int i = 1; i < nodes.Count; i++)
            for (int j = i + 1; j < nodes.Count; j++)
            {
                if (CaveDist(nodes[i].c, nodes[j].c) > 48f || edges.Exists(e => (e.a == i && e.b == j) || (e.a == j && e.b == i))) continue;
                if (_rng.NextDouble() < 0.3) { edges.Add(new CaveEdge { a = i, b = j, crawl = extraCount < 2 }); extraCount++; }
            }
        foreach (var e in edges)
        {
            e.r = e.crawl ? 2.2f : Rand(2.2f, 3.2f);
            e.pts = WindingPath(nodes[e.a].c, nodes[e.b].c, 4.5f, e.crawl ? 2f : 5f);
        }

        // 2 bis) Petites grottes en cul-de-sac le long des galeries
        int mainNodes = nodes.Count;
        var alcoveTubes = new List<List<Vector3>>();
        var shuffled = new List<CaveEdge>(edges);
        for (int i = shuffled.Count - 1; i > 0; i--) { int j = _rng.Next(i + 1); (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]); }
        foreach (var e in shuffled)
        {
            if (alcoveTubes.Count >= 9 || e.crawl || e.pts.Count < 3) continue;
            int mi = e.pts.Count / 2;
            var m = e.pts[mi];
            var along = (e.pts[mi + 1] - e.pts[mi - 1]); along.y = 0f;
            if (along.sqrMagnitude < 0.01f) continue;
            var side = Vector3.Cross(Vector3.up, along.normalized) * (_rng.NextDouble() < 0.5 ? 1f : -1f);
            var c = m + side * Rand(9f, 12f) + Vector3.up * Rand(-1.5f, 1.5f);
            if (c.x < 150f || c.x > 255f || c.z < -132f || c.z > -24f || c.y < -124f || c.y > -103f) continue;
            bool clear = true;
            foreach (var n in nodes) if (Vector3.Distance(c, n.c) < Mathf.Max(n.radii.x, n.radii.z) + 5f) { clear = false; break; }
            if (!clear) continue;
            float r = Rand(3.2f, 4.5f);
            nodes.Add(new CaveNode { c = c, radii = new Vector3(r * Rand(0.9f, 1.2f), r * 0.75f, r * Rand(0.9f, 1.2f)), role = CaveRole.Alcove });
            alcoveTubes.Add(WindingPath(m, c, 3f, 1.5f));
        }

        // 2 ter) Derrière le cœur : la descente en colimaçon vers le -10 (même tube dans les deux grilles)
        var helix = HelixPath(nodes[heart], nodes[0].c);

        // 3) Formes du vide (peu de bruit : surfaces lisses)
        AddTube(new List<Vector3> { new Vector3(139.6f, -100f + VaultCY, VaultDoorZ), new Vector3(146f, -100f + VaultCY - 0.1f, VaultDoorZ), new Vector3(153f, -100.2f, -75f), nodes[0].c + new Vector3(-4f, 0f, -1f) }, 1.65f, 0.15f);
        foreach (var n in nodes)
            _caveShapes.Add(new CaveShape { A = n.c, B = n.c, radii = n.radii, down = 1.6f, up = 1f, noise = 0.45f });
        foreach (var e in edges)
        {
            if (e.crawl)
            {
                int n = e.pts.Count;
                for (int i = 0; i < n - 1; i++)
                {
                    float t = (i + 0.5f) / (n - 1);
                    bool middle = t > 0.25f && t < 0.75f;
                    _caveShapes.Add(new CaveShape { A = e.pts[i], B = e.pts[i + 1], rA = middle ? 0.95f : 2f, rB = middle ? 0.95f : 2f,
                        down = middle ? 1.35f : 1.8f, up = middle ? 1.35f : 0.9f, noise = 0.15f });
                }
            }
            else AddTube(e.pts, e.r, 0.4f);
        }
        foreach (var t in alcoveTubes) AddTube(t, 1.9f, 0.4f);
        int helixFirst = _caveShapes.Count;
        AddTube(helix, 2.3f, 0.2f);
        _helixShapes = _caveShapes.GetRange(helixFirst, _caveShapes.Count - helixFirst);

        // 4) Champ + surface (matériau organique, lissage renforcé)
        var root = Child(L.root, "Organique");
        root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        var field = BuildCaveField();
        BuildCaveMeshes(root, field, L);
        Physics.SyncTransforms();
        // Seuil : plaque de sol entre le labo et l'entrée du tunnel
        Box(root, "Seuil_Porte_Ronde", new Vector3(139.9f, y0 - 0.3f, VaultDoorZ - 1.3f), new Vector3(141.2f, y0 + 0.01f, VaultDoorZ + 1.3f), Mat("Labo_Sol", new Color(0.8f, 0.84f, 0.84f)), _layerGround);
        // Manchon octogonal entre la porte ronde et la bouche du tunnel : la surface s'arrête une demi-maille
        // après le bord de la grille (x = 140,2) et le lissage la rétrécit, d'où un interstice qui laissait voir le ciel.
        {
            const float rIn = VaultR - 0.1f, rOut = VaultR + 0.5f, x0 = 140.1f, x1 = 141.5f; // rIn = passage de la porte ronde ; x0 = dos du mur du labo
            var c = new Vector3((x0 + x1) * 0.5f, y0 + VaultCY, VaultDoorZ);    // axe de la porte ronde
            float rMid = (rIn + rOut) * 0.5f, chord = 2f * rOut * Mathf.Tan(Mathf.PI / 8f) + 0.02f;
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                var radial = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                Cube(root, "Manchon_Porte_Ronde", c + radial * rMid, new Vector3(x1 - x0, rOut - rIn, chord),
                     Quaternion.LookRotation(Vector3.Cross(Vector3.right, radial), radial), mat, false, -1);
            }
        }

        // 5) Décor
        var deco = Child(root, "Decor");
        var D = new LevelDef { number = L.number, y = L.y, h = L.h, root = root, props = deco, markers = L.markers };
        ResetCavePropMeshes();
        var spawn = new GameObject("Arrivee_-9").transform;
        spawn.SetParent(root, false);
        spawn.SetPositionAndRotation(new Vector3(143f, y0 + 0.2f, VaultDoorZ), Quaternion.LookRotation(Vector3.right));
        L.devSpawn = spawn;
        Marker(D, "Entree_-9 (porte ronde)", new Vector3(143f, y0, VaultDoorZ), Color.magenta);
        CaveView(D, "Vue_Organique_Entree", new Vector3(142f, y0, VaultDoorZ + 0.5f), nodes[0].c);

        // Câbles du laboratoire qui s'enfoncent dans la paroi, le long du tunnel d'entrée
        var cable = Mat("Cable_Noir", new Color(0.03f, 0.03f, 0.03f), 0.4f);
        for (int k = 0; k < 4; k++)
        {
            var a = new Vector3(141f, y0 + 0.08f, VaultDoorZ - 1.0f + k * 0.18f);
            var b = new Vector3(152f, y0 - 0.5f, VaultDoorZ - 1.2f + k * 0.2f);
            if (CaveFloor(b + Vector3.up * 2f, out var hb)) b = hb.point + Vector3.up * 0.05f;
            var mid = (a + b) * 0.5f;
            Cylinder(deco, "Cable_Experience", mid, 0.035f, Vector3.Distance(a, b), Quaternion.FromToRotation(Vector3.up, (b - a).normalized), cable, false);
        }

        var pods = new List<Vector3>();
        foreach (var n in nodes)
        {
            switch (n.role)
            {
                case CaveRole.Coeur: OrganicHeart(D, n); break;
                case CaveRole.Lac: OrganicPool(D, n); break;
                case CaveRole.Camp: ExpeditionCamp(D, n); break;
                case CaveRole.Cotes: RibcageHall(D, n); break;
                case CaveRole.Couveuse: Nursery(D, n); break;
                case CaveRole.Engloutie: SwallowedLab(D, n); break;
                case CaveRole.Alcove: if (_rng.NextDouble() < 0.6) pods.Add(n.c); break;
                case CaveRole.Foret: for (int k = 0; k < 14; k++) pods.Add(n.c + new Vector3(Rand(-n.radii.x, n.radii.x) * 0.7f, 0f, Rand(-n.radii.z, n.radii.z) * 0.7f)); break;
                case CaveRole.Entree:
                    CaveView(D, "Vue_Organique_Antichambre", n.c + new Vector3(-n.radii.x * 0.6f, 0f, 0f), n.c + Vector3.right * 6f);
                    break;
            }
        }
        // Poches lumineuses : dans le nid, et quelques-unes ailleurs
        var spots = new List<Vector3>();
        foreach (var n in nodes) spots.Add(n.c);
        foreach (var e in edges) foreach (var p in e.pts) spots.Add(p);
        for (int k = 0; k < 18; k++) pods.Add(spots[_rng.Next(spots.Count)]);
        // La descente : quelques poches le long du colimaçon (dans la partie du -9)
        for (int k = 2; k < helix.Count; k += 4) if (helix[k].y > OrgY0 + 1f) pods.Add(helix[k]);
        Marker(D, "Descente_vers_-10", helix[0], Color.magenta);
        int podLights = 0;
        foreach (var p in pods)
            if (CaveFloor(p, out var hp)) OrganicPod(D, hp.point, podLights++ < 26);
        // Filaments pendus au plafond, ossements, piles
        for (int k = 0; k < 70; k++) HangingTendril(D, spots[_rng.Next(spots.Count)]);
        for (int k = 0; k < 7; k++) BonePile(D, spots[_rng.Next(spots.Count)]);
        for (int k = 0; k < 3; k++)
            if (CaveFloor(spots[_rng.Next(spots.Count)], out var hbat)) PlaceItem(D, "pile", hbat.point, Rand(0f, 360f));

        Debug.Log($"[EchoesMap] -9 : {mainNodes} chambres organiques + {nodes.Count - mainNodes} petites grottes, {edges.Count} galeries ({extraCount} en boucle), {pods.Count} poches.");
    }

    /// Le cœur : une masse organique énorme qui bat, reliée aux parois par des filaments.
    static void OrganicHeart(LevelDef D, CaveNode n)
    {
        var mat = OrganicMaterial();
        var floor = CaveFloor(n.c, out var hf) ? hf.point : n.c - Vector3.up * 6f;
        var c = floor + Vector3.up * 4.2f;
        var heart = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        heart.name = "Coeur";
        heart.transform.SetParent(D.props, false);
        heart.transform.position = c;
        heart.transform.localScale = new Vector3(7.5f, 6.5f, 7f);
        heart.GetComponent<Renderer>().sharedMaterial = mat;
        heart.layer = _layerWalls;
        var glow = PointLight(D, c + Vector3.up * 0.5f, 18f, D.props);
        glow.color = new Color(1f, 0.12f, 0.08f); glow.intensity = 0.8f;
        var hb = heart.AddComponent<Heartbeat>();
        hb.bpm = 36f; hb.amplitude = 0.05f; hb.glow = glow; hb.glowMin = 0.25f; hb.glowMax = 1.6f;
        // Filaments vers les parois
        for (int k = 0; k < 14; k++)
        {
            var dir = Quaternion.Euler(Rand(-50f, 30f), Rand(0f, 360f), 0f) * Vector3.forward;
            if (!Physics.Raycast(c, dir, out var h, 30f, 1 << _layerGround, QueryTriggerInteraction.Ignore)) continue;
            var a = c + dir * 3f;
            Cylinder(D.props, "Filament_Coeur", (a + h.point) * 0.5f, Rand(0.12f, 0.3f), Vector3.Distance(a, h.point), Quaternion.FromToRotation(Vector3.up, (h.point - a).normalized), mat, false);
        }
        PlaceItem(D, "note_labo_8", floor + new Vector3(Rand(-6f, 6f), 0.05f, -7f), Rand(0f, 360f));
        BonePile(D, floor + new Vector3(5f, 1f, 3f));
        Marker(D, "Coeur_de_l_experience", floor + Vector3.forward * 8f, Color.red);
        CaveView(D, "Vue_Organique_Coeur", floor + new Vector3(-10f, 0.3f, -6f), c);
    }

    /// Bassin de fluide sombre au fond d'une chambre basse.
    static void OrganicPool(LevelDef D, CaveNode n)
    {
        if (!CaveFloor(n.c, out var hf)) return;
        var m = WaterMat("Fluide_Organique", new Color(0.35f, 0.06f, 0.05f), new Color(0.06f, 0.0f, 0.01f), 0.8f, 0f, 0.2f, 0.9f, 0.06f);
        var pool = Cylinder(D.props, "Bassin_Organique", hf.point + Vector3.up * 0.35f, Mathf.Min(n.radii.x, n.radii.z) * 0.55f, 0.02f, Quaternion.identity, m, false);
        pool.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        WaterVolumeDisc(D.props, "Bassin_Patauger", hf.point + Vector3.up * 0.35f, Mathf.Min(n.radii.x, n.radii.z) * 0.55f, 0.5f);
        var l = PointLight(D, hf.point + Vector3.up * 1.5f, 9f, D.props);
        l.color = new Color(0.8f, 0.1f, 0.06f); l.intensity = 0.3f;
        CaveView(D, "Vue_Organique_Bassin", n.c + new Vector3(-n.radii.x * 0.6f, -1f, 0f), hf.point);
    }

    /// Campement de la 3e expédition : lampe morte, caisses, bidon, radio, sac de couchage, carnet.
    static void ExpeditionCamp(LevelDef D, CaveNode n)
    {
        if (!CaveFloor(n.c, out var hf)) return;
        var c = hf.point;
        Vector3 At(float x, float z) => CaveFloor(c + new Vector3(x, 1f, z), out var g) ? g.point : c + new Vector3(x, 0f, z);
        CaveProp(D, "Lantern_01", At(0.6f, 0.4f), Rand(0f, 360f), new Vector3(0.3f, 0.4f, 0.3f));
        CaveProp(D, "wooden_crate_01", At(-1.2f, 0.8f), Rand(0f, 360f), new Vector3(0.8f, 0.6f, 0.8f), true);
        CaveProp(D, "metal_jerrycan", At(-1.6f, -0.6f), Rand(0f, 360f), new Vector3(2f, 0.45f, 2f), true);
        CaveProp(D, "vintage_radio_transceiver", At(0.9f, -0.9f), Rand(0f, 360f), new Vector3(0.5f, 0.35f, 0.35f));
        Cube(D.props, "Sac_De_Couchage", At(1.8f, 0.6f) + Vector3.up * 0.06f, new Vector3(0.8f, 0.12f, 1.9f), Quaternion.Euler(0f, Rand(0f, 360f), 0f), Mat("Sac_Couchage", new Color(0.18f, 0.24f, 0.16f), 0.3f), false, -1);
        PlaceItem(D, "note_labo_7", At(0.3f, -0.2f), Rand(0f, 360f));
        BonePile(D, c + new Vector3(2.5f, 1f, -1.5f));
        Marker(D, "Campement_Expedition", c, Color.yellow);
        CaveView(D, "Vue_Organique_Campement", c + new Vector3(-4f, 0.3f, -3f), c);
    }

    /// Poche organique translucide qui palpite (lumière rouge orangé à l'intérieur).
    static void OrganicPod(LevelDef D, Vector3 floor, bool withLight)
    {
        var mat = OrganicMaterial();
        float s = Rand(0.5f, 1.2f);
        var pod = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pod.name = "Poche";
        pod.transform.SetParent(D.props, false);
        pod.transform.position = floor + Vector3.up * (s * 0.55f);
        pod.transform.localScale = new Vector3(s, s * 1.3f, s) * Rand(0.9f, 1.1f);
        pod.transform.rotation = Quaternion.Euler(Rand(-12f, 12f), Rand(0f, 360f), Rand(-12f, 12f));
        pod.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(pod.GetComponent<Collider>());
        var inner = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        inner.name = "Poche_Lueur";
        inner.transform.SetParent(pod.transform, false);
        inner.transform.localScale = Vector3.one * 0.6f;
        inner.GetComponent<Renderer>().sharedMaterial = GlowMat("Poche_Lueur", new Color(1f, 0.35f, 0.1f), 1.4f);
        Object.DestroyImmediate(inner.GetComponent<Collider>());
        var hb = pod.AddComponent<Heartbeat>();
        hb.bpm = Rand(30f, 55f); hb.amplitude = 0.08f; hb.phase = Rand(0f, 1f);
        if (withLight)
        {
            var l = PointLight(D, pod.transform.position + Vector3.up * 0.3f, 4.5f, D.props);
            l.color = new Color(1f, 0.3f, 0.1f);
            hb.glow = l; hb.glowMin = 0.08f; hb.glowMax = 0.5f;
        }
        NonStatic(pod);
    }

    /// Filament qui pend du plafond.
    static void HangingTendril(LevelDef D, Vector3 around)
    {
        var from = around + new Vector3(Rand(-3f, 3f), 0f, Rand(-3f, 3f));
        if (!Physics.Raycast(from, Vector3.up, out var h, 14f, 1 << _layerGround, QueryTriggerInteraction.Ignore)) return;
        float len = Rand(0.8f, 3.2f), r = Rand(0.04f, 0.12f);
        var top = h.point + Vector3.up * 0.1f;
        var dir = (Vector3.down + new Vector3(Rand(-0.15f, 0.15f), 0f, Rand(-0.15f, 0.15f))).normalized;
        Cylinder(D.props, "Filament", top + dir * (len * 0.5f), r, len, Quaternion.FromToRotation(Vector3.up, -dir), OrganicMaterial(), false);
        if (_rng.NextDouble() < 0.4)
        {
            var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drop.name = "Filament_Bout";
            drop.transform.SetParent(D.props, false);
            drop.transform.position = top + dir * len;
            drop.transform.localScale = Vector3.one * r * 2.6f;
            drop.GetComponent<Renderer>().sharedMaterial = GlowMat("Poche_Lueur", new Color(1f, 0.35f, 0.1f), 1.4f);
            Object.DestroyImmediate(drop.GetComponent<Collider>());
        }
    }

    static Material BoneMat() => Mat("Os", new Color(0.78f, 0.72f, 0.6f), 0.35f);

    /// Cage thoracique : une longue nef dont la voûte est faite de côtes géantes, avec une colonne au sommet.
    static void RibcageHall(LevelDef D, CaveNode n)
    {
        if (!CaveFloor(n.c, out var hf)) return;
        var bone = BoneMat();
        float fy = hf.point.y;
        float ceil = Physics.Raycast(hf.point + Vector3.up * 0.5f, Vector3.up, out var hc, 20f, 1 << _layerGround, QueryTriggerInteraction.Ignore) ? hc.point.y - fy : 6f;
        float R = Mathf.Clamp(ceil - 0.8f, 2.8f, 4.8f);
        float len = n.radii.x * 0.75f;
        int ribs = 0;
        for (float x = -len; x <= len; x += 2.1f)
        {
            float rr = R;
            Vector3 P(float a) => new Vector3(n.c.x + x, fy - 0.3f + Mathf.Sin(a) * rr, n.c.z + Mathf.Cos(a) * rr * 1.15f);
            const int seg = 8;
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.Lerp(0.05f, Mathf.PI - 0.05f, i / (float)seg), a1 = Mathf.Lerp(0.05f, Mathf.PI - 0.05f, (i + 1) / (float)seg);
                var p0 = P(a0); var p1 = P(a1);
                float th = Mathf.Lerp(0.26f, 0.16f, Mathf.Sin((a0 + a1) * 0.5f));
                Cylinder(D.props, "Cote", (p0 + p1) * 0.5f, th, Vector3.Distance(p0, p1) + th, Quaternion.FromToRotation(Vector3.up, (p1 - p0).normalized), bone, false);
            }
            // Pieds des côtes : contreforts qui servent de collision (on ne traverse pas les os)
            foreach (var sz in new[] { -1f, 1f })
                Cube(D.props, "Cote_Pied", new Vector3(n.c.x + x, fy + 0.5f, n.c.z + sz * rr * 1.1f), new Vector3(0.45f, 1.2f, 0.45f), Quaternion.identity, bone, true, _layerWalls);
            // Vertèbre au sommet
            var top = P(Mathf.PI * 0.5f);
            Sphere(D.props, "Vertebre", top + Vector3.up * 0.15f, new Vector3(0.9f, 0.55f, 0.7f), bone);
            ribs++;
        }
        Cylinder(D.props, "Colonne", new Vector3(n.c.x, fy - 0.3f + R * 0.98f, n.c.z), 0.2f, len * 2f + 1f, Quaternion.Euler(0f, 0f, 90f), bone, false);
        // Lueur rouge au fond de la nef
        var l = PointLight(D, new Vector3(n.c.x + len, fy + 1.2f, n.c.z), 12f, D.props);
        l.color = new Color(0.9f, 0.15f, 0.1f); l.intensity = 0.5f;
        BonePile(D, hf.point + new Vector3(Rand(-3f, 3f), 1f, Rand(-1.5f, 1.5f)));
        Marker(D, "Cage_Thoracique", hf.point, new Color(0.9f, 0.85f, 0.7f));
        CaveView(D, "Vue_Organique_Cotes", new Vector3(n.c.x - len - 2f, fy + 0.3f, n.c.z), new Vector3(n.c.x + len, fy + 1.5f, n.c.z));
    }

    /// Couveuse : les parois sont tapissées de cocons allongés, certains luisent et battent.
    static void Nursery(LevelDef D, CaveNode n)
    {
        if (!CaveFloor(n.c, out var hf)) return;
        var mat = OrganicMaterial();
        var glow = GlowMat("Poche_Lueur", new Color(1f, 0.35f, 0.1f), 1.4f);
        int lights = 0, made = 0;
        for (int k = 0; k < 40 && made < 26; k++)
        {
            float ang = k * 137.5f;
            var origin = hf.point + Vector3.up * Rand(0.8f, 4.5f);
            var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
            if (!Physics.Raycast(origin, dir, out var h, 18f, 1 << _layerGround, QueryTriggerInteraction.Ignore)) continue;
            float sz = Rand(0.7f, 1.1f);
            var pos = h.point - dir * (sz * 0.35f);
            var cocoon = Sphere(D.props, "Cocon", pos, new Vector3(sz, sz * Rand(1.8f, 2.4f), sz * 0.9f), mat);
            cocoon.transform.rotation = Quaternion.LookRotation(-h.normal) * Quaternion.Euler(Rand(-10f, 10f), 0f, Rand(-15f, 15f));
            var inner = Sphere(cocoon.transform, "Cocon_Lueur", cocoon.transform.position, Vector3.one, glow);
            inner.transform.SetParent(cocoon.transform, false);
            inner.transform.localPosition = Vector3.zero;
            inner.transform.localScale = new Vector3(0.55f, 0.7f, 0.55f);
            var hb = cocoon.AddComponent<Heartbeat>();
            hb.bpm = Rand(28f, 46f); hb.amplitude = 0.06f; hb.phase = Rand(0f, 1f);
            if (lights < 6 && made % 4 == 0)
            {
                var l = PointLight(D, pos - dir * 0.8f, 5f, D.props);
                l.color = new Color(1f, 0.3f, 0.1f);
                hb.glow = l; hb.glowMin = 0.05f; hb.glowMax = 0.45f; lights++;
            }
            NonStatic(cocoon);
            made++;
        }
        // Un cocon éclos au sol : coque ouverte, vide
        var shellAt = hf.point + new Vector3(Rand(-2f, 2f), 0f, Rand(-2f, 2f));
        for (int i = 0; i < 5; i++)
        {
            var dir = Quaternion.Euler(0f, i * 72f + Rand(-10f, 10f), 0f) * Vector3.forward;
            Cube(D.props, "Coque_Eclose", shellAt + dir * 0.45f + Vector3.up * 0.35f, new Vector3(0.5f, 0.9f, 0.08f),
                Quaternion.LookRotation(dir) * Quaternion.Euler(-Rand(20f, 45f), 0f, 0f), mat, false, -1);
        }
        for (int k = 0; k < 5; k++) if (CaveFloor(hf.point + new Vector3(Rand(-5f, 5f), 1f, Rand(-5f, 5f)), out var hp)) OrganicPod(D, hp.point, false);
        PlaceItem(D, "pile", hf.point + new Vector3(Rand(-3f, 3f), 0.05f, Rand(-3f, 3f)), Rand(0f, 360f));
        Marker(D, "Couveuse", hf.point, new Color(1f, 0.4f, 0.1f));
        CaveView(D, "Vue_Organique_Couveuse", hf.point + new Vector3(-n.radii.x * 0.5f, 0.3f, -n.radii.z * 0.4f), hf.point + Vector3.up * 2f);
    }

    /// Labo englouti : un poste de recherche avancé que la chair a avalé (meubles enfoncés, penchés, enlacés).
    static void SwallowedLab(LevelDef D, CaveNode n)
    {
        if (!CaveFloor(n.c, out var hf)) return;
        var c = hf.point;
        var mat = OrganicMaterial();
        Vector3 At(float x, float z) => CaveFloor(c + new Vector3(x, 1.5f, z), out var g) ? g.point : c + new Vector3(x, 0f, z);
        // Dalles du sol du labo, à moitié recouvertes
        var tile = Mat("Labo_Sol", new Color(0.8f, 0.84f, 0.84f));
        for (int i = -2; i <= 2; i++)
            for (int j = -2; j <= 2; j++)
            {
                if (_rng.NextDouble() < 0.35) continue;
                var p = At(i * 1.2f, j * 1.2f);
                Cube(D.props, "Dalle_Engloutie", p + Vector3.up * 0.02f, new Vector3(1.15f, 0.05f, 1.15f), Quaternion.Euler(Rand(-6f, 6f), Rand(-4f, 4f), Rand(-6f, 6f)), tile, false, -1);
            }
        var props = new List<GameObject>();
        void Sunk(string id, float x, float z, float sink, Vector3 tilt, Vector3 fit)
        {
            var go = CaveProp(D, id, At(x, z) - Vector3.up * sink, Rand(0f, 360f), fit, sink < 0.5f);
            if (go == null) return;
            go.transform.rotation = Quaternion.Euler(tilt) * go.transform.rotation;
            props.Add(go);
        }
        Sunk("metal_office_desk", 0f, 0f, 0.3f, new Vector3(7f, 0f, -5f), new Vector3(1.6f, 0.8f, 0.8f));
        Sunk("steel_frame_shelves_01", 2.8f, 1.5f, 0.4f, new Vector3(0f, 0f, 22f), new Vector3(1.8f, 2f, 0.6f));
        Sunk("vintage_cabinet_01", -2.6f, 1.8f, 0.9f, new Vector3(-12f, 0f, 0f), new Vector3(1.4f, 2f, 0.5f));
        Sunk("SchoolChair_01", 1.2f, -1.5f, 0.05f, new Vector3(85f, 0f, 0f), new Vector3(0.5f, 0.9f, 0.5f));
        Sunk("korean_fire_extinguisher_01", -1.5f, -1.8f, 0f, new Vector3(0f, 0f, 90f), new Vector3(0.3f, 0.6f, 0.3f));
        Sunk("classic_laptop", -0.8f, -0.6f, 0f, new Vector3(0f, 0f, 0f), new Vector3(0.38f, 0.3f, 0.3f));
        // Filaments qui enlacent les meubles et les tirent vers le sol
        foreach (var go in props)
            for (int k = 0; k < 3; k++)
            {
                var a = go.transform.position + Vector3.up * Rand(0.3f, 1.2f) + new Vector3(Rand(-0.4f, 0.4f), 0f, Rand(-0.4f, 0.4f));
                var b = At(a.x - c.x + Rand(-1.5f, 1.5f), a.z - c.z + Rand(-1.5f, 1.5f));
                Cylinder(D.props, "Filament_Englobant", (a + b) * 0.5f, Rand(0.05f, 0.12f), Vector3.Distance(a, b), Quaternion.FromToRotation(Vector3.up, (b - a).normalized), mat, false);
            }
        // Un néon du labo pend encore au plafond, et grésille
        if (Physics.Raycast(c + Vector3.up, Vector3.up, out var hc, 15f, 1 << _layerGround, QueryTriggerInteraction.Ignore))
        {
            float drop = Mathf.Min(1.6f, hc.distance * 0.4f);
            var lampAt = hc.point - Vector3.up * drop;
            Cylinder(D.props, "Cable_Neon", (hc.point + lampAt) * 0.5f, 0.02f, drop, Quaternion.identity, Mat("Cable_Noir", new Color(0.03f, 0.03f, 0.03f), 0.4f), false);
            Cube(D.props, "Neon_Englouti", lampAt, new Vector3(1.2f, 0.08f, 0.2f), Quaternion.Euler(0f, Rand(0f, 180f), Rand(-15f, 15f)), GlowMat("Neon_Froid", new Color(0.85f, 0.95f, 1f), 1.2f), false, -1);
            var l = PointLight(D, lampAt - Vector3.up * 0.2f, 9f, D.props);
            l.color = new Color(0.85f, 0.95f, 1f); l.intensity = 0.6f;
            l.gameObject.AddComponent<LightFlicker>();
        }
        Marker(D, "Labo_Englouti", c, Color.cyan);
        CaveView(D, "Vue_Organique_Labo_Englouti", c + new Vector3(-5f, 0.3f, -4f), c + Vector3.up);
    }

    static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
}
