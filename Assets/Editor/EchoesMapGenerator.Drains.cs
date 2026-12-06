// Niveau -8,5 : les drains, sous le bunker et le laboratoire. Le passage direct bunker → labo est condamné
// (porte ronde soudée côté labo) : on descend par une trappe des Réservoirs du bunker dans le collecteur des eaux
// du labo. Un éboulement coupe le collecteur : on le contourne par une galerie de service au sud (local de
// maintenance). La station de pompage (badge du labo + courant) vide le secteur noyé et relève la vanne ; au bout du
// collecteur, un trou dans le béton ouvre sur le boyau creusé à la main par le sujet 7, qui remonte jusqu'à la
// brèche du mur sud de la quarantaine du laboratoire.

using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    const float DrainY = -108f, DrainH = 3.2f, DrainX0 = 26f, DrainZ1 = -74.5f;
    const float DrainCorrZ = -85f;                 // axe du collecteur (ligne 3 du plan)
    const float DrainGateX = 71f;                  // vanne qui barre le collecteur (secteur noyé à l'est)
    const float BreachX = 102.5f;                  // brèche dans le mur sud de la quarantaine du labo (z = -83,5)
    static readonly Rect DrainHatch = Rect.MinMaxRect(35.9f, -82.6f, 37.1f, -81.4f); // trappe des Réservoirs du bunker

    // Plan (une case = 3 m) : regard d'accès sous la trappe, collecteur, station de pompage, bassin de décantation
    static readonly string[] DrainPlan =
    {
        "##EEEE###PPPPP########",
        "##EEEE###PPPPP########",
        "##EEEE###PPPPP########",
        "##....................",
        "###.##########.#BBBBB#",
        "###.##########.#BBBBB#",
        "###.##MMMMM###.#######",
        "###.##MMMMM###.#######",
        "###.##MMMMM###.#######",
        "###............#######",
    };
    const float DrainCollapseX = 45.5f;            // éboulement qui coupe le collecteur (colonne 6) : détour par le sud

    static readonly Dictionary<char, string> DrainNames = new Dictionary<char, string>
    {
        ['E'] = "Regard d'accès", ['P'] = "Station de pompage", ['B'] = "Bassin de décantation", ['M'] = "Local de maintenance",
    };

    static void BuildDrains(LevelDef L8)
    {
        var root = Child(L8.root, "Drains_-8.5");
        var D = new LevelDef
        {
            number = -8, name = "-8,5 Les drains", kind = Kind.Bunker, y = DrainY, h = DrainH,
            wall = new Color(0.38f, 0.4f, 0.36f), floor = new Color(0.22f, 0.23f, 0.2f),
            ambient = new Color(0.005f, 0.007f, 0.006f), fog = 0.06f,
            lightColor = new Color(0.75f, 0.9f, 0.7f), lightIntensity = 0.8f, danger = 5,
            root = root, props = Child(root, "Props"), markers = L8.markers,
        };
        var p = new Plan { rows = DrainPlan, x0 = DrainX0, z1 = DrainZ1, cell = PlanCell, y = DrainY, h = DrainH, ceilHole = DrainHatch };
        float y0 = DrainY, y1 = DrainY + DrainH;
        var mw = Mat("Drain_Mur", D.wall); var mf = Mat("Drain_Sol", D.floor); var mc = Mat("Drain_Plafond", D.wall * 0.8f);
        var metal = Mat("Metal_-8", new Color(0.35f, 0.33f, 0.3f));
        var rust = Mat("Grille_Metal", new Color(0.18f, 0.18f, 0.2f), 0.5f);

        // Trou percé dans le mur est du collecteur : départ du boyau
        var openings = new Dictionary<PEdge, Hole>
        {
            [new PEdge { horiz = false, a = p.NX, b = 3 }] = new Hole(DrainCorrZ, 1.4f, y0, y0 + 1.8f),
        };
        var rooms = BuildPlan(D, root, p, mw, mf, mc, new List<(char, char)>(), openings, Mat("Porte_Technique", new Color(0.4f, 0.32f, 0.26f), 0.4f), DrainNames);

        // Éclairage : celui des plans (néons sur le groupe électrogène, lampes de secours), en plus glauque
        var pl = new PlanLights { root = Child(root, "Eclairage") };
        PlanLighting(D, p, rooms, pl, Mat("Neon_Eteint", new Color(0.22f, 0.23f, 0.24f), 0.4f), Mat("Neon_Boitier", new Color(0.55f, 0.56f, 0.55f), 0.4f));
        foreach (var l in pl.on) { l.color = new Color(0.72f, 0.9f, 0.68f); l.intensity = 0.75f; }
        FinishLighting(pl, NeonTubeMat(), Mat("Neon_Eteint", new Color(0.22f, 0.23f, 0.24f), 0.4f));

        DrainShaft(D, root, rust, metal);
        DrainCollector(D, rooms, metal, rust);
        DrainEscapeTunnel(D, root);
        DrainCollapse(D, mw);
        DrainBypass(D, p, rooms, metal, rust);

        // Zone d'étage (deux volumes : les drains, et le boyau qui remonte vers le labo)
        var spawn = new GameObject("Arrivee_-8.5").transform;
        spawn.SetParent(root, false);
        spawn.SetPositionAndRotation(new Vector3(38f, y0 + 0.1f, -80f), Quaternion.LookRotation(Vector3.right));
        void Zone(string n, Vector3 min, Vector3 max)
        {
            var go = new GameObject(n);
            go.transform.SetParent(root, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = (min + max) * 0.5f; bc.size = max - min;
            var z = go.AddComponent<FloorZone>();
            z.floorNumber = D.number; z.displayName = D.name; z.dangerLevel = D.danger;
            z.ambientColor = D.ambient; z.fogColor = D.ambient * 0.6f; z.fogDensity = D.fog; z.reflectionIntensity = 0f;
            z.devSpawn = spawn;
        }
        Zone("Zone_Drains", new Vector3(DrainX0, y0 - 0.5f, p.Z(p.NZ)), new Vector3(p.X(p.NX) + 0.2f, -100.5f, DrainZ1));
        Zone("Zone_Drains_Boyau", new Vector3(p.X(p.NX) + 0.2f, y0 - 1.5f, -91f), new Vector3(108f, -97f, -83.7f));
        Marker(D, "Drains (-8,5)", spawn.position, Color.green);
        Debug.Log($"[EchoesMap] -8,5 drains : {rooms.Count} pièces, {pl.on.Count} néons, boyau d'évasion jusqu'à la quarantaine du labo.");
    }

    // ───────────────────────── Trappe et échelle ─────────────────────────

    /// Puits entre la trappe des Réservoirs (sol du bunker) et le plafond du regard d'accès, avec une échelle scellée.
    static void DrainShaft(LevelDef D, Transform root, Material rust, Material metal)
    {
        var h = DrainHatch;
        float yTop = -100f - Slab, yBot = DrainY + DrainH + Slab; // sous la dalle du bunker → au-dessus de la dalle des drains
        var mw = Mat("Drain_Mur", D.wall);
        const float t = 0.12f;
        Box(root, "Puits_Mur", new Vector3(h.xMin - t, yBot - Slab, h.yMin - t), new Vector3(h.xMin, yTop, h.yMax + t), mw, _layerWalls);
        Box(root, "Puits_Mur", new Vector3(h.xMax, yBot - Slab, h.yMin - t), new Vector3(h.xMax + t, yTop, h.yMax + t), mw, _layerWalls);
        Box(root, "Puits_Mur", new Vector3(h.xMin, yBot - Slab, h.yMin - t), new Vector3(h.xMax, yTop, h.yMin), mw, _layerWalls);
        Box(root, "Puits_Mur", new Vector3(h.xMin, yBot - Slab, h.yMax), new Vector3(h.xMax, yTop, h.yMax + t), mw, _layerWalls);

        // Échelle contre la paroi est du puits, du sol des drains jusqu'au-dessus du sol du bunker
        float low = DrainY, top = -100f, xr = h.xMax - 0.12f, zc = h.center.y;
        var lad = new GameObject("Echelle_Drains").transform;
        lad.SetParent(root, false);
        foreach (var s in new[] { -0.24f, 0.24f })
            Cylinder(lad, "Montant", new Vector3(xr, (top + 1.05f + low) * 0.5f, zc + s), 0.025f, top + 1.05f - low, Quaternion.identity, rust, false);
        for (float y = low + 0.3f; y < top + 0.1f; y += 0.3f)
            Cylinder(lad, "Barreau", new Vector3(xr, y, zc), 0.018f, 0.48f, Quaternion.FromToRotation(Vector3.up, Vector3.forward), rust, false);
        var zone = new GameObject("Echelle_Zone");
        zone.transform.SetParent(lad, false);
        zone.transform.SetPositionAndRotation(new Vector3(xr - 0.35f, (top + 1.05f + low) * 0.5f + 0.3f, zc), Quaternion.LookRotation(Vector3.right));
        var bc = zone.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(0.9f, top + 1.05f - low + 0.6f, 0.7f);
        zone.AddComponent<Ladder>().toWall = Vector3.right;
        zone.layer = 2;
        NonStatic(zone);

        // Côté bunker : cadre de la trappe, grille arrachée posée à côté, bandes de danger
        var frame = Mat("Porte_Ronde_Fer", new Color(0.2f, 0.2f, 0.2f), 0.5f);
        foreach (var (c, s) in new[] {
            (new Vector3(h.center.x, -100f + 0.02f, h.yMin - 0.06f), new Vector3(h.width + 0.24f, 0.04f, 0.12f)),
            (new Vector3(h.center.x, -100f + 0.02f, h.yMax + 0.06f), new Vector3(h.width + 0.24f, 0.04f, 0.12f)),
            (new Vector3(h.xMin - 0.06f, -100f + 0.02f, h.center.y), new Vector3(0.12f, 0.04f, h.height)),
            (new Vector3(h.xMax + 0.06f, -100f + 0.02f, h.center.y), new Vector3(0.12f, 0.04f, h.height)) })
            Cube(D.props, "Cadre_Trappe", c, s, Quaternion.identity, frame, false, -1);
        var grate = Cube(D.props, "Grille_Trappe_Arrachee", new Vector3(h.xMin - 0.85f, -100f + 0.03f, h.center.y + 0.3f), new Vector3(1.15f, 0.05f, 1.15f), Quaternion.Euler(0f, 23f, 0f), rust, true, -1);
        for (int k = -4; k <= 4; k++)
            Cube(grate.transform.parent, "Grille_Barre", grate.transform.position + grate.transform.right * (k * 0.12f) + Vector3.up * 0.03f, new Vector3(0.03f, 0.02f, 1.1f), grate.transform.rotation, metal, false, -1);
        Stripes(D, new Vector3(h.center.x, -100f, h.yMax + 0.45f), Vector3.right, 1.6f);
        Plaque(D, "COLLECTEUR — ACCÈS TECHNIQUE", new Vector3(38f - Wall * 0.5f - 0.02f, -100f + 1.9f, h.center.y), Vector3.left);
        Marker(D, "Trappe (bunker -> drains)", new Vector3(h.xMin - 0.8f, -100f, h.center.y), Color.cyan);
    }

    // ───────────────────────── Collecteur, pompes, vanne, bassin ─────────────────────────

    static void DrainCollector(LevelDef D, Dictionary<char, PRoom> rooms, Material metal, Material rust)
    {
        float y0 = DrainY, y1 = DrainY + DrainH;
        float zN = DrainCorrZ + 1.5f, zS = DrainCorrZ - 1.5f;  // murs du collecteur (axes)
        float xW = DrainX0 + 6f, xE = DrainX0 + 22f * PlanCell;
        var pipeMat = Mat("Tuyau_Rouille", new Color(0.3f, 0.22f, 0.17f), 0.35f);

        // Tuyaux sous le plafond, sur toute la longueur ; quelques fuites
        Pipe(D.props, new Vector3((xW + xE) * 0.5f, y1 - 0.3f, zN - 0.35f), Vector3.right, xE - xW, 0.16f, pipeMat, PipeStyle.Metal);
        Pipe(D.props, new Vector3((xW + xE) * 0.5f, y1 - 0.55f, zN - 0.3f), Vector3.right, xE - xW, 0.07f, metal, PipeStyle.Metal);
        // Tuyau au sol interrompu devant les deux entrées de la galerie de service (colonnes 3 et 14 du plan)
        float g1 = DrainX0 + 3 * PlanCell, g2 = DrainX0 + 14 * PlanCell;
        foreach (var (a, c) in new[] { (xW, g1 - 0.1f), (g1 + PlanCell + 0.1f, g2 - 0.1f), (g2 + PlanCell + 0.1f, xE) })
            Pipe(D.props, new Vector3((a + c) * 0.5f, y0 + 0.35f, zS + 0.35f), Vector3.right, c - a, 0.22f, pipeMat, PipeStyle.Metal);
        foreach (var x in new[] { 40f, 58f, 79f, 88f }) Leak(D, D.props, new Vector3(x, y0, DrainCorrZ + Rand(-0.6f, 0.6f)));
        BrokenPipe(D, D.props, new Vector3(50f, y0, DrainCorrZ + 0.6f), pipeMat);

        // Eau : jusqu'aux chevilles à l'ouest de la vanne ; à l'est, le secteur noyé (1,5 m) que les pompes vident
        Material water = WaterFlood;
        GameObject WaterSlab(string n, Rect r, float top)
        {
            var w = Cube(D.props, n, new Vector3(r.center.x, top - 0.06f, r.center.y), new Vector3(r.width, 0.12f, r.height), Quaternion.identity, water, false, -1);
            w.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            w.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return w;
        }
        WaterSlab("Eau_Collecteur", Rect.MinMaxRect(xW, zS, DrainGateX, zN), y0 + 0.2f);
        WaterVolumeBox(D.props, "Collecteur_Patauger", new Vector3((xW + DrainGateX) * 0.5f, y0 + 0.6f, DrainCorrZ), new Vector3(DrainGateX - xW, 1.2f, 3f), Quaternion.identity, 0.8f);
        const float deep = 1.5f, drop = 1.3f;
        var bassin = rooms.TryGetValue('B', out var rb) ? rb.r : Rect.zero;
        var w1 = WaterSlab("Eau_Secteur_Noye", Rect.MinMaxRect(DrainGateX, zS, xE, zN), y0 + deep);
        var w2 = WaterSlab("Eau_Secteur_Noye_Bassin", bassin, y0 + deep);
        NonStatic(w1); NonStatic(w2);
        var vols = new List<WaterVolume>();
        foreach (var r in new[] { Rect.MinMaxRect(DrainGateX, zS, xE, zN), bassin })
        {
            var go = new GameObject("Secteur_Noye_Eau");
            go.transform.SetParent(D.props, false);
            go.transform.position = new Vector3(r.center.x, y0 + 1.6f, r.center.y);
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(r.width, 3.2f, r.height);
            var wv = go.AddComponent<WaterVolume>(); wv.speedMultiplier = 0.6f; wv.splash = SndWaterSteps; wv.hasSurface = true; wv.surfaceY = y0 + deep;
            NonStatic(go);
            vols.Add(wv);
        }

        // Vanne : plaque d'acier (bas) et barreaux (haut) entre deux glissières ; elle remonte quand l'eau est partie
        var gate = new GameObject("Vanne_Collecteur").transform;
        gate.SetParent(D.props, false);
        gate.position = new Vector3(DrainGateX, y0, DrainCorrZ);
        var plate = Mat("Porte_Ronde_Acier", new Color(0.32f, 0.38f, 0.3f), 0.45f);
        var iron = Mat("Porte_Ronde_Fer", new Color(0.2f, 0.2f, 0.2f), 0.5f);
        var block = Cube(gate, "Vanne_Plaque", new Vector3(DrainGateX, y0 + 0.9f, DrainCorrZ), new Vector3(0.14f, 1.8f, 2.85f), Quaternion.identity, plate, true, _layerWalls);
        for (int k = 0; k < 3; k++)
            Cube(gate, "Vanne_Renfort", new Vector3(DrainGateX - 0.09f, y0 + 0.3f + k * 0.6f, DrainCorrZ), new Vector3(0.05f, 0.1f, 2.85f), Quaternion.identity, iron, false, -1);
        for (float z = -1.3f; z <= 1.31f; z += 0.16f)
            Cylinder(gate, "Vanne_Barreau", new Vector3(DrainGateX, y0 + 1.8f + 0.68f, DrainCorrZ + z), 0.02f, 1.36f, Quaternion.identity, iron, false);
        Cube(gate, "Vanne_Traverse", new Vector3(DrainGateX, y0 + 3.15f, DrainCorrZ), new Vector3(0.12f, 0.1f, 2.85f), Quaternion.identity, iron, false, -1);
        var bars = Cube(gate, "Vanne_Barreaux_Collision", new Vector3(DrainGateX, y0 + 2.5f, DrainCorrZ), new Vector3(0.1f, 1.4f, 2.85f), Quaternion.identity, iron, true, _layerWalls);
        bars.GetComponent<Renderer>().enabled = false;
        NonStatic(gate.gameObject);
        foreach (var s in new[] { -1f, 1f })
            Cube(D.props, "Vanne_Glissiere", new Vector3(DrainGateX, y0 + DrainH * 0.5f, DrainCorrZ + s * 1.43f), new Vector3(0.3f, DrainH, 0.1f), Quaternion.identity, iron, true, _layerWalls);
        Plaque(D, "SECTEUR NOYÉ — POMPES À L'ARRÊT", new Vector3(DrainGateX - 2.7f, y0 + 2.2f, zN - Wall * 0.5f - 0.02f), Vector3.back);
        Puddle(D.props, new Vector3(DrainGateX - 0.8f, y0 + 0.2f, DrainCorrZ), 1.0f);
        WaterSound(D.props, new Vector3(DrainGateX - 0.3f, y0 + 0.5f, DrainCorrZ), SndDrip, 0.5f, 10f, D.number);

        // Station de pompage : badge du labo + courant ; trois pompes, pupitre et manette
        if (rooms.TryGetValue('P', out var pr))
        {
            if (pr.door != null)
            {
                pr.door.locked = true; pr.door.requiresPower = true; pr.door.requiredKeyId = BadgeLabo;
                pr.door.lockedMessage = "STATION DE RELEVAGE — PERSONNEL DU LABORATOIRE UNIQUEMENT. Un lecteur de badge.";
            }
            var R = pr.r; float yy = pr.y;
            var pumpMat = Mat("Pompe", new Color(0.2f, 0.32f, 0.42f), 0.45f);
            for (int k = 0; k < 3; k++)
            {
                var c = new Vector3(R.xMin + 3f + k * 4.5f, yy, R.yMax - 1.6f);
                Cylinder(D.props, "Pompe_Corps", c + Vector3.up * 0.75f, 0.6f, 1.5f, Quaternion.identity, pumpMat, true);
                Cylinder(D.props, "Pompe_Moteur", c + Vector3.up * 1.75f, 0.42f, 0.6f, Quaternion.identity, Mat("Pompe_Moteur", new Color(0.15f, 0.16f, 0.17f), 0.5f), false);
                Pipe(D.props, new Vector3(c.x, (yy + 2.1f + yy + DrainH) * 0.5f, c.z), Vector3.up, DrainH - 2.1f, 0.14f, pipeMat, PipeStyle.Metal);
                Pipe(D.props, new Vector3(c.x, yy + 0.5f, (c.z + R.yMin) * 0.5f), Vector3.forward, c.z - R.yMin - 0.6f, 0.16f, pipeMat, PipeStyle.Metal);
                Cylinder(D.props, "Pompe_Socle", c + Vector3.up * 0.05f, 0.75f, 0.1f, Quaternion.identity, iron, false);
            }
            CaveProp(D, "old_military_compressor", new Vector3(R.xMax - 1.6f, yy, R.yMax - 1.6f), 180f, new Vector3(2.0f, 1.1f, 1.6f), true);
            CaveProp(D, "power_box_01", new Vector3(R.xMin + 0.35f, yy + 1.1f, R.center.y), 90f, new Vector3(0.3f, 0.6f, 0.5f));

            // Pupitre au milieu de la pièce, face au sud (on y arrive depuis la porte)
            var at = new Vector3(R.center.x, yy, R.center.y - 0.6f);
            var desk = Cube(D.props, "Pupitre_Pompes (E)", at + Vector3.up * 0.55f, new Vector3(1.4f, 1.1f, 0.7f), Quaternion.identity, Mat("Armoire_Electrique", new Color(0.3f, 0.36f, 0.3f), 0.35f), true, _layerFurniture);
            Cube(D.props, "Pupitre_Pompes_Plateau", at + new Vector3(0f, 1.15f, -0.1f), new Vector3(1.3f, 0.06f, 0.5f), Quaternion.Euler(-20f, 0f, 0f), Mat("TV_Cadre", new Color(0.03f, 0.03f, 0.035f), 0.75f), false, -1);
            Cube(D.props, "Pupitre_Voyants", at + new Vector3(-0.3f, 1.2f, -0.2f), new Vector3(0.5f, 0.03f, 0.08f), Quaternion.Euler(-20f, 0f, 0f), GlowMat("Voyant_Orange", new Color(1f, 0.5f, 0.05f), 1.5f), false, -1);
            var lever = new GameObject("Manette").transform;
            lever.SetParent(desk.transform, true);
            lever.position = at + new Vector3(0.4f, 1.2f, -0.15f);
            NonStatic(Cube(lever, "Manette_Manche", lever.position + Vector3.up * 0.15f, new Vector3(0.05f, 0.3f, 0.05f), Quaternion.identity, Mat("Volant_Rouge", new Color(0.5f, 0.08f, 0.05f), 0.4f), false, -1));
            var ps = desk.AddComponent<PumpStation>();
            ps.waters = new[] { w1.transform, w2.transform };
            ps.volumes = vols.ToArray();
            ps.drop = drop;
            ps.gate = gate;
            ps.gateClip = SndDoorCreak;
            ps.lever = lever;
            var hum = desk.AddComponent<AudioSource>();
            hum.clip = SndAmbBasement; hum.loop = true; hum.playOnAwake = false; hum.spatialBlend = 1f; hum.volume = 0.5f; hum.maxDistance = 25f;
            hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 1f;
            desk.AddComponent<ZoneSound>().floor = D.number;   // pas à travers les dalles
            ps.pumpHum = hum;
            NonStatic(desk);
            Plaque(D, "POMPES DE RELEVAGE — COLLECTEUR LABO", new Vector3(R.center.x, yy + 2.5f, R.yMax - Wall * 0.5f - 0.02f), Vector3.back);
            PlaceItem(D, "note_labo_10", at + new Vector3(-0.45f, 1.2f, 0.1f), Rand(0f, 360f));
            Marker(D, "Pupitre des pompes (vanne du collecteur)", at + Vector3.back * 1f, Color.yellow);
        }

        // Bassin de décantation : cuve à rebord, liquide verdâtre, fûts chimiques
        if (rooms.TryGetValue('B', out var br))
        {
            var R = br.r; float yy = br.y;
            var conc = Mat("Drain_Mur", D.wall);
            var basin = Rect.MinMaxRect(R.xMin + 2f, R.yMin + 1f, R.xMax - 2f, R.yMax - 1.6f);
            float hb = 0.7f;
            Box(D.props, "Bassin_Rebord", new Vector3(basin.xMin, yy, basin.yMin), new Vector3(basin.xMax, yy + hb, basin.yMin + 0.25f), conc, _layerWalls);
            Box(D.props, "Bassin_Rebord", new Vector3(basin.xMin, yy, basin.yMax - 0.25f), new Vector3(basin.xMax, yy + hb, basin.yMax), conc, _layerWalls);
            Box(D.props, "Bassin_Rebord", new Vector3(basin.xMin, yy, basin.yMin), new Vector3(basin.xMin + 0.25f, yy + hb, basin.yMax), conc, _layerWalls);
            Box(D.props, "Bassin_Rebord", new Vector3(basin.xMax - 0.25f, yy, basin.yMin), new Vector3(basin.xMax, yy + hb, basin.yMax), conc, _layerWalls);
            Cube(D.props, "Bassin_Liquide", new Vector3(basin.center.x, yy + hb - 0.12f, basin.center.y), new Vector3(basin.width - 0.5f, 0.04f, basin.height - 0.5f), Quaternion.identity,
                 GlowMat("Liquide_Decantation", new Color(0.25f, 0.45f, 0.12f), 0.35f), false, -1);
            var glow = PointLight(D, new Vector3(basin.center.x, yy + hb + 0.4f, basin.center.y), 6f, D.props);
            glow.color = new Color(0.4f, 0.8f, 0.25f); glow.intensity = 0.5f;
            string[] drums = { "Barrel_01", "Barrel_02", "barrel_03", "metal_jerrycan_green" };
            for (int k = 0; k < 7; k++)
            {
                float u = (k + 0.5f) / 7f;
                var at = new Vector3(Mathf.Lerp(R.xMin + 0.6f, R.xMax - 0.6f, u), yy, k % 2 == 0 ? R.yMin + 0.55f : R.yMax - 0.55f);
                string id = drums[_rng.Next(drums.Length)];
                var fit = id.StartsWith("metal") ? new Vector3(0.35f, 0.45f, 0.2f) : new Vector3(0.6f, 0.9f, 0.6f);
                var drum = CaveProp(D, id, at, Rand(0f, 360f), fit, true);
                if (drum != null && _rng.NextDouble() < 0.3) { drum.transform.RotateAround(at, Vector3.forward, 90f); Ground(drum, at); } // fût renversé
            }
            Plaque(D, "BASSIN DE DÉCANTATION — PRODUITS DU LABORATOIRE", new Vector3(R.center.x, yy + 2.4f, R.yMin + Wall * 0.5f + 0.02f), Vector3.forward);
        }

        // Fond du collecteur : le trou dans le béton, gravats, griffures autour
        float xEnd = xE - Wall * 0.5f;
        var debris = Mat("Drain_Mur", D.wall);
        for (int k = 0; k < 9; k++)
        {
            var at = new Vector3(xEnd - Rand(0.3f, 2.2f), y0 + 0.08f, DrainCorrZ + Rand(-1.1f, 1.1f));
            float s = Rand(0.12f, 0.35f);
            Cube(D.props, "Gravat_Beton", at, new Vector3(s, s * 0.6f, s * Rand(0.7f, 1.3f)), Quaternion.Euler(Rand(-20f, 20f), Rand(0f, 360f), Rand(-20f, 20f)), debris, false, -1);
        }
        CaveProp(D, "rock_07", new Vector3(xEnd - 1.2f, y0, DrainCorrZ + 1.0f), Rand(0f, 360f), new Vector3(0.5f, 0.35f, 0.5f));
        Scratches(D.props, new Vector3(xEnd - 0.01f, y0 + 1.1f, DrainCorrZ + 1.05f), Vector3.left, 6, 0.5f);
        Scratches(D.props, new Vector3(xEnd - 0.01f, y0 + 0.7f, DrainCorrZ - 1.0f), Vector3.left, 5, 0.4f);
        CaveView(D, "Vue_Drains_Collecteur", new Vector3(xW + 2f, y0, DrainCorrZ + 0.8f), new Vector3(DrainGateX, y0 + 1.2f, DrainCorrZ));
        CaveView(D, "Vue_Drains_Trou", new Vector3(xEnd - 5f, y0, DrainCorrZ - 0.6f), new Vector3(xEnd, y0 + 0.9f, DrainCorrZ));
    }

    // ───────────────────────── Éboulement et galerie de contournement ─────────────────────────

    /// Le plafond du collecteur s'est effondré : dalle tombée en biais, ferraillage, blocs de béton. Infranchissable
    /// (un mur invisible tient le tas) : on passe par la galerie de service qui descend au sud.
    static void DrainCollapse(LevelDef D, Material mw)
    {
        float y0 = DrainY, y1 = DrainY + DrainH, x = DrainCollapseX, zc = DrainCorrZ;
        var root = Child(D.props, "Eboulement_Collecteur");
        var conc = Mat("Drain_Mur", D.wall);
        var rebar = Mat("Fer_Beton", new Color(0.24f, 0.16f, 0.1f), 0.3f);
        // Dalle de plafond tombée, appuyée contre le tas
        Cube(root, "Dalle_Tombee", new Vector3(x - 0.2f, y0 + 1.2f, zc - 0.1f), new Vector3(2.4f, 0.28f, 3.2f), Quaternion.Euler(4f, 6f, 38f), conc, false, -1);
        Cube(root, "Dalle_Tombee", new Vector3(x + 1.1f, y0 + 0.9f, zc + 0.6f), new Vector3(1.6f, 0.25f, 1.7f), Quaternion.Euler(-14f, 25f, -30f), conc, false, -1);
        // Trou au plafond (bord déchiqueté), d'où pend le ferraillage
        Cube(root, "Plafond_Trou", new Vector3(x, y1 - 0.01f, zc), new Vector3(2.2f, 0.02f, 2.4f), Quaternion.identity, Mat("Ombre_Trou", new Color(0.01f, 0.01f, 0.01f), 0f), false, -1);
        for (int k = 0; k < 9; k++)
        {
            var top = new Vector3(x + Rand(-1f, 1f), y1 - 0.02f, zc + Rand(-1.1f, 1.1f));
            float len = Rand(0.6f, 1.8f);
            var tilt = Quaternion.Euler(Rand(-35f, 35f), 0f, Rand(-35f, 35f));
            Cylinder(root, "Fer_A_Beton", top + tilt * Vector3.down * (len * 0.5f), 0.012f, len, tilt, rebar, false);
        }
        // Tas de blocs, du sol jusqu'à mi-hauteur
        for (int k = 0; k < 26; k++)
        {
            float u = Rand(-1.4f, 1.4f), w = Rand(-1.35f, 1.35f);
            float hgt = Mathf.Max(0.05f, 1.6f - Mathf.Abs(u) * 0.9f + Rand(-0.3f, 0.2f));
            float sz = Rand(0.25f, 0.75f);
            Cube(root, "Bloc_Beton", new Vector3(x + u, y0 + Rand(0f, hgt), zc + w), new Vector3(sz, sz * Rand(0.4f, 0.8f), sz * Rand(0.7f, 1.3f)),
                Quaternion.Euler(Rand(-30f, 30f), Rand(0f, 360f), Rand(-30f, 30f)), conc, false, -1);
        }
        for (int k = 0; k < 14; k++)
        {
            var at = new Vector3(x + Rand(-2.6f, 2.6f), y0 + 0.05f, zc + Rand(-1.3f, 1.3f));
            float sz = Rand(0.08f, 0.22f);
            Cube(root, "Gravat_Beton", at, new Vector3(sz, sz * 0.6f, sz), Quaternion.Euler(Rand(-20f, 20f), Rand(0f, 360f), Rand(-20f, 20f)), conc, false, -1);
        }
        CaveProp(D, "rock_07", new Vector3(x - 1.3f, y0, zc - 0.8f), Rand(0f, 360f), new Vector3(0.9f, 0.6f, 0.9f));
        CaveProp(D, "rock_07", new Vector3(x + 1.4f, y0, zc + 0.9f), Rand(0f, 360f), new Vector3(0.7f, 0.5f, 0.7f));
        // Mur invisible qui tient le tas
        var block = Cube(root, "Eboulement_Collision", new Vector3(x, y0 + DrainH * 0.5f, zc), new Vector3(2.4f, DrainH, 3f), Quaternion.identity, conc, true, _layerWalls);
        block.GetComponent<Renderer>().enabled = false;
        // Poussière qui tombe encore, une lampe de chantier posée au pied
        Leak(D, root, new Vector3(x - 1.9f, y0, zc + 0.9f));
        Plaque(D, "DANGER — EFFONDREMENT", new Vector3(x - 3.2f, y0 + 1.9f, zc + 1.5f - Wall * 0.5f - 0.02f), Vector3.back);
        Stripes(D, new Vector3(x - 2.5f, y0, zc), Vector3.forward, 2.8f);
        CaveView(D, "Vue_Drains_Eboulement", new Vector3(x - 6.5f, y0, zc - 0.5f), new Vector3(x, y0 + 1.1f, zc));
        Marker(D, "Eboulement (detour par le sud)", new Vector3(x - 2.5f, y0, zc), Color.red);
    }

    /// Galerie de service au sud du collecteur : deux puits de liaison, une longue galerie basse avec des tuyaux,
    /// et le local de maintenance des égoutiers (établi, casiers, lit de camp, la note d'un ouvrier).
    static void DrainBypass(LevelDef D, Plan p, Dictionary<char, PRoom> rooms, Material metal, Material rust)
    {
        float y0 = DrainY, y1 = DrainY + DrainH;
        var pipeMat = Mat("Tuyau_Rouille", new Color(0.3f, 0.22f, 0.17f), 0.35f);
        float xW = p.X(3) + 1.5f, xE = p.X(14) + 1.5f, zS = p.Z(9) - 1.5f, zN = p.Z(4);
        // Tuyaux le long des galeries (descente ouest, galerie sud, remontée est)
        Pipe(D.props, new Vector3(xW + 1.15f, y1 - 0.35f, (zN + zS) * 0.5f), Vector3.forward, zN - zS, 0.12f, pipeMat, PipeStyle.Metal);
        Pipe(D.props, new Vector3((xW + xE) * 0.5f, y1 - 0.35f, zS - 1.15f), Vector3.right, xE - xW, 0.16f, pipeMat, PipeStyle.Metal);
        Pipe(D.props, new Vector3((xW + xE) * 0.5f, y0 + 0.3f, zS - 1.2f), Vector3.right, xE - xW, 0.1f, metal, PipeStyle.Metal);
        Pipe(D.props, new Vector3(xE - 1.15f, y1 - 0.35f, (zN + zS) * 0.5f), Vector3.forward, zN - zS, 0.12f, pipeMat, PipeStyle.Metal);
        foreach (var z in new[] { -93f, -99f }) Puddle(D.props, new Vector3(xW + Rand(-0.4f, 0.4f), y0 + 0.01f, z), Rand(0.6f, 1.0f));
        Puddle(D.props, new Vector3(52f, y0 + 0.01f, zS + Rand(-0.5f, 0.5f)), 1.2f);
        Leak(D, D.props, new Vector3(xE + 0.3f, y0, -96f));
        WaterSound(D.props, new Vector3(56f, y0 + 2f, zS), SndDrip, 0.4f, 9f, D.number);
        CaveProp(D, "Barrel_01", new Vector3(xW - 0.9f, y0, p.Z(9) - 0.5f), Rand(0f, 360f), new Vector3(0.6f, 0.9f, 0.6f), true);
        CaveProp(D, "wooden_crate_01", new Vector3(xE + 0.8f, y0, p.Z(9) - 0.6f), Rand(0f, 360f), new Vector3(0.8f, 0.7f, 0.8f), true);
        CaveProp(D, "cardboard_box_01", new Vector3(64f, y0, zS - 1.0f), Rand(0f, 360f), new Vector3(0.55f, 0.4f, 0.55f), true);
        Plaque(D, "GALERIE DE SERVICE", new Vector3(p.X(4) + 1.6f, y0 + 2.3f, p.Z(4) + Wall * 0.5f + 0.02f), Vector3.forward);   // à côté de l'ouverture, pas au-dessus du vide
        Scratches(D.props, new Vector3(p.X(14) + Wall * 0.5f + 0.01f, y0 + 1.2f, -94f), Vector3.right, 5, 0.45f);
        CaveView(D, "Vue_Drains_Galerie", new Vector3(xW + 1f, y0, zS), new Vector3(xE, y0 + 1.1f, zS));

        if (!rooms.TryGetValue('M', out var mr)) return;
        var R = mr.r; float yy = mr.y;
        if (mr.door != null) mr.door.displayName = "la porte du local de maintenance";
        // Établi et outils contre le mur nord
        CaveProp(D, "portable_welding_cart", new Vector3(R.xMin + 1.2f, yy, R.yMax - 0.7f), 180f, new Vector3(0.9f, 1.1f, 0.7f), true);
        var bench = Cube(D.props, "Etabli", new Vector3(R.center.x, yy + 0.45f, R.yMax - 0.5f), new Vector3(2.4f, 0.9f, 0.75f), Quaternion.identity, Mat("Bois_Etabli", new Color(0.36f, 0.27f, 0.18f), 0.25f), true, _layerFurniture);
        Cube(D.props, "Etabli_Panneau", new Vector3(R.center.x, yy + 1.55f, R.yMax - Wall * 0.5f - 0.03f), new Vector3(2.4f, 1.1f, 0.04f), Quaternion.identity, Mat("Panneau_Outils", new Color(0.5f, 0.42f, 0.3f), 0.2f), false, -1);
        for (int k = 0; k < 6; k++)
            Cube(D.props, "Outil", new Vector3(R.center.x - 1f + k * 0.4f, yy + 1.5f + Rand(-0.2f, 0.25f), R.yMax - Wall * 0.5f - 0.07f), new Vector3(0.05f, Rand(0.25f, 0.45f), 0.03f), Quaternion.Euler(0f, 0f, Rand(-15f, 15f)), metal, false, -1);
        CaveProp(D, "tire_pump", new Vector3(R.center.x + 0.7f, yy + 0.9f, R.yMax - 0.5f), Rand(0f, 360f), new Vector3(0.25f, 0.5f, 0.25f));
        CaveProp(D, "Lantern_01", new Vector3(R.center.x - 0.8f, yy + 0.9f, R.yMax - 0.45f), Rand(0f, 360f), new Vector3(0.22f, 0.38f, 0.22f));
        CaveProp(D, "folding_wooden_stool", new Vector3(R.center.x - 0.2f, yy, R.yMax - 1.3f), Rand(0f, 360f), new Vector3(0.4f, 0.5f, 0.4f), true);
        // Étagères et casiers contre le mur ouest
        CaveProp(D, "steel_frame_shelves_01", new Vector3(R.xMin + 0.45f, yy, R.center.y + 1f), 270f, new Vector3(0.6f, 2.0f, 1.6f), true);
        CaveProp(D, "vintage_cabinet_01", new Vector3(R.xMin + 0.4f, yy, R.center.y - 1.4f), 90f, new Vector3(0.6f, 1.7f, 1.0f), true);
        // Lit de camp et caisse-chevet contre le mur est : quelqu'un a dormi ici
        CaveProp(D, "old_bed_frame", new Vector3(R.xMax - 1.1f, yy, R.center.y), 0f, new Vector3(1.0f, 0.7f, 2.0f), true);
        CaveProp(D, "wooden_crate_01", new Vector3(R.xMax - 0.45f, yy, R.center.y - 1.6f), 10f, new Vector3(0.55f, 0.5f, 0.55f), true);
        CaveProp(D, "vintage_radio_transceiver", new Vector3(R.xMax - 0.45f, yy + 0.5f, R.center.y - 1.6f), -100f, new Vector3(0.35f, 0.22f, 0.25f));
        CaveProp(D, "trashbag", new Vector3(R.xMin + 1.3f, yy, R.yMin + 0.6f), Rand(0f, 360f), new Vector3(0.6f, 0.6f, 0.6f), true);
        CaveProp(D, "Barrel_02", new Vector3(R.xMax - 0.6f, yy, R.yMax - 0.6f), Rand(0f, 360f), new Vector3(0.6f, 0.9f, 0.6f), true);
        TallyMarks(D.props, new Vector3(R.xMax - Wall * 0.5f - 0.01f, yy + 1.6f, R.center.y + 0.8f), Vector3.left, 23);
        PlaceItem(D, "note_labo_13", new Vector3(R.center.x + 0.3f, yy + 0.92f, R.yMax - 0.45f), Rand(0f, 360f));
        var lamp = PointLight(D, new Vector3(R.center.x, yy + 2.5f, R.center.y), 8f, D.props);
        lamp.color = new Color(1f, 0.78f, 0.5f); lamp.intensity = 0.6f;
        DressRoom(D, mr, false, DrainH);   // caisses, cartons, fûts, extincteur le long des murs restants
        CaveView(D, "Vue_Drains_Maintenance", new Vector3(R.center.x - 1.5f, yy, R.yMin + 0.8f), new Vector3(R.center.x, yy + 0.9f, R.yMax));
        Marker(D, "Local de maintenance (-8,5)", new Vector3(R.center.x, yy, R.center.y), Color.green);
    }

    /// Griffures sur une paroi : traits fins et sombres, en biais, face à « outward ».
    static void Scratches(Transform p, Vector3 at, Vector3 outward, int n, float len)
    {
        var m = Mat("Griffure", new Color(0.05f, 0.04f, 0.035f), 0.1f);
        var rot = Quaternion.LookRotation(-outward, Vector3.up);
        var side = Vector3.Cross(Vector3.up, outward).normalized;
        for (int k = 0; k < n; k++)
        {
            var c = at + side * ((k - n * 0.5f) * 0.05f) + Vector3.up * Rand(-0.08f, 0.08f);
            Cube(p, "Griffure", c, new Vector3(0.012f, len * Rand(0.7f, 1.1f), 0.006f), rot * Quaternion.Euler(0f, 0f, Rand(-25f, -12f)), m, false, -1);
        }
    }

    /// Bâtons pour compter les jours (paquets de cinq, le cinquième en travers), face à « outward ».
    static void TallyMarks(Transform p, Vector3 at, Vector3 outward, int days)
    {
        var m = Mat("Griffure", new Color(0.05f, 0.04f, 0.035f), 0.1f);
        var rot = Quaternion.LookRotation(-outward, Vector3.up);
        var side = Vector3.Cross(Vector3.up, outward).normalized;
        int groups = (days + 4) / 5;
        for (int g = 0; g < groups; g++)
        {
            int row = g / 6, col = g % 6;
            var o = at + side * (col * 0.26f) - Vector3.up * (row * 0.24f);
            int inGroup = Mathf.Min(5, days - g * 5);
            for (int k = 0; k < Mathf.Min(4, inGroup); k++)
                Cube(p, "Baton", o + side * (k * 0.04f), new Vector3(0.012f, 0.17f, 0.006f), rot * Quaternion.Euler(0f, 0f, Rand(-6f, 6f)), m, false, -1);
            if (inGroup == 5)
                Cube(p, "Baton", o + side * 0.06f + outward * 0.004f, new Vector3(0.012f, 0.24f, 0.006f), rot * Quaternion.Euler(0f, 0f, 62f), m, false, -1);
        }
    }

    // ───────────────────────── Le boyau du sujet 7 ─────────────────────────

    /// Boyau creusé à la main (générateur des grottes, petite grille) : du trou du collecteur à la brèche de la quarantaine.
    static void DrainEscapeTunnel(LevelDef D, Transform root)
    {
        const float gx0 = 92f, gy0 = -109.5f, gz0 = -91f;
        const int nx = 33, ny = 27, nz = 16; // 16 × 13 × 7,5 m ; le bord nord (z = -83,5) est l'axe du mur sud du labo
        UseCaveGrid(gx0, gy0, gz0, nx, ny, nz, MatFolder + "/CaveMeshesDrains.asset",
            (x, y, z, pt) => (x == 0 && Mathf.Abs(pt.z - DrainCorrZ) < 0.7f && pt.y > DrainY - 0.01f && pt.y < DrainY + 1.8f)
                          || (z == nz - 1 && Mathf.Abs(pt.x - BreachX) < 0.65f && pt.y > LabY - 0.01f && pt.y < LabY + 1.8f),
            null, 2);
        _caveShapes = new List<CaveShape>();
        var path = new List<Vector3>
        {
            new Vector3(91f, -107.3f, DrainCorrZ), new Vector3(95f, -106.3f, -85.6f), new Vector3(98.5f, -104.7f, -86.8f),
            new Vector3(101.8f, -103f, -87.4f), new Vector3(104.6f, -101.3f, -86.6f), new Vector3(103.6f, -99.9f, -85f),
            new Vector3(BreachX, -99.2f, -83f),
        };
        // Rayons continus d'un tronçon à l'autre (AddTube les tire au hasard par tronçon : marche nette à chaque coude)
        var radii = new float[path.Count];
        for (int i = 0; i < path.Count; i++) radii[i] = 1.1f * Rand(0.92f, 1.08f);
        for (int i = 0; i < path.Count - 1; i++)
            _caveShapes.Add(new CaveShape { A = path[i], B = path[i + 1], rA = radii[i], rB = radii[i + 1], noise = 0.35f });
        // Bouts évasés : la roche doit envelopper entièrement les deux trous (sinon on voit le vide autour du manchon).
        // Centre à sol + r / 1,8 (aplatissement du sol des formes) : le sol du boyau affleure le seuil du trou.
        const float flare = 1.7f;
        _caveShapes.Add(new CaveShape { A = new Vector3(91.4f, DrainY + flare / 1.8f, DrainCorrZ), B = new Vector3(93.6f, DrainY + flare / 1.8f + 0.1f, DrainCorrZ - 0.2f), rA = flare, rB = flare * 0.85f, noise = 0.35f });
        _caveShapes.Add(new CaveShape { A = new Vector3(102.9f, LabY + flare / 1.8f + 0.1f, -85.6f), B = new Vector3(BreachX, LabY + flare / 1.8f, -83f), rA = flare * 0.85f, rB = flare, noise = 0.35f });
        var tunnel = Child(root, "Boyau_Sujet7");
        tunnel.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        BuildCaveMeshes(tunnel, BuildCaveField(), D);
        Physics.SyncTransforms();

        // Manchons derrière les deux trous (la surface s'arrête une demi-maille après le bord de la grille)
        var conc = Mat("Drain_Mur", D.wall);
        BreachSleeve(tunnel, new Vector3(DrainX0 + 22f * PlanCell + Wall * 0.5f, DrainY, DrainCorrZ), Vector3.right, 1.4f, 1.8f, 0.8f, conc);
        BreachSleeve(tunnel, new Vector3(BreachX, LabY, PlanZ1 - 16f * PlanCell - Wall * 0.5f), Vector3.back, 1.3f, 1.8f, 0.8f, conc);

        // Le long du boyau : bâtons des jours, griffures, couverture, gamelle, lampe morte, le carnet du sujet 7
        Vector3 Along(float t)
        {
            float total = 0f; for (int i = 0; i < path.Count - 1; i++) total += Vector3.Distance(path[i], path[i + 1]);
            float d = t * total;
            for (int i = 0; i < path.Count - 1; i++)
            {
                float l = Vector3.Distance(path[i], path[i + 1]);
                if (d <= l) return Vector3.Lerp(path[i], path[i + 1], d / l);
                d -= l;
            }
            return path[path.Count - 1];
        }
        bool WallHit(Vector3 c, Vector3 dir, out RaycastHit hit) =>
            Physics.Raycast(c, dir, out hit, 3f, 1 << _layerGround, QueryTriggerInteraction.Ignore);
        void OnWall(float t, bool left, System.Action<Vector3, Vector3> put)
        {
            var c = Along(t); var fwd = (Along(Mathf.Min(1f, t + 0.02f)) - Along(Mathf.Max(0f, t - 0.02f))); fwd.y = 0f;
            var side = Vector3.Cross(Vector3.up, fwd.normalized) * (left ? 1f : -1f);
            if (WallHit(c + Vector3.up * 0.2f, side, out var h) && h.normal.y < 0.5f)
            {
                var n = h.normal; n.y = 0f; n.Normalize();
                put(h.point + n * 0.01f, n);
            }
        }
        OnWall(0.2f, true, (pt, n) => TallyMarks(D.props, pt + Vector3.up * 0.25f, n, 63));
        OnWall(0.35f, false, (pt, n) => Scratches(D.props, pt, n, 7, 0.6f));
        OnWall(0.62f, true, (pt, n) => Scratches(D.props, pt, n, 5, 0.45f));
        OnWall(0.8f, false, (pt, n) => TallyMarks(D.props, pt + Vector3.up * 0.2f, n, 17));
        void OnFloor(float t, System.Action<Vector3> put) { if (CaveFloor(Along(t) + Vector3.up * 0.5f, out var h)) put(h.point); }
        OnFloor(0.12f, f =>
        {
            Cube(D.props, "Couverture", f + Vector3.up * 0.03f, new Vector3(0.9f, 0.05f, 1.5f), Quaternion.Euler(Rand(-3f, 3f), Rand(0f, 360f), Rand(-3f, 3f)),
                 Mat("Couverture", new Color(0.32f, 0.36f, 0.42f), 0.05f), false, -1);
            PlaceItem(D, "note_labo_9", f + new Vector3(0.15f, 0.07f, 0.1f), Rand(0f, 360f));
        });
        OnFloor(0.17f, f => CaveProp(D, "pot_enamel_01", f, Rand(0f, 360f), new Vector3(0.22f, 0.14f, 0.22f)));
        OnFloor(0.18f, f => Cylinder(D.props, "Cuillere_Usee", f + Vector3.up * 0.01f, 0.008f, 0.17f, Quaternion.Euler(90f, Rand(0f, 360f), 0f), Mat("Inox", new Color(0.6f, 0.6f, 0.62f), 0.7f), false));
        OnFloor(0.45f, f => CaveProp(D, "small_plastic_torch", f, Rand(0f, 360f), new Vector3(0.2f, 0.2f, 0.2f)));
        OnFloor(0.55f, f => CaveProp(D, "wooden_candlestick", f, 0f, new Vector3(0.1f, 0.22f, 0.1f)));
        CaveView(D, "Vue_Drains_Boyau", path[1] + Vector3.down * 0.9f, path[3]);
    }

    /// Manchon derrière un trou percé dans un mur : quatre blocs qui ferment l'espace entre le mur et le boyau.
    /// faceBottom = milieu du bas du trou, sur la face extérieure du mur ; outward = vers le boyau.
    static void BreachSleeve(Transform p, Vector3 faceBottom, Vector3 outward, float w, float h, float depth, Material m)
    {
        var side = Vector3.Cross(Vector3.up, outward).normalized;
        var mid = faceBottom + outward * (depth * 0.5f);
        var rot = Quaternion.LookRotation(outward, Vector3.up); // x = côté, z = profondeur
        const float t = 0.7f;
        Cube(p, "Manchon_Breche", mid + Vector3.up * (h + t * 0.5f), new Vector3(w + 2f * t, t, depth), rot, m, true, _layerWalls);
        Cube(p, "Manchon_Breche_Sol", mid + Vector3.down * 0.25f, new Vector3(w + 2f * t, 0.5f, depth), rot, m, true, _layerGround);
        foreach (var s in new[] { -1f, 1f })
            Cube(p, "Manchon_Breche", mid + side * (s * (w + t) * 0.5f) + Vector3.up * (h * 0.5f), new Vector3(t, h + 0.5f, depth), rot, m, true, _layerWalls);
    }

    // ───────────────────────── Côté labo : la brèche de la quarantaine ─────────────────────────

    static void LabBreach(LevelDef L, PRoom q)
    {
        float y = q.y, zw = q.r.yMin; // mur sud de la quarantaine
        var wallMat = Mat("Labo_Mur", new Color(0.8f, 0.86f, 0.84f));
        var rebar = Mat("Fer_Beton", new Color(0.25f, 0.18f, 0.13f), 0.3f);
        // Bords déchiquetés : éclats de béton collés au pourtour, fers à béton tordus
        for (int k = 0; k < 10; k++)
        {
            float a = k / 10f * Mathf.PI;
            var at = new Vector3(BreachX + Mathf.Cos(a) * 0.75f, y + 0.9f + Mathf.Sin(a) * 1.0f, zw + 0.02f);
            if (k == 0 || k == 9) at.y = y + Rand(0.3f, 1.2f);
            float s = Rand(0.15f, 0.3f);
            Cube(L.props, "Breche_Eclat", at, new Vector3(s, s, 0.22f), Quaternion.Euler(0f, 0f, Rand(0f, 90f)), wallMat, false, -1);
        }
        for (int k = 0; k < 4; k++)
        {
            var at = new Vector3(BreachX + Rand(-0.6f, 0.6f), y + Rand(0.4f, 1.6f), zw);
            Cylinder(L.props, "Fer_A_Beton", at + Vector3.forward * 0.12f, 0.008f, 0.35f, Quaternion.Euler(70f + Rand(-15f, 15f), Rand(-30f, 30f), 0f), rebar, false);
        }
        // Gravats au sol, côté chambre
        for (int k = 0; k < 8; k++)
        {
            var at = new Vector3(BreachX + Rand(-1.2f, 1.2f), y + 0.06f, zw + Rand(0.3f, 1.6f));
            float s = Rand(0.08f, 0.25f);
            Cube(L.props, "Gravat_Beton", at, new Vector3(s, s * 0.6f, s), Quaternion.Euler(Rand(-20f, 20f), Rand(0f, 360f), Rand(-20f, 20f)), wallMat, false, -1);
        }
        // Ruban de confinement arraché, alarme rouge, scellés, rapport d'incident
        var tape = Mat("Ruban_Confinement", new Color(0.95f, 0.78f, 0.1f), 0.3f);
        Cube(L.props, "Ruban_Confinement", new Vector3(BreachX - 0.45f, y + 1.3f, zw + 0.06f), new Vector3(1.0f, 0.06f, 0.005f), Quaternion.Euler(0f, 0f, -28f), tape, false, -1);
        Cube(L.props, "Ruban_Confinement", new Vector3(BreachX + 0.75f, y + 0.95f, zw + 0.06f), new Vector3(0.05f, 0.9f, 0.005f), Quaternion.Euler(0f, 0f, 8f), tape, false, -1); // pend, arraché
        Cube(L.props, "Ruban_Confinement", new Vector3(BreachX - 0.2f, y + 0.02f, zw + 0.8f), new Vector3(1.3f, 0.005f, 0.06f), Quaternion.Euler(0f, 35f, 0f), tape, false, -1);
        PlaqueBig(L, "CONFINEMENT — SUJET 7", new Vector3(BreachX, y + 2.55f, zw + Wall * 0.5f + 0.03f), Vector3.forward, 0.011f, 1.8f, 0.24f);
        var red = PointLight(L, new Vector3(BreachX, y + 2.9f, zw + 0.8f), 6f, L.props);
        red.color = new Color(1f, 0.12f, 0.06f); red.intensity = 0.9f;
        red.gameObject.AddComponent<LightFlicker>();
        Cube(L.props, "Alarme_Confinement", new Vector3(BreachX, y + 3.0f, zw + 0.12f), new Vector3(0.2f, 0.14f, 0.14f), Quaternion.identity, GlowMat("Lampe_Secours", new Color(1f, 0.1f, 0.05f), 2.5f), false, -1);
        PlaceItem(L, "note_labo_11", new Vector3(BreachX + 1.4f, y + 0.02f, zw + 1.3f), Rand(0f, 360f));
        CaveView(L, "Vue_Labo_Breche", new Vector3(BreachX + 0.4f, y, zw + 3.2f), new Vector3(BreachX, y + 0.9f, zw));
        Marker(L, "Breche (drains -> labo)", new Vector3(BreachX, y, zw + 1f), Color.cyan);
    }
}
