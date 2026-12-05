// Chambre du joueur (3e étage, dernière chambre côté sud, fenêtre face au lac) : la chambre d'un étudiant
// qui vient d'emménager. Tapis, rideaux, cadres, horloge, lampe de bureau allumée, ordinateur portable,
// réveil, cartons pas encore déballés, valise sur l'armoire, plante.
// Les meubles de base (lit, chevet, bureau, armoire, kitchenette, salle de bains) viennent de FurnishStudio.

using System;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    /// Remet un modèle à une hauteur exacte (mesurée sur ses maillages), reposé au sol en floor.
    /// La mise à l'échelle « tient dans la boîte » rend trop petits les modèles larges ou aux bounds trompeuses.
    static GameObject SetHeight(GameObject go, float height, Vector3 floor)
    {
        if (go == null || !TryBounds(go, out var b) || b.size.y < 1e-4f) return go;
        go.transform.localScale *= height / b.size.y;
        Ground(go, floor);
        return go;
    }

    /// P(u, d, up) : u le long du mur du fond (depuis le mur de gauche), d du fond vers le couloir.
    static void DecoratePlayerRoom(LevelDef L, Rect r, Func<float, float, float, Vector3> P, float sideL, float sx, float back, float s,
                                   GameObject bed, GameObject nightstand, GameObject desk, GameObject closet)
    {
        float y = L.y;
        float face = s > 0f ? 0f : 180f;          // tourné vers le couloir
        float intoRoomX = sx > 0f ? 90f : -90f;   // dos au mur de gauche
        float towardLeft = -intoRoomX;            // vers le mur de gauche (là où est la chaise du bureau)

        // Tapis à carreaux au centre de la pièce (passe un peu sous le lit)
        var rug = Mat("Tapis_Chambre", new Color(0.55f, 0.16f, 0.14f), 0.05f);
        Cube(L.props, "Tapis", P(2.15f, 2.55f, 0.006f), new Vector3(1.6f, 0.012f, 2.0f), Quaternion.identity, rug, false, -1);

        // Rideaux ouverts de part et d'autre de la fenêtre (u 1,3 → 2,7), plis en lames décalées, et leur tringle
        var cloth = Mat("Rideau", new Color(0.86f, 0.78f, 0.62f), 0.15f);
        var rodMat = Mat("Tringle", new Color(0.12f, 0.11f, 0.1f), 0.6f);
        rodMat.SetFloat("_Metallic", 0.8f);
        float rodY = y + WinTop + 0.15f, hemY = y + WinSill - 0.12f;
        Vector3 rodA = P(0.95f, -0.1f, 0f), rodB = P(3.05f, -0.1f, 0f);
        float zRod = back + s * (Wall / 2 + 0.07f); // r est mesuré au milieu des murs : face intérieure à Wall/2
        Cylinder(L.props, "Tringle", new Vector3((rodA.x + rodB.x) * 0.5f, rodY, zRod), 0.012f, Mathf.Abs(rodB.x - rodA.x), Quaternion.Euler(0, 0, 90), rodMat, false);
        foreach (float u in new[] { 0.95f, 3.05f })
            Sphere(L.props, "Embout_Tringle", new Vector3(P(u, 0f, 0f).x, rodY, zRod), Vector3.one * 0.035f, rodMat);
        void Curtain(float u0, float u1)
        {
            const int folds = 7;
            float w = (u1 - u0) / folds, h = rodY - 0.03f - hemY;
            for (int i = 0; i < folds; i++)
            {
                var c = P(u0 + w * (i + 0.5f), 0f, 0f);
                float z = back + s * (Wall / 2 + 0.045f + (i % 2 == 0 ? 0f : 0.018f));
                Cube(L.props, "Rideau", new Vector3(c.x, hemY + h * 0.5f, z), new Vector3(w * 1.25f, h, 0.012f),
                     Quaternion.Euler(0f, (i % 2 == 0 ? 18f : -18f), 0f), cloth, false, -1);
            }
        }
        Curtain(0.95f, 1.42f);
        Curtain(2.58f, 3.05f);

        // Deux cadres au-dessus du lit, sur le mur de gauche
        var wallL = new Vector3(sideL + sx * (Wall / 2 + 0.03f), 0f, 0f);
        CaveProp(L, "fancy_picture_frame_01", new Vector3(wallL.x, y + 1.35f, P(0f, 0.75f, 0f).z), intoRoomX, F(0.42f, 0.52f, 0.05f, intoRoomX));
        CaveProp(L, "fancy_picture_frame_02", new Vector3(wallL.x, y + 1.45f, P(0f, 1.5f, 0f).z), intoRoomX, F(0.55f, 0.42f, 0.05f, intoRoomX));

        // Horloge murale sur le mur du fond, à droite de la fenêtre, au-dessus du bureau
        CaveProp(L, "wall_clock", P(3.45f, 0.05f, 1.95f), face, new Vector3(0.3f, 0.3f, 0.08f));

        // Plante dans le coin, entre la fenêtre et le bureau
        SetHeight(CaveProp(L, "potted_plant_02", P(3.62f, 0.12f, 0f), 0f, new Vector3(0.42f, 0.95f, 0.42f)), 1.05f, P(3.62f, 0.12f, 0f));

        // Sur le chevet : un réveil
        var nsTop = TopOf(nightstand, P(1.95f, 0.32f, 0.7f));
        CaveProp(L, "alarm_clock_01", nsTop + new Vector3(sx * 0.08f, 0f, 0f), face + 15f, new Vector3(0.12f, 0.13f, 0.12f));

        // Sur le bureau : lampe articulée (allumée) contre le mur, ordinateur portable tourné vers la chaise
        var deskTop = TopOf(desk, P(3.55f, 1.2f, 0.78f));
        var lamp = CaveProp(L, "desk_lamp_arm_01", new Vector3(deskTop.x + sx * 0.12f, deskTop.y, P(0f, 0.7f, 0f).z), towardLeft + 30f, F(0.3f, 0.5f, 0.3f, towardLeft));
        if (lamp != null && TryBounds(lamp, out var lb))
        {
            var lightGo = new GameObject("Lampe_Bureau_Lumiere");
            lightGo.transform.SetParent(L.props, false);
            lightGo.transform.position = new Vector3(lb.center.x - sx * 0.05f, lb.max.y - 0.12f, lb.center.z + s * 0.1f);
            var li = lightGo.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = new Color(1f, 0.78f, 0.5f);
            li.range = 2.6f;
            li.intensity = 1.6f;
            li.shadows = LightShadows.None;
        }
        CaveProp(L, "classic_laptop", new Vector3(deskTop.x - sx * 0.05f, deskTop.y, P(0f, 1.58f, 0f).z), towardLeft, F(0.36f, 0.28f, 0.3f, towardLeft));

        // Cartons du déménagement au pied du lit, pas encore tous déballés
        var box = CaveProp(L, "cardboard_box_01", P(0.45f, 2.6f, 0f), face + 8f, new Vector3(0.55f, 0.42f, 0.5f), true);
        CaveProp(L, "cardboard_box_01", TopOf(box, P(0.45f, 2.6f, 0.42f)), face - 14f, new Vector3(0.4f, 0.3f, 0.38f));

        // Valise rangée sur l'armoire
        if (closet != null)
            CaveProp(L, "vintage_suitcase", TopOf(closet, P(3.65f, 2.75f, 2.1f)), face + 90f, F(0.6f, 0.22f, 0.42f, face + 90f));
    }
}
