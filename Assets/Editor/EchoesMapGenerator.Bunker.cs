// Niveau -8 : le gouffre (puits vertical depuis une salle des grottes du -7, échelles et paliers)
// au fond duquel commence le bunker ; le bunker et le laboratoire (sous-niveaux) sont dans EchoesMapGenerator.Bunker8.cs.

using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    // Gouffre : centre du puits, rayon du vide dans les grottes, rayon du conduit rocheux en dessous
    const float GouffreX = -62f, GouffreZ = -58f, GouffreR = 4.3f, GouffreTubeR = 3.7f;
    static readonly Rect GouffreOpenRect = Rect.MinMaxRect(GouffreX - 6f, GouffreZ - 6f, GouffreX + 6f, GouffreZ + 6f);
    const float GouffreTubeTop = -78f;          // le conduit commence dans le bas du puits des grottes (recouvrement)
    const float LadderR = 3.2f;                 // distance des échelles à l'axe du puits

    // Bunker : mur ouest (porte blindée) en x = -52, dans l'axe du tunnel (z = GouffreZ). Plans : EchoesMapGenerator.Bunker8.cs
    const float BkX0 = -52f;
    const string BadgeLabo = "badge_labo";

    static CctvSystem _labCctv;

    static readonly string[] LabNoteTexts =
    {
        // 0 : poste de garde
        "REGISTRE DU POSTE DE GARDE — Bunker 8\n\n02 h 10 : bruits dans la salle des cuves.\n02 h 40 : le sujet 7 ne répond plus.\n03 h 05 : ordre de sceller l'accès -9.\n03 h 06 : on entend toujours frapper.\n03 h 30 : la relève n'est pas descendue.",
        // 1 : analyses
        "RAPPORT D'ANALYSE — Projet ÉCHO\n\nLes prélèvements effectués sous la résidence réagissent à la présence humaine.\nPlus il y a d'occupants au-dessus, plus l'activité augmente.\n\nRecommandation : maintenir la résidence pleine. Toute l'année.",
        // 2 : archives
        "DOSSIER : RÉSIDENCE DU PARC\n\nConstruction financée par le programme.\nChaque studio est équipé.\nLes étudiants ne doivent jamais savoir.\n\nLes surveillants rendent compte chaque nuit. Ceux qui posent des questions sont réaffectés.",
        // 3 : salle de contrôle
        "JOURNAL DU SUPERVISEUR\n\nIls ne descendent pas par hasard. Le niveau les appelle.\n\nOn a scellé le -9 de notre côté. Je ne suis plus sûr que ce soit de notre côté qu'il fallait le faire.\n\nCelui qui atteindra le -9 ne remontera pas comme il est descendu.",
        // 4 : bord du gouffre
        "Équipe de relève, 3e rotation.\n\nLes échelles tiennent jusqu'au fond, mais le troisième palier a du jeu.\nNe pas regarder en bas trop longtemps : on a l'impression que le puits respire.\n\n— M.",
        // 5 : bureau du commandant
        "ORDRE DE MISSION — Bunker 8\n\nAssurer la sécurité du laboratoire voisin.\nNe pas interroger le personnel scientifique.\nEn cas d'incident au -9 : sceller, puis évacuer par le gouffre.\n\nNe jamais remonter par la résidence.",
        // 6 : salle radio
        "JOURNAL RADIO\n\n23 h 52 : la résidence signale un étudiant disparu au sous-sol. Consigne : ne rien faire.\n00 h 14 : la résidence signale des pas sous le niveau 0. Consigne : ne rien faire.\n00 h 31 : plus de réponse de la résidence.\n00 h 32 : quelqu'un respire dans le combiné.",
        // 7 : campement de l'expédition (-9)
        "EXPÉDITION 3 — jour 2\n\nLa paroi est chaude. Quand on pose la main dessus, on sent un pouls. Lent.\nIl accélère quand on parle.\n\nDupont dit que ça écoute. On a arrêté de parler.",
        // 8 : près du cœur (-9)
        "On croyait étudier quelque chose. C'est lui qui nous étudiait.\n\nLa résidence, les étudiants, les caméras… tout remonte jusqu'ici. Il a faim des gens au-dessus.\n\nNe le réveille pas.",
        // 9 : boyau des drains (-8,5), écrit par le sujet 7
        "Jour 63. Je crois.\n\nIci je suis le sujet 7. Avant j'avais un prénom : je l'écris chaque soir sur la paroi pour ne pas l'oublier.\nLa cuillère est usée jusqu'au manche. Sous le mur de la chambre, il y avait de l'eau. L'eau va forcément quelque part.\n\nCe qui est au -9 m'appelle la nuit. Je ne descendrai pas. Je remonte.",
        // 10 : station de pompage (-8,5)
        "REGISTRE — STATION DE RELEVAGE\n\nLes pompes tournent en continu : à l'arrêt, le secteur est du collecteur est noyé en six heures.\nLe laboratoire vidange ses cuves dans le collecteur sans prévenir. L'eau est tiède et sent le métal.\n\nNote du 14 : grattements derrière le mur est du collecteur. Des rats, sans doute. Gros, les rats.",
        // 11 : quarantaine du laboratoire, devant la brèche
        "RAPPORT D'INCIDENT — QUARANTAINE\n\n04 h 20 : chambre 3 vide. Porte verrouillée, scellés intacts.\nLe mur sud est percé de l'intérieur. Outil retrouvé : une cuillère.\nLe sujet 7 a creusé pendant des semaines sans que personne ne l'entende.\n\nConsigne du directeur : condamner l'accès au bunker. Personne ne sort. Personne n'entre.",
        // 12 : Sous-sol 0, sur la coiffeuse de la loge
        "THE ECHOES BELOW — SCÈNE 1, PRISE 47\n\nINT. CHAMBRE DE L'ÉTUDIANT — NUIT\n\nL'étudiant soulève la trappe. Il ne sait pas qu'on le regarde.\nIl descend. Il descend toujours. Chaque étage est un peu moins vrai que le précédent.\n\nAu crayon rouge, dans la marge : « Il commence à se souvenir des prises précédentes. Tout effacer avant la 48. »",
        // 13 : local de maintenance des drains (-8,5), écrit par un égoutier resté en bas
        "Le collecteur s'est effondré mardi, entre le regard et les pompes. On passe par la galerie de service, c'est plus long.\n\nLe labo nous a interdit de remonter par le bunker. « Quarantaine. » On dort ici en attendant la relève.\nLa relève ne vient pas.\n\nLe sas du labo s'ouvre seulement de leur côté. Si quelqu'un lit ça et qu'il est DANS le labo : la commande est juste derrière la porte ronde.",
    };

    static string NoteTitle(int k) => k == 12 ? "Page de scénario" : k == 9 ? "Lambeau de blouse" : k == 10 ? "Registre de maintenance" : k == 13 ? "Feuille de carnet" : k == 11 ? "Rapport d'incident"
        : (k == 4 || k == 7 || k == 8) ? "Message griffonné" : "Document du bunker";
    static string NoteDesc(int k) => k == 12 ? "Une page de script cornée, annotée au crayon rouge." : k == 9 ? "Un morceau de blouse d'hôpital, couvert d'une écriture serrée, au crayon."
        : k == 10 ? "Une fiche plastifiée, gondolée par l'humidité."
        : k == 13 ? "Une page de carnet à spirale, tachée de graisse."
        : k == 4 ? "Un papier coincé sous une pierre, au bord du puits."
        : (k == 7 || k == 8) ? "Une page arrachée à un carnet d'expédition, tiède au toucher."
        : "Une feuille dactylographiée, tamponnée « CONFIDENTIEL ».";

    /// Objets du -8 : badge du laboratoire et documents.
    static void EnsureBunkerItems()
    {
        var card = SavePrefab("Badge", root =>
        {
            Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.054f, 0.002f, 0.086f), Quaternion.identity, Mat("Badge_Plastique", new Color(0.9f, 0.92f, 0.95f), 0.5f));
            Part(root, PrimitiveType.Cube, new Vector3(0f, 0.0012f, 0.025f), new Vector3(0.05f, 0.0005f, 0.025f), Quaternion.identity, Mat("Badge_Bande", new Color(0.1f, 0.35f, 0.75f), 0.4f));
            Part(root, PrimitiveType.Cube, new Vector3(0.012f, 0.0012f, -0.015f), new Vector3(0.018f, 0.0005f, 0.022f), Quaternion.identity, Mat("Badge_Photo", new Color(0.35f, 0.3f, 0.28f), 0.2f));
        }, 0.001f);
        _items[BadgeLabo] = SaveItem(BadgeLabo, "Badge « Laboratoire — Niv. 2 »", "Un badge plastifié, la photo est effacée. Au dos : « Projet ÉCHO — accès laboratoire ».",
            ItemKind.Key, card, 0.12f, i => i.keyId = BadgeLabo);
        var cleModel = AssetDatabase.LoadAssetAtPath<GameObject>(ItemsFolder + "/Prefabs/Cle.prefab");
        _items[DirectionKey] = SaveItem(DirectionKey, "Clé « DIRECTION »", "Une clé plate, lourde, accrochée à une étiquette rouge : « Déverrouillage d'urgence — Direction uniquement ».",
            ItemKind.Key, cleModel, 0.13f, i => i.keyId = DirectionKey);
        var feuille = AssetDatabase.LoadAssetAtPath<GameObject>(ItemsFolder + "/Prefabs/Feuille.prefab");
        for (int k = 0; k < LabNoteTexts.Length; k++)
        {
            string text = LabNoteTexts[k];
            _items["note_labo_" + k] = SaveItem("note_labo_" + k, NoteTitle(k), NoteDesc(k), ItemKind.Note, feuille, 0.2f, i => i.noteText = text);
        }
    }

    // ───────────────────────── Niveau ─────────────────────────

    static void BuildBunker(LevelDef L)
    {
        if (_items != null && !_items.ContainsKey(BadgeLabo)) EnsureBunkerItems();
        var bunker = BunkerMap(L.y, L.h);
        float west = GouffreX - GouffreTubeR - 1f, east = bunker.X(bunker.NX);
        L.xMid = (west + east) * 0.5f; L.halfX = (east - west) * 0.5f;
        L.zMin = bunker.Z(bunker.NZ); L.zMax = bunker.Z(0);
        L.zoneH = -81.5f - L.y;   // la zone englobe le bas du gouffre (sous les grottes)

        BuildGouffre(L);
        BuildBunker8(L, bunker);
        L.patrol = null;
    }

    // ───────────────────────── Le gouffre ─────────────────────────

    static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
    static Vector3 ShaftPoint(float a, float r, float y) => new Vector3(GouffreX, y, GouffreZ) + Radial(a) * r;

    static void BuildGouffre(LevelDef L)
    {
        var root = Child(L.root, "Gouffre");
        root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        var metal = Mat("Grille_Metal", new Color(0.18f, 0.18f, 0.2f), 0.5f);
        var rust = Mat("Echelle_Rouille", new Color(0.32f, 0.24f, 0.18f), 0.35f);
        float bottom = L.y;

        // 1) Conduit rocheux sous les grottes (ouvert côté bunker en bas)
        float tunnelA = 0f, tunnelHalf = 0.42f, tunnelH = 3.1f;
        BuildShaftTube(root, GouffreTubeTop, bottom - 0.05f, tunnelA, tunnelHalf, bottom + tunnelH);
        var floor = Cylinder(root, "Fond_Gouffre", new Vector3(GouffreX, bottom - 0.15f, GouffreZ), GouffreTubeR + 0.8f, 0.3f, Quaternion.identity, Mat("Grotte_Sol", new Color(0.5f, 0.45f, 0.4f)), true);
        floor.layer = _layerGround;

        // 2) Hauteur du bord (sol de la salle des grottes autour du trou)
        Physics.SyncTransforms();
        float rim = -65.7f; int nRim = 0; float sum = 0f;
        for (int k = 0; k < 12; k++)
        {
            var p = ShaftPoint(k * Mathf.PI / 6f, GouffreR + 1.6f, -60f);
            if (Physics.Raycast(p, Vector3.down, out var h, 20f, 1 << _layerGround, QueryTriggerInteraction.Ignore)) { sum += h.point.y; nRim++; }
        }
        if (nRim > 0) rim = sum / nRim;
        bool holeOpen = !Physics.Raycast(new Vector3(GouffreX, rim + 1.5f, GouffreZ), Vector3.down, 15f, 1 << _layerGround, QueryTriggerInteraction.Ignore);
        Debug.Log($"[EchoesMap] Gouffre : bord à y = {rim:0.0} ({nRim}/12 mesures), trou {(holeOpen ? "ouvert" : "BOUCHÉ")}, fond à y = {bottom:0.0}.");

        // 3) Échelles et paliers : on descend en spirale, chaque échelle à côté de l'extrémité d'un palier
        const int N = 5;
        float step = (rim - bottom) / N;
        float a0 = Mathf.PI;                      // départ côté ouest (le tunnel du bunker est à l'est)
        const float turn = 0.95f;                 // rotation entre deux échelles (rad)
        float gapEnd = 0.55f / LadderR, gapStart = 0.45f / LadderR;
        var respawn = new GameObject("Reprise_Gouffre").transform;
        respawn.SetParent(root, false);

        // Palier du haut : passerelle depuis la roche jusqu'à l'échelle 0
        {
            float aEnd = a0 - gapEnd, aStart = aEnd - 0.75f;
            Walkway(root, aStart, aEnd, rim, GouffreR + 1.6f - (LadderR - 0.55f), GouffreR + 1.6f, metal, true);
            var at = ShaftPoint((aStart + aEnd) * 0.5f, GouffreR + 1.2f, rim);
            respawn.SetPositionAndRotation(at + Vector3.up * 0.1f, Quaternion.LookRotation(-Radial((aStart + aEnd) * 0.5f), Vector3.up));
            // Garde-corps de chantier et panneau au bord
            CaveProp(L, "concrete_road_barrier", ShaftPoint(a0 + 0.9f, GouffreR + 1.2f, rim), (-(a0 + 0.9f)) * Mathf.Rad2Deg, new Vector3(2.2f, 0.9f, 0.8f), true);
            CaveProp(L, "concrete_road_barrier", ShaftPoint(a0 - 1.9f, GouffreR + 1.2f, rim), (-(a0 - 1.9f)) * Mathf.Rad2Deg, new Vector3(2.2f, 0.9f, 0.8f), true);
            var post = ShaftPoint(aStart - 0.25f, GouffreR + 1.5f, rim);
            Cylinder(root, "Poteau_Panneau", post + Vector3.up * 0.9f, 0.035f, 1.8f, Quaternion.identity, rust, false);
            Plaque(L, "DANGER — PUITS", post + Vector3.up * 1.6f - Radial(aStart - 0.25f) * 0.05f, -Radial(aStart - 0.25f));
            CaveProp(L, "industrial_wall_lamp", post + Vector3.up * 1.95f, (-(aStart - 0.25f)) * Mathf.Rad2Deg + 90f, new Vector3(0.3f, 0.3f, 0.3f)); // lampe de chantier morte
            PlaceItem(L, "note_labo_4", ShaftPoint(aStart - 0.6f, GouffreR + 2.2f, rim + 0.05f), Rand(0f, 360f));
            CaveView(L, "Vue_Gouffre_Haut", ShaftPoint(a0 + Mathf.PI, GouffreR + 0.8f, rim), new Vector3(GouffreX, rim - 8f, GouffreZ));
            Marker(L, "Gouffre (vers -8)", ShaftPoint(a0 - 0.5f, GouffreR + 2f, rim), Color.magenta);
        }

        for (int k = 0; k < N; k++)
        {
            float a = a0 + k * turn;
            float top = rim - k * step, low = rim - (k + 1) * step;
            bool broken = k == 2;
            BuildLadder(root, a, top, low, rust, metal, broken);
            if (k < N - 1) // palier où arrive cette échelle ; la suivante part de son autre extrémité
                Walkway(root, a - gapStart, a + turn - gapEnd, low, 1.3f, LadderR + 0.75f, metal, false);
        }
        // Fond : lueur rouge du tunnel, débris d'un palier tombé, échelle tordue
        var glow = PointLight(L, ShaftPoint(tunnelA, GouffreTubeR + 2.5f, bottom + 2.4f), 11f, root);
        glow.color = new Color(1f, 0.15f, 0.08f); glow.intensity = 0.8f;
        Cube(root, "Palier_Tombe", ShaftPoint(a0 + 2.6f, 1.4f, bottom + 0.12f), new Vector3(1.4f, 0.06f, 2.4f), Quaternion.Euler(8f, 37f, 14f), metal, true, _layerFurniture);
        Cube(root, "Echelle_Tordue", ShaftPoint(a0 + 3.4f, 2.3f, bottom + 1.1f), new Vector3(0.5f, 2.6f, 0.05f), Quaternion.Euler(62f, 120f, 0f), rust, false, -1);
        for (int k = 0; k < 6; k++)
            CaveProp(L, k % 2 == 0 ? "rock_09" : "stone_01", ShaftPoint(Rand(0f, 6.28f), Rand(0.5f, GouffreTubeR - 0.6f), bottom), Rand(0f, 360f), Vector3.one * Rand(0.3f, 0.7f));
        CaveView(L, "Vue_Gouffre_Milieu", ShaftPoint(a0 + 2f * turn, 1.2f, rim - 2.5f * step), new Vector3(GouffreX, bottom, GouffreZ));
        CaveView(L, "Vue_Gouffre_Bas", ShaftPoint(tunnelA + 0.3f, 1.5f, bottom), new Vector3(GouffreX, rim, GouffreZ));

        // Chute : arrivée trop rapide au fond → on se réveille au bord
        var trap = new GameObject("Chute_Gouffre");
        trap.transform.SetParent(root, false);
        trap.transform.position = new Vector3(GouffreX, bottom + 1f, GouffreZ);
        var tb = trap.AddComponent<BoxCollider>(); tb.isTrigger = true; tb.size = new Vector3(GouffreTubeR * 2f, 2f, GouffreTubeR * 2f);
        var ft = trap.AddComponent<FallTrap>();
        ft.respawn = respawn; ft.minFallSpeed = 11f;
        ft.message = "Tu as lâché prise… Tu reprends connaissance au bord du gouffre, le cœur battant.";
        trap.layer = 2; // Ignore Raycast
        NonStatic(trap);
    }

    /// Conduit rocheux (normales vers l'intérieur), légèrement irrégulier, évasé en haut pour se raccorder aux grottes.
    static void BuildShaftTube(Transform root, float yTop, float yBot, float openA, float openHalf, float openTop)
    {
        const int S = 56; float dy = 0.6f;
        int R = Mathf.CeilToInt((yTop - yBot) / dy) + 1;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int j = 0; j < R; j++)
        {
            float y = Mathf.Lerp(yTop, yBot, j / (float)(R - 1));
            float flare = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yTop - 2.5f, yTop, y)); // 0 en bas → 1 au sommet
            for (int s = 0; s < S; s++)
            {
                float a = s * Mathf.PI * 2f / S;
                float n = Mathf.PerlinNoise(Mathf.Cos(a) * 1.7f + 11f, y * 0.35f + Mathf.Sin(a) * 1.7f) - 0.5f;
                float r = GouffreTubeR + n * 0.45f + flare * 1.3f;
                v.Add(new Vector3(GouffreX + Mathf.Cos(a) * r, y, GouffreZ + Mathf.Sin(a) * r));
            }
        }
        for (int j = 0; j < R - 1; j++)
            for (int s = 0; s < S; s++)
            {
                int s2 = (s + 1) % S;
                float am = (s + 0.5f) * Mathf.PI * 2f / S;
                float yLow = Mathf.Lerp(yTop, yBot, (j + 1) / (float)(R - 1));
                float da = Mathf.Abs(Mathf.DeltaAngle(am * Mathf.Rad2Deg, openA * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                if (da < openHalf && yLow < openTop) continue; // ouverture vers le tunnel du bunker
                int a0 = j * S + s, a1 = j * S + s2, b0 = (j + 1) * S + s, b1 = (j + 1) * S + s2;
                t.Add(a0); t.Add(b0); t.Add(a1); t.Add(a1); t.Add(b0); t.Add(b1);
            }
        // Faces vers l'axe du puits
        for (int i = 0; i < t.Count; i += 3)
        {
            var p0 = v[t[i]]; var nrm = Vector3.Cross(v[t[i + 1]] - p0, v[t[i + 2]] - p0);
            var toAxis = new Vector3(GouffreX - p0.x, 0f, GouffreZ - p0.z);
            if (Vector3.Dot(nrm, toAxis) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
        }
        var mesh = new Mesh { name = "Gouffre_Conduit", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.AddObjectToAsset(mesh, _boxContainer);
        var go = new GameObject("Gouffre_Conduit");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = CaveRockMaterial();
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.layer = _layerWalls;
    }

    /// Palier en caillebotis le long de la paroi, de l'angle a0 à a1 (garde-corps côté vide).
    static void Walkway(Transform root, float a0, float a1, float y, float depth, float outerR, Material metal, bool top)
    {
        float am = (a0 + a1) * 0.5f;
        float rc = outerR - depth * 0.5f;
        var p0 = ShaftPoint(a0, rc, y); var p1 = ShaftPoint(a1, rc, y);
        var along = p1 - p0; float len = along.magnitude + 0.25f;
        var rot = Quaternion.LookRotation(along.normalized, Vector3.up);
        var c = (p0 + p1) * 0.5f;
        Cube(root, top ? "Passerelle_Haut" : "Palier", c + Vector3.down * 0.04f, new Vector3(depth, 0.08f, len), rot, metal, true, _layerGround);
        // Poutres d'ancrage dans la roche
        foreach (var f in new[] { -0.35f, 0.35f })
        {
            var at = c + along.normalized * (f * len);
            var outward = Radial(Mathf.Atan2(at.z - GouffreZ, at.x - GouffreX));
            Cube(root, "Poutre_Ancrage", at + outward * 0.6f + Vector3.down * 0.18f, new Vector3(0.1f, 0.16f, depth + 1.2f), Quaternion.LookRotation(outward, Vector3.up), metal, false, -1);
        }
        // Garde-corps côté vide : poteaux + main courante
        var inner = Radial(am) * -1f;
        var railC = c + inner * (depth * 0.5f - 0.05f);
        for (int k = 0; k <= 2; k++)
            Cylinder(root, "Garde_Corps_Poteau", railC + along.normalized * ((k / 2f - 0.5f) * (len - 0.2f)) + Vector3.up * 0.5f, 0.025f, 1f, Quaternion.identity, metal, false);
        Cube(root, "Garde_Corps", railC + Vector3.up * 1.0f, new Vector3(0.05f, 0.05f, len - 0.15f), rot, metal, true, _layerWalls);
        Cube(root, "Garde_Corps_Bas", railC + Vector3.up * 0.5f, new Vector3(0.04f, 0.04f, len - 0.15f), rot, metal, false, -1);
    }

    /// Échelle fixée à la paroi à l'angle a, de top à low ; zone d'escalade devant ; équerres dans la roche.
    static void BuildLadder(Transform root, float a, float top, float low, Material rust, Material metal, bool loose)
    {
        var outward = Radial(a);
        var side = Vector3.Cross(Vector3.up, outward);
        var rot = Quaternion.LookRotation(outward, Vector3.up);
        var basePt = ShaftPoint(a, LadderR, 0f);
        float yTop = top + 1.05f, h = yTop - low;
        var lad = new GameObject("Echelle").transform;
        lad.SetParent(root, false);
        foreach (var s in new[] { -0.24f, 0.24f })
            Cylinder(lad, "Montant", new Vector3(basePt.x, (yTop + low) * 0.5f, basePt.z) + side * s, 0.025f, h, Quaternion.identity, rust, false);
        for (float y = low + 0.3f; y < top + 0.1f; y += 0.3f)
        {
            if (loose && y > low + h * 0.45f && y < low + h * 0.45f + 0.65f) continue; // deux barreaux arrachés
            Cylinder(lad, "Barreau", new Vector3(basePt.x, y, basePt.z), 0.018f, 0.48f, Quaternion.FromToRotation(Vector3.up, side), rust, false);
        }
        for (float y = low + 0.8f; y < top; y += 2.2f) // équerres
            foreach (var s in new[] { -0.24f, 0.24f })
                Cube(lad, "Equerre", new Vector3(basePt.x, y, basePt.z) + side * s + outward * 0.45f, new Vector3(0.04f, 0.04f, 0.9f), rot, metal, false, -1);
        // Zone d'escalade (devant les barreaux)
        var zone = new GameObject("Echelle_Zone");
        zone.transform.SetParent(lad, false);
        zone.transform.SetPositionAndRotation(new Vector3(basePt.x, (yTop + low) * 0.5f + 0.3f, basePt.z) - outward * 0.3f, rot);
        var bc = zone.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(0.9f, h + 0.6f, 0.7f);
        var ladder = zone.AddComponent<Ladder>();
        ladder.toWall = outward;
        zone.layer = 2; // Ignore Raycast : ne gêne pas la visée
        NonStatic(zone);
    }

    /// Verrerie de labo : flacons et éprouvettes (verre + liquide coloré).
    static void Glassware(LevelDef L, Vector3 top, int n)
    {
        var glass = GlassMat();
        Color[] cols = { new Color(0.3f, 0.9f, 0.45f), new Color(0.9f, 0.6f, 0.15f), new Color(0.4f, 0.55f, 0.95f) };
        for (int k = 0; k < n; k++)
        {
            var p = top + new Vector3(Rand(-0.3f, 0.3f), 0f, Rand(-1.0f, 1.0f));
            float h = Rand(0.12f, 0.28f), r = Rand(0.03f, 0.06f);
            Cylinder(L.props, "Flacon", p + Vector3.up * (h * 0.5f), r, h, Quaternion.identity, glass, false);
            Cylinder(L.props, "Flacon_Liquide", p + Vector3.up * (h * 0.3f), r * 0.85f, h * 0.55f, Quaternion.identity, GlowMat("Liquide_" + (k % 3), cols[k % 3], 0.6f), false);
        }
    }
}
