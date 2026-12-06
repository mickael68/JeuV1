// Easter egg : « le Sous-sol 0 », l'envers du jeu.
// Au bout de la boucle des chambres (-10), la trappe de la dernière chambre finit par lâcher : on tombe dans
// la chambre du joueur… qui n'est qu'un décor en contreplaqué au milieu d'un plateau de tournage.
// Projecteurs, caméra sur rails, maquettes des niveaux, décors en attente, loge de « l'étudiant ».
// La porte SORTIE ramène à la chambre du début du jeu.
// Bloc à part sous la racine (sa propre scène de zone), sans zone d'étage : le mode dev ne le montre pas.

using System.Collections.Generic;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    static readonly Vector3 PlateauSet = new Vector3(-130f, -50f, 0f);  // sol du décor (centre de la chambre-décor)
    const float PlateauRiser = 0.35f;                                         // estrade sous le décor

    /// Construit le plateau ; renvoie le repère de la chambre-décor (centre au sol, même orientation que la vraie chambre).
    static Vector3 BuildPlateau(LevelDef D, Bounds room, Vector3 center, List<Transform> doors, List<Transform> singles,
        Material flesh, Material floorMat, Material wallMat)
    {
        var mapRoot = D.root; // bloc propre, enfant direct de ECHOES_MAP → sa propre scène de zone
        while (mapRoot.parent != null && mapRoot.name != RootName) mapRoot = mapRoot.parent;
        var root = new GameObject("Plateau_Sous-sol_0").transform;
        root.SetParent(mapRoot, false);
        root.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
        var P = new LevelDef
        {
            number = 0, name = "Sous-sol 0", y = PlateauSet.y, h = 13f,
            lightColor = new Color(1f, 0.92f, 0.8f), lightIntensity = 1f,
            root = root, props = Child(root, "Props"), markers = Child(root, "Marqueurs"),
        };
        var S = PlateauSet;
        var off = S - center;                         // vraie chambre → décor
        float H = room.size.y;                        // hauteur des murs du décor = hauteur sous plafond
        float yF = S.y - PlateauRiser;                // sol du plateau

        var ply = Mat("Contreplaque", new Color(0.72f, 0.6f, 0.45f));
        var stud = Mat("Tasseau", new Color(0.6f, 0.48f, 0.33f));
        var black = Mat("Plateau_Noir", new Color(0.02f, 0.02f, 0.022f), 0.05f);
        var stageFloor = Mat("Plateau_Sol", new Color(0.2f, 0.2f, 0.21f), 0.25f);
        var metal = Mat("Plateau_Metal", new Color(0.12f, 0.12f, 0.13f), 0.6f);
        var canvas = Mat("Toile_Sac", new Color(0.32f, 0.28f, 0.2f));
        var tapeY = Mat("Scotch_Jaune", new Color(0.95f, 0.8f, 0.1f), 0.3f);
        var tapeB = Mat("Scotch_Bleu", new Color(0.15f, 0.35f, 0.9f), 0.3f);
        var cable = Mat("Cable_Noir", new Color(0.03f, 0.03f, 0.03f), 0.4f);
        if (wallMat == null) wallMat = Mat("Mur_Decor", new Color(0.82f, 0.8f, 0.74f));
        if (floorMat == null) floorMat = Mat("Sol_Decor", new Color(0.45f, 0.36f, 0.27f));

        // ── Où est la porte ? Le côté opposé reste ouvert, face aux caméras ──
        Vector3 doorDir = Vector3.forward;
        if (doors.Count > 0 && TryWorldBounds(doors[0], out var db0))
        {
            var d = db0.center - center;
            float ex = room.extents.x, ez = room.extents.z;
            doorDir = Mathf.Abs(d.x) / ex > Mathf.Abs(d.z) / ez ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));
        }
        var f = -doorDir;                             // vers le plateau (côté ouvert)
        var r = Vector3.Cross(Vector3.up, f);         // à droite quand on regarde le décor depuis la caméra… vu du décor
        float halfF = Mathf.Abs(Vector3.Dot(room.extents, f)), halfR = Mathf.Abs(Vector3.Dot(room.extents, r));
        var setC = new Vector3(room.center.x, center.y, room.center.z) + off; // centre de l'emprise du décor (au sol)
        Vector3 Loc(float rr, float ff, float y) => new Vector3(setC.x, yF + y, setC.z) + r * rr + f * ff;
        void BoxL(string n, float r0, float f0, float y0, float r1, float f1, float y1, Material m, int layer)
        {
            var a = Loc(r0, f0, y0); var b = Loc(r1, f1, y1);
            Box(root, n, Vector3.Min(a, b), Vector3.Max(a, b), m, layer);
        }
        float Yaw(Vector3 dir) => Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z)).eulerAngles.y;
        // Certains modèles sont enregistrés au centimètre : CaveProp bute sur sa taille minimale (1 cm), on termine l'ajustement ici
        GameObject PropFit(string id, Vector3 floor, float yaw, Vector3 fit, bool col = false)
        {
            var go = CaveProp(P, id, floor, yaw, fit, col);
            if (go != null && TryBounds(go, out var pb))
            {
                float k = Mathf.Min(fit.x / Mathf.Max(pb.size.x, 1e-5f), fit.y / Mathf.Max(pb.size.y, 1e-5f), fit.z / Mathf.Max(pb.size.z, 1e-5f));
                if (k > 1.5f) { go.transform.localScale *= k; Ground(go, floor); }
            }
            return go;
        }

        // ── Le hangar : murs et plafond noirs, sol béton ──
        float back = -(halfF + 6f), front = halfF + 17f, side = 12.5f, top = 9.5f;
        BoxL("Plateau_Sol", -side, back, -0.3f, side, front, 0f, stageFloor, _layerGround);
        BoxL("Plateau_Plafond", -side, back, top, side, front, top + 0.3f, black, _layerWalls);
        BoxL("Plateau_Mur", -side - 0.4f, back, 0f, -side, front, top, black, _layerWalls);
        BoxL("Plateau_Mur", side, back, 0f, side + 0.4f, front, top, black, _layerWalls);
        BoxL("Plateau_Mur", -side, back - 0.4f, 0f, side, back, top, black, _layerWalls);
        // Mur du fond avec la porte SORTIE
        const float exitW = 1.1f, exitH = 2.3f;
        BoxL("Plateau_Mur", -side, front, 0f, -exitW, front + 0.4f, top, black, _layerWalls);
        BoxL("Plateau_Mur", exitW, front, 0f, side, front + 0.4f, top, black, _layerWalls);
        BoxL("Plateau_Mur", -exitW, front, exitH, exitW, front + 0.4f, top, black, _layerWalls);

        // ── L'estrade et le décor de la chambre ──
        var rm = room; rm.center += off;
        Box(root, "Estrade", new Vector3(rm.min.x - 0.6f, yF, rm.min.z - 0.6f), new Vector3(rm.max.x + 0.6f, S.y, rm.max.z + 0.6f), ply, _layerGround);
        Box(root, "Decor_Sol", new Vector3(rm.min.x, S.y, rm.min.z), new Vector3(rm.max.x, S.y + 0.01f, rm.max.z), floorMat, _layerGround);

        // Meubles de la vraie chambre, recopiés (comme pour la boucle : ce qui tient dans la pièce)
        var set = Child(root, "Decor_Chambre");
        int copied = 0;
        foreach (var t in singles)
        {
            var rd = t.GetComponent<Renderer>();
            if (rd == null || t.GetComponent<Light>() != null) continue;
            var b = rd.bounds;
            bool inside = b.min.x > room.min.x + 0.05f && b.max.x < room.max.x - 0.05f && b.min.z > room.min.z + 0.05f && b.max.z < room.max.z - 0.05f
                && b.min.y > room.min.y - 0.05f && b.max.y < room.max.y - 0.05f;
            if (!inside) continue;
            var go = Object.Instantiate(t.gameObject, set);
            for (int i = go.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
            go.name = t.name;
            go.transform.SetPositionAndRotation(t.position + off, t.rotation);
            go.transform.localScale = t.lossyScale;
            // Maillage animé (os restés dans la vraie chambre, donc dans une autre scène) : on le fige en maillage simple
            if (go.TryGetComponent<SkinnedMeshRenderer>(out var smr) && rd is SkinnedMeshRenderer src)
            {
                var baked = new Mesh { name = t.name + "_fige" };
                src.BakeMesh(baked, true);   // repère du rendu, échelle comprise, sans rotation ni position
                var vs = baked.vertices; var ns = baked.normals;
                for (int i = 0; i < vs.Length; i++)
                    vs[i] = go.transform.InverseTransformPoint(src.transform.position + off + src.transform.rotation * vs[i]);
                for (int i = 0; i < ns.Length; i++)
                    ns[i] = go.transform.InverseTransformDirection(src.transform.rotation * ns[i]).normalized;
                baked.vertices = vs; if (ns.Length == vs.Length) baked.normals = ns;
                baked.RecalculateBounds();
                if (baked.bounds.size.magnitude * go.transform.lossyScale.magnitude > 20f)
                {
                    Debug.LogWarning($"[EchoesMap] Sous-sol 0 : « {t.name} » mal figé ({baked.bounds.size}), retiré du décor.");
                    Object.DestroyImmediate(go); continue;
                }
                var mats = smr.sharedMaterials;
                Object.DestroyImmediate(smr);
                go.AddComponent<MeshFilter>().sharedMesh = baked;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            }
            copied++;
        }
        foreach (var t in doors)
        {
            var go = Object.Instantiate(t.gameObject, set);
            go.name = t.name;
            go.transform.SetPositionAndRotation(t.position + off, t.rotation);
            go.transform.localScale = t.lossyScale;
            var dd = go.GetComponent<Door>(); if (dd != null) { dd.locked = false; dd.requiredKeyId = ""; dd.requiresPower = false; }
        }

        // Murs du décor : face peinte côté chambre, contreplaqué et tasseaux derrière, jambes de force et sacs de sable
        void Flat(Vector3 n, float half, float len, List<(float a, float b, float h)> holes)
        {
            var t = Vector3.Cross(Vector3.up, n);
            var basePt = new Vector3(rm.center.x, S.y, rm.center.z) + n * half;
            var rot = Quaternion.LookRotation(n, Vector3.up);
            var cuts = new List<(float a, float b, float y0)>();
            float cur = -len / 2;
            holes.Sort((x, y) => x.a.CompareTo(y.a));
            foreach (var h in holes) { cuts.Add((cur, h.a, 0f)); cuts.Add((h.a, h.b, h.h)); cur = h.b; }
            cuts.Add((cur, len / 2, 0f));
            foreach (var (a, b, y0) in cuts)
            {
                if (b - a < 0.01f || H - y0 < 0.01f) continue;
                var mid = basePt + t * ((a + b) / 2) + Vector3.up * ((y0 + H) / 2);
                Cube(set, "Decor_Mur", mid + n * 0.02f, new Vector3(b - a, H - y0, 0.04f), rot, wallMat, true, _layerWalls);
                Cube(set, "Decor_Contreplaque", mid + n * 0.0525f, new Vector3(b - a, H - y0, 0.025f), rot, ply, false, -1);
            }
            for (float s = -len / 2 + 0.05f; s <= len / 2; s += 0.6f)          // tasseaux verticaux
                Cube(set, "Tasseau", basePt + t * s + n * 0.09f + Vector3.up * (H / 2), new Vector3(0.045f, H, 0.07f), rot, stud, false, -1);
            Cube(set, "Tasseau", basePt + n * 0.09f + Vector3.up * (H - 0.03f), new Vector3(len, 0.06f, 0.07f), rot, stud, false, -1);
            for (float s = -len / 2 + 0.6f; s < len / 2 - 0.3f; s += 1.8f)      // jambes de force
            {
                var topP = basePt + t * s + n * 0.12f + Vector3.up * (H * 0.72f);
                var foot = basePt + t * s + n * 1.45f;
                var dir = topP - foot;
                Cube(set, "Jambe_De_Force", (topP + foot) / 2, new Vector3(0.045f, dir.magnitude, 0.07f), Quaternion.LookRotation(t, dir.normalized), stud, false, -1);
                Cube(set, "Sac_De_Sable", foot + Vector3.up * 0.08f + n * 0.1f, new Vector3(0.38f, 0.16f, 0.26f), rot * Quaternion.Euler(0f, Rand(-10f, 10f), 0f), canvas, true, _layerFurniture);
            }
        }
        foreach (var n in new[] { doorDir, r, -r })
        {
            float half = Mathf.Abs(Vector3.Dot(room.extents, n));
            float len = Mathf.Abs(Vector3.Dot(room.size, Vector3.Cross(Vector3.up, n))) + (n == doorDir ? 0f : 0.13f);
            var holes = new List<(float a, float b, float h)>();
            if (n == doorDir)
                foreach (var t in doors)
                    if (TryWorldBounds(t, out var b))
                    {
                        var tt = Vector3.Cross(Vector3.up, n);
                        float c0 = Vector3.Dot(b.min - center, tt), c1 = Vector3.Dot(b.max - center, tt);
                        float roomC = Vector3.Dot(room.center - center, tt);
                        holes.Add((Mathf.Min(c0, c1) - roomC, Mathf.Max(c0, c1) - roomC, Mathf.Min(H, b.max.y - room.min.y + 0.02f)));
                    }
            Flat(n, half, len, holes);
        }

        // ── Lumières : deux projecteurs sur pied face au décor, une rampe au-dessus, le reste dans le noir ──
        Light Spot(Vector3 pos, Vector3 target, Color c, float intensity, float range, float angle, bool shadows)
        {
            var go = new GameObject("Projecteur");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot; l.color = c; l.intensity = intensity; l.range = range; l.spotAngle = angle;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }
        var warm = new Color(1f, 0.9f, 0.76f);
        var aim = new Vector3(setC.x, S.y + 1.1f, setC.z);
        foreach (float s in new[] { -1f, 1f })
        {
            var foot = Loc(s * (halfR + 3.4f), halfF + 4f, 0f);                // trois projecteurs sur pied (modèle groupé, ~4,5 m de large)
            CaveProp(P, "flood_lights", foot, Yaw(aim - foot), new Vector3(5f, 1.9f, 5f), true);
            Spot(foot + Vector3.up * 1.9f, aim, warm, s < 0 ? 14f : 9f, 26f, 72f, s < 0);
        }
        // Lampes de service, faibles, pour qu'on devine le hangar autour
        foreach (var (lr, lf) in new[] { (-side * 0.55f, back * 0.5f), (side * 0.55f, back * 0.5f), (-side * 0.55f, front * 0.55f), (side * 0.55f, front * 0.55f), (0f, front * 0.8f) })
        {
            var lp = Loc(lr, lf, top - 2.2f);
            var sl = PointLight(P, lp + Vector3.down * 0.3f, 11f, root);
            sl.color = new Color(1f, 0.82f, 0.6f); sl.intensity = 0.9f;
            CaveProp(P, "caged_hanging_light", lp, 0f, new Vector3(0.3f, 0.4f, 0.3f));
            BoxL("Suspente", lr - 0.01f, lf - 0.01f, top - 1.8f, lr + 0.01f, lf + 0.01f, top, metal, -1);
        }
        for (int i = -1; i <= 1; i++)                                      // rampe : poutres et projecteurs vers le bas
        {
            BoxL("Rampe", -halfR - 2f, i * 1.6f - 0.06f, 8.4f, halfR + 2f, i * 1.6f + 0.06f, 8.55f, metal, -1);
            Spot(Loc(i * 1.5f, i * 1.6f, 8.3f), Loc(i * 0.8f, 0f, 0f) + Vector3.up * PlateauRiser, warm, 4f, 14f, 60f, false);
        }
        BoxL("Rampe_Suspente", -0.04f, -0.04f, 8.55f, 0.04f, 0.04f, top, metal, -1);

        // ── Caméra sur trépied, rails de travelling, régie vidéo, fauteuils ──
        float camF = halfF + 6f;
        var head = Loc(0f, camF, 1.35f);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f * Mathf.Deg2Rad;
            var footP = Loc(Mathf.Cos(a) * 0.5f, camF + Mathf.Sin(a) * 0.5f, 0f);
            var dir = head - footP;
            Cube(root, "Trepied", (head + footP) / 2, new Vector3(0.035f, dir.magnitude, 0.035f), Quaternion.FromToRotation(Vector3.up, dir.normalized), metal, false, -1);
        }
        PropFit("vintage_video_camera", head, Yaw(-f) - 90f, new Vector3(0.45f, 0.45f, 0.7f));
        foreach (float s in new[] { -0.32f, 0.32f })
            BoxL("Rail_Travelling", -3.6f, camF + s - 0.02f, 0f, 3.6f, camF + s + 0.02f, 0.05f, metal, -1);
        for (float x = -3.4f; x <= 3.5f; x += 0.7f)
            BoxL("Traverse", x - 0.05f, camF - 0.45f, 0f, x + 0.05f, camF + 0.45f, 0.03f, stud, -1);

        var desk = CaveProp(P, "metal_office_desk", Loc(halfR + 5f, camF + 1.8f, 0f), Yaw(-f), new Vector3(1.4f, 0.8f, 0.7f), true);
        if (desk != null && TryBounds(desk, out var deskB))
            foreach (float s in new[] { -0.35f, 0.35f })
                CaveProp(P, "television_02", new Vector3(deskB.center.x, deskB.max.y, deskB.center.z) + r * s, Yaw(f), new Vector3(0.5f, 0.42f, 0.4f));
        var monitorGlow = PointLight(P, Loc(halfR + 5f, camF + 1.4f, 1.2f), 3f, root);
        monitorGlow.color = new Color(0.55f, 0.7f, 1f); monitorGlow.intensity = 0.6f;

        void DirectorChair(Vector3 foot, Vector3 facing, string label)
        {
            var rot = Quaternion.LookRotation(facing);
            var right = rot * Vector3.right;
            var fabric = Mat("Toile_Fauteuil", new Color(0.08f, 0.08f, 0.09f), 0.1f);
            var wood = Mat("Bois_Fauteuil", new Color(0.35f, 0.24f, 0.15f), 0.3f);
            foreach (float s in new[] { -1f, 1f })
            {
                Cube(root, "Fauteuil_Pied", foot + right * (s * 0.25f) + Vector3.up * 0.25f, new Vector3(0.03f, 0.62f, 0.03f), rot * Quaternion.Euler(28f, 0f, 0f), wood, false, -1);
                Cube(root, "Fauteuil_Pied", foot + right * (s * 0.25f) + Vector3.up * 0.25f, new Vector3(0.03f, 0.62f, 0.03f), rot * Quaternion.Euler(-28f, 0f, 0f), wood, false, -1);
                Cube(root, "Fauteuil_Montant", foot + right * (s * 0.25f) - facing * 0.2f + Vector3.up * 0.75f, new Vector3(0.03f, 0.55f, 0.03f), rot, wood, false, -1);
            }
            Cube(root, "Fauteuil_Assise", foot + Vector3.up * 0.47f, new Vector3(0.5f, 0.02f, 0.4f), rot, fabric, true, _layerFurniture);
            var backC = foot - facing * 0.21f + Vector3.up * 0.86f;
            Cube(root, "Fauteuil_Dossier", backC, new Vector3(0.52f, 0.2f, 0.02f), rot, fabric, false, -1);
            PlaqueBig(P, label, backC - facing * 0.015f, -facing, 0.0042f, 0.36f, 0.07f);
        }
        DirectorChair(Loc(halfR + 3.4f, camF + 2.4f, 0f), -f, "RÉALISATEUR");
        DirectorChair(Loc(halfR + 2.5f, camF + 2.6f, 0f), -f, "SCRIPTE");
        CaveProp(P, "folding_wooden_stool", Loc(halfR + 6.4f, camF + 2.6f, 0f), Rand(0f, 360f), new Vector3(0.4f, 0.5f, 0.4f), true);

        // Clap posé sur l'assise du réalisateur
        var clapC = Loc(halfR + 3.4f, camF + 2.4f, 0.49f);
        var clapRot = Quaternion.LookRotation(Vector3.up, -f) ;
        Cube(root, "Clap", clapC, new Vector3(0.3f, 0.24f, 0.02f), clapRot, Mat("Clap_Ardoise", new Color(0.05f, 0.05f, 0.05f), 0.3f), false, -1);
        var txt = new GameObject("Texte_Clap");
        txt.transform.SetParent(root, false);
        txt.transform.SetPositionAndRotation(clapC + Vector3.up * 0.012f, Quaternion.LookRotation(Vector3.down, -f));
        var tm = txt.AddComponent<TextMesh>();
        tm.text = "THE ECHOES BELOW\nSC. 1    PRISE 47\nINT. CHAMBRE — NUIT";
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.fontSize = 96; tm.characterSize = 0.0028f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.9f, 0.9f, 0.85f);
        if (tm.font != null) txt.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(tm.font);

        // Marques au sol devant le décor, câbles vers le groupe électrogène
        void Mark(Vector3 p, Material m)
        {
            Cube(root, "Marque_Sol", p + Vector3.up * 0.002f, new Vector3(0.3f, 0.003f, 0.05f), Quaternion.Euler(0f, Yaw(f), 0f), m, false, -1);
            Cube(root, "Marque_Sol", p + Vector3.up * 0.002f, new Vector3(0.05f, 0.003f, 0.3f), Quaternion.Euler(0f, Yaw(f), 0f), m, false, -1);
        }
        Mark(Loc(-0.6f, halfF + 1.2f, 0f), tapeY); Mark(Loc(0.7f, halfF + 1.6f, 0f), tapeB); Mark(Loc(0f, halfF + 2.6f, 0f), tapeY);
        var gen = Loc(-halfR - 7f, camF + 3f, 0f);
        CaveProp(P, "portable_generator", gen, Yaw(f), new Vector3(0.9f, 0.7f, 0.6f), true);
        void Cable(params Vector3[] pts)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                var a = pts[i] + Vector3.up * 0.015f; var b = pts[i + 1] + Vector3.up * 0.015f;
                Cube(root, "Cable", (a + b) / 2, new Vector3(0.03f, 0.03f, (b - a).magnitude + 0.02f), Quaternion.LookRotation(b - a), cable, false, -1);
            }
        }
        foreach (float s in new[] { -1f, 1f })
            Cable(gen, Loc(-halfR - 3f, camF + 1.5f, 0f), Loc(s * (halfR + 2f), halfF + 5f, 0f), Loc(s * (halfR + 3.4f), halfF + 4.2f, 0f));
        Cable(gen, Loc(-halfR - 2f, camF + 3.6f, 0f), Loc(halfR + 4.6f, camF + 1.5f, 0f));

        // ── Maquettes des niveaux, sur des tables le long du mur gauche ──
        var maq = Child(root, "Maquettes");
        string[] labels = { "ÉTAGES 1 À 3 — RÉSIDENCE", "-3 — TUNNELS", "-7 — GROTTES", "-8 — BUNKER", "-9 — ORGANIQUE", "-10 — RÉPLIQUE", "SOUS-SOL 0 — PLATEAU" };
        var beige = Mat("Maquette_Facade", new Color(0.86f, 0.83f, 0.76f));
        var dark = Mat("Maquette_Sombre", new Color(0.1f, 0.1f, 0.11f));
        var grey = Mat("Maquette_Beton", new Color(0.45f, 0.45f, 0.44f));
        var yellow = Mat("Maquette_Jaune", new Color(0.85f, 0.65f, 0.1f), 0.4f);
        float rT = -side + 1.1f;
        for (int k = 0; k < labels.Length; k++)
        {
            float fT = back + 3f + k * 2.6f;
            var table = CaveProp(P, "WoodenTable_01", Loc(rT, fT, 0f), Yaw(f) + 90f, new Vector3(0.9f, 0.8f, 1.6f), true);
            float topY = table != null && TryBounds(table, out var tb) ? tb.max.y : yF + 0.78f;
            var c = new Vector3(Loc(rT, fT, 0f).x, topY, Loc(rT, fT, 0f).z);
            void M(string n, Vector3 lc, Vector3 size, Material m, float yaw = 0f) =>
                Cube(maq, n, c + r * lc.x + Vector3.up * (lc.y + size.y / 2) + f * lc.z, size, Quaternion.Euler(0f, Yaw(f) + yaw, 0f), m, false, -1);
            switch (k)
            {
                case 0: // la résidence : bâtiment, toit, fenêtres
                    M("Maquette", Vector3.zero, new Vector3(0.45f, 0.32f, 1.1f), beige);
                    M("Maquette", new Vector3(0f, 0.32f, 0f), new Vector3(0.5f, 0.03f, 1.15f), dark);
                    for (int fl = 0; fl < 3; fl++) for (int w = 0; w < 9; w++)
                        M("Maquette_Fenetre", new Vector3(0.228f, 0.05f + fl * 0.095f, -0.48f + w * 0.12f), new Vector3(0.006f, 0.05f, 0.06f), dark);
                    break;
                case 1: // le labyrinthe du -3
                    M("Maquette", Vector3.zero, new Vector3(0.6f, 0.02f, 1.1f), grey);
                    for (int w = 0; w < 14; w++)
                    {
                        bool along = Rand(0f, 1f) < 0.5f;
                        M("Maquette_Mur", new Vector3(Rand(-0.25f, 0.25f), 0.02f, Rand(-0.5f, 0.5f)), along ? new Vector3(0.012f, 0.05f, Rand(0.12f, 0.3f)) : new Vector3(Rand(0.12f, 0.25f), 0.05f, 0.012f),
                            Mat("Maquette_Brique", new Color(0.4f, 0.24f, 0.18f)));
                    }
                    break;
                case 2: // les grottes : un rocher
                    CaveProp(P, "rock_07", c, Rand(0f, 360f), new Vector3(0.55f, 0.35f, 1.0f));
                    break;
                case 3: // le bunker : blocs gris, porte ronde jaune
                    M("Maquette", Vector3.zero, new Vector3(0.6f, 0.02f, 1.1f), grey);
                    for (int w = 0; w < 6; w++) M("Maquette_Bloc", new Vector3(Rand(-0.2f, 0.2f), 0.02f, -0.45f + w * 0.18f), new Vector3(Rand(0.12f, 0.22f), Rand(0.05f, 0.12f), 0.14f), grey);
                    Cylinder(maq, "Maquette_Porte_Ronde", c + Vector3.up * 0.1f + f * 0.52f, 0.06f, 0.006f, Quaternion.FromToRotation(Vector3.up, f), yellow, false);
                    break;
                case 4: // l'organique : chair
                    for (int w = 0; w < 7; w++)
                        Sphere(maq, "Maquette_Chair", c + r * Rand(-0.18f, 0.18f) + f * Rand(-0.42f, 0.42f) + Vector3.up * Rand(0.06f, 0.12f), Vector3.one * Rand(0.12f, 0.24f), flesh);
                    break;
                case 5: // la réplique : petite résidence sous un dôme noir
                    Sphere(maq, "Maquette_Caverne", c + Vector3.up * 0.02f, new Vector3(0.58f, 0.36f, 1.05f), dark);
                    M("Maquette", new Vector3(0f, 0.18f, 0.32f), new Vector3(0.2f, 0.12f, 0.36f), beige);
                    break;
                case 6: // le plateau lui-même, avec sa petite chambre-décor et sa petite caméra
                    M("Maquette", Vector3.zero, new Vector3(0.6f, 0.02f, 1.1f), dark);
                    M("Maquette_Decor", new Vector3(0f, 0.02f, -0.3f), new Vector3(0.22f, 0.08f, 0.2f), ply);
                    M("Maquette_Camera", new Vector3(0f, 0.02f, 0.15f), new Vector3(0.03f, 0.04f, 0.05f), metal);
                    break;
            }
            PlaqueBig(P, labels[k], c + r * 0.5f + Vector3.down * 0.06f, r, 0.0045f, 0.08f + labels[k].Length * 0.029f, 0.07f);
            var lamp = PointLight(P, c + Vector3.up * 1.05f, 3.5f, root);
            lamp.intensity = 1.4f; lamp.color = warm;
            CaveProp(P, "caged_hanging_light", c + Vector3.up * 1.2f, 0f, new Vector3(0.25f, 0.35f, 0.25f));
            BoxL("Suspente", rT - 0.01f, fT - 0.01f, (c.y - yF) + 1.55f, rT + 0.01f, fT + 0.01f, top, metal, -1);
        }

        // ── Décors en attente, appuyés contre le mur droit ──
        string[] flats = { "COULOIR — ÉTAGE 2", "CAVE — NIVEAU -1", "ACCUEIL", "CHAMBRE (DOUBLURE)" };
        for (int k = 0; k < flats.Length; k++)
        {
            var baseP = Loc(side - 0.45f, back + 4f + k * 2.9f, 0f);
            var rot = Quaternion.LookRotation(-r) * Quaternion.Euler(-7f, 0f, 0f);
            var c = baseP + Vector3.up * 1.4f;
            Cube(root, "Decor_En_Attente", c - r * 0.02f, new Vector3(2.4f, 2.8f, 0.04f), rot, wallMat, true, _layerWalls);
            Cube(root, "Decor_En_Attente_Dos", c + r * 0.015f, new Vector3(2.4f, 2.8f, 0.025f), rot, ply, false, -1);
            PlaqueBig(P, flats[k], c - r * 0.06f + Vector3.up * 0.9f, -r, 0.006f, 0.12f + flats[k].Length * 0.038f, 0.1f);
        }
        CaveProp(P, "projector_screen", Loc(-halfR - 1.5f, back + 1.2f, 0f), Yaw(f), new Vector3(2.2f, 2.4f, 0.6f), true);

        // ── La loge de « l'étudiant » (coin avant droit) ──
        var logeWall = Mat("Loge_Mur", new Color(0.86f, 0.76f, 0.66f));
        float l0 = side - 4.6f, l1 = side - 0.1f, g0 = front - 4.2f, g1 = front - 0.1f, lh = 2.7f;
        const float lt = 0.08f;
        BoxL("Loge_Mur", l1 - lt, g0, 0f, l1, g1, lh, logeWall, _layerWalls);                 // fond (le miroir)
        BoxL("Loge_Mur", l0, g1 - lt, 0f, l1, g1, lh, logeWall, _layerWalls);
        BoxL("Loge_Mur", l0, g0, 0f, l1, g0 + lt, lh, logeWall, _layerWalls);
        float doorMid = (g0 + g1) / 2;
        BoxL("Loge_Mur", l0, g0, 0f, l0 + lt, doorMid - 0.5f, lh, logeWall, _layerWalls);     // côté porte
        BoxL("Loge_Mur", l0, doorMid + 0.5f, 0f, l0 + lt, g1, lh, logeWall, _layerWalls);
        BoxL("Loge_Mur", l0, doorMid - 0.5f, 2.15f, l0 + lt, doorMid + 0.5f, lh, logeWall, _layerWalls);
        BoxL("Loge_Plafond", l0, g0, lh, l1, g1, lh + 0.06f, ply, _layerWalls);
        BoxL("Loge_Sol", l0, g0, 0f, l1, g1, 0.02f, Mat("Loge_Sol", new Color(0.3f, 0.12f, 0.1f), 0.15f), _layerGround);
        PlaqueBig(P, "LOGE — L'ÉTUDIANT", Loc(l0 - 0.01f, doorMid, 2.4f), -r, 0.0055f, 0.75f, 0.1f);

        var mirrorC = Loc(l1 - lt - 0.02f, doorMid, 1.6f);
        PropFit("ornate_mirror_01", Loc(l1 - lt - 0.025f, doorMid, 1.0f), Yaw(-r), Mathf.Abs(r.x) > 0.5f ? new Vector3(0.12f, 1.2f, 1.0f) : new Vector3(1.0f, 1.2f, 0.12f)); // boîte en axes du monde
        Cube(root, "Miroir_Glace", mirrorC - r * 0.025f, new Vector3(0.6f, 0.85f, 0.01f), Quaternion.LookRotation(-r), Mat("Miroir", new Color(0.75f, 0.78f, 0.8f), 0.98f), false, -1);
        var bulbGlow = GlowMat("Ampoule_Loge", new Color(1f, 0.85f, 0.6f), 2.2f);
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            var bp = mirrorC - r * 0.06f + Quaternion.LookRotation(-r) * new Vector3(Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.62f, 0f);
            var bulb = PropFit("lightbulb_01", bp + Vector3.down * 0.05f, 0f, new Vector3(0.07f, 0.11f, 0.07f));
            if (bulb != null) foreach (var rr in bulb.GetComponentsInChildren<Renderer>()) { var ms = rr.sharedMaterials; for (int m = 0; m < ms.Length; m++) ms[m] = bulbGlow; rr.sharedMaterials = ms; }
        }
        var logeLight = PointLight(P, mirrorC - r * 0.6f, 5f, root);
        logeLight.color = new Color(1f, 0.85f, 0.62f); logeLight.intensity = 1.1f;
        var probe = new GameObject("Reflet_Loge").AddComponent<ReflectionProbe>();
        probe.transform.SetParent(root, false); probe.transform.position = Loc((l0 + l1) / 2, doorMid, 1.4f);
        probe.size = new Vector3(4.6f, 2.8f, 4.2f); probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
        // « ON LA REFAIT. » au rouge à lèvres sur la glace
        var lip = new GameObject("Texte_Miroir");
        lip.transform.SetParent(root, false);
        lip.transform.SetPositionAndRotation(mirrorC - r * 0.035f + Vector3.up * 0.1f, Quaternion.LookRotation(r) * Quaternion.Euler(0f, 0f, -4f));
        var ltm = lip.AddComponent<TextMesh>();
        ltm.text = "ON LA REFAIT."; ltm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        ltm.fontSize = 96; ltm.characterSize = 0.0105f; ltm.anchor = TextAnchor.MiddleCenter; ltm.color = new Color(0.75f, 0.05f, 0.08f);
        if (ltm.font != null) lip.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(ltm.font);

        var vanity = CaveProp(P, "WoodenTable_03", Loc(l1 - lt - 0.32f, doorMid, 0f), Yaw(-r), new Vector3(0.55f, 0.78f, 1.3f), true);
        float vTop = vanity != null && TryBounds(vanity, out var vb) ? vb.max.y : yF + 0.78f;
        PlaceItem(P, "note_labo_12", new Vector3(Loc(l1 - lt - 0.3f, doorMid + 0.3f, 0f).x, vTop, Loc(l1 - lt - 0.3f, doorMid + 0.3f, 0f).z), Yaw(-r));
        var chair = CaveProp(P, "BarberShopChair_01", Loc(l1 - 1.35f, doorMid, 0f), Yaw(r), new Vector3(0.75f, 1.15f, 0.85f), true);
        if (chair != null && TryBounds(chair, out var cb))
        {
            var pc = new Vector3(cb.center.x, cb.min.y + cb.size.y * 0.82f, cb.center.z) - r * (Vector3.Dot(cb.extents, new Vector3(Mathf.Abs(r.x), 0f, Mathf.Abs(r.z))) + 0.03f);
            PlaqueBig(P, "L'ÉTUDIANT", pc, -r, 0.0045f, 0.42f, 0.08f);
        }
        CaveProp(P, "vintage_suitcase", Loc(l0 + 0.7f, g1 - 0.5f, 0f), Rand(0f, 360f), new Vector3(0.7f, 0.25f, 0.45f), true);

        // Portant de costumes devant la loge : blouse d'hôpital, uniforme de surveillant, blouse de labo
        var rack = CaveProp(P, "worn_metal_rack", Loc(l0 - 1.6f, g0 - 1.2f, 0f), Yaw(f), new Vector3(1.6f, 1.9f, 0.6f), true);
        if (rack != null && TryBounds(rack, out var rb))
        {
            var costumes = new[] { (new Color(0.62f, 0.72f, 0.78f), "Blouse_Hopital"), (new Color(0.12f, 0.13f, 0.16f), "Uniforme_Surveillant"), (new Color(0.9f, 0.9f, 0.88f), "Blouse_Labo") };
            for (int k = 0; k < costumes.Length; k++)
                Cube(root, "Costume_" + costumes[k].Item2, new Vector3(rb.center.x, rb.max.y - 0.55f, rb.center.z) + r * (-0.45f + k * 0.45f),
                    new Vector3(0.42f, 0.9f, 0.06f), Quaternion.LookRotation(f), Mat(costumes[k].Item2, costumes[k].Item1, 0.1f), false, -1);
        }

        // ── Sortie : couloir noir derrière la porte, retour dans la chambre du début ──
        var exitSign = Loc(0f, front - 0.03f, exitH + 0.35f);
        Cube(root, "Sortie_Cadre", exitSign + f * 0.0f, new Vector3(0.9f, 0.3f, 0.04f), Quaternion.LookRotation(-f), GlowMat("Sortie_Vert", new Color(0.1f, 0.9f, 0.3f), 1.6f), false, -1);
        PlaqueBig(P, "SORTIE", exitSign - f * 0.03f, -f, 0.009f, 0.78f, 0.22f);
        var exitLight = PointLight(P, exitSign - f * 0.5f, 4f, root);
        exitLight.color = new Color(0.3f, 1f, 0.45f); exitLight.intensity = 0.7f;
        BoxL("Sortie_Couloir", -exitW - 0.3f, front + 0.4f, -0.3f, exitW + 0.3f, front + 4f, 0f, black, _layerGround);
        BoxL("Sortie_Couloir", -exitW - 0.3f, front + 0.4f, 0f, -exitW, front + 4f, exitH + 0.3f, black, _layerWalls);
        BoxL("Sortie_Couloir", exitW, front + 0.4f, 0f, exitW + 0.3f, front + 4f, exitH + 0.3f, black, _layerWalls);
        BoxL("Sortie_Couloir", -exitW, front + 0.4f, exitH, exitW, front + 4f, exitH + 0.3f, black, _layerWalls);
        BoxL("Sortie_Couloir", -exitW, front + 4f, 0f, exitW, front + 4.3f, exitH, black, _layerWalls);
        var exitGo = new GameObject("Sortie_Plateau");
        exitGo.transform.SetParent(root, false);
        exitGo.transform.position = Loc(0f, front + 2.2f, 1.1f);
        var ebc = exitGo.AddComponent<BoxCollider>(); ebc.isTrigger = true;
        ebc.size = new Vector3(Mathf.Abs(f.x) > 0.5f ? 1f : 2.2f, 2.2f, Mathf.Abs(f.z) > 0.5f ? 1f : 2.2f);
        exitGo.AddComponent<StageExit>().arrivalMessage = "Ta chambre. Le lit est encore tiède.";

        // ── « Coupez ! » en descendant du décor, et un mot en entrant dans la loge ──
        void Cue(string n, Vector3 a, Vector3 b, string message)
        {
            var go = new GameObject(n);
            go.transform.SetParent(root, false);
            go.transform.position = (a + b) / 2;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true;
            bc.size = new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), Mathf.Abs(b.z - a.z));
            go.AddComponent<StageCue>().message = message;
        }
        Cue("Cue_Coupez", Loc(-halfR - 3f, halfF + 1f, 0.1f), Loc(halfR + 3f, halfF + 3f, 2.4f),
            "Une voix, quelque part dans le noir : « Coupez ! … On la refait depuis le début. »");
        Cue("Cue_Loge", Loc(l0 + 0.3f, g0 + 0.2f, 0.1f), Loc(l1 - 0.3f, g1 - 0.2f, 2.2f),
            "Une loge à ton nom. Personne ne t'a jamais dit que tu en avais une.");

        if (SndAmbBasement != null) WaterSound(root, head, SndAmbBasement, 0.25f, 30f, 0);

        // Vues de contrôle (menu « Capturer des vues de la map »)
        // (le repère est au sol, la capture se fait à hauteur d'œil : on vise le point voulu moins 1,6 m)
        void View(string n, Vector3 at, Vector3 target) => CaveView(P, n, at, target + Vector3.down * 1.6f);
        View("Vue_Plateau_Decor", Loc(1.2f, camF - 0.6f, 0f), new Vector3(setC.x, S.y + 1.2f, setC.z));
        View("Vue_Plateau_Ensemble", Loc(-halfR - 4.5f, camF + 4f, 0f), Loc(1f, halfF, 1.2f));
        View("Vue_Plateau_Camera", Loc(1.6f, camF + 2.4f, 0f), head);
        View("Vue_Plateau_Maquettes", Loc(rT + 2.6f, back + 5f, 0f), Loc(rT, back + 9.5f, 0.8f));
        View("Vue_Plateau_Loge", Loc(l0 + 0.9f, doorMid - 0.6f, 0f), Loc(l1, doorMid, 1.2f));
        Marker(P, "Easter_egg_Sous-sol_0", S, Color.magenta);
        foreach (var rr in root.GetComponentsInChildren<Renderer>(true))
            if ((rr.bounds.center - S).sqrMagnitude > 100f * 100f)
                Debug.LogWarning($"[EchoesMap] Sous-sol 0 : « {rr.name} » ({rr.GetType().Name}, parent {rr.transform.parent?.name}) est loin du plateau : {rr.bounds.center}");
        Physics.SyncTransforms();
        foreach (var cc in root.GetComponentsInChildren<Collider>(true))
            if ((cc.bounds.center - S).sqrMagnitude > 100f * 100f)
                Debug.LogWarning($"[EchoesMap] Sous-sol 0 : collider « {cc.name} » ({cc.GetType().Name}) est loin du plateau : {cc.bounds.center}");
        Debug.Log($"[EchoesMap] Sous-sol 0 : plateau de tournage ({copied} meubles recopiés dans le décor, côté ouvert {f}).");
        return S;
    }
}
