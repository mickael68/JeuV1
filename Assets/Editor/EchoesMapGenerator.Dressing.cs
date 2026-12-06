// Habillage du bunker et du laboratoire (-8) : après le mobilier principal de chaque pièce, une passe ajoute
// des objets de décor contre les murs (caisses, fûts, armoires, valises, plantes…) selon le thème de la pièce,
// en évitant ce qui est déjà posé et les abords des portes.

using System.Collections.Generic;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    struct Deco
    {
        public string id; public Vector3 fit; public int yaw; public bool col;
        // yaw : 0 = face à la pièce (comme les armoires), 1 = retourné (étagères métalliques), 2 = au hasard
        public Deco(string id, float w, float h, float d, int yaw = 2, bool col = true) { this.id = id; fit = new Vector3(w, h, d); this.yaw = yaw; this.col = col; }
    }

    static readonly Deco DShelf1 = new Deco("steel_frame_shelves_01", 1.4f, 2f, 0.6f, 1), DShelf2 = new Deco("steel_frame_shelves_02", 1.4f, 2f, 0.6f, 1);
    static readonly Deco DCab = new Deco("vintage_cabinet_01", 1.4f, 2f, 0.5f, 0), DPCab = new Deco("painted_wooden_cabinet", 1.0f, 1.9f, 0.5f, 0);
    static readonly Deco DBook = new Deco("wooden_bookshelf_worn", 1.8f, 2.1f, 0.5f, 0), DDrawer = new Deco("vintage_wooden_drawer_01", 0.9f, 1.1f, 0.5f, 0);
    static readonly Deco DExt = new Deco("korean_fire_extinguisher_01", 0.3f, 0.6f, 0.3f, 0, false);
    static readonly Deco DCrate = new Deco("wooden_crate_01", 0.8f, 0.7f, 0.8f), DBox = new Deco("cardboard_box_01", 0.6f, 0.45f, 0.6f);
    static readonly Deco DBarrel1 = new Deco("Barrel_01", 0.6f, 0.9f, 0.6f), DBarrel2 = new Deco("Barrel_02", 0.6f, 0.9f, 0.6f), DBarrel3 = new Deco("barrel_03", 0.6f, 0.9f, 0.6f);
    static readonly Deco DTrash = new Deco("trashbag", 0.6f, 0.6f, 0.6f), DBucket = new Deco("wooden_bucket_01", 0.35f, 0.35f, 0.35f, 2, false);
    static readonly Deco DPlant1 = new Deco("potted_plant_01", 0.7f, 1.3f, 0.7f), DPlant2 = new Deco("potted_plant_02", 0.7f, 1.3f, 0.7f);
    static readonly Deco DUtil1 = new Deco("utility_box_01", 1.2f, 1.8f, 0.6f, 0), DUtil2 = new Deco("utility_box_02", 1.0f, 1.6f, 0.6f, 0);
    static readonly Deco DPropane = new Deco("propane_tank", 0.7f, 1.2f, 0.7f), DLpg = new Deco("small_lpg_tank", 0.9f, 0.6f, 0.9f);
    static readonly Deco DWeld = new Deco("portable_welding_cart", 0.9f, 1.1f, 0.7f, 0), DCompressor = new Deco("old_military_compressor", 1.6f, 1.0f, 1.6f, 0);
    static readonly Deco DTirePump = new Deco("tire_pump", 0.25f, 0.5f, 0.25f, 2, false), DStool = new Deco("folding_wooden_stool", 0.4f, 0.5f, 0.4f);
    static readonly Deco DNight = new Deco("painted_wooden_nightstand", 0.5f, 0.6f, 0.45f, 0), DNight2 = new Deco("ClassicNightstand_01", 0.5f, 0.65f, 0.45f, 0);
    static readonly Deco DChair = new Deco("SchoolChair_01", 0.5f, 0.9f, 0.5f), DWChair = new Deco("WoodenChair_01", 0.5f, 0.9f, 0.5f);
    static readonly Deco DChalk = new Deco("standing_chalkboard_01", 1.6f, 1.9f, 0.7f, 0), DSuitcase = new Deco("vintage_suitcase", 0.7f, 0.45f, 0.7f);
    static readonly Deco DCoffee = new Deco("CoffeeCart_01", 0.9f, 1.1f, 0.6f, 0), DBasket = new Deco("wicker_basket_02", 0.5f, 0.4f, 0.5f, 2, false);
    static readonly Deco DGen = new Deco("portable_generator", 1.0f, 0.8f, 1.0f);

    static Deco[] DecoTheme(char id, bool lab)
    {
        if (!lab)
            switch (id)
            {
                case 'G': return new[] { DCrate, DBox, DExt, DChair, DTrash, DDrawer };
                case 'D': case 'E': return new[] { DSuitcase, DNight, DBasket, DTrash, DBox, DWChair, DCrate };
                case 'R': return new[] { DCoffee, DTrash, DCrate, DBarrel1, DWChair, DPCab };
                case 'K': return new[] { DBarrel1, DBarrel3, DCrate, DBox, DBucket, DPCab, DTrash };
                case 'S': return new[] { DCrate, DCrate, DBox, DBox, DBarrel1, DBarrel2, DShelf1, DShelf2, DPropane, DLpg };
                case 'N': return new[] { DBook, DCab, DBox, DBox, DDrawer };
                case 'B': return new[] { DChalk, DChair, DCab, DBox, DExt };
                case 'C': return new[] { DBook, DPCab, DPlant1, DNight2, DSuitcase };
                case 'V': return new[] { DSuitcase, DTrash, DBasket, DStool, DBox };
                case 'I': return new[] { DCab, DPCab, DBox, DStool, DTrash, DBucket };
                case 'P': return new[] { DUtil1, DUtil2, DBarrel1, DLpg, DPropane, DCrate, DExt, DGen };
                case 'T': return new[] { DWeld, DCompressor, DTirePump, DCrate, DBarrel2, DShelf1, DStool, DUtil2 };
                case 'H': return new[] { DUtil1, DUtil2, DCrate, DBox, DBarrel3 };
                case 'M': return new[] { DCrate, DBox, DBarrel1, DExt };
                case 'J': return new[] { DBucket, DStool, DTrash };
                case 'W': return new[] { DCrate, DCrate, DShelf1, DShelf2, DBox };
                case 'O': return new[] { DCab, DShelf2, DBox, DStool, DUtil2 };
                case 'Y': return new[] { DBarrel1, DBarrel2, DBarrel3, DLpg, DPropane };
            }
        else
            switch (id)
            {
                case 'O': return new[] { DCab, DBook, DPlant1, DBox, DChair, DDrawer };
                case 'H': return new[] { DBook, DCab, DBox, DBox, DDrawer };
                case 'P': return new[] { DCab, DPCab, DBox, DShelf1 };
                case 'S': return new[] { DUtil1, DUtil2, DBox, DExt };
                case 'M': return new[] { DPlant2, DExt, DTrash };
                case 'A': return new[] { DCab, DShelf2, DBox, DStool, DPlant1 };
                case 'Z': return new[] { DBarrel3, DBarrel1, DLpg, DCrate, DUtil1 };
                case 'U': return new[] { DBarrel3, DTrash, DBox, DExt };
                case 'F': return new[] { DCrate, DBox, DShelf1 };
                case 'X': return new[] { DCab, DPCab, DTrash, DStool };
                case 'D': return new[] { DBook, DPlant1, DPlant2, DNight2, DPCab, DSuitcase };
                case 'J': return new[] { DStool, DTrash };
                case 'R': return new[] { DPlant1, DCoffee, DWChair, DBox, DSuitcase, DBook };
                case 'V': return new[] { DSuitcase, DStool, DTrash, DBasket };
                case 'I': return new[] { DShelf1, DBarrel3, DBox, DCrate, DLpg };
            }
        return null;   // pièces laissées telles quelles (salle de contrôle, quarantaine…)
    }

    /// Ajoute des objets de décor contre les murs d'une pièce, sans chevaucher ce qui y est déjà ni gêner les portes.
    static void DressRoom(LevelDef L, PRoom r, bool lab, float h)
    {
        var theme = DecoTheme(r.id, lab);
        if (theme == null) return;
        var R = r.r; float y = r.y;
        if (!lab && r.id == 'T') CaveView(L, "Vue_Bunker_Atelier", new Vector3(R.xMin + 1f, y, R.yMin + 1f), new Vector3(R.xMax, y + 0.8f, R.yMax));
        if (lab && r.id == 'O') CaveView(L, "Vue_Labo_Bureaux", new Vector3(R.xMin + 1f, y, R.yMin + 1f), new Vector3(R.xMax, y + 0.8f, R.yMax));
        float inset = Wall * 0.5f + 0.02f;
        var room = Rect.MinMaxRect(R.xMin + inset, R.yMin + inset, R.xMax - inset, R.yMax - inset);

        // Ce qui occupe déjà la pièce (meubles, appareils) : on ignore les objets plats (tapis, papiers) et ceux du plafond
        var taken = new List<Bounds>();
        foreach (var rd in L.props.GetComponentsInChildren<Renderer>())
        {
            var b = rd.bounds;
            if (b.size.y < 0.05f || b.min.y > y + 1.9f || b.max.y < y + 0.02f) continue;
            if (b.max.x < R.xMin || b.min.x > R.xMax || b.max.z < R.yMin || b.min.z > R.yMax) continue;
            if (b.size.x * b.size.z > R.width * R.height * 0.6f) continue;      // dalle d'eau, volume de pièce…
            taken.Add(b);
        }

        bool Free(Bounds b)
        {
            if (b.min.x < room.xMin || b.max.x > room.xMax || b.min.z < room.yMin || b.max.z > room.yMax) return false;
            foreach (var d in r.doorPts)
            {
                float dx = Mathf.Max(b.min.x - d.x, 0f, d.x - b.max.x), dz = Mathf.Max(b.min.z - d.z, 0f, d.z - b.max.z);
                if (dx * dx + dz * dz < 1.3f * 1.3f) return false;
            }
            var s = b; s.Expand(new Vector3(0.1f, -0.04f, 0.1f));
            foreach (var t in taken)
                if (s.min.x < t.max.x && s.max.x > t.min.x && s.min.z < t.max.z && s.max.z > t.min.z && s.min.y < t.max.y && s.max.y > t.min.y) return false;
            return true;
        }

        var slots = Slots(r, 1.1f, 0.5f, 1.5f);
        for (int k = slots.Count - 1; k > 0; k--) { int j = _rng.Next(k + 1); (slots[k], slots[j]) = (slots[j], slots[k]); }
        int want = Mathf.Clamp(Mathf.RoundToInt(R.width * R.height / 6f), 3, 18);
        int placed = 0;
        var tries = new List<(Vector3 p, Vector3 n, Vector3 along)>(slots); tries.AddRange(slots);   // deux passes : un autre objet peut tenir là où le premier ne tenait pas
        foreach (var s in tries)
        {
            if (placed >= want) break;
            var d = theme[_rng.Next(theme.Length)];
            float yaw = d.yaw == 0 ? YawOf(s.n) : d.yaw == 1 ? YawOf(s.n) + 180f : Rand(0f, 360f);
            if (d.yaw == 0 || d.yaw == 1) yaw += Rand(-3f, 3f);
            var go = CaveProp(L, d.id, s.p + s.n * (d.fit.z * 0.5f + 0.05f) + s.along * Rand(-0.2f, 0.2f), yaw, d.fit, d.col);
            if (go == null) continue;
            if (!TryBounds(go, out var b)) { Object.DestroyImmediate(go); continue; }
            // Plaqué contre le mur : on recule l'objet jusqu'à 3 cm de la paroi
            float back = Vector3.Dot(b.center - s.p, s.n) - Mathf.Abs(b.extents.x * s.n.x) - Mathf.Abs(b.extents.z * s.n.z);
            var shift = s.n * (0.03f - back);
            go.transform.position += shift; b.center += shift;
            if (!Free(b)) { Object.DestroyImmediate(go); continue; }
            taken.Add(b);
            placed++;

            // Un carton ou une caisse posé dessus, parfois
            if ((d.id == "wooden_crate_01" || d.id == "cardboard_box_01") && _rng.NextDouble() < 0.4)
            {
                var top = new Vector3(b.center.x + Rand(-0.08f, 0.08f), b.max.y, b.center.z + Rand(-0.08f, 0.08f));
                var up = CaveProp(L, "cardboard_box_01", top, Rand(0f, 360f), new Vector3(0.45f, 0.35f, 0.45f), true);
                if (up != null && TryBounds(up, out var ub)) taken.Add(ub);
            }
        }

        // ── Îlots au centre des grandes pièces : table et chaises (pièces de travail) ou palette de caisses et fûts (stockage) ──
        if (R.width * R.height < 60f) return;
        string work = lab ? "OHADR" : "BCRNOG", store = lab ? "ZIFUS" : "SWTPYHMK";
        bool isWork = work.IndexOf(r.id) >= 0, isStore = store.IndexOf(r.id) >= 0;
        if (!isWork && !isStore) return;

        Bounds bb = default;
        bool Try(string id, Vector3 at, float yaw, Vector3 fit)
        {
            var go = CaveProp(L, id, at, yaw, fit, true);
            if (go == null) return false;
            if (!TryBounds(go, out bb) || !Free(bb)) { Object.DestroyImmediate(go); return false; }
            taken.Add(bb);
            return true;
        }
        foreach (var c in Grid(r, 5f, 5f, 3.2f))
        {
            if (_rng.NextDouble() < 0.35) continue;
            bool nearDoor = false;
            foreach (var d in r.doorPts) if (new Vector2(d.x - c.x, d.z - c.z).magnitude < 3f) { nearDoor = true; break; }
            if (nearDoor) continue;
            var at = c + new Vector3(Rand(-0.6f, 0.6f), 0f, Rand(-0.6f, 0.6f));
            float yaw = _rng.Next(4) * 90f + Rand(-6f, 6f);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            if (isWork)
            {
                if (!Try(_rng.NextDouble() < 0.5 ? "WoodenTable_01" : "WoodenTable_03", at, yaw, new Vector3(1.5f, 0.8f, 0.9f))) continue;
                string chair = lab ? "SchoolChair_01" : "WoodenChair_01";
                foreach (var side in new[] { -1f, 1f })
                    if (_rng.NextDouble() < 0.8)
                        Try(chair, at + rot * new Vector3(Rand(-0.3f, 0.3f), 0f, side * 0.85f), yaw + (side > 0 ? 180f : 0f) + Rand(-20f, 20f), new Vector3(0.5f, 0.9f, 0.5f));
            }
            else
            {
                int n = _rng.Next(2, 5);
                for (int k = 0; k < n; k++)
                {
                    var o = at + rot * new Vector3((k % 2) * 0.95f - 0.45f, 0f, (k / 2) * 0.95f - 0.45f);
                    double u = _rng.NextDouble();
                    if (u < 0.45) { if (Try("wooden_crate_01", o, yaw + Rand(-8f, 8f), new Vector3(0.85f, 0.75f, 0.85f)) && _rng.NextDouble() < 0.5)
                                        Try("cardboard_box_01", new Vector3(bb.center.x, bb.max.y + 0.01f, bb.center.z), Rand(0f, 360f), new Vector3(0.55f, 0.4f, 0.55f)); }
                    else if (u < 0.75) Try(_rng.NextDouble() < 0.5 ? "Barrel_01" : "barrel_03", o, Rand(0f, 360f), new Vector3(0.6f, 0.9f, 0.6f));
                    else Try("cardboard_box_01", o, Rand(0f, 360f), new Vector3(0.6f, 0.45f, 0.6f));
                }
            }
        }
    }
}
