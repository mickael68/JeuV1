// Easter egg du -10 : « la chambre sous la chambre ».
// Dans la chambre (intacte) de la réplique, une seule différence avec la vraie : une trappe au pied du lit.
// Elle mène à une copie de la même chambre, puis à une autre… chacune un peu plus petite, plus sombre,
// plus fausse. La trappe de la dernière ramène à la première. Sortir par la porte ramène dans la réplique.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    const int LoopRooms = 4;
    const float LoopDrop = 40f; // les copies sont empilées sous la caverne, hors de toute zone d'étage

    static void BuildRoomBelowRoom(LevelDef D, Transform rep, Vector3 roomCopy, Material flesh)
    {
        Physics.SyncTransforms();
        const QueryTriggerInteraction NoTrig = QueryTriggerInteraction.Ignore;
        if (!Physics.Raycast(roomCopy + Vector3.up * 1.2f, Vector3.down, out var hf, 3f, ~0, NoTrig))
        {
            Debug.LogWarning("[EchoesMap] -10 : sol de la chambre de la réplique introuvable, pas de chambre sous la chambre.");
            return;
        }
        float floorY = hf.point.y;

        // Dimensions de la pièce : rayons à hauteur d'homme levée (au-dessus des meubles), on garde le plus long
        float Reach(Vector3 dir, Vector3 side, float max)
        {
            float best = 0f;
            foreach (float s in new[] { -0.8f, 0f, 0.8f })
                foreach (float h in new[] { 2.1f, 2.6f })
                {
                    var o = new Vector3(roomCopy.x, floorY + h, roomCopy.z) + side * s;
                    best = Mathf.Max(best, Physics.Raycast(o, dir, out var hit, max, ~0, NoTrig) ? hit.distance : 0f);
                }
            return best > 0f ? best : 2f;
        }
        float xp = Reach(Vector3.right, Vector3.forward, 7f), xn = Reach(Vector3.left, Vector3.forward, 7f);
        float zp = Reach(Vector3.forward, Vector3.right, 8f), zn = Reach(Vector3.back, Vector3.right, 8f);
        float ceil = Physics.Raycast(new Vector3(roomCopy.x, floorY + 0.5f, roomCopy.z), Vector3.up, out var hc, 5f, ~0, NoTrig) ? hc.distance + 0.5f : 3.2f;
        var room = new Bounds();
        room.SetMinMax(new Vector3(roomCopy.x - xn, floorY, roomCopy.z - zn), new Vector3(roomCopy.x + xp, floorY + ceil, roomCopy.z + zp));
        var grab = room; grab.Expand(new Vector3(0.7f, 0.7f, 0.7f));     // murs, dalles, chambranle
        var center = new Vector3(room.center.x, floorY, room.center.z);

        // Contenu à recopier : tout ce qui touche la pièce (portes entières, le reste objet par objet)
        var doors = new List<Transform>();
        var singles = new List<Transform>();
        foreach (var t in rep.GetComponentsInChildren<Transform>(true))
        {
            if (t == rep || t.name.StartsWith("Chambres_Sous_Chambre")) continue;
            if (t.GetComponentInParent<Door>(true) is Door d)
            {
                if (d.transform == t && TryWorldBounds(t, out var db) && db.Intersects(grab)) doors.Add(t);
                continue;
            }
            var r = t.GetComponent<Renderer>();
            var c = t.GetComponent<Collider>();
            var l = t.GetComponent<Light>();
            if (l != null && room.Contains(t.position)) { singles.Add(t); continue; }
            if (r == null && (c == null || c.isTrigger)) continue;
            var b = r != null ? r.bounds : c.bounds;
            if (!b.Intersects(grab) || b.size.x > 60f || b.size.z > 60f) continue;
            singles.Add(t);
        }

        // Le lit (pour la trappe et pour la dernière copie)
        Bounds? bed = null;
        foreach (var t in singles)
        {
            var n = t.name.ToLowerInvariant();
            if (!(n.Contains("bed") || n.Contains("lit")) || n.Contains("lite") || n.Contains("light")) continue;
            var r = t.GetComponent<Renderer>();
            if (r == null || !room.Contains(r.bounds.center)) continue;
            if (bed == null) bed = r.bounds; else { var bb = bed.Value; bb.Encapsulate(r.bounds); bed = bb; }
        }

        // Place de la trappe : au pied ou à côté du lit, sur du sol libre ; sinon au milieu de la pièce
        var spots = new List<Vector3>();
        if (bed != null)
        {
            var b = bed.Value;
            bool longX = b.size.x > b.size.z;
            // pied du lit d'abord (côté le plus éloigné du mur), puis les deux côtés
            if (longX)
            {
                spots.Add(new Vector3(b.max.x + 0.55f, floorY, b.center.z)); spots.Add(new Vector3(b.min.x - 0.55f, floorY, b.center.z));
                spots.Add(new Vector3(b.center.x, floorY, b.max.z + 0.5f)); spots.Add(new Vector3(b.center.x, floorY, b.min.z - 0.5f));
            }
            else
            {
                spots.Add(new Vector3(b.center.x, floorY, b.max.z + 0.55f)); spots.Add(new Vector3(b.center.x, floorY, b.min.z - 0.55f));
                spots.Add(new Vector3(b.max.x + 0.5f, floorY, b.center.z)); spots.Add(new Vector3(b.min.x - 0.5f, floorY, b.center.z));
            }
        }
        spots.Add(center);
        for (int i = 0; i < 12; i++) spots.Add(new Vector3(Rand(room.min.x + 0.6f, room.max.x - 0.6f), floorY, Rand(room.min.z + 0.6f, room.max.z - 0.6f)));
        Vector3 trap = center;
        foreach (var s in spots)
        {
            if (s.x < room.min.x + 0.5f || s.x > room.max.x - 0.5f || s.z < room.min.z + 0.5f || s.z > room.max.z - 0.5f) continue;
            if (Physics.CheckBox(s + Vector3.up * 0.55f, new Vector3(0.5f, 0.45f, 0.42f), Quaternion.identity, ~0, NoTrig)) continue;
            trap = s; break;
        }

        // Repère de la chambre de la réplique (la vraie taille)
        var holder = Child(rep, "Chambres_Sous_Chambre");
        var anchors = new Transform[LoopRooms + 1];
        anchors[0] = Child(holder, "Ancre_Chambre_Replique");
        anchors[0].position = center;

        var black = Mat("Neant", new Color(0.005f, 0.005f, 0.005f), 0f);
        var wood = Mat("Trappe_Bois", new Color(0.22f, 0.15f, 0.1f), 0.2f);
        var metal = Mat("Trappe_Anneau", new Color(0.25f, 0.24f, 0.22f), 0.5f);
        int copiedTotal = 0;

        for (int k = 1; k <= LoopRooms; k++)
        {
            var shift = Vector3.down * (LoopDrop * k);
            var anchor = Child(holder, "Chambre_" + k);
            anchor.position = center + shift;
            anchors[k] = anchor;
            float wrong = (k - 1) / (float)(LoopRooms - 1);   // 0 pour la première copie, 1 pour la dernière

            foreach (var t in doors)
            {
                var go = Object.Instantiate(t.gameObject, anchor);
                go.name = t.name;
                go.transform.SetPositionAndRotation(t.position + shift, t.rotation);
                go.transform.localScale = t.lossyScale;
                var d = go.GetComponent<Door>(); if (d != null) { d.locked = false; d.requiredKeyId = ""; d.requiresPower = false; }
            }
            var furniture = new List<GameObject>();
            foreach (var t in singles)
            {
                var go = Object.Instantiate(t.gameObject, anchor);
                for (int i = go.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
                go.name = t.name;
                go.transform.SetPositionAndRotation(t.position + shift, t.rotation);
                go.transform.localScale = t.lossyScale;
                copiedTotal++;
                var r = go.GetComponent<Renderer>();
                if (r == null) continue;
                // Meuble : entièrement dans la pièce, sans toucher le sol ni le plafond de plus de 5 cm
                var b = t.GetComponent<Renderer>().bounds;
                bool inside = b.min.x > room.min.x + 0.05f && b.max.x < room.max.x - 0.05f && b.min.z > room.min.z + 0.05f && b.max.z < room.max.z - 0.05f
                    && b.min.y > floorY - 0.05f && b.max.y < room.max.y - 0.05f;
                if (inside) furniture.Add(go);
                else if (Rand(0f, 1f) < wrong * 0.55f) // murs, sol, plafond : la chair gagne
                {
                    var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = flesh; r.sharedMaterials = mats;
                }
            }

            // De plus en plus fausse : meubles qui disparaissent, penchent, deviennent de la chair (le lit reste)
            foreach (var go in furniture)
            {
                var n = go.name.ToLowerInvariant();
                bool isBed = (n.Contains("bed") || n.Contains("lit")) && !n.Contains("light") && !n.Contains("lite");
                if (go.GetComponent<Light>() != null) continue;
                if (!isBed && Rand(0f, 1f) < wrong * 0.6f) { Object.DestroyImmediate(go); continue; }
                if (!isBed && Rand(0f, 1f) < 0.15f + wrong * 0.5f && k > 1)
                {
                    go.transform.rotation = Quaternion.Euler(Rand(-15f, 15f) * wrong, Rand(-25f, 25f), Rand(-15f, 15f) * wrong) * go.transform.rotation;
                    go.transform.position += new Vector3(Rand(-0.3f, 0.3f), -Rand(0f, 0.15f) * wrong, Rand(-0.3f, 0.3f));
                }
                var r = go.GetComponent<Renderer>();
                if (r != null && Rand(0f, 1f) < wrong * 0.45f)
                {
                    var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = flesh; r.sharedMaterials = mats;
                }
            }

            // Lumières : de plus en plus faibles et rouges, la dernière vacille
            foreach (var l in anchor.GetComponentsInChildren<Light>(true))
            {
                l.intensity *= Mathf.Lerp(1f, 0.22f, wrong);
                l.color = Color.Lerp(new Color(1f, 0.88f, 0.7f), new Color(1f, 0.3f, 0.2f), wrong);
                if (k == LoopRooms && l.GetComponent<LightFlicker>() == null) l.gameObject.AddComponent<LightFlicker>().strength = 0.7f;
            }

            // Dernière copie : la chair a poussé dans la pièce
            if (k == LoopRooms)
            {
                var C = new LevelDef { number = -10, y = floorY + shift.y, h = ceil, root = anchor, props = anchor, markers = D.markers };
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3(Rand(room.min.x + 0.5f, room.max.x - 0.5f), floorY, Rand(room.min.z + 0.5f, room.max.z - 0.5f));
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(trap.x, trap.z)) < 1.2f) continue;
                    OrganicPod(C, p + shift, i == 0);
                }
            }

            // Néant autour de la pièce : on ne voit rien par la porte, ni par la fenêtre
            var v = grab; v.Expand(new Vector3(2.4f, 1.2f, 2.4f)); v.center += shift;
            const float th = 0.3f;
            Box(anchor, "Neant", new Vector3(v.min.x, v.min.y - th, v.min.z), new Vector3(v.max.x, v.min.y, v.max.z), black, _layerGround);
            Box(anchor, "Neant", new Vector3(v.min.x, v.max.y, v.min.z), new Vector3(v.max.x, v.max.y + th, v.max.z), black, _layerWalls);
            Box(anchor, "Neant", new Vector3(v.min.x - th, v.min.y, v.min.z), new Vector3(v.min.x, v.max.y, v.max.z), black, _layerWalls);
            Box(anchor, "Neant", new Vector3(v.max.x, v.min.y, v.min.z), new Vector3(v.max.x + th, v.max.y, v.max.z), black, _layerWalls);
            Box(anchor, "Neant", new Vector3(v.min.x, v.min.y, v.min.z - th), new Vector3(v.max.x, v.max.y, v.min.z), black, _layerWalls);
            Box(anchor, "Neant", new Vector3(v.min.x, v.min.y, v.max.z), new Vector3(v.max.x, v.max.y, v.max.z + th), black, _layerWalls);

            // Sorties : juste derrière chaque mur (on n'y arrive que par la porte) → couloir de la réplique
            var r0 = room; r0.center += shift;
            void Exit(Vector3 min, Vector3 max)
            {
                var go = new GameObject("Sortie_Chambre");
                go.transform.SetParent(anchor, false);
                go.transform.position = (min + max) * 0.5f;
                var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = max - min;
                var ex = go.AddComponent<LoopExit>(); ex.fromRoom = anchor; ex.toRoom = anchors[0];
            }
            float y0 = r0.min.y + 0.1f, y1 = r0.min.y + 2.4f;
            Exit(new Vector3(r0.min.x - 1.2f, y0, r0.min.z - 1.2f), new Vector3(r0.min.x - 0.5f, y1, r0.max.z + 1.2f));
            Exit(new Vector3(r0.max.x + 0.5f, y0, r0.min.z - 1.2f), new Vector3(r0.max.x + 1.2f, y1, r0.max.z + 1.2f));
            Exit(new Vector3(r0.min.x - 1.2f, y0, r0.min.z - 1.2f), new Vector3(r0.max.x + 1.2f, y1, r0.min.z - 0.5f));
            Exit(new Vector3(r0.min.x - 1.2f, y0, r0.max.z + 0.5f), new Vector3(r0.max.x + 1.2f, y1, r0.max.z + 1.2f));
        }

        // Sous-sol 0 : le plateau de tournage, au bout de la boucle (matériaux du sol et des murs de la vraie chambre)
        Material floorMat = hf.collider != null && hf.collider.TryGetComponent<Renderer>(out var fr) ? fr.sharedMaterial : null;
        Material wallMat = null;
        foreach (var dir in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            if (Physics.Raycast(new Vector3(room.center.x, floorY + 1.6f, room.center.z), dir, out var hw, 8f, ~0, NoTrig)
                && hw.collider.TryGetComponent<Renderer>(out var wr) && hw.collider.GetComponent<Door>() == null) { wallMat = wr.sharedMaterial; break; }
        var plateau = BuildPlateau(D, room, center, doors, singles, flesh, floorMat, wallMat);

        // Trappes : réplique → 1 → 2 → … → dernière → 1 (boucle) ; la dernière finit par lâcher (3e fois) : Sous-sol 0
        var messages = new[] { "", "", "", "Tu as déjà vu cette pièce.", "Ce n'est pas ta chambre." };
        for (int k = 0; k <= LoopRooms; k++)
        {
            int to = k == LoopRooms ? 1 : k + 1;
            var go = new GameObject("Trappe");
            go.transform.SetParent(k == 0 ? holder : anchors[k], false);
            go.transform.position = trap + (k == 0 ? Vector3.zero : Vector3.down * (LoopDrop * k));
            Cube(go.transform, "Trappe_Planche", go.transform.position + Vector3.up * 0.012f, new Vector3(0.9f, 0.024f, 0.7f), Quaternion.identity, wood, true, _layerFurniture);
            Cube(go.transform, "Trappe_Joint", go.transform.position + Vector3.up * 0.004f, new Vector3(0.96f, 0.01f, 0.76f), Quaternion.identity, black, false, _layerFurniture);
            Cylinder(go.transform, "Trappe_Anneau", go.transform.position + new Vector3(0f, 0.03f, 0.22f), 0.06f, 0.012f, Quaternion.identity, metal, false);
            var td = go.AddComponent<LoopTrapdoor>();
            td.fromRoom = anchors[k]; td.toRoom = anchors[to];
            td.arrivalMessage = k == LoopRooms ? "Encore." : messages[to];
            if (k == LoopRooms)
            {
                td.secretAfter = 3;
                td.secretRoomPos = plateau;
                td.secretRoomRot = Quaternion.identity;
                td.secretMessage = "La chute dure plus longtemps, cette fois.";
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        // Les copies rapetissent un peu à chaque fois (le joueur, lui, garde sa taille)
        for (int k = 1; k <= LoopRooms; k++) anchors[k].localScale = Vector3.one * Mathf.Lerp(1f, 0.84f, (k - 1) / (float)(LoopRooms - 1));

        Marker(D, "Easter_egg_Chambre_sous_la_chambre", trap, Color.yellow);
        CaveView(D, "Vue_Chambre_Sous_Chambre", anchors[2].position + new Vector3(0f, 0.2f, 0f), anchors[2].position + Vector3.forward * 2f + Vector3.up * 1.2f);
        Debug.Log($"[EchoesMap] -10 : chambre sous la chambre ({LoopRooms} copies, pièce {room.size.x:0.0}×{room.size.z:0.0} m, {copiedTotal} objets copiés, lit {(bed != null ? "trouvé" : "absent")}).");
    }
}
