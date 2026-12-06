// Météo de la surface : installe WeatherSystem sur « Systemes » et lui donne ce dont il a besoin
// (soleil, matériau de pluie, matériaux extérieurs qui brillent sous la pluie, sons s'ils sont présents).

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class EchoesMapGenerator
{
    // Sons optionnels : déposer dans Assets/Sounds des fichiers dont le nom contient ces mots
    static AudioClip SndRain => Snd("rain") ?? Snd("pluie");
    static AudioClip SndWind => Snd("wind") ?? Snd("vent");

    static AudioClip[] SndThunder()
    {
        var list = new List<AudioClip>();
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SoundsFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var n = System.IO.Path.GetFileName(path).ToLowerInvariant();
            if (n.Contains("thunder") || n.Contains("tonnerre"))
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (c != null) list.Add(c);
            }
        }
        return list.ToArray();
    }

    static void SetupWeather()
    {
        var sys = GameObject.Find("Systemes");
        if (sys == null) return;
        var w = sys.GetComponent<WeatherSystem>();
        if (w == null) w = sys.AddComponent<WeatherSystem>();
        w.sun = GameObject.Find("Soleil")?.GetComponent<Light>();
        w.rainMaterial = SteamMaterial();
        // Ciels de météo (Poly Haven, CC0) : couvert, pluie / orage, brouillard
        w.overcastSky = SkyMat("Ciel_Couvert", "kloofendal_overcast_puresky", 0.9f);
        w.rainSky = SkyMat("Ciel_Pluie", "overcast_soil_puresky", 0.75f);
        w.fogSky = SkyMat("Ciel_Brouillard", "kloofendal_misty_morning_puresky", 0.85f);

        // Matériaux de l'extérieur et des façades (allées, trottoirs, toits, murs) : ils brilleront mouillés
        var wet = new HashSet<Material>();
        var ext = GameObject.Find("Exterieur");
        if (ext != null)
            foreach (var r in ext.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r.GetComponentInParent<LODGroup>() != null) continue; // arbres, buissons
                var b = r.bounds; // seulement ce qui est à plat (allées, parking, toits) : des murs vernis feraient faux
                if (b.size.y > 0.6f || Mathf.Max(b.size.x, b.size.z) < 1f) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !m.HasProperty("_Smoothness") || m.renderQueue >= 2450) continue; // pas le verre ni l'eau
                    if (m.IsKeywordEnabled("_EMISSION")) continue;
                    if (AssetDatabase.GetAssetPath(m).StartsWith(MatFolder)) wet.Add(m); // seulement nos matériaux générés
                }
            }
        w.wetMaterials = new List<Material>(wet).ToArray();

        w.rainLoop = SndRain;
        w.windLoop = SndWind;
        w.thunderClips = SndThunder();
        EditorUtility.SetDirty(w);
        Debug.Log($"[EchoesMap] Météo : {w.wetMaterials.Length} matériaux mouillables, sons : pluie {(w.rainLoop != null ? "oui" : "non")}, vent {(w.windLoop != null ? "oui" : "non")}, tonnerre {w.thunderClips.Length}.");
    }
}
