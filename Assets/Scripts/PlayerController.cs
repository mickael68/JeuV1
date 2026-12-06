using UnityEngine;

/// <summary>
/// Contrôleur FPS complet avec head bob, sprint, lampe torche.
/// Remplace CharacterBody3D Godot par CharacterController Unity.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // ── Vitesses ──
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5.0f;
    [SerializeField] private float sprintSpeed = 8.0f;
    [SerializeField] private float backwardSpeedMultiplier = 0.6f;
    [SerializeField] private float strafeSpeedMultiplier = 0.8f;

    // ── Accélération / Décélération ──
    [Header("Acceleration")]
    [SerializeField] private float acceleration = 10f;
    [SerializeField] private float deceleration = 8f;

    // ── Saut & Gravité ──
    [Header("Jump & Gravity")]
    [Tooltip("Hauteur d'un saut (m). Gardée basse : on ne franchit pas un muret d'1 m 30 en sautant.")]
    [SerializeField] private float jumpHeight = 0.5f;
    [SerializeField] private float gravity = 20f;
    [SerializeField] private float fallGravityMultiplier = 1.5f;

    // ── Endurance ──
    [Header("Endurance (sprint et saut)")]
    [Tooltip("Secondes de sprint avec une jauge pleine.")]
    [SerializeField] private float staminaMax = 6f;
    [Tooltip("Récupération par seconde (en secondes de sprint).")]
    [SerializeField] private float staminaRegen = 1.1f;
    [Tooltip("Pause avant que la jauge remonte, après un effort.")]
    [SerializeField] private float staminaRegenDelay = 1.2f;
    [SerializeField] private float jumpStaminaCost = 0.8f;
    [Tooltip("Une fois à bout de souffle, part de la jauge à retrouver avant de pouvoir sprinter de nouveau.")]
    [Range(0f, 1f)] [SerializeField] private float exhaustedRecover = 0.35f;

    private float _stamina = -1f, _staminaWait;
    /// Jauge d'endurance (0 à 1) et état « à bout de souffle » (pour l'interface).
    public float Stamina01 => staminaMax > 0f ? Mathf.Clamp01(_stamina / staminaMax) : 1f;
    public bool Exhausted { get; private set; }

    // ── Caméra ──
    [Header("Camera")]
    [SerializeField] private float mouseSensitivity = 2.0f;
    [SerializeField] private float normalFov = 70f;
    [SerializeField] private float sprintFov = 80f;
    [SerializeField] private float fovLerpSpeed = 6f;

    // ── Head Bob ──
    [Header("Head Bob")]
    [SerializeField] private float headBobFrequency = 2.0f;
    [SerializeField] private float headBobAmplitude = 0.04f;

    // ── Lampe Torche ──
    [Header("Flashlight")]
    [SerializeField] private bool hasFlashlight = true;
    [SerializeField] private Color flashlightColor = new Color(1f, 0.95f, 0.85f);
    // Noms changés : les anciens réglages (2,5 / 15 m / 35°) enregistrés dans la scène ne s'appliquent plus
    [SerializeField] private float beamIntensity = 7f;
    [SerializeField] private float beamRange = 30f;
    [SerializeField] private float beamAngle = 55f;       // largeur totale du faisceau
    [SerializeField] private float beamInnerAngle = 28f;  // cœur du faisceau, plus intense

    // ── Accroupissement ──
    // ── Taille de l'étudiant ──
    [Header("Body")]
    [Tooltip("Taille du joueur (m). Un étudiant de taille moyenne : ~1,70 m.")]
    [SerializeField] private float bodyHeight = 1.68f;
    [Tooltip("Hauteur des yeux (m), un peu sous le sommet du crâne.")]
    [SerializeField] private float eyeHeight = 1.52f;

    [Header("Crouch")]
    [Tooltip("Maintenir Ctrl gauche ou C pour s'accroupir (tunnels, trous, bouches d'aération).")]
    [SerializeField] private float crouchHeight = 1.0f;
    [SerializeField] private float crouchSpeedMultiplier = 0.45f;
    [SerializeField] private float crouchTransitionSpeed = 6f;

    private bool _isCrouching;
    private float _standHeight;
    private float _standCenterY;
    private float _standCameraY;

    public bool IsCrouching => _isCrouching;

    private CharacterController _controller;
    private Camera _camera;
    private Light _flashlight;
    private float _rotationX = 0f;
    private float _headBobTimer = 0f;
    private float _defaultCameraY;
    private Vector3 _velocity;

    private PauseMenu _pauseMenu;

    // ── Assis (chaises, lits) ──
    public static PlayerController Instance { get; private set; }
    public bool IsSeated { get; private set; }
    /// Casier dans lequel le joueur est caché (null sinon). Caché = assis, sans déplacement, regard limité.
    public HidingLocker HiddenIn { get; private set; }
    public bool IsHidden => HiddenIn != null;
    private float _hideYaw;
    private const float SeatedEyeHeight = 0.75f; // yeux au-dessus de l'assise
    private Vector3 _standPosition;
    private int _seatFrame = -1;

    /// Point de départ de la partie (sa chambre) : la sortie du plateau du Sous-sol 0 y ramène.
    public Vector3 SpawnPosition { get; private set; }
    public Quaternion SpawnRotation { get; private set; }

    private void Awake()
    {
        Instance = this;
        SpawnPosition = transform.position;
        SpawnRotation = transform.rotation;
    }

    /// S'asseoir : le joueur est posé sur le point d'assise, ne se déplace plus, peut regarder autour.
    public void SitOn(Seat seat)
    {
        if (IsSeated || seat == null) return;
        if (_isCrouching) return;
        _standPosition = transform.position;
        _controller.enabled = false;
        IsSeated = true;
        _seatFrame = Time.frameCount;
        _velocity = Vector3.zero;
        transform.position = seat.SeatPoint;
        transform.rotation = Quaternion.Euler(0f, seat.facingYaw, 0f);
        _rotationX = 10f;
        _defaultCameraY = SeatedEyeHeight;
        var cam = _camera.transform.localPosition;
        cam.y = SeatedEyeHeight;
        _camera.transform.localPosition = cam;
    }

    /// Se cacher dans un casier : debout dedans, face aux fentes, la porte refermée derrière soi.
    public void HideIn(HidingLocker locker)
    {
        if (IsSeated || locker == null) return;
        _standPosition = locker.ExitPoint;
        _controller.enabled = false;
        _isCrouching = false;
        IsSeated = true;
        HiddenIn = locker;
        _seatFrame = Time.frameCount;
        _velocity = Vector3.zero;
        _hideYaw = locker.FacingYaw;
        transform.SetPositionAndRotation(locker.HidePoint, Quaternion.Euler(0f, _hideYaw, 0f));
        _rotationX = 0f;
        _defaultCameraY = _standCameraY;
        var cam = _camera.transform.localPosition;
        cam.y = _standCameraY;
        _camera.transform.localPosition = cam;
        locker.OnPlayerEnter();
    }

    /// Déplace le joueur instantanément (pièges, chutes). Garde l'accroupissement en cours.
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        if (IsSeated) StandUp();
        if (ZoneStreamer.Instance != null) ZoneStreamer.Instance.LoadNowAt(position); // la zone d'arrivée doit être chargée
        _controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
        _velocity = Vector3.zero;
        _controller.enabled = true;
    }

    /// Se lever : retour à l'endroit d'où l'on s'est assis.
    public void StandUp()
    {
        if (!IsSeated || Time.frameCount == _seatFrame) return;
        IsSeated = false;
        if (HiddenIn != null)
        {
            var locker = HiddenIn;
            HiddenIn = null;
            locker.OnPlayerExit();
        }
        transform.position = _standPosition;
        _controller.enabled = true;
        _defaultCameraY = _standCameraY;
        var cam = _camera.transform.localPosition;
        cam.y = _standCameraY;
        _camera.transform.localPosition = cam;
    }

    private void Start()
    {
        _controller = GetComponent<CharacterController>();
        _camera = GetComponentInChildren<Camera>();

        // Capture la souris
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Gabarit d'étudiant : taille et hauteur des yeux
        _controller.height = bodyHeight;
        _controller.center = new Vector3(_controller.center.x, bodyHeight * 0.5f, _controller.center.z);
        _controller.stepOffset = 0.35f;   // marches d'escalier oui, muret ou poubelle non
        var camPos = _camera.transform.localPosition;
        _camera.transform.localPosition = new Vector3(camPos.x, eyeHeight, camPos.z);
        _defaultCameraY = _camera.transform.localPosition.y;
        _standCameraY = _defaultCameraY;
        _standHeight = _controller.height;
        _standCenterY = _controller.center.y;
        _camera.fieldOfView = normalFov;

        SetupFlashlight();
        SetupPauseMenu();
        // Inventaire et pile de lampe : toujours présents, même si la map n'a pas été régénérée
        if (GetComponent<Inventory>() == null) gameObject.AddComponent<Inventory>();
        if (GetComponent<FlashlightBattery>() == null) gameObject.AddComponent<FlashlightBattery>();
        UpdateSettings();
    }

    private void SetupFlashlight()
    {
        if (!hasFlashlight) return;

        // Cherche une lampe existante ou en crée une
        _flashlight = _camera.GetComponentInChildren<Light>();
        if (_flashlight == null)
        {
            GameObject flashlightObj = new GameObject("Flashlight");
            flashlightObj.transform.SetParent(_camera.transform);
            flashlightObj.transform.localPosition = new Vector3(0.3f, -0.2f, 0f);
            flashlightObj.transform.localRotation = Quaternion.identity;
            _flashlight = flashlightObj.AddComponent<Light>();
        }
        // Réglages toujours appliqués, même à une lampe déjà présente.
        // Origine devant le plan de coupe proche de la caméra : derrière lui, le découpage en tuiles de Forward+
        // rogne le cône en gros carrés noirs au bord du faisceau.
        _flashlight.transform.localPosition = new Vector3(0.18f, -0.12f, 0.12f);
        _flashlight.type = LightType.Spot;
        _flashlight.color = flashlightColor;
        _flashlight.shadows = LightShadows.Soft;
        ApplyFlashlightMode();
    }

    // ── Réglage de la lampe : plus elle éclaire, plus elle vide la pile ──
    public struct BeamMode { public string name; public float intensity, range, angle, drain; }
    public static readonly BeamMode[] BeamModes =
    {
        // faible : petite flaque de lumière jaunâtre à quelques mètres ; puissante : faisceau blanc qui porte loin
        new BeamMode { name = "faible",   intensity = 0.12f, range = 0.3f, angle = 0.85f, drain = 0.35f },
        new BeamMode { name = "normale",  intensity = 0.7f,  range = 0.85f, angle = 1f,   drain = 1f },
        new BeamMode { name = "puissante", intensity = 3f,   range = 2.5f, angle = 1.25f, drain = 3.5f },
    };
    public int FlashlightMode { get; private set; } = 1;
    public BeamMode CurrentBeam => BeamModes[FlashlightMode];
    /// Intensité voulue pour le réglage actuel (avant l'effet de la pile faible).
    public float BeamIntensity => beamIntensity * CurrentBeam.intensity;

    private void ApplyFlashlightMode()
    {
        if (_flashlight == null) return;
        var m = CurrentBeam;
        _flashlight.intensity = beamIntensity * m.intensity;
        _flashlight.range = beamRange * m.range;
        _flashlight.spotAngle = Mathf.Min(120f, beamAngle * m.angle);
        _flashlight.innerSpotAngle = Mathf.Min(_flashlight.spotAngle - 2f, beamInnerAngle * m.angle);
        if (FlashlightMode == 2) _flashlight.innerSpotAngle = _flashlight.spotAngle * 0.8f; // cœur large : toute la zone est en pleine lumière
        // Teinte : jaune-orangé quand elle est faible (ampoule sous-alimentée), blanc pur quand elle est poussée
        _flashlight.color = FlashlightMode == 0 ? flashlightColor * new Color(1f, 0.72f, 0.42f)
                          : FlashlightMode == 2 ? Color.Lerp(flashlightColor, Color.white, 0.6f)
                          : flashlightColor;
    }

    private void SetupPauseMenu()
    {
        // Le PauseMenu sera un prefab dans la scène, pas créé dynamiquement
        _pauseMenu = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
    }

    public void UpdateSettings()
    {
        if (GameManager.Instance != null)
        {
            mouseSensitivity = GameManager.Instance.MouseSensitivity;
            normalFov = GameManager.Instance.NormalFov;
            sprintFov = GameManager.Instance.SprintFov;
            headBobAmplitude = GameManager.Instance.HeadBobAmplitude;
            walkSpeed = GameManager.Instance.WalkSpeed;
            sprintSpeed = GameManager.Instance.SprintSpeed;
        }
    }

    private void Update()
    {
        HandlePauseInput();

        // Ne fait rien si le jeu est en pause ou la souris libre
        if (Cursor.lockState != CursorLockMode.Locked) return;

        HandleMouseLook();
        HandleFlashlight();

        // Assis : Espace (ou un déplacement) pour se lever ; E est géré par l'interaction
        if (IsSeated && Time.frameCount != _seatFrame &&
            (KeyBindings.Down(GameAction.Jump) || KeyBindings.Down(GameAction.Forward) || KeyBindings.Down(GameAction.Backward)))
            StandUp();
    }

    private void FixedUpdate()
    {
        if (Cursor.lockState != CursorLockMode.Locked || IsSeated) return;
        if (ZoneStreamer.Holding) { _velocity = Vector3.zero; return; } // zone en cours de chargement : on attend le sol
        HandleMovement();
    }

    private void HandlePauseInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_pauseMenu != null && !_pauseMenu.IsOpen)
            {
                _pauseMenu.OpenMenu();
            }
        }
    }

    private void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Rotation horizontale du corps
        transform.Rotate(Vector3.up * mouseX);
        if (IsHidden) // dans un casier : on ne regarde que par les fentes
        {
            float d = Mathf.Clamp(Mathf.DeltaAngle(_hideYaw, transform.eulerAngles.y), -35f, 35f);
            transform.rotation = Quaternion.Euler(0f, _hideYaw + d, 0f);
        }

        // Rotation verticale de la caméra (clampée)
        _rotationX -= mouseY;
        _rotationX = Mathf.Clamp(_rotationX, IsHidden ? -20f : -90f, IsHidden ? 25f : 90f);
        _camera.transform.localRotation = Quaternion.Euler(_rotationX, 0f, 0f);
    }

    /// La lampe torche du joueur (utilisée aussi par la pile).
    public Light Flashlight => _flashlight;

    private void HandleFlashlight()
    {
        if (_flashlight != null && KeyBindings.Down(GameAction.FlashlightMode))
        {
            FlashlightMode = (FlashlightMode + 1) % BeamModes.Length;
            ApplyFlashlightMode();
            string[] hint = { "économise la pile", "", "vide vite la pile" };
            HudMessage.Show("Lampe " + CurrentBeam.name + (hint[FlashlightMode] != "" ? " — " + hint[FlashlightMode] : ""), 1.8f);
        }
        if (_flashlight == null || !KeyBindings.Down(GameAction.Flashlight)) return;
        if (!_flashlight.enabled && FlashlightBattery.Instance != null && FlashlightBattery.Instance.Charge <= 0f)
        {
            HudMessage.Show("La lampe ne s'allume pas : la pile est vide.", 2.5f);
            return;
        }
        _flashlight.enabled = !_flashlight.enabled;
        Debug.Log($"[Player] Lampe torche : {(_flashlight.enabled ? "ON" : "OFF")}");
    }

    private void HandleMovement()
    {
        float dt = Time.fixedDeltaTime;

        // ── Échelle : pas de gravité, on grimpe ──
        var ladder = Ladder.Current;
        if (ladder != null && !_isCrouching)
        {
            ClimbLadder(ladder, dt);
            return;
        }

        // ── Gravité ──
        if (_controller.isGrounded)
        {
            if (_velocity.y < 0) _velocity.y = -2f; // Petit offset pour rester collé au sol
        }
        else
        {
            float gravForce = gravity;
            if (_velocity.y < 0) gravForce *= fallGravityMultiplier;
            _velocity.y -= gravForce * dt;
        }

        // ── Accroupissement ──
        UpdateCrouch(dt);

        // ── Saut ──
        if (_stamina < 0f) _stamina = staminaMax;
        if (KeyBindings.Held(GameAction.Jump) && _controller.isGrounded && !_isCrouching && !Exhausted && _stamina >= jumpStaminaCost * 0.5f)
        {
            _velocity.y = Mathf.Sqrt(2f * gravity * Mathf.Max(0.05f, jumpHeight));
            _stamina = Mathf.Max(0f, _stamina - jumpStaminaCost);
            _staminaWait = staminaRegenDelay;
        }

        // ── Sprint (limité par l'endurance) ──
        bool wantsSprint = KeyBindings.Held(GameAction.Sprint) && _controller.isGrounded && !_isCrouching;
        bool isSprinting = wantsSprint && !Exhausted && _stamina > 0f;
        bool sprintMoving = isSprinting && new Vector2(_velocity.x, _velocity.z).magnitude > 1.5f;
        if (sprintMoving)
        {
            _stamina -= dt;
            _staminaWait = staminaRegenDelay;
            if (_stamina <= 0f) { _stamina = 0f; Exhausted = true; }
        }
        else if ((_staminaWait -= dt) <= 0f)
        {
            _stamina = Mathf.Min(staminaMax, _stamina + staminaRegen * dt * (_isCrouching || _velocity.sqrMagnitude < 0.5f ? 1.5f : 1f));
        }
        if (Exhausted && _stamina >= staminaMax * exhaustedRecover) Exhausted = false;
        float targetSpeed = isSprinting ? sprintSpeed : walkSpeed;
        if (_isCrouching) targetSpeed *= crouchSpeedMultiplier;
        targetSpeed *= WaterVolume.PlayerSpeedMultiplier; // on avance moins vite dans l'eau
        if (UnderwaterEffect.Active) targetSpeed *= 0.6f;      // et encore moins la tête sous l'eau

        // ── Direction ──
        float inputX = KeyBindings.Axis(GameAction.Left, GameAction.Right, KeyCode.LeftArrow, KeyCode.RightArrow);
        float inputZ = KeyBindings.Axis(GameAction.Backward, GameAction.Forward, KeyCode.DownArrow, KeyCode.UpArrow);
        Vector3 direction = (transform.right * inputX + transform.forward * inputZ).normalized;

        // ── Multiplicateur directionnel ──
        if (direction.sqrMagnitude > 0.01f)
        {
            float speedMultiplier = 1.0f;
            if (inputZ < -0.1f)
                speedMultiplier = backwardSpeedMultiplier;
            else if (Mathf.Abs(inputX) > 0.1f && Mathf.Abs(inputZ) < 0.1f)
                speedMultiplier = strafeSpeedMultiplier;

            float finalSpeed = targetSpeed * speedMultiplier;

            // Accélération progressive
            _velocity.x = Mathf.MoveTowards(_velocity.x, direction.x * finalSpeed, acceleration * dt);
            _velocity.z = Mathf.MoveTowards(_velocity.z, direction.z * finalSpeed, acceleration * dt);
        }
        else
        {
            // Décélération progressive
            _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, deceleration * dt);
            _velocity.z = Mathf.MoveTowards(_velocity.z, 0f, deceleration * dt);
        }

        _controller.Move(_velocity * dt);

        // ── Head Bobbing ──
        Vector2 horizontalVelocity = new Vector2(_velocity.x, _velocity.z);
        if (_controller.isGrounded && horizontalVelocity.magnitude > 0.5f)
        {
            float bobFreq = isSprinting ? headBobFrequency * 1.5f : headBobFrequency;
            _headBobTimer += dt * bobFreq;
            float bobOffset = Mathf.Sin(_headBobTimer * Mathf.PI * 2f) * headBobAmplitude;

            Vector3 camPos = _camera.transform.localPosition;
            camPos.y = _defaultCameraY + bobOffset;
            _camera.transform.localPosition = camPos;
        }
        else
        {
            _headBobTimer = 0f;
            Vector3 camPos = _camera.transform.localPosition;
            camPos.y = Mathf.MoveTowards(camPos.y, _defaultCameraY, headBobAmplitude * 20f * dt);
            _camera.transform.localPosition = camPos;
        }

        // ── Effet FOV dynamique ──
        float targetFovValue = isSprinting && horizontalVelocity.magnitude > 1.0f ? sprintFov : normalFov;
        _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, targetFovValue, fovLerpSpeed * dt);
    }

    private void ClimbLadder(Ladder ladder, float dt)
    {
        float inputX = KeyBindings.Axis(GameAction.Left, GameAction.Right, KeyCode.LeftArrow, KeyCode.RightArrow);
        float inputZ = KeyBindings.Axis(GameAction.Backward, GameAction.Forward, KeyCode.DownArrow, KeyCode.UpArrow);
        var toWall = ladder.toWall; toWall.y = 0f; toWall.Normalize();
        var fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
        bool facing = Vector3.Dot(fwd, toWall) > 0.2f;

        Vector3 v;
        if (facing)
        {
            // Avancer = monter (ou descendre si on regarde franchement vers le bas), reculer = descendre
            float dir = inputZ > 0f && _rotationX > 40f ? -1f : 1f;
            v = Vector3.up * (inputZ * dir * ladder.climbSpeed) + transform.right * (inputX * 1.4f);
            if (_controller.isGrounded && inputZ < 0f) v += -toWall * 1.5f; // en bas : on recule pour lâcher l'échelle
        }
        else
        {
            // Dos à l'échelle : on reste accroché, mais on peut marcher (prendre pied sur un palier)
            Vector3 move = (transform.right * inputX + transform.forward * inputZ);
            if (move.sqrMagnitude > 1f) move.Normalize();
            v = move * 1.8f;
            if (_controller.isGrounded) v.y = -2f;
        }
        _velocity = v;
        _controller.Move(_velocity * dt);
    }

    private void UpdateCrouch(float dt)
    {
        bool wantsCrouch = KeyBindings.Held(GameAction.Crouch);
        if (wantsCrouch) _isCrouching = true;
        else if (_isCrouching && CanStandUp()) _isCrouching = false; // reste accroupi sous un plafond bas

        float targetHeight = _isCrouching ? crouchHeight : _standHeight;
        float height = Mathf.MoveTowards(_controller.height, targetHeight, crouchTransitionSpeed * dt);
        if (!Mathf.Approximately(height, _controller.height))
        {
            _controller.height = height;
            _controller.center = new Vector3(_controller.center.x, _standCenterY - (_standHeight - height) * 0.5f, _controller.center.z);
        }
        _defaultCameraY = _standCameraY - (_standHeight - _controller.height);
    }

    private bool CanStandUp()
    {
        float radius = _controller.radius * 0.95f;
        Vector3 top = transform.position + _controller.center + Vector3.up * (_controller.height * 0.5f - radius);
        float distance = _standHeight - _controller.height + 0.05f;
        return !Physics.SphereCast(top, radius, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
    }
}
