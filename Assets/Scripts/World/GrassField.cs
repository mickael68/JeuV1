using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Champ d'herbe : une grille (posée par le générateur) dit où pousse l'herbe et à quelle hauteur est le sol.
/// Les touffes sont recréées au chargement, regroupées par carrés, et dessinées en instanciation
/// autour de la caméra (moins denses au loin). Aucun objet par touffe, aucune collision.
/// </summary>
[ExecuteAlways]
public class GrassField : MonoBehaviour
{
    [Header("Grille (remplie par le générateur)")]
    public Vector3 origin;          // coin (x, z) de la grille ; y : hauteur de référence
    public float cell = 0.45f;
    public int nx, nz;
    public float heightStep = 0.02f;
    [HideInInspector] public byte[] heights; // 0 : pas d'herbe ; sinon sol à origin.y + (h - 1) * heightStep

    [Header("Touffes")]
    public Material material;
    public int clumpsPerCell = 2;
    public float bladeHeight = 0.32f;
    public float heightVariation = 0.45f;   // ± en fraction
    public float widthScale = 1f;
    public int seed = 1;

    [Header("Affichage")]
    public float drawDistance = 38f;
    public float fullDensityDistance = 14f; // au-delà, on n'en dessine plus qu'une partie
    public float pushRadius = 0.8f;

    const int ChunkCells = 16, Batch = 1023;

    class Chunk { public Bounds bounds; public Matrix4x4[] m; }
    readonly List<Chunk> _chunks = new List<Chunk>();
    Mesh _mesh;
    static readonly int PusherId = Shader.PropertyToID("_GrassPusher");

    void OnEnable() { Build(); RenderPipelineManager.beginCameraRendering += OnBeginCamera; }
    void OnValidate() { if (isActiveAndEnabled) Build(); }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        _chunks.Clear();
        if (_mesh != null) { if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh); }
        _mesh = null;
    }

    void Build()
    {
        _chunks.Clear();
        if (_mesh == null) _mesh = BuildClumpMesh();
        if (heights == null || heights.Length != nx * nz || material == null) return;

        var rng = new System.Random(seed);
        int cx = (nx + ChunkCells - 1) / ChunkCells, cz = (nz + ChunkCells - 1) / ChunkCells;
        var list = new List<Matrix4x4>();
        for (int bz = 0; bz < cz; bz++)
            for (int bx = 0; bx < cx; bx++)
            {
                list.Clear();
                var b = new Bounds();
                bool any = false;
                for (int z = bz * ChunkCells; z < Mathf.Min(nz, (bz + 1) * ChunkCells); z++)
                    for (int x = bx * ChunkCells; x < Mathf.Min(nx, (bx + 1) * ChunkCells); x++)
                    {
                        byte h = heights[z * nx + x];
                        if (h == 0) continue;
                        float y = origin.y + (h - 1) * heightStep;
                        for (int k = 0; k < clumpsPerCell; k++)
                        {
                            var p = new Vector3(origin.x + (x + (float)rng.NextDouble()) * cell, y,
                                                origin.z + (z + (float)rng.NextDouble()) * cell);
                            float s = bladeHeight * (1f + ((float)rng.NextDouble() * 2f - 1f) * heightVariation);
                            float w = s * widthScale * (0.8f + (float)rng.NextDouble() * 0.5f) / bladeHeight;
                            var q = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                            list.Add(Matrix4x4.TRS(p, q, new Vector3(w, s, w)));
                            if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                        }
                    }
                if (!any) continue;
                // Ordre mélangé : n'importe quel début de liste est un échantillon régulier (densité réduite au loin)
                for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
                b.Expand(new Vector3(1f, bladeHeight * 3f, 1f));
                _chunks.Add(new Chunk { bounds = b, m = list.ToArray() });
            }
    }

    void LateUpdate()
    {
        // Les brins s'écartent autour des pieds du joueur (la caméra est à hauteur d'yeux)
        var cam = Application.isPlaying ? Camera.main : null;
        Shader.SetGlobalVector(PusherId, cam != null
            ? new Vector4(cam.transform.position.x, cam.transform.position.y - 1.6f, cam.transform.position.z, pushRadius) : Vector4.zero);
    }

    // Dessin caméra par caméra (jeu, vue de la scène, captures) : distance mesurée depuis la caméra qui rend
    void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
    {
        if (_chunks.Count == 0 || _mesh == null || material == null || cam == null) return;
        if (cam.cameraType == CameraType.Preview || cam.cameraType == CameraType.Reflection) return;
        var eye = cam.transform.position;
        var rp = new RenderParams(material)
        {
            camera = cam,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = true,
            layer = gameObject.layer,
        };
        float far2 = drawDistance * drawDistance;
        foreach (var c in _chunks)
        {
            float d2 = c.bounds.SqrDistance(eye);
            if (d2 > far2) continue;
            float d = Mathf.Sqrt(d2);
            float keep = d <= fullDensityDistance ? 1f : Mathf.Lerp(1f, 0.15f, (d - fullDensityDistance) / Mathf.Max(1f, drawDistance - fullDensityDistance));
            int count = Mathf.Max(1, Mathf.RoundToInt(c.m.Length * keep));
            rp.worldBounds = c.bounds;
            for (int start = 0; start < count; start += Batch)
                Graphics.RenderMeshInstanced(rp, _mesh, 0, c.m, Mathf.Min(Batch, count - start), start);
        }
    }

    /// Une touffe : 12 brins effilés et courbés, hauteur 1 (mise à l'échelle par touffe). uv.y = hauteur dans le brin.
    static Mesh BuildClumpMesh()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        var r = new System.Random(7);
        const int blades = 12, segs = 3;
        for (int b = 0; b < blades; b++)
        {
            float a = (b / (float)blades + (float)r.NextDouble() * 0.12f) * Mathf.PI * 2f;
            var outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var side = new Vector3(-outDir.z, 0f, outDir.x);
            var basePos = outDir * (0.03f + (float)r.NextDouble() * 0.12f);
            float lean = 0.08f + (float)r.NextDouble() * 0.3f, height = 0.55f + (float)r.NextDouble() * 0.45f;
            float width = 0.011f + (float)r.NextDouble() * 0.007f;
            int i0 = v.Count;
            for (int s = 0; s <= segs; s++)
            {
                float h = s / (float)segs;
                var c = basePos + outDir * (lean * h * h) + Vector3.up * (height * h);
                float w = width * (1f - h * 0.85f);
                var normal = (outDir + Vector3.up * 0.3f).normalized;
                if (s < segs)
                {
                    v.Add(c - side * w); v.Add(c + side * w);
                    n.Add(normal); n.Add(normal);
                    uv.Add(new Vector2(0f, h * height)); uv.Add(new Vector2(1f, h * height));
                }
                else
                {
                    v.Add(c); n.Add(normal); uv.Add(new Vector2(0.5f, height));
                }
            }
            for (int s = 0; s < segs - 1; s++)
            {
                int a0 = i0 + s * 2;
                t.Add(a0); t.Add(a0 + 2); t.Add(a0 + 1);
                t.Add(a0 + 1); t.Add(a0 + 2); t.Add(a0 + 3);
            }
            int last = i0 + (segs - 1) * 2;
            t.Add(last); t.Add(last + 2); t.Add(last + 1);
        }
        var m = new Mesh { name = "Touffe_Herbe", hideFlags = HideFlags.DontSave };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }
}
