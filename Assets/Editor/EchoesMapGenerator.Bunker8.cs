// Niveau -8, deux sous-niveaux côte à côte (même profondeur, reliés par un tunnel-sas à deux portes blindées), construits à partir de plans dessinés en texte (une lettre = une case de 3 m ;
// « . » couloir, « : » « = » « ~ » grands espaces ouverts — hall, hangar, atrium) :
//   · le bunker (y = -100) : on y arrive par le tunnel du gouffre ; il faut relancer le groupe électrogène,
//     récupérer le badge dans le bureau du commandant, puis franchir le sas du laboratoire ;
//   · le laboratoire (à l'est) : décontamination, cuves, salle d'opération, cellules, serveurs…
//     et, au fond de la salle de contrôle, la porte ronde scellée qui mène au -9.
// Les murs, les portes et l'éclairage sont déduits des plans : pour modifier un étage, il suffit de redessiner le plan.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    const float LabY = -100f, LabH = 3.6f;      // même profondeur que le bunker, à l'est
    const float LabX0 = 50f, SasX0 = 38f;         // le tunnel-sas relie le bunker (x = 38) au labo (x = 50)
    const float PlanX0 = -52f, PlanZ1 = -35.5f, PlanCell = 3f;
    const float VaultCY = 1.65f, VaultR = 1.45f;  // porte ronde : centre au-dessus du sol, rayon de l'anneau (le bas ne touche pas le sol)
    const int VaultRow = 13;                       // ligne du plan du labo où la porte ronde perce le mur est (vers le -9)
    const string DirectionKey = "cle_direction";

    // ── Plans (ligne 0 = nord ; « . » = couloir ; « # » = roche ; une lettre = une pièce) ──
    // L'entrée du tunnel du gouffre arrive à l'ouest, sur la ligne 7.
    static readonly string[] BunkerPlan =
    {
        "GGGEEEEEE.RRRRRKKKKK.NNNNNNNNN",
        "GGGEEEEEE.RRRRRKKKKK.NNNNNNNNN",
        "GGGEEEEEE.RRRRRKKKKK.NNNNNNNNN",
        "..........RRRRRKKKKK..........",
        ":::::::::............BBBBBCCCC",
        ":::::::::.==========.BBBBBCCCC",
        ":::::::::.==========.BBBBBCCCC",
        ":::::::::.==========..........",
        ":::::::::.==========.WWOOOHHHH",
        ":::::::::.==========.WWOOOHHHH",
        ":::::::::.==========.WWOOOHHHH",
        ":::::::::.==========.WWOOOHHHH",
        "VVVVIIIII.PPPPPTTTTT..........",
        "VVVVIIIII.PPPPPTTTTT.JJJJJYYYY",
        "VVVVIIIII.PPPPPTTTTT.JJJJJYYYY",
        "VVVVIIIII.PPPPPTTTTT.JJJJJYYYY",
    };

    static readonly Dictionary<char, string> BunkerNames = new Dictionary<char, string>
    {
        ['G'] = "Poste de garde", ['D'] = "Dortoir A", ['E'] = "Dortoir B", ['R'] = "Réfectoire", ['K'] = "Cuisine",
        ['S'] = "Réserves", ['N'] = "Archives militaires", ['B'] = "Salle de briefing", ['C'] = "Commandant",
        ['V'] = "Vestiaires", ['I'] = "Infirmerie", ['P'] = "Groupe électrogène", ['T'] = "Atelier",
        ['H'] = "Ventilation", ['M'] = "Accès laboratoire", ['J'] = "Cellules", ['W'] = "Armurerie", ['O'] = "Radio",
        ['Y'] = "Réservoirs",
    };

    static readonly string[] LabPlan =
    {
        "OOOOOAAAA.HHHHHPPPPP.SSSSSSSSS",
        "OOOOOAAAA.HHHHHPPPPP.SSSSSSSSS",
        "OOOOOAAAA.HHHHHPPPPP.SSSSSSSSS",
        "..............................",
        "UUUDDDXXX.~~~~~~~~~~.ZZZZZZZZZ",
        "UUUDDDXXX.~~~~~~~~~~.ZZZZZZZZZ",
        "UUUDDDXXX.~~~~~~~~~~.ZZZZZZZZZ",
        "UUU.......~~~~~~~~~~.ZZZZZZZZZ",
        "UUUJJJJJJ.~~~~~~~~~~.ZZZZZZZZZ",
        "UUUJJJJJJ.~~~~~~~~~~.ZZZZZZZZZ",
        "UUUJJJJJJ.~~~~~~~~~~.ZZZZZZZZZ",
        "FFFFFFFFF.~~~~~~~~~~.ZZZZZZZZZ",
        "FFFFFFFFF............CCCCCCCCC",
        "RRRRVVVVV.IIIIIQQQQQ.CCCCCCCCC",
        "RRRRVVVVV.IIIIIQQQQQ.CCCCCCCCC",
        "RRRRVVVVV.IIIIIQQQQQ.CCCCCCCCC",
    };

    static readonly Dictionary<char, string> LabNames = new Dictionary<char, string>
    {
        ['O'] = "Bureaux", ['H'] = "Archives", ['P'] = "Pharmacie", ['S'] = "Serveurs", ['M'] = "Escalier",
        ['A'] = "Analyses", ['Z'] = "Salle des cuves", ['C'] = "Salle de contrôle", ['U'] = "Décontamination",
        ['F'] = "Chambre froide", ['X'] = "Salle d'opération", ['D'] = "Directeur", ['J'] = "Isolement",
        ['R'] = "Salle de repos", ['V'] = "Vestiaires", ['I'] = "Stockage biologique", ['Q'] = "Quarantaine",
    };

    // ───────────────────────── Plans → géométrie ─────────────────────────

    class Plan
    {
        public string[] rows; public float x0, z1, cell, y, h;
        public bool lab;
        public int NX => rows[0].Length;
        public int NZ => rows.Length;
        public char At(int i, int j) => i < 0 || j < 0 || i >= NX || j >= NZ ? '#' : rows[j][i];
        /// Grands espaces ouverts : traités comme le couloir (pas de murs entre eux), mais meublés à part.
        public static bool Open(char c) => c == '.' || c == ':' || c == '=' || c == '~';
        public char Norm(int i, int j) { char c = At(i, j); return Open(c) ? '.' : c; }
        public Rect? floorHole, ceilHole;
        public float X(int i) => x0 + i * cell;            // bord ouest de la colonne i
        public float Z(int j) => z1 - j * cell;            // bord nord de la ligne j
        public Vector3 Center(int i, int j) => new Vector3(X(i) + cell * 0.5f, y, Z(j) - cell * 0.5f);
    }

    class PRoom
    {
        public char id; public string name;
        public int i0 = int.MaxValue, i1 = int.MinValue, j0 = int.MaxValue, j1 = int.MinValue;
        public Rect r;                                     // emprise (x, z)
        public float y;
        public readonly List<Vector3> doorPts = new List<Vector3>();
        public Door door;
        public Vector3 C => new Vector3(r.center.x, y, r.center.y);
        public Vector3 P(float x, float z) => new Vector3(x, y, z);
    }

    struct PEdge { public bool horiz; public int a, b; }   // horiz : bord de ligne b (z = Z(b)), colonne a ; sinon bord de colonne a (x = X(a)), ligne b

    static Plan BunkerMap(float y, float h) => new Plan { rows = BunkerPlan, x0 = PlanX0, z1 = PlanZ1, cell = PlanCell, y = y, h = h };
    static Plan LabMap() => new Plan { rows = LabPlan, x0 = LabX0, z1 = PlanZ1, cell = PlanCell, y = LabY, h = LabH, lab = true };

    /// Construit sols, plafonds, murs et portes d'un plan. doorsSpec : liaisons voulues entre deux zones (sinon : chaque pièce ↔ couloir).
    static Dictionary<char, PRoom> BuildPlan(LevelDef L, Transform root, Plan p, Material wall, Material floor, Material ceil,
        List<(char a, char b)> doorsSpec, Dictionary<PEdge, Hole> openings, Material doorMat, Dictionary<char, string> names)
    {
        float y0 = p.y, y1 = p.y + p.h;
        var rooms = new Dictionary<char, PRoom>();
        for (int j = 0; j < p.NZ; j++)
            for (int i = 0; i < p.NX; i++)
            {
                char c = p.At(i, j);
                if (Plan.Open(c) || c == '#') continue;
                if (!rooms.TryGetValue(c, out var r)) rooms[c] = r = new PRoom { id = c, name = names.TryGetValue(c, out var n) ? n : c.ToString(), y = y0 };
                r.i0 = Mathf.Min(r.i0, i); r.i1 = Mathf.Max(r.i1, i); r.j0 = Mathf.Min(r.j0, j); r.j1 = Mathf.Max(r.j1, j);
            }
        foreach (var r in rooms.Values) r.r = Rect.MinMaxRect(p.X(r.i0), p.Z(r.j1 + 1), p.X(r.i1 + 1), p.Z(r.j0));

        // Sols et plafonds (bandes par ligne)
        for (int j = 0; j < p.NZ; j++)
        {
            int s = -1;
            for (int i = 0; i <= p.NX; i++)
            {
                bool o = i < p.NX && p.At(i, j) != '#';
                if (o && s < 0) s = i;
                if (!o && s >= 0)
                {
                    var strip = Rect.MinMaxRect(p.X(s), p.Z(j + 1), p.X(i), p.Z(j));
                    if (p.floorHole.HasValue && p.floorHole.Value.Overlaps(strip))
                        SlabWithHole(root, "Sol", strip.xMin, strip.xMax, strip.yMin, strip.yMax, y0 - Slab, y0, Clip(p.floorHole.Value, strip), floor, _layerGround);
                    else Box(root, "Sol", new Vector3(p.X(s), y0 - Slab, p.Z(j + 1)), new Vector3(p.X(i), y0, p.Z(j)), floor, _layerGround);
                    if (p.ceilHole.HasValue && p.ceilHole.Value.Overlaps(strip))
                        SlabWithHole(root, "Plafond", strip.xMin, strip.xMax, strip.yMin, strip.yMax, y1, y1 + Slab, Clip(p.ceilHole.Value, strip), ceil, _layerWalls);
                    else Box(root, "Plafond", new Vector3(p.X(s), y1, p.Z(j + 1)), new Vector3(p.X(i), y1 + Slab, p.Z(j)), ceil, _layerWalls);
                    s = -1;
                }
            }
        }

        // Portes : une par liaison, au milieu de la frontière commune
        var doorEdges = new Dictionary<PEdge, (char a, char b)>();
        var spec = new List<(char a, char b)>(doorsSpec);
        foreach (var r in rooms.Values)
            if (!spec.Exists(d => d.a == r.id || d.b == r.id)) spec.Add((r.id, '.'));
        foreach (var (a, b) in spec)
        {
            var cand = new List<PEdge>();
            for (int jj = 0; jj <= p.NZ; jj++)
                for (int i = 0; i < p.NX; i++)
                {
                    char u = p.Norm(i, jj - 1), d = p.Norm(i, jj);
                    if ((u == a && d == b) || (u == b && d == a)) cand.Add(new PEdge { horiz = true, a = i, b = jj });
                }
            for (int ii = 0; ii <= p.NX; ii++)
                for (int j = 0; j < p.NZ; j++)
                {
                    char l = p.Norm(ii - 1, j), rr = p.Norm(ii, j);
                    if ((l == a && rr == b) || (l == b && rr == a)) cand.Add(new PEdge { horiz = false, a = ii, b = j });
                }
            if (cand.Count == 0) { Debug.LogWarning($"[EchoesMap] Plan : pas de mur commun entre « {a} » et « {b} »."); continue; }
            // Préférence : les bords horizontaux s'ils existent (portes sur les grands couloirs), puis le milieu
            var horiz = cand.FindAll(e => e.horiz);
            var pick = (horiz.Count > 0 && horiz.Count >= cand.Count / 2 ? horiz : cand);
            pick.Sort((e1, e2) => (e1.horiz ? e1.a : e1.b).CompareTo(e2.horiz ? e2.a : e2.b));
            doorEdges[pick[pick.Count / 2]] = (a, b);
        }

        // Murs (fusionnés), avec ouvertures (portes et passages)
        Hole DoorHole(PEdge e) => new Hole(e.horiz ? p.X(e.a) + p.cell * 0.5f : p.Z(e.b) - p.cell * 0.5f, 1.2f, y0, y0 + DoorH - 0.1f);
        bool Need(char u, char d) => u != d && !(u == '#' && d == '#');
        for (int jj = 0; jj <= p.NZ; jj++)
        {
            float z = p.Z(jj);
            int s = -1;
            for (int i = 0; i <= p.NX; i++)
            {
                bool need = false;
                if (i < p.NX)
                {
                    need = Need(p.Norm(i, jj - 1), p.Norm(i, jj));
                    var e = new PEdge { horiz = true, a = i, b = jj };
                    bool isDoor = doorEdges.ContainsKey(e);
                    if (need && (isDoor || (openings != null && openings.ContainsKey(e))))
                    {
                        if (s >= 0) { Box(root, "Mur", new Vector3(p.X(s) - Wall / 2, y0, z - Wall / 2), new Vector3(p.X(i) + Wall / 2, y1, z + Wall / 2), wall, _layerWalls); s = -1; }
                        WallAlongX(root, "Mur_Porte", z, p.X(i) - Wall / 2, p.X(i + 1) + Wall / 2, y0, y1, wall, isDoor ? DoorHole(e) : openings[e]);
                        continue;
                    }
                }
                if (need && s < 0) s = i;
                if (!need && s >= 0)
                {
                    Box(root, "Mur", new Vector3(p.X(s) - Wall / 2, y0, z - Wall / 2), new Vector3(p.X(i) + Wall / 2, y1, z + Wall / 2), wall, _layerWalls);
                    s = -1;
                }
            }
        }
        for (int ii = 0; ii <= p.NX; ii++)
        {
            float x = p.X(ii);
            int s = -1;
            for (int j = 0; j <= p.NZ; j++)
            {
                bool need = false;
                if (j < p.NZ)
                {
                    need = Need(p.Norm(ii - 1, j), p.Norm(ii, j));
                    var e = new PEdge { horiz = false, a = ii, b = j };
                    bool isDoor = doorEdges.ContainsKey(e);
                    if (need && (isDoor || (openings != null && openings.ContainsKey(e))))
                    {
                        if (s >= 0) { Box(root, "Mur", new Vector3(x - Wall / 2, y0, p.Z(j) - Wall / 2), new Vector3(x + Wall / 2, y1, p.Z(s) + Wall / 2), wall, _layerWalls); s = -1; }
                        WallAlongZ(root, "Mur_Porte", x, p.Z(j + 1) - Wall / 2, p.Z(j) + Wall / 2, y0, y1, wall, isDoor ? DoorHole(e) : openings[e]);
                        continue;
                    }
                }
                if (need && s < 0) s = j;
                if (!need && s >= 0)
                {
                    Box(root, "Mur", new Vector3(x - Wall / 2, y0, p.Z(j) - Wall / 2), new Vector3(x + Wall / 2, y1, p.Z(s) + Wall / 2), wall, _layerWalls);
                    s = -1;
                }
            }
        }

        // Battants des portes + plaques
        foreach (var kv in doorEdges)
        {
            var e = kv.Key; var (a, b) = kv.Value;
            Vector3 c = e.horiz ? new Vector3(p.X(e.a) + p.cell * 0.5f, y0, p.Z(e.b)) : new Vector3(p.X(e.a), y0, p.Z(e.b) - p.cell * 0.5f);
            Door door = e.horiz
                ? BuildDoor(DoorsRoot(L), "Porte", c + new Vector3(-0.58f, 0.01f, 0f), 0f, 1.16f, DoorH - 0.12f, doorMat, "la porte")
                : BuildDoor(DoorsRoot(L), "Porte", c + new Vector3(0f, 0.01f, -0.58f), -90f, 1.16f, DoorH - 0.12f, doorMat, "la porte");
            door.openClip = SndDoorCreak;
            foreach (var id in new[] { a, b })
                if (rooms.TryGetValue(id, out var room))
                {
                    room.doorPts.Add(c);
                    if (room.door == null) room.door = door;
                }
            // Nom de la pièce : sur la plaque côté couloir (ou côté « b »)
            char target = b == '.' ? a : b;
            if (rooms.TryGetValue(target, out var tr))
            {
                door.displayName = "la porte (" + tr.name.ToLowerInvariant() + ")";
                door.name = "Porte_" + tr.name;
                var into = (tr.C - c); into.y = 0f;
                var n = e.horiz ? new Vector3(0f, 0f, Mathf.Sign(into.z)) : new Vector3(Mathf.Sign(into.x), 0f, 0f); // vers la pièce
                Plaque(L, tr.name.ToUpperInvariant(), c + Vector3.up * 2.45f - n * (Wall * 0.5f + 0.02f), -n);
            }
            if (_rng.NextDouble() < 0.35) door.startAngle = (_rng.NextDouble() < 0.5 ? -1f : 1f) * Rand(20f, 70f);
        }
        return rooms;
    }

    // ── Aides de placement dans une pièce ──

    /// Emplacements le long des murs (point au pied du mur, normale vers l'intérieur, direction du mur), loin des portes.
    static List<(Vector3 p, Vector3 n, Vector3 along)> Slots(PRoom r, float spacing, float corner = 0.8f, float doorClear = 1.4f)
    {
        var list = new List<(Vector3, Vector3, Vector3)>();
        float w = Wall * 0.5f;
        void Side(Vector3 a, Vector3 b, Vector3 n)
        {
            var dir = (b - a); float len = dir.magnitude; dir /= len;
            int count = Mathf.FloorToInt((len - 2f * corner) / spacing) + 1;
            if (count <= 0) return;
            float start = (len - (count - 1) * spacing) * 0.5f;
            for (int k = 0; k < count; k++)
            {
                var pt = a + dir * (start + k * spacing);
                bool nearDoor = false;
                foreach (var d in r.doorPts) if (new Vector2(pt.x - d.x, pt.z - d.z).magnitude < doorClear) { nearDoor = true; break; }
                if (!nearDoor) list.Add((pt, n, dir));
            }
        }
        var R = r.r; float y = r.y;
        Side(new Vector3(R.xMin, y, R.yMax - w), new Vector3(R.xMax, y, R.yMax - w), Vector3.back);     // mur nord
        Side(new Vector3(R.xMin, y, R.yMin + w), new Vector3(R.xMax, y, R.yMin + w), Vector3.forward);  // mur sud
        Side(new Vector3(R.xMin + w, y, R.yMin), new Vector3(R.xMin + w, y, R.yMax), Vector3.right);    // mur ouest
        Side(new Vector3(R.xMax - w, y, R.yMin), new Vector3(R.xMax - w, y, R.yMax), Vector3.left);     // mur est
        return list;
    }

    static Rect Clip(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

    /// Emprise (x, z) des cases d'un grand espace ouvert (« : », « = », « ~ »).
    static Rect? HallRect(Plan p, char c)
    {
        int i0 = int.MaxValue, i1 = -1, j0 = int.MaxValue, j1 = -1;
        for (int j = 0; j < p.NZ; j++)
            for (int i = 0; i < p.NX; i++)
                if (p.At(i, j) == c) { i0 = Mathf.Min(i0, i); i1 = Mathf.Max(i1, i); j0 = Mathf.Min(j0, j); j1 = Mathf.Max(j1, j); }
        if (i1 < 0) return null;
        return Rect.MinMaxRect(p.X(i0), p.Z(j1 + 1), p.X(i1 + 1), p.Z(j0));
    }

    static float YawOf(Vector3 n) => Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;

    /// Points sur une grille au centre de la pièce (marge aux murs).
    static List<Vector3> Grid(PRoom r, float sx, float sz, float margin)
    {
        var pts = new List<Vector3>();
        int nx = Mathf.Max(1, Mathf.FloorToInt((r.r.width - 2f * margin) / sx) + 1);
        int nz = Mathf.Max(1, Mathf.FloorToInt((r.r.height - 2f * margin) / sz) + 1);
        float ox = r.r.center.x - (nx - 1) * sx * 0.5f, oz = r.r.center.y - (nz - 1) * sz * 0.5f;
        for (int a = 0; a < nx; a++) for (int b = 0; b < nz; b++) pts.Add(new Vector3(ox + a * sx, r.y, oz + b * sz));
        return pts;
    }

    // ───────────────────────── Éclairage commun ─────────────────────────

    class PlanLights { public List<Light> on = new List<Light>(); public List<Renderer> tubes = new List<Renderer>(); public List<Light> emergency = new List<Light>(); public Transform root; }

    static void PlanLighting(LevelDef L, Plan p, Dictionary<char, PRoom> rooms, PlanLights pl, Material tubeOff, Material housing)
    {
        float y1 = p.y + p.h;
        void Neon(Vector3 at, float yaw)
        {
            var ceil = new Vector3(at.x, y1, at.z);
            Cube(pl.root, "Neon_Boitier", ceil + Vector3.down * 0.03f, new Vector3(1.3f, 0.05f, 0.22f), Quaternion.Euler(0f, yaw, 0f), housing, false, -1);
            var tube = Cube(pl.root, "Neon_Tube", ceil + Vector3.down * 0.065f, new Vector3(1.2f, 0.03f, 0.08f), Quaternion.Euler(0f, yaw, 0f), tubeOff, false, -1);
            NonStatic(tube);
            var l = PointLight(L, ceil + Vector3.down * 0.4f, 8f, pl.root);
            l.color = p.lab ? new Color(0.85f, 0.95f, 1f) : new Color(1f, 0.95f, 0.85f);
            l.intensity = 1.3f;
            l.enabled = false;
            pl.on.Add(l); pl.tubes.Add(tube.GetComponent<Renderer>());
        }
        void Emergency(Vector3 at)
        {
            var ceil = new Vector3(at.x, y1, at.z);
            Cube(pl.root, "Lampe_Secours", ceil + Vector3.down * 0.05f, new Vector3(0.18f, 0.1f, 0.12f), Quaternion.identity, GlowMat("Lampe_Secours", new Color(1f, 0.1f, 0.05f), 2.5f), false, -1);
            var l = PointLight(L, ceil + Vector3.down * 0.3f, 7f, pl.root);
            l.color = new Color(1f, 0.12f, 0.06f); l.intensity = 0.75f;
            pl.emergency.Add(l);
        }
        // Couloirs : un néon une case sur deux, une lampe de secours toutes les quatre
        int k = 0;
        for (int j = 0; j < p.NZ; j++)
            for (int i = 0; i < p.NX; i++)
            {
                if (!Plan.Open(p.At(i, j))) continue;
                if ((i + j) % 2 == 0)
                {
                    bool along = Plan.Open(p.At(i - 1, j)) || Plan.Open(p.At(i + 1, j));
                    Neon(p.Center(i, j), along ? 0f : 90f);
                }
                if (k++ % 5 == 0) Emergency(p.Center(i, j) + new Vector3(0.9f, 0f, 0.9f));
            }
        // Pièces : grille de néons, une lampe de secours dans un coin
        foreach (var r in rooms.Values)
        {
            foreach (var pt in Grid(r, 4.5f, 4.5f, 2f)) Neon(pt, 90f);
            Emergency(new Vector3(r.r.xMax - 0.8f, r.y, r.r.yMax - 0.8f));
        }
    }

    static void FinishLighting(PlanLights pl, Material tubeOn, Material tubeOff)
    {
        var comp = pl.root.gameObject.AddComponent<PoweredLights>();
        comp.lights = pl.on.ToArray(); comp.tubes = pl.tubes.ToArray();
        comp.onMat = tubeOn; comp.offMat = tubeOff;
        comp.emergency = pl.emergency.ToArray();
        NonStatic(pl.root.gameObject);
    }

    // ───────────────────────── Le bunker ─────────────────────────

    static void BuildBunker8(LevelDef L, Plan p)
    {
        var root = Child(L.root, "Bunker");
        var mw = Mat("Mur_-8", L.wall); var mf = Mat("Sol_-8", L.floor); var mc = Mat("Plafond_-8", L.wall * 0.8f);
        var mDoor = Mat("Porte_Bunker", new Color(0.45f, 0.5f, 0.42f), 0.4f);
        float y0 = p.y;
        int entryRow = 7;
        var openings = new Dictionary<PEdge, Hole>
        {
            [new PEdge { horiz = false, a = 0, b = entryRow }] = new Hole(p.Z(entryRow) - p.cell * 0.5f, 2.4f, y0, y0 + 2.6f),
            [new PEdge { horiz = false, a = p.NX, b = entryRow }] = new Hole(p.Z(entryRow) - p.cell * 0.5f, 2.2f, y0 + VaultCY - 1.2f, y0 + VaultCY + 1.2f), // porte ronde condamnée vers le labo
        };
        p.floorHole = DrainHatch; // trappe des Réservoirs vers les drains (-8,5)
        var rooms = BuildPlan(L, root, p, mw, mf, mc, new List<(char, char)>(), openings, mDoor, BunkerNames);

        // Tunnel bétonné depuis le fond du gouffre + porte blindée à moitié ouverte
        float tx0 = GouffreX + GouffreTubeR - 0.7f, tz0 = GouffreZ - 1.3f, tz1 = GouffreZ + 1.3f, th = 3.0f;
        Box(root, "Tunnel_Sol", new Vector3(tx0, y0 - Slab, tz0 - 0.2f), new Vector3(BkX0, y0, tz1 + 0.2f), mf, _layerGround);
        Box(root, "Tunnel_Plafond", new Vector3(tx0, y0 + th, tz0 - 0.2f), new Vector3(BkX0, y0 + th + Slab, tz1 + 0.2f), mc, _layerWalls);
        WallAlongX(root, "Tunnel_Mur", tz0 - 0.1f, tx0, BkX0, y0, y0 + th, mw);
        WallAlongX(root, "Tunnel_Mur", tz1 + 0.1f, tx0, BkX0, y0, y0 + th, mw);
        var metal = Mat("Metal_-8", new Color(0.35f, 0.33f, 0.3f));
        Pipe(root, new Vector3((tx0 + BkX0) * 0.5f, y0 + th - 0.25f, tz1 - 0.15f), Vector3.right, BkX0 - tx0, 0.07f, metal, PipeStyle.Metal);
        var steel = Mat("Porte_Blindee", new Color(0.32f, 0.34f, 0.33f), 0.55f);
        var hinge = new Vector3(BkX0 + 0.2f, y0, GouffreZ + 1.25f);
        var slab = Cube(root, "Porte_Blindee", hinge + Quaternion.Euler(0f, -58f, 0f) * new Vector3(0.19f, 1.28f, -1.2f), new Vector3(0.38f, 2.55f, 2.4f), Quaternion.Euler(0f, -58f, 0f), steel, true, _layerWalls);
        Cylinder(root, "Volant", slab.transform.position + slab.transform.right * 0.22f, 0.32f, 0.05f, slab.transform.rotation * Quaternion.Euler(0f, 0f, 90f), Mat("Volant_Rouge", new Color(0.5f, 0.08f, 0.05f), 0.4f), false);
        foreach (var dz in new[] { -1.35f, 1.35f })
            Cube(root, "Cadre_Porte_Blindee", new Vector3(BkX0 - 0.25f, y0 + 1.4f, GouffreZ + dz), new Vector3(0.5f, 2.8f, 0.3f), Quaternion.identity, steel, true, _layerWalls);
        Cube(root, "Cadre_Porte_Blindee", new Vector3(BkX0 - 0.25f, y0 + 2.75f, GouffreZ), new Vector3(0.5f, 0.3f, 3.0f), Quaternion.identity, steel, true, _layerWalls);
        Plaque(L, "BUNKER 8 — ZONE RÉGLEMENTÉE", new Vector3(BkX0 - 0.52f, y0 + 3.0f, GouffreZ - 0.2f), Vector3.left);

        // Éclairage
        var pl = new PlanLights { root = Child(root, "Eclairage") };
        var tubeOff = Mat("Neon_Eteint", new Color(0.22f, 0.23f, 0.24f), 0.4f);
        var housing = Mat("Neon_Boitier", new Color(0.55f, 0.56f, 0.55f), 0.4f);
        PlanLighting(L, p, rooms, pl, tubeOff, housing);
        pl.emergency.Add(PointLight(L, new Vector3(GouffreX + GouffreTubeR + 2.5f, y0 + th - 0.3f, GouffreZ), 7f, pl.root));
        pl.emergency[pl.emergency.Count - 1].color = new Color(1f, 0.12f, 0.06f);
        FinishLighting(pl, NeonTubeMat(), tubeOff);

        // Tuyaux le long du grand couloir, bandes au sas
        float zc = p.Z(entryRow) - p.cell * 0.5f;
        Pipe(L.props, new Vector3((p.X(0) + p.X(p.NX)) * 0.5f, y0 + p.h - 0.25f, zc + 1.2f), Vector3.right, p.X(p.NX) - p.X(0), 0.09f, metal, PipeStyle.Metal);
        Pipe(L.props, new Vector3((p.X(0) + p.X(p.NX)) * 0.5f, y0 + p.h - 0.45f, zc + 1.2f), Vector3.right, p.X(p.NX) - p.X(0), 0.05f, metal, PipeStyle.Metal);
        Stripes(L, new Vector3(p.X(2), y0, zc), Vector3.forward, 3f);

        foreach (var r in rooms.Values) FurnishBunkerRoom(L, r, metal);
        foreach (var r in rooms.Values) DressRoom(L, r, false, p.h);
        var hall = HallRect(p, ':'); if (hall.HasValue) FurnishHall(L, hall.Value, y0, p.h, "hall");
        var hangar = HallRect(p, '='); if (hangar.HasValue) FurnishHall(L, hangar.Value, y0, p.h, "hangar");

        // Portes spéciales
        if (rooms.TryGetValue('W', out var arm) && arm.door != null) { arm.door.locked = true; arm.door.requiresPower = true; arm.door.lockedMessage = "Armurerie : serrure électrique, sans courant."; }
        if (rooms.TryGetValue('C', out var cmd) && cmd.door != null) { cmd.door.locked = true; cmd.door.requiresPower = true; cmd.door.lockedMessage = "Bureau du commandant : serrure électrique, sans courant."; }

        CaveView(L, "Vue_Bunker_Sas", new Vector3(BkX0 + 0.6f, y0, zc - 0.6f), new Vector3(BkX0 + 30f, y0 + 1.2f, zc));
        CaveView(L, "Vue_Bunker_Couloir", new Vector3(p.X(10) + 1.5f, y0, zc + 0.8f), new Vector3(p.X(p.NX), y0 + 1.2f, zc));
        Marker(L, "Bunker_Entree", new Vector3(BkX0 + 1.5f, y0, zc), Color.green);
        Debug.Log($"[EchoesMap] -8 bunker : {rooms.Count} pièces, {pl.on.Count} néons (sur le groupe électrogène), {pl.emergency.Count} lampes de secours.");

        // Laboratoire (sous-niveau, à l'est) et tunnel-sas entre les deux
        var lab = LabMap();
        BuildSas(L, p.X(p.NX), lab.X(0), zc, y0);
        BuildLab8(L, lab);
        BuildDrains(L);
    }

    static void Stripes(LevelDef L, Vector3 at, Vector3 across, float width)
    {
        var stripe = Mat("Bande_Danger", new Color(0.85f, 0.68f, 0.08f), 0.3f);
        int n = Mathf.FloorToInt(width / 0.5f);
        for (int k = 0; k < n; k++)
            Cube(L.props, "Bande_Danger", at + across * ((k - (n - 1) * 0.5f) * 0.5f) + Vector3.up * 0.005f, new Vector3(0.35f, 0.01f, 0.22f), Quaternion.Euler(0f, 35f, 0f), stripe, false, -1);
    }

    static void FurnishBunkerRoom(LevelDef L, PRoom r, Material metal)
    {
        float y = r.y, y1 = r.y + L.h;
        var mp = Mat("Meuble_-8", new Color(0.35f, 0.37f, 0.34f));
        var dark = Mat("Casier_Interieur", new Color(0.05f, 0.05f, 0.05f));
        var locker = Mat("Casier_Bunker", new Color(0.32f, 0.38f, 0.32f), 0.35f);
        GameObject Ph(string id, Vector3 at, float yaw, Vector3 fit, bool col = true) => CaveProp(L, id, at, yaw, fit, col);
        GameObject Bed(Vector3 at, float yaw) => Piece(L, new[] { "__aucun" }, KFurniture + "bedSingle", at, yaw, F(1.0f, 0.6f, 2.05f, yaw), mp);
        var slots = Slots(r, 1.6f);
        int si = 0;
        (Vector3 p, Vector3 n, Vector3 along) Next() => slots.Count == 0 ? (r.C, Vector3.forward, Vector3.right) : slots[si++ % slots.Count];
        Vector3 Off((Vector3 p, Vector3 n, Vector3 along) s, float d) => s.p + s.n * d;

        switch (r.id)
        {
            case 'G': // poste de garde
            {
                var desk = Ph("metal_office_desk", r.C + Vector3.forward * 0.5f, 180f, new Vector3(1.6f, 0.8f, 0.8f));
                Ph("SchoolChair_01", r.C + Vector3.forward * 1.4f, 180f, new Vector3(0.5f, 0.9f, 0.5f));
                var top = TopOf(desk, r.C + Vector3.up * 0.76f);
                Ph("Television_01", top + new Vector3(-0.45f, 0f, 0f), 0f, new Vector3(0.6f, 0.5f, 0.5f), false);
                PlaceItem(L, "note_labo_0", top + new Vector3(0.4f, 0f, 0f), Rand(0f, 360f));
                for (int k = 0; k < 4; k++) { var s = Next(); Ph(k % 2 == 0 ? "steel_frame_shelves_01" : "steel_frame_shelves_02", Off(s, 0.35f), YawOf(s.n) + 180f, new Vector3(1.4f, 2f, 0.6f)); }
                var e = Next(); Ph("korean_fire_extinguisher_01", Off(e, 0.2f), YawOf(e.n), new Vector3(0.3f, 0.6f, 0.3f));
                var lk = Next(); LockerBank(L.props, lk.p, lk.n, lk.along, 4, locker, dark);
                break;
            }
            case 'D': case 'E': // dortoirs : lits contre les murs, casiers
            {
                Vector3 last = r.C; int beds = 0;
                foreach (var s in Slots(r, 1.5f, 1.2f, 1.6f))
                {
                    if (Mathf.Abs(s.n.z) < 0.5f && r.r.width > r.r.height) continue; // lits sur les grands murs seulement
                    if (Mathf.Abs(s.n.x) < 0.5f && r.r.height > r.r.width) continue;
                    Bed(Off(s, 1.1f), YawOf(s.n)); last = Off(s, 1.1f); beds++;
                }
                foreach (var s in Slots(r, 3f, 1.2f))
                    if ((Mathf.Abs(s.n.z) < 0.5f) == (r.r.width > r.r.height)) { LockerBank(L.props, s.p, s.n, s.along, 5, locker, dark); break; }
                Ph("vintage_suitcase", r.C + new Vector3(Rand(-2f, 2f), 0f, Rand(-1f, 1f)), Rand(0f, 360f), new Vector3(0.7f, 0.3f, 0.5f));
                Ph("wooden_crate_01", r.C + new Vector3(Rand(-3f, 3f), 0f, Rand(-1f, 1f)), Rand(0f, 360f), new Vector3(0.7f, 0.6f, 0.7f));
                if (r.id == 'E') BonePile(new LevelDef { number = L.number, y = y, props = L.props, root = L.root, markers = L.markers }, last + Vector3.up * 0.5f);
                if (r.id == 'D') CaveView(L, "Vue_Bunker_Dortoir", new Vector3(r.r.xMin + 1f, y, r.r.yMin + 1f), r.C + Vector3.up * 0.6f);
                break;
            }
            case 'R': // réfectoire : longues tables
                foreach (var pt in Grid(r, 4.2f, 3.0f, 2.2f))
                    TableWithChairs(L, pt, MP("Tables", "Table41", "Table33"), 2.4f, 0.75f, 0.9f, MP("Chairs", "Chair29", "Chair24"), 2, mp);
                { var s = Next(); Ph("CoffeeCart_01", Off(s, 0.4f), YawOf(s.n), new Vector3(0.9f, 1.1f, 0.6f)); }
                { var s = Next(); Ph("metal_trash_can", Off(s, 0.35f), 0f, new Vector3(0.5f, 0.8f, 0.5f)); }
                break;
            case 'K': // cuisine : plans de travail le long des murs, îlot, marmites
            {
                var counter = Mat("Inox", new Color(0.6f, 0.62f, 0.64f), 0.7f);
                foreach (var s in Slots(r, 1.0f, 0.6f, 1.4f))
                {
                    var c = Off(s, 0.32f);
                    Cube(L.props, "Plan_Travail", c + Vector3.up * 0.45f, new Vector3(1.0f, 0.9f, 0.62f), Quaternion.LookRotation(s.n), counter, true, _layerFurniture);
                    if (_rng.NextDouble() < 0.3) Ph("pot_enamel_01", c + Vector3.up * 0.9f, Rand(0f, 360f), new Vector3(0.35f, 0.25f, 0.35f), false);
                }
                Cube(L.props, "Ilot", r.C + Vector3.up * 0.45f, new Vector3(3.2f, 0.9f, 1.2f), Quaternion.identity, counter, true, _layerFurniture);
                Ph("wooden_crate_01", r.C + new Vector3(2.5f, 0f, 2.5f), Rand(0f, 360f), new Vector3(0.7f, 0.6f, 0.7f));
                break;
            }
            case 'S': // réserves : rayonnages en rangées, fûts
                foreach (var pt in Grid(r, 3.2f, 3.0f, 2.2f))
                {
                    Ph("steel_frame_shelves_01", pt, 0f, new Vector3(1.8f, 2f, 0.6f));
                    Ph("cardboard_box_01", pt + new Vector3(Rand(-0.5f, 0.5f), 0f, 0.8f), Rand(0f, 360f), new Vector3(0.55f, 0.4f, 0.55f));
                }
                for (int k = 0; k < 4; k++) { var s = Next(); Ph(k % 2 == 0 ? "Barrel_01" : "Barrel_02", Off(s, 0.5f), Rand(0f, 360f), new Vector3(2f, 0.9f, 2f)); }
                break;
            case 'N': // archives militaires
                foreach (var pt in Grid(r, 3.4f, 3.0f, 2.2f)) Ph("wooden_bookshelf_worn", pt, 0f, new Vector3(1.8f, 2.1f, 0.5f));
                for (int k = 0; k < 3; k++) { var s = Next(); Ph("vintage_cabinet_01", Off(s, 0.3f), YawOf(s.n), new Vector3(1.4f, 2f, 0.5f)); }
                for (int k = 0; k < 5; k++) Ph("cardboard_box_01", r.C + new Vector3(Rand(-r.r.width * 0.4f, r.r.width * 0.4f), 0f, Rand(-1f, 1f)), Rand(0f, 360f), new Vector3(0.55f, 0.4f, 0.55f));
                break;
            case 'B': // salle de briefing : tableau, rangées de chaises
            {
                var front = Next();
                Ph("standing_chalkboard_01", Off(front, 0.6f), YawOf(front.n), new Vector3(1.8f, 1.9f, 0.7f));
                for (int row = 0; row < 3; row++)
                    for (int k = -3; k <= 3; k++)
                        Ph("SchoolChair_01", Off(front, 3f + row * 1.4f) + front.along * (k * 0.8f), YawOf(-front.n), new Vector3(0.5f, 0.9f, 0.5f));
                PlaqueBig(new LevelDef { number = L.number, y = y, h = L.h, props = L.props, root = L.root }, "SECTEUR 8", front.p + Vector3.up * 2.6f + front.n * 0.03f, front.n, 0.02f, 2.2f, 0.32f);
                break;
            }
            case 'C': // bureau du commandant : badge du laboratoire et ordre de mission
            {
                var desk = Ph("metal_office_desk", r.C, 0f, new Vector3(1.6f, 0.8f, 0.8f));
                Ph("SchoolChair_01", r.C + Vector3.back * 0.9f, 0f, new Vector3(0.5f, 0.9f, 0.5f));
                var top = TopOf(desk, r.C + Vector3.up * 0.76f);
                PlaceItem(L, BadgeLabo, top + new Vector3(0.35f, 0f, 0.05f), Rand(0f, 360f));
                PlaceItem(L, "note_labo_5", top + new Vector3(-0.4f, 0f, 0f), Rand(0f, 360f));
                Ph("classic_laptop", top + new Vector3(0f, 0f, 0.2f), 180f, new Vector3(0.38f, 0.3f, 0.3f), false);
                { var s = Next(); Ph("wooden_bookshelf_worn", Off(s, 0.3f), YawOf(s.n), new Vector3(1.8f, 2.1f, 0.5f)); }
                { var s = Next(); Ph("painted_wooden_cabinet", Off(s, 0.3f), YawOf(s.n), new Vector3(1.0f, 1.9f, 0.5f)); }
                { var s = Next(); Ph("potted_plant_02", Off(s, 0.4f), 0f, new Vector3(0.6f, 1.2f, 0.6f)); }
                { var s = Next(); Ph("wall_clock", Off(s, 0.06f) + Vector3.up * 2.3f, YawOf(s.n), new Vector3(0.3f, 0.3f, 0.1f), false); }
                break;
            }
            case 'V': // vestiaires : casiers, bancs, douches
            {
                int k = 0;
                foreach (var s in Slots(r, 2.2f, 0.9f)) { if (k++ % 3 == 2) continue; LockerBank(L.props, s.p, s.n, s.along, 4, locker, dark); }
                foreach (var pt in Grid(r, 3f, 3f, 2.4f)) MakeSeat(Model(L, KFurniture + "bench", pt, 90f, new Vector3(1.6f, 0.9f, 0.5f), mp), 90f, "S'asseoir sur le banc");
                Puddle(L.props, r.C + new Vector3(1f, 0f, -1f), 0.9f);
                break;
            }
            case 'I': // infirmerie
            {
                int k = 0;
                foreach (var s in Slots(r, 2.2f, 1.2f, 1.6f))
                {
                    if (k++ % 2 == 0) Bed(Off(s, 1.1f), YawOf(s.n));
                    else Ph("painted_wooden_cabinet", Off(s, 0.3f), YawOf(s.n), new Vector3(1.0f, 1.9f, 0.5f));
                }
                Ph("pot_enamel_01", r.C, 0f, new Vector3(0.4f, 0.25f, 0.4f));
                Cube(L.props, "Tache_Sol", r.C + new Vector3(1.2f, 0.006f, 0.4f), new Vector3(1.4f, 0.004f, 0.9f), Quaternion.Euler(0f, 23f, 0f), Mat("Tache_Sombre", new Color(0.12f, 0.04f, 0.03f), 0.6f), false, -1);
                PlaceItem(L, "pile", r.C + new Vector3(-1f, 0f, 0.5f), Rand(0f, 360f));
                break;
            }
            case 'P': // groupe électrogène : machines, réservoirs, armoires, tableau de démarrage
            {
                foreach (var pt in Grid(r, 3.6f, 4.5f, 2.6f))
                {
                    var gen = Ph("portable_generator", pt, 90f, new Vector3(2.4f, 1.4f, 2.4f));
                    if (gen != null && TryBounds(gen, out var gb))
                        Pipe(L.props, new Vector3(gb.center.x, (gb.max.y + y1) * 0.5f, gb.center.z), Vector3.up, y1 - gb.max.y, 0.1f, metal, PipeStyle.Metal);
                }
                var panelSlot = Next();
                for (int k = 0; k < 4; k++) { var s = Next(); Ph(k < 3 ? "utility_box_01" : "propane_tank", Off(s, 0.35f), YawOf(s.n), k < 3 ? new Vector3(1.2f, 1.8f, 0.6f) : new Vector3(2f, 1.2f, 2f)); }
                for (int k = 0; k < 3; k++) { var s = Next(); Ph("Barrel_01", Off(s, 0.5f), Rand(0f, 360f), new Vector3(2f, 0.9f, 2f)); }
                // Tableau de démarrage : armoire + levier rouge (PowerSwitch)
                var at = Off(panelSlot, 0.2f);
                var rot = Quaternion.LookRotation(panelSlot.n);
                var panel = Cube(L.props, "Tableau_Demarrage (E : relancer le groupe)", at + Vector3.up * 1.0f, new Vector3(1.2f, 2.0f, 0.35f), rot, Mat("Armoire_Electrique", new Color(0.3f, 0.36f, 0.3f), 0.35f), true, _layerFurniture);
                var lever = new GameObject("Levier").transform;
                lever.SetParent(L.props, false);
                lever.SetPositionAndRotation(at + panelSlot.n * 0.2f + Vector3.up * 1.25f, rot);
                NonStatic(Cube(lever, "Levier_Manche", lever.position + Vector3.up * 0.18f, new Vector3(0.05f, 0.36f, 0.05f), rot, Mat("Volant_Rouge", new Color(0.5f, 0.08f, 0.05f), 0.4f), false, -1));
                Cube(L.props, "Voyants", at + panelSlot.n * 0.18f + Vector3.up * 1.6f + panelSlot.along * 0.3f, new Vector3(0.3f, 0.05f, 0.02f), rot, GlowMat("Voyant_Orange", new Color(1f, 0.5f, 0.05f), 1.5f), false, -1);
                panel.AddComponent<PowerSwitch>().lever = lever;
                NonStatic(panel);
                Plaque(L, "GROUPE ÉLECTROGÈNE — DÉMARRAGE", at + Vector3.up * 2.3f + panelSlot.n * 0.2f, panelSlot.n);
                Marker(L, "Groupe_Electrogene (courant du -8)", at + panelSlot.n * 1f, Color.yellow);
                CaveView(L, "Vue_Bunker_Generateurs", new Vector3(r.r.xMin + 1f, y, r.r.yMax - 1f), r.C + Vector3.up * 0.8f);
                break;
            }
            case 'T': // atelier
                for (int k = 0; k < 3; k++) { var s = Next(); Ph("WoodenTable_03", Off(s, 0.5f), YawOf(s.n), new Vector3(2.0f, 0.95f, 0.9f)); }
                { var s = Next(); Ph("portable_welding_cart", Off(s, 0.6f), YawOf(s.n), new Vector3(2f, 1.3f, 2f)); }
                { var s = Next(); Ph("old_military_compressor", Off(s, 0.9f), YawOf(s.n), new Vector3(2.4f, 1.1f, 2.4f)); }
                Ph("metal_jerrycan_green", r.C + new Vector3(1f, 0f, 1f), Rand(0f, 360f), new Vector3(2f, 0.45f, 2f));
                Ph("tire_pump", r.C + new Vector3(-1f, 0f, 0.5f), Rand(0f, 360f), new Vector3(1f, 0.6f, 1f));
                break;
            case 'W': // armurerie : râteliers vides, caisses
                for (int k = 0; k < 4; k++) { var s = Next(); Ph("steel_frame_shelves_02", Off(s, 0.35f), YawOf(s.n), new Vector3(1.8f, 2f, 0.6f)); }
                foreach (var pt in Grid(r, 1.4f, 1.4f, 3f)) Ph("wooden_crate_01", pt, Rand(-8f, 8f), new Vector3(0.8f, 0.6f, 0.6f));
                PlaceItem(L, "pile", r.C + Vector3.right * 2f, Rand(0f, 360f), 2);
                break;
            case 'O': // salle radio
                for (int k = 0; k < 3; k++)
                {
                    var s = Next();
                    var d = Ph("metal_office_desk", Off(s, 0.45f), YawOf(s.n) + 180f, new Vector3(1.6f, 0.8f, 0.8f));
                    Ph("SchoolChair_01", Off(s, 1.3f), YawOf(s.n) + 180f, new Vector3(0.5f, 0.9f, 0.5f));
                    Ph("vintage_radio_transceiver", TopOf(d, Off(s, 0.45f) + Vector3.up * 0.76f), YawOf(s.n), new Vector3(0.5f, 0.35f, 0.35f), false);
                    if (k == 0) PlaceItem(L, "note_labo_6", TopOf(d, Off(s, 0.45f) + Vector3.up * 0.76f) + s.along * 0.5f, Rand(0f, 360f));
                }
                break;
            case 'H': // ventilation : grosses gaines, ventilateurs, compresseur
            {
                var duct = Mat("Gaine_Ventilation", new Color(0.55f, 0.56f, 0.55f), 0.5f);
                foreach (var dz in new[] { -2.5f, 2.5f })
                    Cylinder(L.props, "Gaine", new Vector3(r.r.center.x, y1 - 0.75f, r.r.center.y + dz), 0.6f, r.r.width - 0.4f, Quaternion.Euler(0f, 0f, 90f), duct, false);
                foreach (var pt in Grid(r, 5f, 6f, 3f))
                {
                    Cube(L.props, "Ventilateur", pt + Vector3.up * 0.9f, new Vector3(1.6f, 1.8f, 1.6f), Quaternion.identity, duct, true, _layerFurniture);
                    Cylinder(L.props, "Ventilateur_Grille", pt + new Vector3(0f, 1.0f, 0.81f), 0.6f, 0.03f, Quaternion.Euler(90f, 0f, 0f), Mat("Grille_Metal", new Color(0.18f, 0.18f, 0.2f), 0.5f), false);
                }
                { var s = Next(); Ph("old_military_compressor", Off(s, 1f), YawOf(s.n), new Vector3(2.4f, 1.1f, 2.4f)); }
                break;
            }
            case 'Y': // réservoirs d'eau
            {
                var tank = Mat("Citerne", new Color(0.4f, 0.45f, 0.42f), 0.4f);
                foreach (var pt in Grid(r, 6.5f, 5f, 3.2f))
                {
                    Cylinder(L.props, "Citerne", pt + Vector3.up * 1.5f, 1.7f, 3.0f, Quaternion.identity, tank, true);
                    Pipe(L.props, new Vector3(pt.x, (y + 3f + y1) * 0.5f, pt.z), Vector3.up, y1 - y - 3f, 0.1f, metal, PipeStyle.Metal);
                }
                Puddle(L.props, r.C + new Vector3(2f, 0f, 1f), 1.2f);
                Leak(L, L.props, r.C + new Vector3(-3f, 0f, -1f));
                break;
            }
            case 'J': // cellules : barreaux, couchettes, une porte arrachée
            {
                var bars = Mat("Barreaux", new Color(0.25f, 0.25f, 0.27f), 0.5f);
                float zb = r.r.yMin + 3.2f; // les cellules sont au sud (la porte du bloc est au nord), profondeur 3 m
                int n = Mathf.FloorToInt(r.r.width / 3f);
                for (int k = 0; k < n; k++)
                {
                    float x0 = r.r.xMin + k * 3f, x1 = x0 + 3f;
                    if (k > 0) Cube(L.props, "Cloison_Cellule", new Vector3(x0, y + L.h * 0.5f, zb - 1.6f), new Vector3(0.15f, L.h, 3.2f), Quaternion.identity, Mat("Mur_-8", L.wall), true, _layerWalls);
                    bool open = k == n / 2;
                    for (float x = x0 + 0.2f; x < x1 - 0.1f; x += 0.16f)
                    {
                        if (open && x > x0 + 0.9f && x < x0 + 2.1f) continue;
                        Cylinder(L.props, "Barreau", new Vector3(x, y + 1.25f, zb), 0.02f, 2.5f, Quaternion.identity, bars, false);
                    }
                    if (!open) Cube(L.props, "Barreaux_Collision", new Vector3((x0 + x1) * 0.5f, y + 1.25f, zb), new Vector3(2.9f, 2.5f, 0.1f), Quaternion.identity, bars, true, _layerWalls).GetComponent<Renderer>().enabled = false;
                    Cube(L.props, "Couchette", new Vector3((x0 + x1) * 0.5f, y + 0.4f, r.r.yMin + 0.6f), new Vector3(1.9f, 0.1f, 0.75f), Quaternion.identity, metal, true, _layerFurniture);
                    Ph("metal_trash_can", new Vector3(x0 + 0.4f, y, zb - 0.5f), 0f, new Vector3(0.35f, 0.5f, 0.35f));
                }
                break;
            }
            case 'M': // accès laboratoire : l'escalier (BuildLabStairs)
                Plaque(L, "LABORATOIRE", new Vector3(r.r.xMax - 0.12f, y + 2.2f, r.r.center.y), Vector3.left);
                break;
        }
    }

    // ───────────────────────── Le laboratoire ─────────────────────────

    /// Volée d'escalier (dans la salle « M », le long de son mur sud) : du sol du bunker à celui du labo.
    static Rect StairRect(Plan p)
    {
        int i0 = int.MaxValue, j1 = -1;
        for (int j = 0; j < p.NZ; j++)
            for (int i = 0; i < p.NX; i++)
                if (p.At(i, j) == 'M') { i0 = Mathf.Min(i0, i); j1 = Mathf.Max(j1, j); }
        float x0 = p.X(i0) + 3.2f, zs = p.Z(j1 + 1) + Wall * 0.5f;
        return Rect.MinMaxRect(x0, zs, x0 + StairRun + 0.6f, zs + 2.5f);
    }

    const int StairSteps = 21;
    const float StairTread = 0.3f;
    static float StairRun => StairSteps * StairTread;

    static void BuildLabStairs(LevelDef L, Rect hole, float topY, float bottomY)
    {
        var root = Child(L.root, "Escalier_Laboratoire");
        var concrete = Mat("Escalier_Marche", new Color(0.5f, 0.5f, 0.5f));
        var metal = Mat("Grille_Metal", new Color(0.18f, 0.18f, 0.2f), 0.5f);
        float rise = (topY - bottomY) / StairSteps;
        float z0 = hole.yMin + 0.05f, z1 = hole.yMax - 0.05f;
        for (int k = 0; k < StairSteps; k++)
        {
            float xa = hole.xMin + k * StairTread, top = topY - (k + 1) * rise;
            Box(root, "Marche", new Vector3(xa, bottomY, z0), new Vector3(xa + StairTread, top, z1), concrete, _layerGround);
        }
        // Garde-corps autour de la trémie (côté bunker) : bord nord et bout est
        Cube(root, "Garde_Corps", new Vector3(hole.center.x, topY + 1.0f, hole.yMax + 0.04f), new Vector3(hole.width, 0.05f, 0.05f), Quaternion.identity, metal, true, _layerWalls);
        Cube(root, "Garde_Corps", new Vector3(hole.xMax + 0.04f, topY + 1.0f, hole.center.y), new Vector3(0.05f, 0.05f, hole.height), Quaternion.identity, metal, true, _layerWalls);
        for (float x = hole.xMin + 0.8f; x <= hole.xMax; x += 1.2f)
            Cylinder(root, "Garde_Corps_Poteau", new Vector3(x, topY + 0.5f, hole.yMax + 0.04f), 0.03f, 1f, Quaternion.identity, metal, false);
        Cylinder(root, "Garde_Corps_Poteau", new Vector3(hole.xMax + 0.04f, topY + 0.5f, hole.yMin + 0.3f), 0.03f, 1f, Quaternion.identity, metal, false);
        // Main courante le long du mur
        float run = StairRun, drop = topY - bottomY;
        var hand = Cylinder(root, "Main_Courante", new Vector3(hole.xMin + run * 0.5f, (topY + bottomY) * 0.5f + 0.95f, z0 + 0.08f), 0.03f, Mathf.Sqrt(run * run + drop * drop), Quaternion.identity, metal, false);
        hand.transform.rotation = Quaternion.FromToRotation(Vector3.up, new Vector3(run, -drop, 0f).normalized);
        Stripes(L, new Vector3(hole.xMin - 0.5f, topY, hole.center.y), Vector3.forward, 2.5f);
        CaveView(L, "Vue_Escalier_Labo", new Vector3(hole.xMin - 1.6f, topY, hole.center.y + 1.6f), new Vector3(hole.xMax, bottomY, hole.center.y));
        Marker(L, "Escalier (bunker -> laboratoire)", new Vector3(hole.xMin - 0.8f, topY, hole.center.y), Color.cyan);
    }

    const float SasDoorR = 1.3f; // porte ronde bunker → labo : un peu plus petite (le couloir du bunker fait 3 m)

    /// Passage bunker ↔ laboratoire, à sens unique : côté bunker, une porte ronde verrouillée (rien ne s'ouvre de ce côté) ;
    /// derrière, un court tunnel où le labo a entassé de quoi tenir la porte, et le pupitre qui la commande.
    /// Pour entrer au labo, il faut passer par les drains (-8,5) ; une fois dedans, on peut rouvrir le sas vers le bunker.
    static void BuildSas(LevelDef L, float xa, float xb, float zc, float y0)
    {
        var root = Child(L.root, "Sas_Laboratoire");
        var mw = Mat("Mur_-8", L.wall); var mf = Mat("Sol_-8", L.floor); var mc = Mat("Plafond_-8", L.wall * 0.8f);
        var metal = Mat("Metal_-8", new Color(0.35f, 0.33f, 0.3f));
        float hw = 1.7f, h = 3.4f;
        Box(root, "Sas_Sol", new Vector3(xa, y0 - Slab, zc - hw - 0.2f), new Vector3(xb, y0, zc + hw + 0.2f), mf, _layerGround);
        Box(root, "Sas_Plafond", new Vector3(xa, y0 + h, zc - hw - 0.2f), new Vector3(xb, y0 + h + Slab, zc + hw + 0.2f), mc, _layerWalls);
        WallAlongX(root, "Sas_Mur", zc - hw - 0.1f, xa, xb, y0, y0 + h, mw);
        WallAlongX(root, "Sas_Mur", zc + hw + 0.1f, xa, xb, y0, y0 + h, mw);

        // Côté bunker : porte ronde verrouillée de l'autre côté (pas de soudure : le labo peut l'ouvrir)
        var vault = VaultRoundDoor(L, new Vector3(xa - Wall * 0.5f - 0.22f, y0 + VaultCY, zc), Vector3.left, SasDoorR,
            "ACCÈS LABORATOIRE — CONDAMNÉ",
            "Une porte ronde, la jumelle de celle du laboratoire. Elle ne bouge pas d'un millimètre : les verrous sont tirés… de l'autre côté.\n" +
            "Aucune poignée, aucun lecteur de ce côté. Mais l'eau du labo doit bien s'écouler quelque part.",
            "Porte_Ronde (bunker <-> labo)", mw, false);

        // Côté labo : ce que le labo avait entassé contre la porte, poussé contre les murs ; poutrelles tombées
        var beam = Mat("Porte_Ronde_Fer", new Color(0.2f, 0.2f, 0.2f), 0.5f);
        float xBack = xa + Wall * 0.5f + 0.12f;
        Cube(root, "Poutrelle_Tombee", new Vector3(xBack + 2.2f, y0 + 0.1f, zc + 1.3f), new Vector3(3.3f, 0.2f, 0.16f), Quaternion.Euler(0f, 8f, 0f), beam, true, _layerFurniture);
        Cube(root, "Poutrelle_Appuyee", new Vector3(xBack + 3.6f, y0 + 1.1f, zc - 1.45f), new Vector3(0.16f, 2.4f, 0.2f), Quaternion.Euler(0f, 0f, 24f), beam, false, -1);
        CaveProp(L, "wooden_crate_01", new Vector3(xBack + 5.2f, y0, zc - 1.1f), 12f, new Vector3(0.9f, 0.8f, 0.9f), true);
        CaveProp(L, "wooden_crate_01", new Vector3(xBack + 5.25f, y0 + 0.8f, zc - 1.05f), -8f, new Vector3(0.75f, 0.65f, 0.75f), true);
        CaveProp(L, "cardboard_box_01", new Vector3(xBack + 6.3f, y0, zc + 1.2f), 30f, new Vector3(0.6f, 0.45f, 0.6f), true);
        CaveProp(L, "Barrel_02", new Vector3(xBack + 6.9f, y0, zc + 1.2f), 75f, new Vector3(0.6f, 0.9f, 0.6f), true);
        Plaque(L, "NE PAS OUVRIR — ORDRE DU DIRECTEUR", new Vector3(xa + Wall * 0.5f + 0.02f, y0 + 3.05f, zc), Vector3.right);

        // Pupitre de commande du sas (côté labo, contre le mur sud) : il faut le courant
        var at = new Vector3(xBack + 1.6f, y0, zc - hw + 0.45f);
        var panel = Cube(root, "Commande_Sas (E)", at + Vector3.up * 0.55f, new Vector3(0.7f, 1.1f, 0.55f), Quaternion.identity, Mat("Armoire_Electrique", new Color(0.3f, 0.36f, 0.3f), 0.35f), true, _layerFurniture);
        Cube(root, "Commande_Sas_Pupitre", at + new Vector3(0f, 1.15f, 0.08f), new Vector3(0.6f, 0.06f, 0.45f), Quaternion.Euler(-20f, 0f, 0f), Mat("TV_Cadre", new Color(0.03f, 0.03f, 0.035f), 0.75f), false, -1);
        var led = Cube(root, "Commande_Sas_Voyant", at + new Vector3(0.18f, 1.2f, 0.05f), new Vector3(0.05f, 0.05f, 0.05f), Quaternion.identity, GlowMat("Voyant_Rouge", new Color(1f, 0.1f, 0.05f), 2f), false, -1);
        NonStatic(led);
        var vc = panel.AddComponent<VaultConsole>();
        vc.door = vault; vc.requiredKeyId = "";
        vc.label = "Commande du sas (vers le bunker)";
        vc.openMessage = "Tu abaisses la manette. Les verrous claquent un à un, puis la porte ronde recule et roule dans le mur.\nLe bunker est de l'autre côté.";
        vc.led = led.GetComponent<Renderer>(); vc.ledOn = GlowMat("Voyant_Vert", new Color(0.1f, 1f, 0.2f), 2f);
        Plaque(L, "COMMANDE DU SAS", at + new Vector3(0f, 1.75f, -0.24f), Vector3.forward);
        Marker(L, "Commande du sas (labo -> bunker)", at + Vector3.forward * 1f, Color.yellow);

        var red = PointLight(L, new Vector3((xa + xb) * 0.5f, y0 + h - 0.3f, zc + 1f), 6f, root);
        red.color = new Color(1f, 0.12f, 0.06f); red.intensity = 0.7f;
        Cube(root, "Lampe_Secours", new Vector3((xa + xb) * 0.5f, y0 + h - 0.05f, zc + 1f), new Vector3(0.18f, 0.1f, 0.12f), Quaternion.identity, GlowMat("Lampe_Secours", new Color(1f, 0.1f, 0.05f), 2.5f), false, -1);
        Stripes(L, new Vector3(xb - 2f, y0, zc), Vector3.forward, 2.8f);
        Stripes(L, new Vector3(xa + 1.2f, y0, zc), Vector3.forward, 2.8f);

        // Porte du laboratoire (ordinaire)
        var steel = Mat("Porte_Labo", new Color(0.85f, 0.88f, 0.9f), 0.5f);
        var d = BuildDoor(DoorsRoot(L), "Porte_Labo_Sas", new Vector3(xb, y0 + 0.01f, zc - 0.58f), -90f, 1.16f, DoorH - 0.12f, steel, "la porte du sas");
        d.displayName = "la porte du sas (accès bunker)"; d.openClip = SndDoorCreak;
        Plaque(L, "SAS — ACCÈS BUNKER", new Vector3(xb + 0.12f, y0 + 2.45f, zc), Vector3.right);

        CaveView(L, "Vue_Sas_Labo", new Vector3(xa - 4.5f, y0, zc + 0.6f), new Vector3(xa, y0 + 1.6f, zc));
        CaveView(L, "Vue_Sas_Commande", new Vector3(xb - 1.5f, y0, zc + 1f), new Vector3(xa + 1.5f, y0 + 0.9f, zc - 1.2f));
        Marker(L, "Porte ronde (bunker <-> labo, s'ouvre cote labo)", new Vector3(xa - 1.5f, y0, zc), Color.cyan);
    }

    static void BuildLab8(LevelDef L, Plan p)
    {
        var root = Child(L.root, "Laboratoire");
        var lw = Mat("Labo_Mur", new Color(0.8f, 0.86f, 0.84f));
        var lf = Mat("Labo_Sol", new Color(0.8f, 0.84f, 0.84f));
        var lc = Mat("Labo_Plafond", new Color(0.7f, 0.72f, 0.72f));
        var mDoor = Mat("Porte_Labo", new Color(0.85f, 0.88f, 0.9f), 0.5f);
        var openings = new Dictionary<PEdge, Hole>
        {
            [new PEdge { horiz = false, a = 0, b = 7 }] = new Hole(p.Z(7) - p.cell * 0.5f, 1.2f, p.y, p.y + DoorH - 0.1f),    // sas (ouest)
            [new PEdge { horiz = true, a = Mathf.FloorToInt((BreachX - p.x0) / p.cell), b = p.NZ }] = new Hole(BreachX, 1.3f, p.y, p.y + 1.8f), // brèche du sujet 7 (quarantaine) → drains
            [new PEdge { horiz = false, a = p.NX, b = VaultRow }] = new Hole(p.Z(VaultRow) - p.cell * 0.5f, 2.4f, p.y + VaultCY - 1.35f, p.y + VaultCY + 1.35f), // porte ronde (est) → -9, surélevée
        };
        var rooms = BuildPlan(L, root, p, lw, lf, lc, new List<(char, char)> { ('R', 'V'), ('V', '.') }, openings, mDoor, LabNames);
        float y0 = p.y;

        var pl = new PlanLights { root = Child(root, "Eclairage") };
        var tubeOff = Mat("Neon_Eteint", new Color(0.22f, 0.23f, 0.24f), 0.4f);
        var housing = Mat("Neon_Boitier", new Color(0.55f, 0.56f, 0.55f), 0.4f);
        PlanLighting(L, p, rooms, pl, tubeOff, housing);
        FinishLighting(pl, NeonTubeMat(), tubeOff);

        if (rooms.TryGetValue('Q', out var quarantine)) quarantine.doorPts.Add(new Vector3(BreachX, y0, quarantine.r.yMin)); // pas de lit devant la brèche
        if (rooms.TryGetValue('U', out var decon)) decon.doorPts.Add(new Vector3(p.X(0), y0, p.Z(7) - p.cell * 0.5f)); // arrivée du sas (bunker)
        foreach (var r in rooms.Values) FurnishLabRoom(L, r);
        if (quarantine != null) LabBreach(L, quarantine);
        foreach (var r in rooms.Values) DressRoom(L, r, true, p.h);
        var atrium = HallRect(p, '~'); if (atrium.HasValue) FurnishHall(L, atrium.Value, y0, p.h, "atrium");

        // Zone d'ambiance propre au laboratoire (sous-niveau du -8)
        var zoneGo = new GameObject("Zone_Laboratoire");
        zoneGo.transform.SetParent(root, false);
        var box = zoneGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3((p.X(0) + p.X(p.NX)) * 0.5f, y0 + p.h * 0.5f, (p.Z(0) + p.Z(p.NZ)) * 0.5f);
        box.size = new Vector3(p.X(p.NX) - p.X(0), p.h, p.Z(0) - p.Z(p.NZ));
        var zone = zoneGo.AddComponent<FloorZone>();
        zone.floorNumber = L.number;
        zone.displayName = "-8 Le laboratoire";
        zone.dangerLevel = L.danger;
        zone.overrideAmbience = true;
        zone.ambientColor = new Color(0.006f, 0.008f, 0.009f);
        zone.fogColor = zone.ambientColor * 0.6f;
        zone.fogDensity = 0.045f;
        zone.reflectionIntensity = 0f;
        Debug.Log($"[EchoesMap] -8 laboratoire : {rooms.Count} pièces, {pl.on.Count} néons.");
    }

    /// Cabine de monte-charge dans une salle : plateau, grille, boîtier de commande (FreightLift), point d'arrivée.
    static (FreightLift lift, Transform arrive) LiftCabin(LevelDef L, PRoom r, string where, string message)
    {
        var metal = Mat("Grille_Metal", new Color(0.18f, 0.18f, 0.2f), 0.5f);
        var cage = Mat("Cabine_Monte_Charge", new Color(0.4f, 0.42f, 0.38f), 0.4f);
        var c = r.C;
        float s = 4.2f;
        Cube(L.props, "Monte_Charge_Plateau", c + Vector3.up * 0.04f, new Vector3(s, 0.08f, s), Quaternion.identity, metal, true, _layerGround);
        // Grille sur trois côtés (le côté le plus proche de la porte reste ouvert)
        Vector3 toDoor = r.doorPts.Count > 0 ? (r.doorPts[0] - c) : Vector3.forward; toDoor.y = 0f;
        Vector3 openSide = Mathf.Abs(toDoor.x) > Mathf.Abs(toDoor.z) ? new Vector3(Mathf.Sign(toDoor.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(toDoor.z));
        foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            if (side == openSide) continue;
            var along = Vector3.Cross(Vector3.up, side);
            for (float t = -s * 0.5f + 0.1f; t <= s * 0.5f; t += 0.3f)
                Cube(L.props, "Cabine_Barreau", c + side * (s * 0.5f) + along * t + Vector3.up * 1.4f, new Vector3(0.04f, 2.8f, 0.04f), Quaternion.identity, cage, false, -1);
            Cube(L.props, "Cabine_Paroi_Collision", c + side * (s * 0.5f) + Vector3.up * 1.4f, side.x != 0 ? new Vector3(0.08f, 2.8f, s) : new Vector3(s, 2.8f, 0.08f), Quaternion.identity, cage, true, _layerWalls).GetComponent<Renderer>().enabled = false;
        }
        Cube(L.props, "Cabine_Toit", c + Vector3.up * 2.85f, new Vector3(s, 0.08f, s), Quaternion.identity, cage, false, -1);
        // Boîtier de commande sur la paroi opposée à l'ouverture
        var back = -openSide;
        var boxAt = c + back * (s * 0.5f - 0.15f) + Vector3.up * 1.3f;
        var ctrl = Cube(L.props, "Commande_Monte_Charge (" + where + ")", boxAt, new Vector3(0.35f, 0.5f, 0.35f), Quaternion.LookRotation(-back), Mat("Armoire_Electrique", new Color(0.3f, 0.36f, 0.3f), 0.35f), true, _layerFurniture);
        Cube(L.props, "Commande_Bouton", boxAt - back * 0.18f + Vector3.up * 0.08f, new Vector3(0.08f, 0.08f, 0.03f), Quaternion.LookRotation(-back), GlowMat("Voyant_Vert", new Color(0.1f, 1f, 0.2f), 2f), false, -1);
        var lift = ctrl.AddComponent<FreightLift>();
        lift.label = "Monte-charge : " + where;
        lift.travelMessage = message;
        NonStatic(ctrl);
        var arrive = new GameObject("Arrivee_Monte_Charge").transform;
        arrive.SetParent(L.props, false);
        arrive.SetPositionAndRotation(c + Vector3.up * 0.15f + openSide * 0.6f, Quaternion.LookRotation(openSide));
        Plaque(L, "MONTE-CHARGE", c + back * (s * 0.5f - 0.05f) + Vector3.up * 2.2f, -back);
        return (lift, arrive);
    }

    static void FurnishLabRoom(LevelDef L, PRoom r)
    {
        float y = r.y, y1 = r.y + LabH;
        var metal = Mat("Metal_Labo", new Color(0.7f, 0.72f, 0.74f), 0.6f);
        var mp = Mat("Meuble_Labo", new Color(0.8f, 0.82f, 0.82f), 0.4f);
        var dark = Mat("Casier_Interieur", new Color(0.05f, 0.05f, 0.05f));
        GameObject Ph(string id, Vector3 at, float yaw, Vector3 fit, bool col = true) => CaveProp(L, id, at, yaw, fit, col);
        var slots = Slots(r, 1.8f);
        int si = 0;
        (Vector3 p, Vector3 n, Vector3 along) Next() => slots.Count == 0 ? (r.C, Vector3.forward, Vector3.right) : slots[si++ % slots.Count];
        Vector3 Off((Vector3 p, Vector3 n, Vector3 along) s, float d) => s.p + s.n * d;
        var glass = GlassMat();

        switch (r.id)
        {
            case 'U': // décontamination : arches de douche, bandes, casiers
                foreach (var pt in Grid(r, 3f, 4.5f, 1.5f))
                {
                    // Pas d'arche devant une porte (le sas du bunker arrive au milieu du mur ouest)
                    if (r.doorPts.Exists(d => new Vector2(d.x - pt.x, d.z - pt.z).magnitude < 3.2f)) continue;
                    foreach (var dx in new[] { -1.1f, 1.1f }) Cylinder(L.props, "Arche_Douche", pt + new Vector3(dx, 1.2f, 0f), 0.05f, 2.4f, Quaternion.identity, metal, false);
                    Cylinder(L.props, "Arche_Douche", pt + new Vector3(0f, 2.4f, 0f), 0.05f, 2.2f, Quaternion.Euler(0f, 0f, 90f), metal, false);
                    for (int k = 0; k < 4; k++) Cylinder(L.props, "Buse", pt + new Vector3(-0.75f + k * 0.5f, 2.33f, 0f), 0.04f, 0.08f, Quaternion.identity, metal, false);
                    Stripes(L, pt, Vector3.right, 2f);
                }
                { var s = Next(); LockerBank(L.props, s.p, s.n, s.along, 4, Mat("Casier_Labo", new Color(0.82f, 0.84f, 0.85f), 0.4f), dark); }
                break;
            case 'A': // analyses : paillasses en rangées, verrerie, tableaux
            {
                foreach (var pt in Grid(r, 4.2f, 3.2f, 2.4f))
                {
                    var bench = Ph("WoodenTable_03", pt, 0f, new Vector3(2.6f, 0.95f, 0.9f));
                    Glassware(L, TopOf(bench, pt + Vector3.up * 0.95f), 5);
                }
                for (int k = 0; k < 2; k++) { var s = Next(); Ph("standing_chalkboard_01", Off(s, 0.6f), YawOf(s.n), new Vector3(1.6f, 1.9f, 0.7f)); }
                for (int k = 0; k < 3; k++) { var s = Next(); Ph("steel_frame_shelves_01", Off(s, 0.35f), YawOf(s.n), new Vector3(1.8f, 2f, 0.6f)); }
                break;
            }
            case 'Z': // salle des cuves : deux rangées, une brisée, lueur verte
            {
                var liquid = GlowMat("Liquide_Cuve", new Color(0.25f, 0.9f, 0.45f), 1.2f);
                int k = 0;
                foreach (var c in Grid(r, 6f, 6f, 3f))
                {
                    bool broken = k++ == 3;
                    Cylinder(L.props, "Cuve_Socle", c + Vector3.up * 0.15f, 0.95f, 0.3f, Quaternion.identity, metal, true);
                    Cylinder(L.props, "Cuve_Couvercle", c + Vector3.up * 2.75f, 0.95f, 0.25f, Quaternion.identity, metal, false);
                    Pipe(L.props, new Vector3(c.x, (y + 2.9f + y1) * 0.5f, c.z), Vector3.up, y1 - (y + 2.9f), 0.08f, metal, PipeStyle.Metal);
                    if (!broken)
                    {
                        Cylinder(L.props, "Cuve_Verre", c + Vector3.up * 1.45f, 0.85f, 2.3f, Quaternion.identity, glass, true);
                        Cylinder(L.props, "Cuve_Liquide", c + Vector3.up * 1.3f, 0.8f, 1.95f, Quaternion.identity, liquid, false);
                    }
                    else
                    {
                        for (int s = 0; s < 12; s++)
                            Cube(L.props, "Eclat_Verre", c + new Vector3(Rand(-1.6f, 1.6f), 0.01f, Rand(-1.6f, 1.6f)), new Vector3(Rand(0.08f, 0.3f), 0.01f, Rand(0.06f, 0.2f)), Quaternion.Euler(0f, Rand(0f, 360f), 0f), glass, false, -1);
                        Cube(L.props, "Liquide_Repandu", c + new Vector3(0.6f, 0.006f, 0.8f), new Vector3(2.6f, 0.004f, 1.8f), Quaternion.Euler(0f, 17f, 0f), liquid, false, -1);
                    }
                    var gl = PointLight(L, c + Vector3.up * 1.4f, 5f, L.props);
                    gl.color = new Color(0.3f, 1f, 0.45f); gl.intensity = broken ? 0.12f : 0.5f;
                }
                CableBundle(L.props, new Vector3(r.r.center.x, y1, r.r.center.y), LabH, 4);
                CaveView(L, "Vue_Bunker_Cuves", new Vector3(r.r.xMin + 0.8f, y, r.r.yMin + 0.8f), r.C + Vector3.up * 1.2f);
                break;
            }
            case 'F': // chambre froide : rayonnages, givre, lumière bleue
            {
                foreach (var pt in Grid(r, 3.4f, 3f, 2.2f))
                {
                    Ph("steel_frame_shelves_01", pt, 0f, new Vector3(1.8f, 2f, 0.6f));
                    Ph("cardboard_box_01", pt + new Vector3(Rand(-0.6f, 0.6f), 0f, 0.8f), Rand(0f, 360f), new Vector3(0.5f, 0.4f, 0.5f));
                }
                var cold = PointLight(L, r.C + Vector3.up * (LabH - 0.4f), 9f, L.props);
                cold.color = new Color(0.45f, 0.7f, 1f); cold.intensity = 0.55f;
                Cube(L.props, "Givre_Sol", r.C + Vector3.up * 0.007f, new Vector3(r.r.width - 0.4f, 0.004f, r.r.height - 0.4f), Quaternion.identity, Mat("Givre", new Color(0.75f, 0.82f, 0.9f), 0.85f), false, -1);
                break;
            }
            case 'H': // archives : le dossier de la résidence
            {
                foreach (var pt in Grid(r, 3.4f, 2.6f, 1.8f)) Ph("wooden_bookshelf_worn", pt, 0f, new Vector3(1.8f, 2.1f, 0.5f));
                { var s = Next(); Ph("vintage_cabinet_01", Off(s, 0.3f), YawOf(s.n), new Vector3(1.4f, 2f, 0.5f)); }
                var ds = Next();
                var desk = Ph("WoodenTable_01", Off(ds, 0.6f), YawOf(ds.n), new Vector3(1.4f, 0.78f, 0.8f));
                PlaceItem(L, "note_labo_2", TopOf(desk, Off(ds, 0.6f) + Vector3.up * 0.78f), Rand(0f, 360f));
                break;
            }
            case 'P': // pharmacie : étagères de flacons
                for (int k = 0; k < 6; k++)
                {
                    var s = Next();
                    var sh = Ph("steel_frame_shelves_02", Off(s, 0.35f), YawOf(s.n), new Vector3(1.8f, 2f, 0.6f));
                    if (sh != null && TryBounds(sh, out var b)) Glassware(L, new Vector3(b.center.x, b.min.y + 1.05f, b.center.z), 4);
                }
                break;
            case 'S': // serveurs : baies en rangées, voyants
            {
                var rack = Mat("Baie_Serveur", new Color(0.06f, 0.06f, 0.07f), 0.6f);
                var ledG = GlowMat("Voyant_Vert", new Color(0.1f, 1f, 0.2f), 2f);
                var ledO = GlowMat("Voyant_Orange", new Color(1f, 0.5f, 0.05f), 1.5f);
                for (float x = r.r.xMin + 2f; x < r.r.xMax - 1.5f; x += 1.0f)
                    foreach (var z in new[] { r.r.center.y - 1.4f, r.r.center.y + 1.4f })
                    {
                        Cube(L.props, "Baie", new Vector3(x, y + 1.0f, z), new Vector3(0.8f, 2.0f, 1.0f), Quaternion.identity, rack, true, _layerFurniture);
                        for (int k = 0; k < 5; k++)
                            Cube(L.props, "Voyant", new Vector3(x + Rand(-0.3f, 0.3f), y + 0.4f + k * 0.32f, z + (z < r.r.center.y ? 0.505f : -0.505f)), new Vector3(0.03f, 0.02f, 0.005f), Quaternion.identity, _rng.NextDouble() < 0.8 ? ledG : ledO, false, -1);
                    }
                break;
            }
            case 'O': // bureaux des chercheurs
                for (int k = 0; k < 8; k++)
                {
                    var s = Next();
                    var d = Ph("metal_office_desk", Off(s, 0.45f), YawOf(s.n) + 180f, new Vector3(1.6f, 0.8f, 0.8f));
                    Ph("SchoolChair_01", Off(s, 1.3f), YawOf(s.n) + 180f, new Vector3(0.5f, 0.9f, 0.5f));
                    if (k % 2 == 0) Ph("classic_laptop", TopOf(d, Off(s, 0.45f) + Vector3.up * 0.76f), YawOf(s.n), new Vector3(0.38f, 0.3f, 0.3f), false);
                    if (k == 3) PlaceItem(L, "note_labo_1", TopOf(d, Off(s, 0.45f) + Vector3.up * 0.76f) + s.along * 0.4f, Rand(0f, 360f));
                }
                Ph("standing_chalkboard_01", r.C, 0f, new Vector3(1.6f, 1.9f, 0.7f));
                break;
            case 'X': // salle d'opération
            {
                Cube(L.props, "Table_Operation", r.C + Vector3.up * 0.85f, new Vector3(2.1f, 0.12f, 0.8f), Quaternion.identity, metal, true, _layerFurniture);
                Cylinder(L.props, "Table_Pied", r.C + Vector3.up * 0.4f, 0.15f, 0.8f, Quaternion.identity, metal, false);
                Cylinder(L.props, "Scialytique", r.C + Vector3.up * (LabH - 0.7f), 0.45f, 0.12f, Quaternion.identity, Mat("Plafonnier", new Color(1f, 0.95f, 0.85f), 0.3f), false);
                Cylinder(L.props, "Scialytique_Bras", r.C + Vector3.up * (LabH - 0.35f), 0.03f, 0.6f, Quaternion.identity, metal, false);
                Cube(L.props, "Drap_Tache", r.C + Vector3.up * 0.92f, new Vector3(1.6f, 0.02f, 0.7f), Quaternion.Euler(0f, 6f, 0f), Mat("Drap_Sale", new Color(0.55f, 0.5f, 0.45f), 0.2f), false, -1);
                for (int k = 0; k < 4; k++) { var s = Next(); Ph("painted_wooden_cabinet", Off(s, 0.3f), YawOf(s.n), new Vector3(1.0f, 1.9f, 0.5f)); }
                Ph("pot_enamel_01", r.C + new Vector3(1.6f, 0f, 0.8f), 0f, new Vector3(0.4f, 0.25f, 0.4f));
                Cube(L.props, "Tache_Sol", r.C + new Vector3(-0.6f, 0.006f, 0.9f), new Vector3(1.6f, 0.004f, 1.1f), Quaternion.Euler(0f, 31f, 0f), Mat("Tache_Sombre", new Color(0.12f, 0.04f, 0.03f), 0.6f), false, -1);
                break;
            }
            case 'D': // bureau du directeur
            {
                var desk = Ph("metal_office_desk", r.C, 0f, new Vector3(1.8f, 0.8f, 0.9f));
                Ph("SchoolChair_01", r.C + Vector3.back * 0.9f, 0f, new Vector3(0.5f, 0.9f, 0.5f));
                Ph("classic_laptop", TopOf(desk, r.C + Vector3.up * 0.76f), 180f, new Vector3(0.38f, 0.3f, 0.3f), false);
                PlaceItem(L, DirectionKey, TopOf(desk, r.C + Vector3.up * 0.76f) + new Vector3(0.55f, 0f, -0.1f), Rand(0f, 360f));
                { var s = Next(); Ph("wooden_bookshelf_worn", Off(s, 0.3f), YawOf(s.n), new Vector3(1.8f, 2.1f, 0.5f)); }
                { var s = Next(); Ph("vintage_cabinet_01", Off(s, 0.3f), YawOf(s.n), new Vector3(1.4f, 2f, 0.5f)); }
                { var s = Next(); Ph("potted_plant_01", Off(s, 0.4f), 0f, new Vector3(0.7f, 1.3f, 0.7f)); }
                { var s = Next(); Ph("wall_clock", Off(s, 0.06f) + Vector3.up * 2.4f, YawOf(s.n), new Vector3(0.3f, 0.3f, 0.1f), false); }
                break;
            }
            case 'J': // cellules d'isolement : façades vitrées, lits, une cellule ouverte
            {
                float zb = r.r.yMin + 3.2f; // cellules au sud
                int n = Mathf.FloorToInt(r.r.width / 3f);
                for (int k = 0; k < n; k++)
                {
                    float x0 = r.r.xMin + k * 3f, x1 = x0 + 3f;
                    if (k > 0) Cube(L.props, "Cloison_Cellule", new Vector3(x0, y + LabH * 0.5f, zb - 1.6f), new Vector3(0.15f, LabH, 3.2f), Quaternion.identity, Mat("Labo_Mur", new Color(0.8f, 0.86f, 0.84f)), true, _layerWalls);
                    bool open = k == 1;
                    if (!open) Cube(L.props, "Vitre_Cellule", new Vector3((x0 + x1) * 0.5f, y + LabH * 0.5f, zb), new Vector3(2.9f, LabH, 0.05f), Quaternion.identity, glass, true, _layerWalls);
                    else for (int s = 0; s < 10; s++) Cube(L.props, "Eclat_Verre", new Vector3(Rand(x0 + 0.3f, x1 - 0.3f), y + 0.01f, zb + Rand(-0.2f, 1.4f)), new Vector3(Rand(0.08f, 0.3f), 0.01f, Rand(0.06f, 0.2f)), Quaternion.Euler(0f, Rand(0f, 360f), 0f), glass, false, -1);
                    Cube(L.props, "Lit_Cellule", new Vector3((x0 + x1) * 0.5f, y + 0.35f, r.r.yMin + 0.6f), new Vector3(1.9f, 0.12f, 0.8f), Quaternion.identity, mp, true, _layerFurniture);
                    Plaque(L, "SUJET " + (k + 3), new Vector3((x0 + x1) * 0.5f, y + 2.6f, zb + 0.04f), Vector3.forward);
                }
                break;
            }
            case 'R': // salle de repos
                foreach (var pt in Grid(r, 4f, 3f, 2.2f)) MakeSeat(Piece(L, MP("Sofas", "Sofa34", "Sofa36"), KFurniture + "loungeSofa", pt, 0f, F(2.2f, 0.9f, 0.95f, 0f), mp), 0f, "S'asseoir sur le canapé");
                { var s = Next(); Ph("CoffeeCart_01", Off(s, 0.4f), YawOf(s.n), new Vector3(0.9f, 1.1f, 0.6f)); }
                { var s = Next(); Ph("Television_01", Off(s, 0.3f), YawOf(s.n), new Vector3(0.6f, 0.5f, 0.5f)); }
                break;
            case 'Q': // quarantaine : lits isolés derrière des rideaux en plastique
            {
                var curtain = Mat("Rideau_Plastique", new Color(0.85f, 0.9f, 0.88f), 0.6f);
                int k = 0;
                foreach (var s in Slots(r, 2.6f, 1.3f, 1.6f))
                {
                    if (k++ % 2 == 1) continue;
                    var bed = Off(s, 1.1f);
                    Piece(L, new[] { "__aucun" }, KFurniture + "bedSingle", bed, YawOf(s.n), F(1.0f, 0.6f, 2.05f, YawOf(s.n)), mp);
                    Cube(L.props, "Rideau", bed + s.n * 1.25f + Vector3.up * 1.2f, new Vector3(2.4f, 2.2f, 0.02f), Quaternion.LookRotation(s.n), curtain, false, -1);
                }
                break;
            }
            case 'V': // vestiaires du labo
                foreach (var s in Slots(r, 2.2f, 0.9f)) LockerBank(L.props, s.p, s.n, s.along, 4, Mat("Casier_Labo", new Color(0.82f, 0.84f, 0.85f), 0.4f), dark);
                break;
            case 'I': // stockage biologique : congélateurs
            {
                var freezer = Mat("Congelateur", new Color(0.88f, 0.9f, 0.92f), 0.5f);
                foreach (var s in Slots(r, 1.0f, 0.8f, 1.6f))
                    Cube(L.props, "Congelateur", Off(s, 0.4f) + Vector3.up * 0.95f, new Vector3(0.9f, 1.9f, 0.75f), Quaternion.LookRotation(s.n), freezer, true, _layerFurniture);
                foreach (var pt in Grid(r, 3f, 3f, 3f)) Ph("cardboard_box_01", pt, Rand(0f, 360f), new Vector3(0.6f, 0.45f, 0.6f));
                break;
            }
            case 'C': // salle de contrôle : écrans (caméras de la résidence), pupitres, console, porte ronde (mur est) vers le -9
            {
                var screens = new List<Renderer>();
                var sm = CctvScreenMat();
                float zn = r.r.yMax - Wall * 0.5f - 0.02f;
                for (float x = r.r.xMin + 2f; x < r.r.xMax - 4.5f; x += 1.75f)
                    foreach (var yy in new[] { 1.35f, 2.4f })
                        screens.Add(FlatTv(L, new Vector3(x, y + yy, zn), Vector3.back, 1.35f, sm));
                var sys = new GameObject("Systeme_CCTV_Labo");
                sys.transform.SetParent(L.props, false);
                sys.transform.position = r.C + Vector3.up;
                var cctv = sys.AddComponent<CctvSystem>();
                cctv.screens = screens.ToArray();
                cctv.activeDistance = 20f;
                _labCctv = cctv;
                for (float x = r.r.xMin + 3f; x < r.r.xMax - 5f; x += 3.5f)
                {
                    var at = new Vector3(x, y, r.r.yMax - 1.6f);
                    Ph("metal_office_desk", at, 0f, new Vector3(1.6f, 0.8f, 0.8f));
                    MakeSeat(Ph("SchoolChair_01", at + Vector3.back * 0.9f, 0f, new Vector3(0.5f, 0.9f, 0.5f)), 0f, "S'asseoir devant les écrans");
                    Ph("classic_laptop", at + Vector3.up * 0.76f, 180f, new Vector3(0.38f, 0.3f, 0.3f), false);
                }
                PlaceItem(L, "note_labo_3", new Vector3(r.r.xMin + 3.2f, y + 0.77f, r.r.yMax - 1.4f), Rand(0f, 360f));
                var tableC = new Vector3(r.r.center.x - 2f, y, r.r.yMin + 3f);
                Cube(L.props, "Table_Supervision", tableC + Vector3.up * 0.45f, new Vector3(5f, 0.9f, 2.2f), Quaternion.identity, Mat("Meuble_Labo", new Color(0.8f, 0.82f, 0.82f), 0.4f), true, _layerFurniture);
                Cube(L.props, "Plan_Residence", tableC + Vector3.up * 0.91f, new Vector3(3.2f, 0.01f, 1.5f), Quaternion.Euler(0f, 4f, 0f), Mat("Objet_Papier", new Color(0.88f, 0.85f, 0.76f), 0.1f), false, -1);
                for (int k = -1; k <= 1; k++) Ph("SchoolChair_01", tableC + new Vector3(k * 1.4f, 0f, 1.5f), 180f, new Vector3(0.5f, 0.9f, 0.5f));
                Ph("standing_chalkboard_01", new Vector3(r.r.xMin + 2f, y, r.r.yMin + 1.2f), 0f, new Vector3(1.6f, 1.9f, 0.7f));
                PlaqueBig(new LevelDef { number = L.number, y = y, h = LabH, props = L.props, root = L.root }, "PROJET ÉCHO — SALLE DE CONTRÔLE", new Vector3(r.r.center.x - 2f, y + 2.8f, r.r.yMin + 0.12f), Vector3.forward, 0.016f, 3.2f, 0.32f);
                // Porte ronde dans le mur est (l'ouverture du plan est sur la ligne VaultRow) + console de déverrouillage
                float zd = PlanZ1 - VaultRow * PlanCell - PlanCell * 0.5f;
                var vault = VaultRoundDoor(L, new Vector3(r.r.xMax - Wall * 0.5f - 0.22f, y + VaultCY, zd), Vector3.left);
                var consoleAt = new Vector3(r.r.xMax - 1.2f, y, zd + 2.6f);
                var console = Cube(L.props, "Console_Deverrouillage (E)", consoleAt + Vector3.up * 0.55f, new Vector3(0.8f, 1.1f, 0.6f), Quaternion.identity, Mat("Armoire_Electrique", new Color(0.3f, 0.36f, 0.3f), 0.35f), true, _layerFurniture);
                Cube(L.props, "Console_Pupitre", consoleAt + new Vector3(-0.1f, 1.15f, 0f), new Vector3(0.7f, 0.06f, 0.5f), Quaternion.Euler(0f, 0f, 20f), Mat("TV_Cadre", new Color(0.03f, 0.03f, 0.035f), 0.75f), false, -1);
                var led = Cube(L.props, "Console_Voyant", consoleAt + new Vector3(-0.41f, 0.95f, 0.15f), new Vector3(0.01f, 0.05f, 0.05f), Quaternion.identity, GlowMat("Voyant_Rouge", new Color(1f, 0.1f, 0.05f), 2f), false, -1);
                NonStatic(led);
                var vc = console.AddComponent<VaultConsole>();
                vc.door = vault; vc.requiredKeyId = DirectionKey;
                vc.led = led.GetComponent<Renderer>(); vc.ledOn = GlowMat("Voyant_Vert", new Color(0.1f, 1f, 0.2f), 2f);
                PlaqueBig(L, "DÉVERROUILLAGE D'URGENCE" + "\n" + "DIRECTION", consoleAt + new Vector3(-0.45f, 1.6f, 0f), Vector3.left, 0.0095f, 1.55f, 0.34f); // étroite : ne déborde plus sur la porte
                CaveView(L, "Vue_Bunker_Controle", new Vector3(r.r.xMin + 2f, y, r.r.yMin + 2f), new Vector3(r.r.xMax, y + 1.5f, zd));
                break;
            }
            case 'M': break; // cabine du monte-charge (LiftCabin)
        }
    }

    /// Grands espaces ouverts : piliers, et selon le type, caisses et véhicules (hall, hangar) ou bancs et plantes (atrium).
    static void FurnishHall(LevelDef L, Rect h, float y, float height, string kind)
    {
        bool lab = kind == "atrium";
        var pillar = lab ? Mat("Labo_Mur", new Color(0.8f, 0.86f, 0.84f)) : Mat("Mur_-8", L.wall);
        var c = new Vector3(h.center.x, y, h.center.y);
        // Piliers tous les 6 m (en retrait des bords pour ne pas gêner les portes)
        var pillars = new List<Vector3>();
        for (float x = h.xMin + 6f; x < h.xMax - 3f; x += 6f)
            for (float z = h.yMin + 6f; z < h.yMax - 3f; z += 6f)
            {
                var pt = new Vector3(x, y, z);
                pillars.Add(pt);
                Cube(L.props, "Pilier", pt + Vector3.up * (height * 0.5f), new Vector3(0.7f, height, 0.7f), Quaternion.identity, pillar, true, _layerWalls);
            }
        CaveView(L, "Vue_Grand_" + kind, new Vector3(h.xMin + 1.5f, y, h.yMin + 1.5f), c + Vector3.up * 1.5f);
        GameObject Ph(string id, Vector3 at, float yaw, Vector3 fit, bool col = true) => CaveProp(L, id, at, yaw, fit, col);
        Vector3 Spot(float m) => new Vector3(Rand(h.xMin + m, h.xMax - m), y, Rand(h.yMin + m, h.yMax - m));
        bool Free(Vector3 p, float r)
        {
            foreach (var q in pillars) if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z)) < r + 0.6f) return false;
            return true;
        }
        switch (kind)
        {
            case "hall": // place d'armes : marquage au sol, barrières, quelques caisses et un véhicule bâché
            {
                var paint = Mat("Marquage_Sol", new Color(0.8f, 0.65f, 0.1f), 0.3f);
                Cube(L.props, "Marquage", c + Vector3.up * 0.004f, new Vector3(h.width - 4f, 0.006f, 0.15f), Quaternion.identity, paint, false, -1);
                Cube(L.props, "Marquage", c + Vector3.up * 0.004f + Vector3.forward * 3f, new Vector3(h.width - 4f, 0.006f, 0.15f), Quaternion.identity, paint, false, -1);
                PlaqueBig(new LevelDef { number = L.number, y = y, h = height, props = L.props, root = L.root }, "BUNKER 8", new Vector3(h.xMax - 0.12f, y + 2.6f, c.z - 6f), Vector3.left, 0.03f, 3f, 0.5f);
                for (int k = 0, tries = 0; k < 3 && tries < 40; tries++) { var p = Spot(4f); if (!Free(p, 2.5f)) continue; Ph("covered_car", p, Rand(0f, 360f), new Vector3(4.6f, 1.6f, 2.2f)); k++; }
                for (int k = 0, tries = 0; k < 6 && tries < 60; tries++) { var p = Spot(2.5f); if (!Free(p, 1.2f)) continue; Ph("concrete_road_barrier", p, Rand(0f, 180f), new Vector3(2.2f, 0.9f, 0.8f)); k++; }
                for (int k = 0, tries = 0; k < 8 && tries < 80; tries++) { var p = Spot(2f); if (!Free(p, 1f)) continue; Ph(k % 3 == 0 ? "Barrel_01" : "wooden_crate_01", p, Rand(0f, 360f), k % 3 == 0 ? new Vector3(2f, 0.9f, 2f) : new Vector3(0.9f, 0.7f, 0.9f)); k++; }
                break;
            }
            case "hangar": // entrepôt : rangées de rayonnages, piles de caisses, fûts, véhicules
            {
                for (float x = h.xMin + 3f; x < h.xMax - 2f; x += 6f)
                    for (float z = h.yMin + 3.2f; z < h.yMax - 2f; z += 4.5f)
                    {
                        var p = new Vector3(x, y, z);
                        if (!Free(p, 1.2f)) continue;
                        if (_rng.NextDouble() < 0.5) Ph("steel_frame_shelves_01", p, 0f, new Vector3(1.8f, 2f, 0.6f));
                        else for (int s = 0; s < 3; s++) Ph("wooden_crate_01", p + new Vector3(s * 0.95f - 0.95f, 0f, 0f) + Vector3.up * (s == 1 && _rng.NextDouble() < 0.5 ? 0f : 0f), Rand(-6f, 6f), new Vector3(0.9f, 0.7f, 0.9f));
                    }
                for (int k = 0, tries = 0; k < 2 && tries < 40; tries++) { var p = Spot(4f); if (!Free(p, 2.5f)) continue; Ph("covered_car", p, Rand(0f, 360f), new Vector3(4.6f, 1.6f, 2.2f)); k++; }
                for (int k = 0, tries = 0; k < 10 && tries < 80; tries++) { var p = Spot(1.5f); if (!Free(p, 0.8f)) continue; Ph(k % 2 == 0 ? "Barrel_01" : "Barrel_02", p, Rand(0f, 360f), new Vector3(2f, 0.9f, 2f)); k++; }
                Ph("portable_generator", Spot(3f), Rand(0f, 360f), new Vector3(1.8f, 1.1f, 1.8f));
                break;
            }
            case "atrium": // hall du laboratoire : bancs, plantes, comptoir d'accueil, vitrine d'échantillon
            {
                var glass = GlassMat();
                Cylinder(L.props, "Vitrine_Socle", c + Vector3.up * 0.25f, 1.1f, 0.5f, Quaternion.identity, Mat("Metal_Labo", new Color(0.7f, 0.72f, 0.74f), 0.6f), true);
                Cylinder(L.props, "Vitrine", c + Vector3.up * 1.5f, 1.0f, 2.0f, Quaternion.identity, glass, true);
                var gl = PointLight(L, c + Vector3.up * 2.6f, 6f, L.props);
                gl.color = new Color(0.3f, 1f, 0.45f); gl.intensity = 0.4f;
                Cube(L.props, "Vitrine_Vide_Etiquette", c + new Vector3(0f, 0.55f, -1.12f), new Vector3(0.5f, 0.15f, 0.02f), Quaternion.identity, Mat("Objet_Papier", new Color(0.88f, 0.85f, 0.76f), 0.1f), false, -1);
                PlaqueBig(new LevelDef { number = L.number, y = y, h = height, props = L.props, root = L.root }, "PROJET ÉCHO", new Vector3(c.x, y + 3.0f, h.yMax - 0.12f), Vector3.back, 0.03f, 3.2f, 0.5f);
                var desk = Mat("Meuble_Labo", new Color(0.8f, 0.82f, 0.82f), 0.4f);
                Cube(L.props, "Comptoir_Accueil_Labo", new Vector3(c.x, y + 0.55f, h.yMax - 2.2f), new Vector3(4f, 1.1f, 0.8f), Quaternion.identity, desk, true, _layerFurniture);
                for (int k = 0, tries = 0; k < 6 && tries < 60; tries++)
                {
                    var p = Spot(3f); if (!Free(p, 1.4f) || Vector3.Distance(p, c) < 3f) continue;
                    MakeSeat(Model(L, KFurniture + "bench", p, Rand(0f, 4f) * 90f, new Vector3(1.6f, 0.9f, 0.5f), desk), 0f, "S'asseoir sur le banc"); k++;
                }
                foreach (var q in pillars) if (_rng.NextDouble() < 0.5) Ph(_rng.NextDouble() < 0.5 ? "potted_plant_01" : "potted_plant_02", q + new Vector3(0.9f, 0f, 0.9f), 0f, new Vector3(0.7f, 1.3f, 0.7f));
                break;
            }
        }
    }

    /// Porte ronde blindée, soudée : l'accès au -9.
    /// Porte ronde blindée (l'accès au -9) : un battant (VaultDoor) qui recule puis roule sur le côté une fois déverrouillé.
    static VaultDoor VaultRoundDoor(LevelDef L, Vector3 dc, Vector3 inward, float ringR = VaultR,
        string plaque = "ACCÈS -9 — SCELLÉ PAR ORDRE", string sealedMsg = null, string name = "Porte_Ronde (vers -9)", Material wallMat = null, bool welded = true)
    {
        // Matériaux (textures Poly Haven) : battant vert militaire rouillé, acier sombre, bandes jaunes rouillées, volant rouge
        var plate = Mat("Porte_Ronde_Acier", new Color(0.32f, 0.38f, 0.3f), 0.45f);
        var iron = Mat("Porte_Ronde_Fer", new Color(0.2f, 0.2f, 0.2f), 0.5f);
        var yellow = Mat("Porte_Ronde_Jaune", new Color(0.85f, 0.68f, 0.08f), 0.3f);
        var wheelMat = Mat("Porte_Ronde_Volant", new Color(0.55f, 0.1f, 0.06f), 0.4f);
        var weld = Mat("Soudure", new Color(0.18f, 0.16f, 0.14f), 0.3f);
        var glass = Mat("Ecran_Noir", new Color(0.02f, 0.02f, 0.02f), 0.9f);
        var axis = Quaternion.FromToRotation(Vector3.up, inward);          // axe du disque vers la pièce
        var side = Vector3.Cross(Vector3.up, inward);
        Vector3 Radial(float a) => Vector3.up * Mathf.Sin(a) + side * Mathf.Cos(a);
        Quaternion OnFace(float a) => Quaternion.LookRotation(inward, Radial(a)); // x tangentiel, y radial, z vers la pièce
        // Anneau de segments (tore approché) dans le plan de la porte
        void Ring(Transform p, string name, Vector3 c, float r, int n, float width, float depth, Material m, Material alt = null)
        {
            float chord = 2f * r * Mathf.Tan(Mathf.PI / n) + 0.01f;
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 2f / n;
                Cube(p, name, c + Radial(a) * r, new Vector3(chord, width, depth), OnFace(a), alt != null && k % 2 == 1 ? alt : m, false, -1);
            }
        }

        // ── Cadre (fixe) : anneau à bandes jaune et noir boulonné, coins de l'ouverture bouchés
        float sc = ringR / VaultR; // tailles intérieures à l'échelle de l'anneau
        Ring(L.props, "Cadre_Porte_Ronde", dc + inward * 0.04f, ringR, 20, 0.2f, 0.12f, yellow, iron);
        for (int k = 0; k < 20; k++)
        {
            float a = k * Mathf.PI * 2f / 20f;
            Cylinder(L.props, "Boulon_Cadre", dc + inward * 0.11f + Radial(a) * ringR, 0.03f, 0.04f, axis, iron, false);
        }
        if (wallMat == null) wallMat = Mat("Labo_Mur", new Color(0.8f, 0.86f, 0.84f));
        foreach (var sy in new[] { -1f, 1f })
            foreach (var sx in new[] { -1f, 1f })
                Cube(L.props, "Coin_Ouverture", dc - inward * 0.12f + Vector3.up * (sy * 1.35f * sc) + side * (sx * 1.2f * sc), new Vector3(0.8f, 0.8f, 0.3f) * sc, Quaternion.AngleAxis(45f, inward) * Quaternion.LookRotation(inward), wallMat, true, _layerWalls);

        // ── Battant mobile : parent non mis à l'échelle (up = vers la pièce), pièces en enfants
        var leaf = new GameObject(name).transform;
        leaf.SetParent(L.props, false);
        leaf.SetPositionAndRotation(dc + inward * 0.12f, axis);
        float R = ringR - 0.1f;
        Cylinder(leaf, "Porte_Ronde_Disque", leaf.position, R, 0.32f, axis, plate, true);
        var face = dc + inward * 0.28f; // face avant du battant
        Ring(leaf, "Porte_Ronde_Bord", face, R - 0.05f, 32, 0.1f, 0.05f, iron);       // bord renforcé
        Ring(leaf, "Porte_Ronde_Anneau", face, 0.98f * sc, 28, 0.09f, 0.05f, iron);        // anneau de renfort
        foreach (var (r, n) in new[] { (R - 0.17f, 28), (0.86f * sc, 20) })               // rivets
            for (int k = 0; k < n; k++)
                Sphere(leaf, "Rivet", face + Radial((k + 0.5f) * Mathf.PI * 2f / n) * r + inward * 0.01f, Vector3.one * 0.045f, iron);
        // Six pênes radiaux (le mécanisme que le volant actionne), avec leur glissière
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.PI / 3f; // aucun vers le haut : le hublot y est
            Cube(leaf, "Penne_Glissiere", face + Radial(a) * 0.7f * sc + inward * 0.02f, new Vector3(0.17f, 0.5f * sc, 0.05f), OnFace(a), iron, false, -1);
            Cube(leaf, "Penne", face + Radial(a) * 0.72f * sc + inward * 0.05f, new Vector3(0.08f, 0.44f * sc, 0.05f), OnFace(a), plate, false, -1);
        }
        // Volant central : moyeu, quatre rayons, jante
        var wc = face + inward * 0.2f;
        Cylinder(leaf, "Volant_Axe", face + inward * 0.1f, 0.06f, 0.2f, axis, iron, false);
        Cylinder(leaf, "Volant_Moyeu", wc, 0.1f, 0.08f, axis, wheelMat, false);
        for (int k = 0; k < 4; k++)
        {
            float a = k * Mathf.PI / 2f + Mathf.PI / 4f;
            Cube(leaf, "Volant_Rayon", wc + Radial(a) * 0.22f, new Vector3(0.035f, 0.34f, 0.035f), OnFace(a), wheelMat, false, -1);
        }
        Ring(leaf, "Volant_Jante", wc, 0.4f, 24, 0.05f, 0.05f, wheelMat);
        // Hublot : verre sombre, couronne et boulons, au-dessus du volant
        var hp = face + Vector3.up * 0.62f * sc;
        Cylinder(leaf, "Hublot_Verre", hp + inward * 0.01f, 0.13f, 0.02f, axis, glass, false);
        Ring(leaf, "Hublot_Couronne", hp, 0.16f, 16, 0.05f, 0.05f, iron);
        // Soudures tout autour, à cheval sur le battant et le cadre : « soudée sur tout son pourtour »
        for (int k = 0; k < (welded ? 12 : 0); k++)
        {
            float a = (k + 0.25f) * Mathf.PI * 2f / 12f;
            Cube(leaf, "Soudure", face - inward * 0.05f + Radial(a) * (R + 0.02f), new Vector3(0.16f, 0.12f, 0.08f), OnFace(a), weld, false, -1);
        }

        var vd = leaf.gameObject.AddComponent<VaultDoor>();
        vd.sealedMessage = sealedMsg ?? "Une porte ronde, blindée, soudée sur tout son pourtour. Gravé dans l'acier : « -9 — EXPÉRIENCE ÉCHO — NE JAMAIS OUVRIR ».\nDe l'autre côté, quelque chose frappe. Trois coups. Puis plus rien.";
        vd.slide = side * 3.05f;
        NonStatic(leaf.gameObject);
        // Mur derrière : rien (l'ouverture du plan mène au -9). Panneaux, lumière rouge, repère
        PlaqueBig(L, plaque, dc + inward * 0.03f + Vector3.up * (ringR + 0.34f), inward, 0.011f, 2.1f, 0.2f); // contre le mur, entre l'anneau et le plafond
        var red = PointLight(L, dc + inward * 1.2f + Vector3.up * 1.6f, 5f, L.props);
        red.color = new Color(1f, 0.15f, 0.08f); red.intensity = 0.6f;
        Marker(L, name, dc + inward * 1.5f + Vector3.down * VaultCY, Color.red);
        return vd;
    }
}
