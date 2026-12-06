using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fond animé du menu principal : charge la zone extérieure (la résidence) en scène additive et y promène lentement
/// la caméra du menu. Pendant le chargement, l'écran reste noir, puis la résidence apparaît en fondu.
/// </summary>
[RequireComponent(typeof(Camera))]
public class MenuBackdrop : MonoBehaviour
{
    public string sceneName = "Zone_Exterieur";
    [Tooltip("Image fixe : gardée si la résidence n'est pas disponible, sinon remplacée par du noir pendant le chargement.")] public RawImage stillImage;
    public float fadeSeconds = 2f;

    MenuViewPath _path;
    float _t0;

    IEnumerator Start()
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName)) yield break;   // pas de résidence : l'image fixe reste
        // Pendant le chargement : noir (pas l'ancienne image fixe), puis fondu vers la résidence
        if (stillImage != null) { stillImage.texture = null; stillImage.color = Color.black; }
        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        while (!op.isDone) yield return null;
        _path = FindFirstObjectByType<MenuViewPath>();
        if (_path == null) yield break;

        var cam = GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        DynamicGI.UpdateEnvironment();
        _t0 = Time.time;
        Apply();

        if (stillImage != null)
        {
            var c = stillImage.color;
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds))
            {
                stillImage.color = new Color(c.r, c.g, c.b, a);
                yield return null;
            }
            stillImage.gameObject.SetActive(false);
        }
    }

    void LateUpdate() { if (_path != null) Apply(); }

    void Apply()
    {
        var p = _path.PoseAt(Time.time - _t0);
        transform.SetPositionAndRotation(p.position, p.rotation);
    }
}
