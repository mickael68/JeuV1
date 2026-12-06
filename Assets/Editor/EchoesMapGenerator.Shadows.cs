// (EchoesMapGenerator.Shadows)
// Ombres plus réalistes et légères : ombres douces du soleil sur 2 cascades, portée 55 m.
// Réglages appliqués à chaque génération (l'occlusion ambiante SSAO a été retirée : grain et lenteur).

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static partial class EchoesMapGenerator
{
    static void EnsureShadowQuality()
    {
        if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;

        // 1) Ombres du soleil
        var so = new SerializedObject(urp);
        void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
        void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
        void SetB(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
        SetF("m_ShadowDistance", 55f);
        SetI("m_ShadowCascadeCount", 2);
        SetI("m_MainLightShadowmapResolution", 2048);
        SetB("m_SoftShadowsSupported", true);
        SetI("m_SoftShadowQuality", 1);   // basse : bords adoucis sans grain ni coût
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp);

        // 2) Occlusion ambiante (SSAO) : essayée puis retirée (grain sur les surfaces et grosse perte d'images par seconde).
        //    Si elle a déjà été ajoutée au renderer, on la désactive.
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/EchoesBelow_Renderer.asset");
        if (data != null)
            foreach (var f in data.rendererFeatures)
                if (f is ScreenSpaceAmbientOcclusion && f.isActive) { f.SetActive(false); EditorUtility.SetDirty(f); EditorUtility.SetDirty(data); data.SetDirty(); }
        AssetDatabase.SaveAssets();
    }
}
