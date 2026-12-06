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
    public bool flowers;                    // fleurs (tige, feuilles, corolle) au lieu de touffes d'herbe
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
        if (_mesh != null && _mesh.name != (flowers ? "Fleur" : "Touffe_Herbe")) { DestroyImmediate(_mesh); _mesh = null; }
        if (_mesh == null) _mesh = flowers ? BuildFlowerMesh() : BuildClumpMesh();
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

    /// Une fleur, hauteur 1 : tige courbe, deux feuilles, six pétales en coupe et un cœur (uv1.x : 0 tige, 1 pétale, 2 cœur).
    /// x et z en mètres, y relatif (mis à l'échelle de la hauteur de la fleur).
    static Mesh BuildFlowerMesh()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv1 = new List<Vector2>(); var t = new List<int>();
        void Blade(Vector3 a, Vector3 dir, float lean, float len, float width, float h0)
        {
            var side = new Vector3(-dir.z, 0f, dir.x);
            int i0 = v.Count; const int segs = 3;
            for (int s = 0; s <= segs; s++)
            {
                float h = s / (float)segs;
                var c = a + dir * (lean * h * h) + Vector3.up * (len * h);
                float w = width * (s == segs ? 0f : 1f - h * 0.6f);
                v.Add(c - side * w); v.Add(c + side * w);
                var nn = (dir + Vector3.up * 0.4f).normalized; n.Add(nn); n.Add(nn);
                float hh = h0 + len * h;
                uv.Add(new Vector2(0f, hh)); uv.Add(new Vector2(1f, hh));
                uv1.Add(Vector2.zero); uv1.Add(Vector2.zero);
            }
            for (int s = 0; s < segs; s++)
            {
                int q = i0 + s * 2;
                t.Add(q); t.Add(q + 2); t.Add(q + 1); t.Add(q + 1); t.Add(q + 2); t.Add(q + 3);
            }
        }
        var lean = new Vector3(1f, 0f, 0.3f).normalized;
        Blade(Vector3.zero, lean, 0.03f, 1f, 0.0035f, 0f);                                  // tige
        Blade(Vector3.zero, new Vector3(0.7f, 0f, -0.7f), 0.06f, 0.3f, 0.01f, 0f);          // feuilles
        Blade(Vector3.zero, new Vector3(-0.8f, 0f, 0.5f), 0.05f, 0.24f, 0.009f, 0f);
        var top = lean * 0.03f + Vector3.up;
        const int petals = 6; const float rad = 0.032f, cup = 0.045f;
        for (int k = 0; k < petals; k++)
        {
            float a = k * Mathf.PI * 2f / petals;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var sd = new Vector3(-d.z, 0f, d.x);
            int i0 = v.Count;
            v.Add(top); v.Add(top + d * rad * 0.5f + sd * rad * 0.32f + Vector3.up * cup * 0.4f);
            v.Add(top + d * rad + Vector3.up * cup); v.Add(top + d * rad * 0.5f - sd * rad * 0.32f + Vector3.up * cup * 0.4f);
            for (int j = 0; j < 4; j++) { n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 1f)); uv1.Add(new Vector2(1f, 0f)); }
            t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
        }
        int c0 = v.Count; var cTop = top + Vector3.up * 0.025f;
        v.Add(cTop); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 1f)); uv1.Add(new Vector2(2f, 0f));
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.PI / 3f;
            v.Add(cTop + new Vector3(Mathf.Cos(a), -0.15f, Mathf.Sin(a)) * 0.011f); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 1f)); uv1.Add(new Vector2(2f, 0f));
        }
        for (int k = 0; k < 6; k++) { t.Add(c0); t.Add(c0 + 1 + (k + 1) % 6); t.Add(c0 + 1 + k); }
        var m = new Mesh { name = "Fleur", hideFlags = HideFlags.DontSave };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, uv1); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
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
        m.SetUVs(1, new List<Vector2>(new Vector2[v.Count]));   // uv1 = 0 : brins (sans ce canal, le GPU relit uv0 et colore l'herbe en pétales)
        m.RecalculateBounds();
        return m;
    }
}
