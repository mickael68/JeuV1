using UnityEditor;
// Niveau -10 : la réplique. Sous le -9, une descente en colimaçon (creusée derrière le cœur) mène à une
// immense caverne. Au milieu, la résidence : entière, debout sous la roche. C'est une copie des étages 1 à 3
// et de leur façade — parfaite de loin, de plus en plus fausse à mesure qu'on s'enfonce à l'intérieur
// (chair à la place des murs et des meubles, filaments, poches, lumières qui rougissent et vacillent).
// Seule la chambre du joueur est restée parfaitement identique.

using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    // Descente en colimaçon (-9 → -10)
    const float HelixR = 7f, HelixPitch = 13f;
    const float ReplicaFloor = -166f;            // sol de la caverne
    const float ReplicaGround = ReplicaFloor + 0.5f; // pelouse morte et rez-de-chaussée de la réplique
    static Vector3 _helixC;
    static List<CaveShape> _helixShapes;
    static List<Vector3> _helixPts;
    static Vector3 _replicaC;                    // centre de la caverne (au sol)

    static bool HelixRing(Vector3 p) =>
        _helixShapes != null && Mathf.Abs(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(_helixC.x, _helixC.z)) - HelixR) < 3.6f;

    /// Tracé de la descente : du fond de la chambre du cœur, en colimaçon jusqu'au sol de la caverne, puis vers l'ouest.
    static List<Vector3> HelixPath(CaveNode hn, Vector3 entrance)
    {
        var away = hn.c - entrance; away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Vector3.right;
        away.Normalize();
        float rr = Mathf.Max(hn.radii.x, hn.radii.z);
        var hc = hn.c + away * (rr + HelixR + 1f);
        float xMax = OrgX0 + (OrgNX - 1) * CaveStep, zMax = OrgZ0 + (OrgNZ - 1) * CaveStep;
        hc.x = Mathf.Clamp(hc.x, OrgX0 + HelixR + 5f, xMax - HelixR - 5f);
        hc.z = Mathf.Clamp(hc.z, OrgZ0 + HelixR + 5f, zMax - HelixR - 5f);
        hc.y = 0f;
        _helixC = hc;

        float floorY = hn.c.y - hn.radii.y / 1.6f;
        var start = hn.c + away * (rr * 0.75f); start.y = floorY + 1.3f;
        var pts = new List<Vector3> { start };
        float a = Mathf.Atan2(start.z - hc.z, start.x - hc.x);
        float y = start.y, end = ReplicaGround + 1.25f, stepA = 18f * Mathf.Deg2Rad;
        while (y > end)
        {
            pts.Add(new Vector3(hc.x + Mathf.Cos(a) * HelixR, y, hc.z + Mathf.Sin(a) * HelixR));
            a += stepA; y -= stepA / (2f * Mathf.PI) * HelixPitch;
        }
        pts.Add(new Vector3(hc.x + Mathf.Cos(a) * HelixR, end, hc.z + Mathf.Sin(a) * HelixR));
        pts.Add(new Vector3(hc.x - HelixR - 5f, end, hc.z));
        _replicaC = new Vector3(hc.x - 57f, ReplicaFloor, hc.z);
        pts.Add(new Vector3(_replicaC.x + 40f, end, hc.z));   // bouche du tunnel, face à la résidence
        _helixPts = pts;
        return pts;
    }

    // ───────────────────────── La caverne ─────────────────────────

    static void BuildReplicaCavern(LevelDef L)
    {
        if (_helixShapes == null) { Debug.LogWarning("[EchoesMap] -10 : pas de descente depuis le -9, caverne non construite."); return; }
        var C = _replicaC;
        // Grille alignée sur celle du -9 (mêmes points sur le plan de jonction y = OrgY0 : raccord sans fente)
        float Snap(float v, float o) => o + Mathf.Round((v - o) / CaveStep) * CaveStep;
        float x0 = Snap(C.x - 51f, OrgX0), x1 = _helixC.x + HelixR + 4f;
        float z0 = Snap(C.z - 41f, OrgZ0), z1 = C.z + 41f;
        // La grille monte 3 m dans le -9 : les deux maillages se chevauchent dans la descente (sinon fente au raccord)
        const int overlap = 6;
        float yTop = OrgY0 + overlap * CaveStep, y0 = OrgY0 - 76 * CaveStep;   // -129 … -170
        int nx = Mathf.CeilToInt((x1 - x0) / CaveStep) + 1, nz = Mathf.CeilToInt((z1 - z0) / CaveStep) + 1, ny = 77 + overlap;
        UseCaveGrid(x0, y0, z0, nx, ny, nz, MatFolder + "/CaveMeshes10.asset",
            (x, y, z, p) => y == CaveNY - 1 && HelixRing(p), null, 2);
        L.xMid = x0 + (nx - 1) * CaveStep * 0.5f; L.halfX = (nx - 1) * CaveStep * 0.5f;
        L.zMin = z0; L.zMax = z0 + (nz - 1) * CaveStep;
        L.y = y0; L.h = OrgY0 - y0;   // la zone du -10 s'arrête au plan de jonction

        _caveShapes = new List<CaveShape>(_helixShapes);
        // Voûte immense + sol presque plat (galette), bords irréguliers
        _caveShapes.Add(new CaveShape { A = C + Vector3.up * 6f, B = C + Vector3.up * 6f, radii = new Vector3(48f, 24f, 38f), down = 4f, up = 1f, noise = 0.9f });
        _caveShapes.Add(new CaveShape { A = C + Vector3.up * 1f, B = C + Vector3.up * 1f, radii = new Vector3(48f, 8f, 38f), down = 8f, up = 1f, noise = 0.5f });
        for (int k = 0; k < 9; k++)
        {
            float ang = k * 40f + Rand(-12f, 12f);
            var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
            var c = C + new Vector3(dir.x * 42f, Rand(3f, 8f), dir.z * 33f);
            float r = Rand(8f, 12f);
            _caveShapes.Add(new CaveShape { A = c, B = c, radii = new Vector3(r, r * 0.8f, r), down = 2f, up = 1f, noise = 0.9f });
        }

        var root = Child(L.root, "Caverne");
        root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        var field = BuildCaveField();
        // Dans le chevauchement, la descente du -10 est un peu plus large que celle du -9 : sa paroi reste cachée
        // derrière la chair du -9 et bouche le bord ouvert de son maillage.
        for (int z = 0; z < CaveNZ; z++)
            for (int y = 0; y < CaveNY; y++)
                for (int x = 0; x < CaveNX; x++)
                {
                    var p = CP(x, y, z);
                    if (p.y < OrgY0 - 2f || !HelixRing(p)) continue;
                    int i = CI(x, y, z);
                    field[i] += 0.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(OrgY0 - 2f, OrgY0 - 0.5f, p.y));
                }
        BuildCaveMeshes(root, field, L);
        Physics.SyncTransforms();

        // Pelouse morte devant et autour de la réplique
        Box(root, "Pelouse_Morte", new Vector3(C.x - 34f, ReplicaFloor - 0.6f, C.z - 25f), new Vector3(C.x + 42f, ReplicaGround - 0.06f, C.z + 25f), // un peu sous les dalles : sinon elles scintillent
            Mat("Herbe_Morte", new Color(0.16f, 0.15f, 0.11f)), _layerGround);
        // Herbe morte, rase et immobile (pas un souffle d'air dans la caverne)
        PlantGrass(root, "Herbe_Morte_Touffes", Rect.MinMaxRect(C.x - 34f, C.z - 25f, C.x + 42f, C.z + 25f), ReplicaGround, Mat("Herbe_Morte", new Color(0.16f, 0.15f, 0.11f)),
            GrassMat("Herbe_Morte_Touffes", new Color(0.05f, 0.045f, 0.035f), new Color(0.24f, 0.22f, 0.16f), new Color(0.32f, 0.3f, 0.24f), 0.5f, 0f),
            0.5f, 2, 0.2f);
        PlantDeadFlowers(root, Rect.MinMaxRect(C.x - 34f, C.z - 25f, C.x + 42f, C.z + 25f), ReplicaGround, Mat("Herbe_Morte", new Color(0.16f, 0.15f, 0.11f)));
        CaveView(L, "Vue_Pelouse_Morte", new Vector3(C.x + 30f, ReplicaGround, C.z + 14f), new Vector3(C.x + 6f, ReplicaGround, C.z + 4f));

        var spawn = new GameObject("Arrivee_-10").transform;
        spawn.SetParent(root, false);
        spawn.SetPositionAndRotation(new Vector3(C.x + 38f, ReplicaGround + 0.2f, C.z), Quaternion.LookRotation(Vector3.left));
        L.devSpawn = spawn;
        Debug.Log($"[EchoesMap] -10 : caverne {nx}×{ny}×{nz}, descente de {_helixPts.Count} points.");
    }

    // ───────────────────────── La réplique ─────────────────────────

    static void BuildReplicaResidence(Transform mapRoot)
    {
        if (!_levels.TryGetValue(-10, out var L) || _helixShapes == null) return;
        var C = _replicaC;
        var L1 = _levels[1];
        var rep = Child(L.root, "Replique_Residence");
        // Décalage : coordonnées de la vraie résidence → caverne
        var off = new Vector3(C.x - 5f - 0f, ReplicaGround - L1.y, C.z - 8.5f);
        var foot = new Bounds();
        foot.SetMinMax(new Vector3(-26.5f, L1.y - Slab - 0.3f, CorrS - RoomDepth - 1.5f), new Vector3(23.8f, FacadeTop + 6f, WZ1 + 1.5f));

        // La chambre du joueur (originale), pour la laisser intacte
        var pj = GameObject.Find("Chambre_Joueur");
        Vector3 playerRoom = pj != null ? pj.transform.position - Vector3.up * 0.5f : new Vector3(999f, 0f, 0f);

        // 1) Copie : étages 1 à 3 entiers, façades et escalier de la résidence (ce qui tient dans l'emprise)
        var sources = new List<(Transform t, bool ext)>();
        foreach (var n in new[] { 1, 2, 3 }) sources.Add((_levels[n].root, false));
        void Collect(Transform t, bool ext)
        {
            if (!TryWorldBounds(t, out var b)) return;
            if (!b.Intersects(foot)) return;
            bool inside = b.min.x >= foot.min.x && b.max.x <= foot.max.x && b.min.z >= foot.min.z && b.max.z <= foot.max.z
                && b.min.y >= foot.min.y && b.max.y <= foot.max.y;
            if (inside) { sources.Add((t, ext)); return; }
            for (int i = 0; i < t.childCount; i++) Collect(t.GetChild(i), ext);
        }
        var extRoot = mapRoot.Find("Exterieur");
        if (extRoot != null) for (int i = 0; i < extRoot.childCount; i++) Collect(extRoot.GetChild(i), true);
        var shafts = mapRoot.Find("Cages_Escalier");
        if (shafts != null) for (int i = 0; i < shafts.childCount; i++) Collect(shafts.GetChild(i), false);

        var clones = new List<(GameObject go, bool ext)>();
        foreach (var (t, ext) in sources)
        {
            var go = Object.Instantiate(t.gameObject, rep);
            go.name = t.name;
            go.transform.SetPositionAndRotation(t.position + off, t.rotation);
            go.transform.localScale = t.lossyScale;
            clones.Add((go, ext));
        }

        // 2) Nettoyage : ni zones d'étage, ni repères, ni objets à ramasser, ni caméras, ni scripts de l'original
        var keep = new HashSet<System.Type> { typeof(Door), typeof(LightFlicker), typeof(FailingLight), typeof(Heartbeat), typeof(NavMeshModifier), typeof(Seat) };
        foreach (var mb in rep.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            if (mb is FloorZone || mb is EditorMarker || mb is ItemPickup) { Object.DestroyImmediate(mb.gameObject); continue; }
            if (!keep.Contains(mb.GetType())) Object.DestroyImmediate(mb);
        }
        foreach (var c in rep.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
        foreach (var c in rep.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(c);
        foreach (var g in rep.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(g.gameObject); // buissons : remplacés par de la chair
        foreach (var d in rep.GetComponentsInChildren<Door>(true)) { d.locked = false; d.requiredKeyId = ""; d.requiresPower = false; }
        if (rep.GetComponent<NavMeshModifier>() == null) rep.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        clones.RemoveAll(c => c.go == null); // morceaux entièrement retirés par le nettoyage (buissons, objets…)

        // 3) « De plus en plus fausse » : 0 = identique (entrée, façade), 1 = méconnaissable (fond de l'aile, étage 3)
        bool InPlayerRoom(Vector3 orig) => Mathf.Abs(orig.x - playerRoom.x) < 2.1f && Mathf.Abs(orig.z - playerRoom.z) < 3.2f
            && orig.y > playerRoom.y - 0.4f && orig.y < playerRoom.y + 3.2f;
        float W(Vector3 world, bool ext)
        {
            var o = world - off;                          // position dans la vraie résidence
            if (InPlayerRoom(o)) return 0f;
            if (ext) return 0.05f;
            float fl = Mathf.Clamp01((o.y - L1.y) / 7f);
            float depth = Mathf.Clamp01((HalfX - o.x) / (2f * HalfX));
            float wing = o.z > CorrN + RoomDepth + 1f ? 0.25f : 0f;
            return Mathf.Clamp01(0.05f + depth * 0.5f + fl * 0.3f + wing + Rand(-0.08f, 0.08f));
        }

        var flesh = OrganicMaterial();
        int swapped = 0, tilted = 0;
        foreach (var (go, ext) in clones)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                float w = W(r.bounds.center, ext);
                int layer = r.gameObject.layer;
                float p = layer == _layerGround ? (w - 0.5f) * 0.8f : layer == _layerWalls ? (w - 0.4f) : (w - 0.25f) * 1.3f;
                if (Rand(0f, 1f) < p)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = flesh;
                    r.sharedMaterials = mats;
                    swapped++;
                }
            }
            // Meubles (enfants directs des dossiers « Props » des étages) : penchés, enfoncés, déformés.
            // (Les couches Unity ne sont pas fiables dans la scène : on s'appuie sur la hiérarchie.)
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.parent == null || t.parent.name != "Props") continue;
                if (t.GetComponentInChildren<Light>(true) != null) continue;  // lampes : traitées plus bas
                if (t.GetComponentInChildren<Door>(true) != null || t.GetComponentInParent<Door>(true) != null) continue; // les portes doivent encore tourner
                float w = W(t.position, ext);
                if (Rand(0f, 1f) > (w - 0.5f) * 1.2f) continue;
                t.rotation = Quaternion.Euler(Rand(-22f, 22f), 0f, Rand(-22f, 22f)) * t.rotation;
                t.position -= Vector3.up * Rand(0f, 0.3f);
                if (Rand(0f, 1f) < 0.4f) t.localScale = Vector3.Scale(t.localScale, new Vector3(Rand(0.85f, 1.15f), Rand(0.7f, 1.3f), Rand(0.85f, 1.15f)));
                tilted++;
            }
        }

        // Lumières : de plus en plus faibles, rouges, vacillantes ; certaines éteintes
        foreach (var l in rep.GetComponentsInChildren<Light>(true))
        {
            float w = W(l.transform.position, false);
            if (InPlayerRoom(l.transform.position - off)) { l.color = new Color(1f, 0.88f, 0.7f); continue; } // la chambre : exactement comme chez soi
            l.intensity *= Mathf.Lerp(0.9f, 0.3f, w);
            l.color = Color.Lerp(l.color, new Color(1f, 0.32f, 0.22f), w * 0.8f);
            if (w > 0.45f && Rand(0f, 1f) < 0.5f && l.GetComponent<LightFlicker>() == null) l.gameObject.AddComponent<LightFlicker>().strength = Mathf.Lerp(0.3f, 0.8f, w);
            if (w > 0.75f && Rand(0f, 1f) < 0.35f) l.enabled = false;
        }

        // Gaine de l'ascenseur (non copiée) : remplie de chair, du rez-de-chaussée au toit
        Box(rep, "Gaine_Chair", new Vector3(ElevRect.xMin, L1.y - Slab, ElevRect.yMin) + off, new Vector3(ElevRect.xMax, _levels[3].y + _levels[3].h + Slab, ElevRect.yMax) + off, flesh, _layerWalls);

        Physics.SyncTransforms();
        var D = new LevelDef { number = -10, y = ReplicaGround, h = 14f, root = rep, props = Child(rep, "Chair"), markers = L.markers };

        // 4) La chair gagne l'intérieur : poches au sol, filaments au plafond, excroissances sur les murs
        int grown = 0;
        int solid = (1 << _layerGround) | (1 << _layerWalls);
        var areas = new[] { Rect.MinMaxRect(-HalfX + 0.5f, CorrS - RoomDepth + 0.5f, HalfX - 0.5f, CorrN + RoomDepth - 0.5f), Rect.MinMaxRect(WX0 + 0.5f, WZ0 + 0.5f, WX1 - 0.5f, WZ1 - 0.5f) };
        foreach (var n in new[] { 1, 2, 3 })
        {
            float fy = _levels[n].y;
            for (int k = 0; k < 110; k++)
            {
                var a = areas[k % 3 == 0 ? 1 : 0];
                var o = new Vector3(Rand(a.xMin, a.xMax), fy + 1.5f, Rand(a.yMin, a.yMax));
                var p = o + off;
                float w = W(p, false);
                if (InPlayerRoom(o) || Rand(0f, 1f) > (w - 0.35f) * 1.3f) continue;
                switch (k % 3)
                {
                    case 0:
                        if (Physics.Raycast(p, Vector3.down, out var hd, 2f, solid, QueryTriggerInteraction.Ignore)) { OrganicPod(D, hd.point, w > 0.6f && grown % 3 == 0); grown++; }
                        break;
                    case 1:
                        if (Physics.Raycast(p, Vector3.up, out var hu, 2.5f, solid, QueryTriggerInteraction.Ignore))
                        {
                            float len = Rand(0.5f, 1.6f);
                            Cylinder(D.props, "Filament", hu.point - Vector3.up * (len * 0.5f), Rand(0.03f, 0.09f), len, Quaternion.identity, flesh, false);
                            grown++;
                        }
                        break;
                    default:
                        var dir = Quaternion.Euler(0f, Rand(0f, 360f), 0f) * Vector3.forward;
                        if (Physics.Raycast(p, dir, out var hw, 3f, solid, QueryTriggerInteraction.Ignore))
                        {
                            var bump = Sphere(D.props, "Excroissance", hw.point, new Vector3(Rand(0.8f, 1.8f), Rand(0.8f, 1.6f), 0.35f), flesh);
                            bump.transform.rotation = Quaternion.LookRotation(hw.normal);
                            grown++;
                        }
                        break;
                }
            }
        }

        // 5) Le « parc » devant : allée, lampadaires et arbres de chair
        float doorX = HalfX + 0.2f + off.x, doorZ = ExitZ + off.z;
        var path = Mat("Exterieur_Allee", Color.white);
        Box(rep, "Allee_Replique", new Vector3(doorX + 2.5f, ReplicaGround, doorZ - 1.1f), new Vector3(C.x + 40f, ReplicaGround + 0.03f, doorZ + 1.1f), path, _layerGround);
        var bulb = GlowMat("Ampoule_Organique", new Color(1f, 0.72f, 0.4f), 1.6f);
        for (float x = doorX + 6f; x < C.x + 38f; x += 8f)
        {
            var b = new Vector3(x, ReplicaGround, doorZ + 1.9f);
            // Copie du lampadaire du parc (Poly Haven), mais en chair et penché, la lanterne gonflée d'une lueur
            var lamp = CaveProp(D, "street_lamp_01", b, Rand(0f, 360f), new Vector3(0.7f, 3.8f, 0.7f));
            Vector3 top;
            if (lamp != null)
            {
                lamp.name = "Lampadaire_Chair";
                foreach (var r in lamp.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int k = 0; k < ms.Length; k++)
                        ms[k] = ms[k] != null && (ms[k].name.Contains("bulb") || ms[k].name.Contains("glass")) ? bulb : flesh;
                    r.sharedMaterials = ms;
                }
                float height = TryBounds(lamp, out var lb) ? lb.max.y - b.y : 3.8f;
                var tilt = Quaternion.AngleAxis(Rand(4f, 11f), Quaternion.Euler(0f, Rand(0f, 360f), 0f) * Vector3.forward);
                lamp.transform.rotation = tilt * lamp.transform.rotation;
                lamp.transform.position = b + tilt * (lamp.transform.position - b);
                top = b + tilt * (Vector3.up * (height - 0.45f));
                var trunk = new GameObject("Lampadaire_Chair_Pied");
                trunk.transform.SetParent(D.props, false);
                trunk.transform.SetPositionAndRotation(b, tilt);
                trunk.layer = _layerFurniture;
                var cc = trunk.AddComponent<CapsuleCollider>();
                cc.radius = 0.14f; cc.height = 3.5f; cc.center = Vector3.up * 1.75f;
                var hb = lamp.AddComponent<Heartbeat>();
                hb.bpm = Rand(30f, 45f); hb.amplitude = 0.02f; hb.phase = Rand(0f, 1f);
                NonStatic(lamp);
            }
            else
            {
                var mid = b + new Vector3(Rand(-0.25f, 0.25f), 1.7f, Rand(-0.25f, 0.25f));
                top = mid + new Vector3(0f, 1.6f, -0.5f);
                Cylinder(D.props, "Lampadaire_Tige", (b + mid) * 0.5f, 0.11f, Vector3.Distance(b, mid), Quaternion.FromToRotation(Vector3.up, (mid - b).normalized), flesh, true);
                Cylinder(D.props, "Lampadaire_Tige", (mid + top) * 0.5f, 0.08f, Vector3.Distance(mid, top), Quaternion.FromToRotation(Vector3.up, (top - mid).normalized), flesh, false);
                Sphere(D.props, "Lampadaire_Bulbe", top, new Vector3(0.38f, 0.5f, 0.38f), bulb);
                top -= Vector3.up * 0.3f;
            }
            var l = PointLight(D, top, 9f, D.props);
            l.color = new Color(1f, 0.7f, 0.45f); l.intensity = 0.9f;
        }
        int trees = 0;
        for (int tries = 0; tries < 200 && trees < 11; tries++)
        {
            var p = new Vector3(Rand(C.x - 30f, C.x + 36f), ReplicaGround, Rand(C.z - 22f, C.z + 22f));
            var o = p - off;
            if (o.x > -27f && o.x < 24f && o.z > CorrS - RoomDepth - 2.5f && o.z < WZ1 + 2.5f) continue; // pas dans la résidence
            if (Mathf.Abs(p.z - doorZ) < 4f && p.x > doorX) continue;                                   // pas sur l'allée
            FleshTree(D, p);
            if (trees == 0)   // vue d'ensemble du premier arbre, depuis un point dégagé
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI / 4f;
                    var eye = p + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 9f;
                    Physics.SyncTransforms();
                    bool blocked = Physics.CheckSphere(eye + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore)
                        || Physics.Linecast(eye + Vector3.up * 1.6f, p + Vector3.up * 1.6f + (eye - p).normalized * 0.8f, ~0, QueryTriggerInteraction.Ignore);
                    if (blocked && k < 7) continue;   // faute de mieux, la dernière direction
                    CaveView(D, "Vue_Arbre_Chair", eye, new Vector3(p.x, eye.y, p.z));
                    break;
                }
            trees++;
        }

        // Repères
        var roomCopy = playerRoom + off;
        if (pj != null) Marker(D, "Chambre_Joueur_Replique", roomCopy, Color.cyan);
        Marker(D, "Entree_-10 (bouche du tunnel)", new Vector3(C.x + 38f, ReplicaGround, C.z), Color.magenta);
        CaveView(D, "Vue_Replique_Arrivee", new Vector3(C.x + 37f, ReplicaGround + 0.2f, C.z + 1f), new Vector3(off.x, ReplicaGround + 5f, off.z + 4f));
        CaveView(D, "Vue_Replique_Facade", new Vector3(doorX + 9f, ReplicaGround + 0.2f, doorZ - 7f), new Vector3(doorX - 4f, ReplicaGround + 4f, doorZ + 2f));
        if (pj != null) CaveView(D, "Vue_Replique_Chambre", roomCopy + new Vector3(0f, 0f, 0f), roomCopy + Vector3.forward * 2f);
        if (pj != null) BuildRoomBelowRoom(D, rep, roomCopy, flesh); // easter egg : la trappe de la chambre
        Debug.Log($"[EchoesMap] -10 : réplique de la résidence ({clones.Count} morceaux copiés, {swapped} surfaces en chair, {tilted} meubles déformés, {grown} excroissances, {trees} arbres de chair).");
    }

    /// Arbre de chair : un arbre carquois Poly Haven (tronc fourchu, couronnes en rosettes) recouvert de chair qui respire.
    /// Les rosettes de feuilles deviennent des grappes de tentacules plus sombres ; une lueur couve dans certaines couronnes.
    static readonly string[] FleshTreeModels = { "quiver_tree_01", "quiver_tree_02", "dead_quiver_trunk" };
    static void FleshTree(LevelDef D, Vector3 foot)
    {
        var mat = OrganicMaterial();
        var leaves = FleshLeafMaterial(mat);
        string id = FleshTreeModels[_rng.Next(FleshTreeModels.Length)];
        float h = id == "dead_quiver_trunk" ? Rand(3.5f, 5f) : Rand(4.5f, 7f);
        var t = InstantiateAt(D, PolyHavenModels.FbxPath(id), foot + Vector3.down * 0.1f, Rand(0f, 360f), new Vector3(h * 1.2f, h, h * 1.2f));
        if (t == null) { FleshTreePrimitive(D, foot, mat); return; }
        t.name = "Arbre_Chair_" + id;
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials;
            for (int k = 0; k < ms.Length; k++)
                ms[k] = ms[k] != null && ms[k].name.Contains("leaf") ? leaves : mat;
            r.sharedMaterials = ms;
        }
        // Le tronc arrête le joueur (pas les branches)
        var trunk = new GameObject("Arbre_Chair_Tronc");
        trunk.transform.SetParent(D.props, false);
        trunk.transform.position = foot;
        trunk.layer = _layerFurniture;
        var cap = trunk.AddComponent<CapsuleCollider>();
        cap.radius = 0.35f; cap.height = h * 0.6f; cap.center = new Vector3(0f, h * 0.3f, 0f);
        var hb = t.AddComponent<Heartbeat>();
        hb.bpm = Rand(25f, 40f); hb.amplitude = 0.015f; hb.phase = Rand(0f, 1f);
        NonStatic(t);
        if (_rng.NextDouble() < 0.5 && TryWorldBounds(t.transform, out var b))
        {
            var l = PointLight(D, new Vector3(foot.x, b.max.y - h * 0.25f, foot.z), 7f, D.props);
            l.color = new Color(1f, 0.3f, 0.12f); l.intensity = 0.5f;
        }
    }

    static Material FleshLeafMaterial(Material flesh)
    {
        string path = $"{MatFolder}/Organique_Tentacules.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(flesh); AssetDatabase.CreateAsset(m, path); }
        m.shader = flesh.shader;
        if (m.HasProperty("_FleshColor")) m.SetColor("_FleshColor", new Color(0.42f, 0.14f, 0.15f));
        if (m.HasProperty("_DeepColor")) m.SetColor("_DeepColor", new Color(0.14f, 0.03f, 0.05f));
        if (m.HasProperty("_VeinScale")) m.SetFloat("_VeinScale", 0.8f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Repli si les modèles manquent : tronc tordu en deux segments, couronne de masses organiques, une poche qui luit parfois.
    static void FleshTreePrimitive(LevelDef D, Vector3 foot, Material mat)
    {
        float h = Rand(3.5f, 6f);
        var mid = foot + new Vector3(Rand(-0.6f, 0.6f), h * 0.55f, Rand(-0.6f, 0.6f));
        var top = mid + new Vector3(Rand(-0.8f, 0.8f), h * 0.45f, Rand(-0.8f, 0.8f));
        Cylinder(D.props, "Arbre_Chair_Tronc", (foot + mid) * 0.5f, Rand(0.28f, 0.4f), Vector3.Distance(foot, mid) + 0.3f, Quaternion.FromToRotation(Vector3.up, (mid - foot).normalized), mat, true);
        Cylinder(D.props, "Arbre_Chair_Tronc", (mid + top) * 0.5f, Rand(0.18f, 0.26f), Vector3.Distance(mid, top) + 0.3f, Quaternion.FromToRotation(Vector3.up, (top - mid).normalized), mat, false);
        int blobs = _rng.Next(3, 6);
        for (int i = 0; i < blobs; i++)
        {
            var at = top + new Vector3(Rand(-1.3f, 1.3f), Rand(-0.6f, 0.9f), Rand(-1.3f, 1.3f));
            float s = Rand(1.2f, 2.4f);
            var blob = Sphere(D.props, "Arbre_Chair_Masse", at, new Vector3(s, s * Rand(0.7f, 1f), s), mat);
            if (i == 0)
            {
                var hb = blob.AddComponent<Heartbeat>();
                hb.bpm = Rand(25f, 40f); hb.amplitude = 0.04f; hb.phase = Rand(0f, 1f);
                NonStatic(blob);
            }
        }
        if (_rng.NextDouble() < 0.5)
        {
            var l = PointLight(D, top + Vector3.down * 0.8f, 6f, D.props);
            l.color = new Color(1f, 0.3f, 0.12f); l.intensity = 0.4f;
            Sphere(D.props, "Arbre_Chair_Lueur", top + Vector3.down * 0.8f, Vector3.one * 0.5f, GlowMat("Poche_Lueur", new Color(1f, 0.35f, 0.1f), 1.4f));
        }
    }

    static bool TryWorldBounds(Transform t, out Bounds b)
    {
        b = default;
        bool any = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
        {
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        foreach (var c in t.GetComponentsInChildren<Collider>(true))
        {
            if (c.isTrigger) continue;
            if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
        }
        return any;
    }
}
