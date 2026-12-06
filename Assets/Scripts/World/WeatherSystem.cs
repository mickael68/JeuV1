using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum WeatherType { Clair, Couvert, Pluie, Orage, Brouillard }

/// <summary>
/// Météo de la surface : clair, couvert, pluie, orage, brouillard, avec des transitions douces.
/// Passe après le cycle jour/nuit (LateUpdate) et module ce qu'il a posé : soleil, ciel, brouillard, vent.
/// Pluie : particules autour du joueur, arrêtées par les toits. Orage : éclairs et tonnerre.
/// Sous terre (étages qui imposent leur ambiance) : plus rien, sauf le tonnerre étouffé aux premiers sous-sols.
/// Les quêtes peuvent imposer le temps : WeatherSystem.Instance.SetWeather(WeatherType.Orage, 60f, true).
/// </summary>
[DefaultExecutionOrder(100)]
public class WeatherSystem : MonoBehaviour
{
    public static WeatherSystem Instance { get; private set; }
    public static event Action<WeatherType> OnWeatherChanged;

    [Header("Temps")]
    public WeatherType startWeather = WeatherType.Clair;
    [Tooltip("Le temps change tout seul (désactivé quand une quête l'impose).")]
    public bool randomWeather = true;
    [Tooltip("Durée d'un temps, en minutes réelles (min, max).")]
    public Vector2 durationMinutes = new Vector2(4f, 10f);
    [Tooltip("Durée d'une transition, en secondes.")]
    public float transitionSeconds = 45f;

    [Header("Références (remplies par le générateur)")]
    public Light sun;
    public Material rainMaterial;
    [Header("Ciels de météo (HDRI Poly Haven, recouvrent le ciel de l'heure)")]
    public Material overcastSky;
    public Material rainSky;
    public Material fogSky;
    [Tooltip("Matériaux extérieurs qui brillent quand c'est mouillé (restaurés à la sortie).")]
    public Material[] wetMaterials;

    [Header("Sons (optionnels)")]
    public AudioClip rainLoop;
    public AudioClip windLoop;
    public AudioClip[] thunderClips;

    public WeatherType Current { get; private set; }
    public float Rain => _cur.rain;
    public float Wetness { get; private set; }
    public bool Locked { get; private set; }

    struct Params
    {
        public float cloud, rain, fog, wind, storm;
        public float cover, skyDark;   // part du ciel de météo, et son assombrissement (orage : ciel noir)
        public static Params Lerp(Params a, Params b, float t) => new Params
        {
            cloud = Mathf.Lerp(a.cloud, b.cloud, t), rain = Mathf.Lerp(a.rain, b.rain, t), fog = Mathf.Lerp(a.fog, b.fog, t),
            wind = Mathf.Lerp(a.wind, b.wind, t), storm = Mathf.Lerp(a.storm, b.storm, t),
            cover = Mathf.Lerp(a.cover, b.cover, t), skyDark = Mathf.Lerp(a.skyDark, b.skyDark, t),
        };
    }

    static Params Of(WeatherType w) => w switch
    {
        WeatherType.Couvert => new Params { cloud = 0.7f, rain = 0f, fog = 0.15f, wind = 0.45f, storm = 0f, cover = 0.85f, skyDark = 1f },
        WeatherType.Pluie => new Params { cloud = 0.85f, rain = 0.65f, fog = 0.3f, wind = 0.6f, storm = 0f, cover = 1f, skyDark = 0.7f },
        WeatherType.Orage => new Params { cloud = 1f, rain = 1f, fog = 0.4f, wind = 1f, storm = 1f, cover = 1f, skyDark = 0.4f },
        WeatherType.Brouillard => new Params { cloud = 0.5f, rain = 0f, fog = 1f, wind = 0.05f, storm = 0f, cover = 0.9f, skyDark = 1f },
        _ => new Params { cloud = 0f, rain = 0f, fog = 0f, wind = 0.2f, storm = 0f, cover = 0f, skyDark = 1f },
    };

    Params _from, _to, _cur;
    Material _fromSky, _toSky;   // ciels de météo de part et d'autre du changement en cours

    Material SkyFor(WeatherType w) => w switch
    {
        WeatherType.Couvert => overcastSky,
        WeatherType.Pluie or WeatherType.Orage => rainSky != null ? rainSky : overcastSky,
        WeatherType.Brouillard => fogSky != null ? fogSky : overcastSky,
        _ => null,
    };
    float _t = 1f, _transition, _nextChange;
    float _baseFog;
    bool _baseFogOn;
    Transform _cam;
    ParticleSystem _rain;
    float _rainRate;
    WindZone _wind;
    Light _flash;
    AudioSource _rainSrc, _windSrc, _thunderSrc;
    AudioLowPassFilter _rainLp, _windLp, _thunderLp;
    float _indoor, _nextLightning, _lastGi = -10f, _giCloud = -1f;
    readonly Dictionary<Material, float> _dry = new Dictionary<Material, float>();
    readonly List<(ParticleSystem ps, float rate)> _drips = new List<(ParticleSystem, float)>();

    void Awake()
    {
        Instance = this;
        _baseFog = RenderSettings.fogDensity;
        _baseFogOn = RenderSettings.fog;
    }

    void Start()
    {
        if (sun == null) sun = RenderSettings.sun;
        Current = startWeather;
        _from = _to = _cur = Of(startWeather);
        _fromSky = _toSky = SkyFor(startWeather);
        ScheduleNext();

        // Pluie : boîte au-dessus du joueur, gouttes étirées, tuées au contact (toits, sol)
        var go = new GameObject("Pluie");
        go.transform.SetParent(transform, false);
        _rain = go.AddComponent<ParticleSystem>();
        _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = _rain.main;
        main.loop = true; main.playOnAwake = false;
        main.startLifetime = 1.7f;
        main.startSpeed = 0f;
        main.gravityModifier = 1.6f;
        main.startSize = 0.025f;
        main.startColor = new Color(0.75f, 0.8f, 0.88f, 0.45f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 8000;
        var shape = _rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(32f, 0.1f, 32f);
        var vel = _rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f); vel.y = new ParticleSystem.MinMaxCurve(-6f); vel.z = new ParticleSystem.MinMaxCurve(0f);
        var col = _rain.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World;
        col.mode = ParticleSystemCollisionMode.Collision3D; col.quality = ParticleSystemCollisionQuality.Low;
        col.lifetimeLoss = 1f; col.bounce = 0f; col.radiusScale = 0.5f;
        var em = _rain.emission; em.rateOverTime = 0f;
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.velocityScale = 0.035f; pr.lengthScale = 1f;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
        if (rainMaterial != null) pr.sharedMaterial = rainMaterial;
        _rain.Play();

        // Vent : arbres du terrain et du parc
        _wind = FindFirstObjectByType<WindZone>();
        if (_wind == null)
        {
            var w = new GameObject("Vent");
            w.transform.SetParent(transform, false);
            w.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
            _wind = w.AddComponent<WindZone>();
            _wind.mode = WindZoneMode.Directional;
        }

        // Éclair : lumière directionnelle brève
        var f = new GameObject("Eclair");
        f.transform.SetParent(transform, false);
        f.transform.rotation = Quaternion.Euler(65f, 140f, 0f);
        _flash = f.AddComponent<Light>();
        _flash.type = LightType.Directional;
        _flash.color = new Color(0.82f, 0.88f, 1f);
        _flash.intensity = 0f;
        _flash.shadows = LightShadows.Hard; // sinon l'éclair traverse les toits et éclaire les pièces sans fenêtre
        _flash.enabled = false;

        _rainSrc = Loop("Son_Pluie", rainLoop, out _rainLp);
        _windSrc = Loop("Son_Vent", windLoop, out _windLp);
        _thunderSrc = Loop("Son_Tonnerre", null, out _thunderLp);
        _thunderSrc.loop = false;

        foreach (var m in wetMaterials ?? Array.Empty<Material>())
            if (m != null && m.HasProperty("_Smoothness") && !_dry.ContainsKey(m)) _dry[m] = m.GetFloat("_Smoothness");

        // Fuites des sous-sols : elles coulent plus fort quand il pleut dehors
        foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (ps.name == "Gouttes") _drips.Add((ps, ps.emission.rateOverTime.constant));

        _nextLightning = Time.time + UnityEngine.Random.Range(6f, 14f);
    }

    AudioSource Loop(string name, AudioClip clip, out AudioLowPassFilter lp)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.clip = clip; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f;
        lp = go.AddComponent<AudioLowPassFilter>();
        lp.cutoffFrequency = 22000f;
        if (clip != null) s.Play();
        return s;
    }

    /// Imposer un temps (quêtes, histoire). lockIt : le hasard ne le change plus jusqu'à Unlock().
    public void SetWeather(WeatherType w, float transition = -1f, bool lockIt = false)
    {
        Locked = lockIt || Locked;
        var shown = _t >= 0.5f ? _toSky : _fromSky;           // le ciel de météo le plus visible en ce moment
        _fromSky = shown != null ? shown : SkyFor(w);
        _toSky = SkyFor(w) != null ? SkyFor(w) : _fromSky;   // vers le beau temps : on garde la texture, la part tombe à 0
        _from = _cur;
        _to = Of(w);
        _transition = transition >= 0f ? transition : transitionSeconds;
        _t = _transition <= 0.01f ? 1f : 0f;
        if (_t >= 1f) _cur = _to;
        if (Current != w) { Current = w; OnWeatherChanged?.Invoke(w); }
        ScheduleNext();
    }

    public void Unlock() { Locked = false; ScheduleNext(); }

    /// Mode dev : passe au temps suivant (transition rapide).
    public void Cycle() => SetWeather((WeatherType)(((int)Current + 1) % 5), 4f);

    void SetWeatherSky(Material sky, string tex, string exp, Material src, float light)
    {
        if (src == null) return;
        var t = src.GetTexture("_MainTex");
        if (sky.GetTexture(tex) != t) sky.SetTexture(tex, t);
        sky.SetFloat(exp, (src.HasProperty("_Exposure") ? src.GetFloat("_Exposure") : 1f) * light * _cur.skyDark);
    }

    void ScheduleNext() => _nextChange = Time.time + UnityEngine.Random.Range(durationMinutes.x, durationMinutes.y) * 60f;

    WeatherType PickNext()
    {
        // Enchaînements plausibles : pas d'orage sorti de nulle part par grand soleil
        float r = UnityEngine.Random.value;
        return Current switch
        {
            WeatherType.Clair => r < 0.55f ? WeatherType.Couvert : r < 0.8f ? WeatherType.Brouillard : WeatherType.Clair,
            WeatherType.Couvert => r < 0.35f ? WeatherType.Clair : r < 0.75f ? WeatherType.Pluie : WeatherType.Orage,
            WeatherType.Pluie => r < 0.4f ? WeatherType.Couvert : r < 0.7f ? WeatherType.Orage : WeatherType.Pluie,
            WeatherType.Orage => r < 0.6f ? WeatherType.Pluie : WeatherType.Couvert,
            _ => r < 0.6f ? WeatherType.Clair : WeatherType.Couvert,
        };
    }

    void Update()
    {
        if (randomWeather && !Locked && Time.time >= _nextChange) SetWeather(PickNext());
        if (_t < 1f)
        {
            _t = Mathf.MoveTowards(_t, 1f, Time.deltaTime / Mathf.Max(0.01f, _transition));
            _cur = Params.Lerp(_from, _to, Mathf.SmoothStep(0f, 1f, _t));
        }
        // Le sol se mouille en une minute environ, sèche en trois
        Wetness = Mathf.MoveTowards(Wetness, _cur.rain > 0.05f ? 1f : 0f, Time.deltaTime / (_cur.rain > 0.05f ? 60f : 180f));
    }

    void LateUpdate()
    {
        if (_cam == null) { var c = Camera.main; if (c != null) _cam = c.transform; }
        var zone = FloorZone.Current;
        bool underground = zone != null && zone.overrideAmbience;
        int floor = zone != null ? zone.floorNumber : 1;
        bool hearsSurface = !underground || floor >= -2; // le tonnerre traverse encore la dalle des premiers sous-sols

        // À l'abri ? (un toit au-dessus de la tête)
        bool roof = _cam != null && Physics.Raycast(_cam.position + Vector3.up * 0.2f, Vector3.up, 40f, ~0, QueryTriggerInteraction.Ignore);
        _indoor = Mathf.MoveTowards(_indoor, underground || roof ? 1f : 0f, Time.deltaTime * 2f);

        // 1) Pluie : ne tombe qu'autour du joueur et seulement à la surface
        if (_rain != null)
        {
            float target = underground ? 0f : _cur.rain * 4500f;
            _rainRate = Mathf.MoveTowards(_rainRate, target, Time.deltaTime * 3000f);
            var em = _rain.emission; em.rateOverTime = _rainRate;
            if (_cam != null)
            {
                var v = _cam.position + Vector3.up * 16f; // au-dessus du toit de la résidence, même depuis le rez-de-chaussée
                _rain.transform.position = v;
                var vel = _rain.velocityOverLifetime;
                vel.x = new ParticleSystem.MinMaxCurve(_cur.wind * 2.2f);
                vel.z = new ParticleSystem.MinMaxCurve(_cur.wind * 1.4f);
            }
        }

        // 2) Ciel, soleil, lumière ambiante, brouillard (à la surface seulement : les sous-sols imposent les leurs)
        if (!underground)
        {
            float daylight = sun != null ? Mathf.Clamp01(sun.intensity / 1.2f) : 1f;   // avant l'effet des nuages
            if (sun != null)
            {
                sun.intensity *= 1f - 0.82f * _cur.cloud;
                sun.shadowStrength = Mathf.Lerp(1f, 0.25f, _cur.cloud);
            }
            var sky = RenderSettings.skybox;
            if (sky != null)
            {
                float dim = 1f - 0.55f * _cur.cloud;
                if (sky.HasProperty("_ExposureA")) { sky.SetFloat("_ExposureA", sky.GetFloat("_ExposureA") * dim); sky.SetFloat("_ExposureB", sky.GetFloat("_ExposureB") * dim); }
                if (sky.HasProperty("_Cover"))
                {
                    // Ciel de météo : gris le jour, presque noir la nuit, encore plus sombre sous l'orage
                    float night = Mathf.Lerp(0.035f, 1f, daylight);
                    SetWeatherSky(sky, "_TexC", "_ExposureC", _fromSky, night);
                    SetWeatherSky(sky, "_TexD", "_ExposureD", _toSky, night);
                    sky.SetFloat("_WeatherMix", Mathf.SmoothStep(0f, 1f, _t));
                    sky.SetFloat("_Cover", _fromSky != null || _toSky != null ? _cur.cover : 0f);
                }
            }
            RenderSettings.ambientIntensity *= 1f - 0.35f * _cur.cloud;
            var fc = RenderSettings.fogColor;
            float lum = fc.r * 0.3f + fc.g * 0.59f + fc.b * 0.11f;
            RenderSettings.fogColor = Color.Lerp(fc, new Color(lum, lum * 1.02f, lum * 1.06f) * 0.85f, _cur.cloud * 0.6f);
            RenderSettings.fog = _baseFogOn || _cur.fog > 0.01f || _cur.rain > 0.01f;
            RenderSettings.fogDensity = Mathf.Lerp(_baseFogOn ? _baseFog : 0f, 0.018f, _cur.fog * _cur.fog) + _cur.rain * 0.0025f;

            // L'éclairage venant du ciel suit les nuages (coûteux : pas trop souvent)
            if (Mathf.Abs(_cur.cloud - _giCloud) > 0.05f && Time.unscaledTime - _lastGi > 2f)
            {
                _giCloud = _cur.cloud; _lastGi = Time.unscaledTime;
                DynamicGI.UpdateEnvironment();
            }
        }

        // 3) Vent
        if (_wind != null)
        {
            _wind.windMain = Mathf.Lerp(0.15f, 1.6f, _cur.wind);
            _wind.windTurbulence = Mathf.Lerp(0.1f, 1.2f, _cur.wind);
            _wind.windPulseMagnitude = Mathf.Lerp(0.2f, 1f, _cur.wind);
        }

        // 4) Sols mouillés
        foreach (var kv in _dry)
            if (kv.Key != null) kv.Key.SetFloat("_Smoothness", Mathf.Lerp(kv.Value, Mathf.Max(kv.Value, 0.78f), Wetness));

        // 5) Fuites
        foreach (var (ps, rate) in _drips)
            if (ps != null) { var em = ps.emission; em.rateOverTime = rate * (1f + 1.8f * _cur.rain); }

        // 6) Sons : forts dehors, étouffés à l'intérieur, absents sous terre
        float outside = underground ? 0f : 1f;
        float cutoff = Mathf.Lerp(22000f, 900f, _indoor);
        if (_rainSrc != null) { _rainSrc.volume = _cur.rain * Mathf.Lerp(0.9f, 0.3f, _indoor) * outside; _rainLp.cutoffFrequency = cutoff; }
        if (_windSrc != null) { _windSrc.volume = Mathf.Max(0f, _cur.wind - 0.25f) * Mathf.Lerp(0.6f, 0.15f, _indoor) * outside; _windLp.cutoffFrequency = cutoff; }

        // 7) Éclairs et tonnerre
        if (_cur.storm > 0.5f && Time.time >= _nextLightning)
        {
            _nextLightning = Time.time + UnityEngine.Random.Range(8f, 26f) / _cur.storm;
            if (hearsSurface) StartCoroutine(Lightning(underground, floor));
        }
    }

    IEnumerator Lightning(bool underground, int floor)
    {
        // Éclair (seulement si on peut voir dehors)
        if (!underground && _flash != null)
        {
            _flash.transform.rotation = Quaternion.Euler(UnityEngine.Random.Range(40f, 75f), UnityEngine.Random.Range(0f, 360f), 0f);
            _flash.enabled = true;
            int strikes = UnityEngine.Random.Range(1, 4);
            for (int i = 0; i < strikes; i++)
            {
                _flash.intensity = UnityEngine.Random.Range(2.5f, 4.5f);
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.04f, 0.09f));
                _flash.intensity = 0.3f;
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.05f, 0.18f));
            }
            _flash.intensity = 0f;
            _flash.enabled = false;
        }
        // Tonnerre : plus ou moins loin
        float dist = UnityEngine.Random.Range(0.3f, 1f);
        yield return new WaitForSeconds(dist * 3.5f);
        if (_thunderSrc != null && thunderClips != null && thunderClips.Length > 0)
        {
            var clip = thunderClips[UnityEngine.Random.Range(0, thunderClips.Length)];
            float vol = Mathf.Lerp(1f, 0.45f, dist) * (underground ? (floor >= -1 ? 0.35f : 0.18f) : Mathf.Lerp(1f, 0.7f, _indoor));
            _thunderLp.cutoffFrequency = underground ? 450f : Mathf.Lerp(22000f, 1600f, _indoor);
            _thunderSrc.PlayOneShot(clip, vol);
        }
    }

    void OnDisable()
    {
        // Les matériaux sont des fichiers du projet : on leur rend leur aspect sec
        foreach (var kv in _dry) if (kv.Key != null) kv.Key.SetFloat("_Smoothness", kv.Value);
        if (Instance == this) Instance = null;
    }
}
