// Habillage de la cabine d'ascenseur de la résidence : sol en pierre, tapis, plinthes inox, lambris bois,
// tableau d'affichage avec les avis des résidents, certificat de contrôle (périmé), plaque de charge,
// interphone, caméra-dôme et grille de ventilation. Le bouton du niveau 0 est entouré de bandes de danger.

using UnityEngine;

public static partial class EchoesMapGenerator
{
    /// Papier (ou plaque) mural avec quelques lignes de texte, face à "outward".
    static void WallPaper(Transform p, string name, Vector3 center, Vector3 outward, float w, float h, Material paper, float charSize, Color ink, string text, float tilt = 0f)
    {
        var rot = Quaternion.AngleAxis(tilt, outward) * Quaternion.LookRotation(-outward, Vector3.up);
        Cube(p, name, center, new Vector3(w, h, 0.003f), rot, paper, false, -1);
        var tm = LedText(p, name + "_Texte", center + outward * 0.002f, outward, charSize, ink, text);
        tm.transform.rotation = Quaternion.AngleAxis(tilt, outward) * tm.transform.rotation;
    }

    static void DecorateCab(Transform cab, Vector3 c)
    {
        var steel = ElevatorSteel();
        var kick = Mat("Ascenseur_Plinthe", new Color(0.16f, 0.16f, 0.17f), 0.55f);
        kick.SetFloat("_Metallic", 0.8f);
        var wood = Mat("Ascenseur_Bois", new Color(0.36f, 0.22f, 0.13f), 0.45f);
        var stone = Mat("Ascenseur_Sol", new Color(0.13f, 0.13f, 0.14f), 0.55f);
        var rubber = Mat("Ascenseur_Tapis", new Color(0.07f, 0.065f, 0.06f), 0.05f);
        var cork = Mat("Liege", new Color(0.55f, 0.4f, 0.25f), 0.1f);
        var paper = Mat("Papier_Avis", new Color(0.9f, 0.88f, 0.82f), 0.05f);
        var paperY = Mat("Papier_Jaune", new Color(0.92f, 0.85f, 0.45f), 0.05f);
        var paperB = Mat("Papier_Bleu", new Color(0.62f, 0.75f, 0.86f), 0.05f);
        var black = Mat("Ecran_Noir", new Color(0.02f, 0.02f, 0.02f), 0.9f);
        var pin = Mat("Punaise_Rouge", new Color(0.75f, 0.08f, 0.06f), 0.5f);
        var ink = new Color(0.08f, 0.08f, 0.1f);
        const float face = 1.72f; // faces intérieures des parois

        // Sol : pierre sombre + tapis devant la porte
        Cube(cab, "Sol_Pierre", c + new Vector3(0f, 0.003f, 0f), new Vector3(3.44f, 0.006f, 3.44f), Quaternion.identity, stone, false, -1);
        Cube(cab, "Tapis", c + new Vector3(0f, 0.012f, 1.2f), new Vector3(1.4f, 0.012f, 0.75f), Quaternion.identity, rubber, false, -1);

        // Soubassement : plinthe (la plus saillante), lambris de noyer, baguette inox. Les côtés courent d'un bout
        // à l'autre de la cabine ; le fond s'arrête exactement contre eux, pour que les angles se rejoignent.
        void Band(string n, float y0, float y1, float t, Material m)
        {
            float h = y1 - y0, y = (y0 + y1) * 0.5f, inner = face * 2f;
            Cube(cab, n, c + new Vector3(-face + t * 0.5f, y, 0f), new Vector3(t, h, inner), Quaternion.identity, m, false, -1);
            Cube(cab, n, c + new Vector3(face - t * 0.5f, y, 0f), new Vector3(t, h, inner), Quaternion.identity, m, false, -1);
            Cube(cab, n, c + new Vector3(0f, y, -face + t * 0.5f), new Vector3(inner - 2f * t, h, t), Quaternion.identity, m, false, -1);
        }
        Band("Plinthe", 0f, 0.1f, 0.022f, kick);
        Band("Lambris", 0.1f, 0.9f, 0.016f, wood);
        Band("Baguette", 0.9f, 0.92f, 0.022f, steel);
        // Main courante aussi sur la paroi ouest
        Cube(cab, "Main_Courante", c + new Vector3(-face + 0.06f, 0.95f, -0.2f), new Vector3(0.04f, 0.04f, 2.6f), Quaternion.identity, steel, false, -1);

        // Paroi ouest : tableau d'affichage en liège, avis des résidents
        var west = Vector3.right; // face intérieure ouest, tournée vers +x
        float wx = c.x - face;
        Cube(cab, "Tableau_Cadre", new Vector3(wx + 0.008f, c.y + 1.55f, c.z - 0.2f), new Vector3(0.016f, 0.84f, 1.44f), Quaternion.identity, steel, false, -1);
        Cube(cab, "Tableau_Liege", new Vector3(wx + 0.018f, c.y + 1.55f, c.z - 0.2f), new Vector3(0.008f, 0.78f, 1.38f), Quaternion.identity, cork, false, -1);
        float bx = wx + 0.024f;
        void Note(string n, float z, float y, float w, float h, Material m, float cs, string t, float tilt)
        {
            WallPaper(cab, n, new Vector3(bx, c.y + y, c.z + z), west, w, h, m, cs, ink, t, tilt);
            Cylinder(cab, "Punaise", new Vector3(bx + 0.006f, c.y + y + h * 0.5f - 0.02f, c.z + z), 0.008f, 0.008f, Quaternion.FromToRotation(Vector3.up, west), pin, false);
        }
        Note("Avis_Coupures", -0.62f, 1.6f, 0.3f, 0.4f, paper, 0.0026f,
            "AVIS AUX RÉSIDENTS\n\nDes coupures de courant\nsont possibles cette\nsemaine (travaux au\nsous-sol).\n\nMerci de votre\ncompréhension.\n\n— Le gardien", -2f);
        Note("Avis_Chat", -0.18f, 1.52f, 0.24f, 0.32f, paperY, 0.0028f,
            "AVEZ-VOUS VU\nCE CHAT ?\n\nRépond au nom\nde Pistache.\n\nAppt 2B", 4f);
        Note("Avis_Reunion", 0.25f, 1.7f, 0.28f, 0.2f, paperB, 0.0024f,
            "RÉUNION DES\nCOPROPRIÉTAIRES\n\nJeudi, 19 h\nSalle commune", -1f);
        Note("Avis_Bruits", 0.2f, 1.33f, 0.26f, 0.16f, paper, 0.0022f,
            "Merci de ne plus taper\ndans les canalisations\nla nuit. Ce n'est pas drôle.", 3f);

        // Paroi ouest, près de la porte : certificat de contrôle dans un cadre (dernière visite il y a longtemps)
        Cube(cab, "Certificat_Cadre", new Vector3(wx + 0.006f, c.y + 1.62f, c.z + 1.15f), new Vector3(0.012f, 0.27f, 0.34f), Quaternion.identity, steel, false, -1);
        WallPaper(cab, "Certificat_Controle", new Vector3(wx + 0.014f, c.y + 1.62f, c.z + 1.15f), west, 0.3f, 0.23f, paper, 0.0021f, ink,
            "CERTIFICAT DE CONTRÔLE\nAppareil n° 3-0\n\nDernière visite : 14/11/1998\nProchaine visite : 14/11/1999\n\nCharge nominale : 630 kg");

        // Paroi est : plaque de charge gravée, interphone près du panneau
        var east = Vector3.left;
        float ex = c.x + face;
        WallPaper(cab, "Plaque_Charge", new Vector3(ex - 0.006f, c.y + 2.05f, c.z - 0.6f), east, 0.46f, 0.1f, steel, 0.0042f, ink, "8 PERSONNES — 630 kg");
        var ic = new Vector3(ex - 0.006f, c.y + 1.35f, c.z + 0.55f);
        Cylinder(cab, "Interphone_Bague", ic, 0.065f, 0.012f, Quaternion.FromToRotation(Vector3.up, east), steel, false);
        Cylinder(cab, "Interphone_Grille", ic + east * 0.004f, 0.05f, 0.012f, Quaternion.FromToRotation(Vector3.up, east), black, false);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Cylinder(cab, "Interphone_Trou", ic + east * 0.009f + new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * 0.025f, 0.005f, 0.004f, Quaternion.FromToRotation(Vector3.up, east), steel, false);
        }
        LedText(cab, "Interphone_Etiquette", ic + Vector3.down * 0.09f + east * 0.004f, east, 0.0028f, ink, "INTERPHONE");

        // Plafond : caméra-dôme dans un coin, grille de ventilation près de la porte
        // Caméra de surveillance (modèle Poly Haven) dans le coin du fond, tournée vers la porte ; sinon un dôme
        var camModel = InstantiateAt(_levels[1], PolyHavenModels.FbxPath("security_camera_01"), c + new Vector3(-1.5f, 2.22f, -1.5f), 45f, new Vector3(0.3f, 0.26f, 0.3f));
        if (camModel != null)
        {
            camModel.name = "Camera_Surveillance";
            camModel.transform.SetParent(cab, true);
            foreach (var col in camModel.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
        }
        else
        {
            var dome = Mat("Camera_Dome", new Color(0.03f, 0.03f, 0.04f), 0.95f);
            var dc = c + new Vector3(-1.45f, 2.5f, -1.45f);
            Cylinder(cab, "Camera_Dome_Socle", dc, 0.11f, 0.02f, Quaternion.identity, steel, false);
            Sphere(cab, "Camera_Dome", dc - Vector3.up * 0.01f, new Vector3(0.16f, 0.12f, 0.16f), dome);
        }
        var vc = c + new Vector3(0f, 2.495f, 1.3f);
        Cube(cab, "Ventilation", vc, new Vector3(0.5f, 0.008f, 0.22f), Quaternion.identity, black, false, -1);
        for (int i = 0; i < 6; i++)
            Cube(cab, "Ventilation_Lame", vc + new Vector3(-0.21f + i * 0.084f, -0.008f, 0f), new Vector3(0.02f, 0.008f, 0.22f), Quaternion.identity, steel, false, -1);
    }

    /// Bouton du niveau 0 : cadre de bandes jaunes et noires, chiffre en rouge, mention « accès restreint ».
    static void RestrictedButtonDecor(Transform cab, Vector3 bp, Vector3 outward, Vector3 u)
    {
        var yellow = Mat("Bande_Danger", new Color(0.85f, 0.68f, 0.08f), 0.3f);
        var black = Mat("Bande_Danger_Noir", new Color(0.03f, 0.03f, 0.03f), 0.3f);
        var rot = Quaternion.LookRotation(-outward, Vector3.up);
        var v = Vector3.up;
        const float s = 0.06f, t = 0.014f;
        var at = bp - outward * 0.001f;
        int k = 0;
        // Bords haut et bas : 6 carreaux ; côtés : 4 carreaux entre les deux
        for (int i = 0; i < 6; i++, k++)
        {
            float seg = 2f * s / 6f, x = -s + (i + 0.5f) * seg;
            Cube(cab, "Bande_Danger", at + v * (s - t * 0.5f) + u * x, new Vector3(seg, t, 0.002f), rot, k % 2 == 0 ? yellow : black, false, -1);
            Cube(cab, "Bande_Danger", at - v * (s - t * 0.5f) + u * x, new Vector3(seg, t, 0.002f), rot, k % 2 == 1 ? yellow : black, false, -1);
        }
        for (int i = 0; i < 4; i++, k++)
        {
            float seg = (2f * s - 2f * t) / 4f, y = -s + t + (i + 0.5f) * seg;
            Cube(cab, "Bande_Danger", at + u * (s - t * 0.5f) + v * y, new Vector3(t, seg, 0.002f), rot, k % 2 == 0 ? yellow : black, false, -1);
            Cube(cab, "Bande_Danger", at - u * (s - t * 0.5f) + v * y, new Vector3(t, seg, 0.002f), rot, k % 2 == 1 ? yellow : black, false, -1);
        }
        // Mention sous le bouton, centrée sur le panneau
        LedText(cab, "Etiquette_Acces_Restreint", bp - v * 0.088f + u * 0.04f, outward, 0.0026f, new Color(0.75f, 0.06f, 0.04f),
            "ACCÈS RESTREINT\nPERSONNEL UNIQUEMENT");
    }
}
