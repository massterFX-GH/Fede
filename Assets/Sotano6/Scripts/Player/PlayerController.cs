using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Sotano6.Player
{
    /// <summary>
    /// Fede en primera persona: caminar, correr con estamina, agacharse, linterna del celular con batería,
    /// modo grabar (ve marcas ocultas), usar objetos, esconderse y contener la respiración.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movimiento")]
        public float walkSpeed = 3f;
        public float runSpeed = 5.6f;
        public float crouchSpeed = 1.6f;
        public float gravity = -20f;

        [Header("Estamina (0-1)")]
        public float staminaDrain = 0.18f;
        public float staminaRegen = 0.12f;
        [Tooltip("Por debajo de esto no se puede volver a correr hasta recuperarse.")]
        public float staminaMinToRun = 0.25f;

        [Header("Celular (0-1)")]
        public float batteryDrain = 0.006f;
        public float batteryRegen = 0.002f;
        [Tooltip("El modo grabar gasta la batería este número de veces más rápido.")]
        public float recordDrainMultiplier = 3f;

        [Header("Respiración (dentro del casillero)")]
        public float breathDrain = 0.25f;
        public float breathRegen = 0.2f;

        [Header("Usar")]
        public float interactRange = 3.3f;

        [Header("Ruido (radio en metros)")]
        public float walkNoise = 4f;
        public float runNoise = 12f;

        public Camera Cam { get; private set; }
        public Light Flashlight { get; private set; }
        public float Stamina { get; private set; } = 1f;
        public float Battery { get; private set; } = 1f;
        public bool IsCrouching { get; private set; }
        public bool IsRunning { get; private set; }
        public bool Recording { get; private set; }
        public bool HoldingBreath { get; private set; }
        public float Breath { get; private set; } = 1f;
        public bool IsHidden => _hiddenIn != null;
        public bool FlashlightOn => Flashlight != null && Flashlight.enabled;
        public Interactable Focus { get; private set; }

        /// <summary>Punto de la cabeza, para la vista de los payasos.</summary>
        public Vector3 HeadPosition => Cam.transform.position;

        CharacterController _cc;
        Transform _pivot;
        float _pitch;
        float _verticalVelocity;
        bool _exhausted;
        float _noiseTimer;
        HidingSpot _hiddenIn;
        Vector3 _posBeforeHide;
        float _standHeight = 1.75f;
        float _crouchHeight = 1.05f;
        float _breathCooldown;
        float _pantTimer;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _cc.height = _standHeight;
            _cc.radius = 0.32f;
            _cc.center = new Vector3(0f, _standHeight / 2f, 0f);
            _cc.stepOffset = 0.3f;

            _pivot = new GameObject("Cabeza").transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = new Vector3(0f, 1.6f, 0f);

            BuildCamera();
        }

        /// <summary>Pone la cámara (y la linterna) en la cabeza del jugador; si no hay cámara, crea una.</summary>
        void BuildCamera()
        {
            Cam = Camera.main;
            if (Cam == null)
            {
                Cam = new GameObject("Main Camera").AddComponent<Camera>();
                Cam.tag = "MainCamera";
                Cam.gameObject.AddComponent<AudioListener>();
            }
            Cam.transform.SetParent(_pivot, false);
            Cam.transform.localPosition = Vector3.zero;
            Cam.transform.localRotation = Quaternion.identity;
            Cam.nearClipPlane = 0.05f;
            Cam.fieldOfView = 70f;

            var flash = new GameObject("Linterna");
            flash.transform.SetParent(Cam.transform, false);
            flash.transform.localPosition = new Vector3(0.18f, -0.15f, 0.2f);
            Flashlight = flash.AddComponent<Light>();
            Flashlight.type = LightType.Spot;
            Flashlight.range = 16f;
            Flashlight.spotAngle = 62f;
            Flashlight.innerSpotAngle = 30f;
            Flashlight.intensity = 3.2f;
            Flashlight.color = new Color(1f, 0.97f, 0.9f);
            Flashlight.shadows = Application.isMobilePlatform ? LightShadows.Hard : LightShadows.Soft;
        }

        /// <summary>
        /// Se asegura de que la cámara siga en la cabeza del jugador. Se llama antes y después de armar una zona:
        /// si estaba en un escondite la saca, y si se perdió (por ejemplo, se borró junto con el escondite) crea otra.
        /// </summary>
        public void EnsureCamera()
        {
            if (_hiddenIn != null) Unhide();
            else if (!ReferenceEquals(_hiddenIn, null)) { _hiddenIn = null; HoldingBreath = false; _cc.enabled = true; }
            if (Cam == null)
            {
                bool flashOn = Flashlight != null && Flashlight.enabled;
                BuildCamera();
                Flashlight.enabled = flashOn;
                var data = Cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
                Debug.LogWarning("[Sotano6] Se perdió la cámara del jugador y se creó otra.");
                return;
            }
            if (Cam.transform.parent != _pivot)
            {
                Cam.transform.SetParent(_pivot, false);
                Cam.transform.localPosition = Vector3.zero;
                Cam.transform.localRotation = Quaternion.identity;
            }
            if (!Cam.gameObject.activeSelf) Cam.gameObject.SetActive(true);
            Cam.enabled = true;
        }

        /// <summary>Inclina la mirada hacia arriba (negativo) o hacia abajo (positivo), en grados.</summary>
        public void SetPitch(float degrees)
        {
            _pitch = Mathf.Clamp(degrees, -80f, 80f);
            _pivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <summary>Coloca al jugador al empezar un piso.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            if (IsHidden) Unhide();
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _cc.enabled = true;
            _pitch = 0f;
            _pivot.localRotation = Quaternion.identity;
            _verticalVelocity = 0f;
            Stamina = 1f;
            Breath = 1f;
            HoldingBreath = false;
        }

        void Update()
        {
            // Red de seguridad: nunca dejar la pantalla en negro por quedarse sin cámara.
            if (Cam == null || (!ReferenceEquals(_hiddenIn, null) && _hiddenIn == null)) EnsureCamera();
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameManager.GameState.Playing || GameUI.KeypadOpen || Sotano6.Escape.EscapeUI.Blocking) return;
            var input = GameInput.Instance;
            if (input == null) return;

            if (input.FlashlightPressed && Battery > 0.02f) Flashlight.enabled = !Flashlight.enabled;
            if (input.RecordPressed && Battery > 0.02f)
            {
                Recording = !Recording;
                GameUI.Toast(Recording ? "● REC: la cámara del celular ve marcas ocultas" : "Grabación detenida");
            }
            UpdateBattery();
            UpdateBreath(input);

            if (IsHidden)
            {
                LookAround(input, hidden: true);
                if (input.InteractPressed || input.TapPressed) Unhide();
                return;
            }

            LookAround(input, hidden: false);
            if (input.CrouchPressed) SetCrouch(!IsCrouching);
            Move(input);
            UpdateFocus();
            if (input.InteractPressed && Focus != null && Focus.CanInteract(this)) Focus.Interact(this);
            else if (input.TapPressed)
            {
                // En el teléfono, tocar algo en la pantalla lo usa.
                var tapped = InteractAim.Find(Cam.ScreenPointToRay(input.TapPosition), interactRange);
                if (tapped != null && tapped.CanInteract(this)) tapped.Interact(this);
            }
        }

        void LookAround(GameInput input, bool hidden)
        {
            var look = input.Look;
            if (hidden)
            {
                // Dentro del casillero solo se puede mover un poco la cabeza.
                _pitch = Mathf.Clamp(_pitch - look.y, -12f, 12f);
                float yaw = Mathf.DeltaAngle(0f, Cam.transform.localEulerAngles.y) + look.x;
                Cam.transform.localRotation = Quaternion.Euler(_pitch, Mathf.Clamp(yaw, -25f, 25f), 0f);
                return;
            }
            transform.Rotate(0f, look.x, 0f);
            _pitch = Mathf.Clamp(_pitch - look.y, -80f, 80f);
            _pivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        void Move(GameInput input)
        {
            var move = input.Move;
            bool wantsRun = input.RunHeld && move.y > 0.3f && !IsCrouching;
            if (Stamina <= 0f) _exhausted = true;
            if (_exhausted && Stamina >= staminaMinToRun) _exhausted = false;
            IsRunning = wantsRun && !_exhausted;

            Stamina = IsRunning
                ? Mathf.Max(0f, Stamina - staminaDrain * Time.deltaTime)
                : Mathf.Min(1f, Stamina + staminaRegen * Time.deltaTime);

            float speed = IsCrouching ? crouchSpeed : IsRunning ? runSpeed : walkSpeed;
            var dir = transform.right * move.x + transform.forward * move.y;
            var velocity = dir * speed;

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * Time.deltaTime;
            velocity.y = _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            // Ruido de pasos: lo que oyen los payasos.
            if (move.sqrMagnitude > 0.04f && !IsCrouching)
            {
                _noiseTimer -= Time.deltaTime;
                if (_noiseTimer <= 0f)
                {
                    NoiseSystem.Emit(transform.position, IsRunning ? runNoise : walkNoise, this);
                    HorrorAudio.PlayAt(HorrorAudio.Clip.Step, transform.position, IsRunning ? 0.35f : 0.18f, 10f);
                    _noiseTimer = IsRunning ? 0.35f : 0.6f;
                }
            }

            // Jadeo: sin aliento, Fede respira fuerte y se le oye.
            if (Stamina < 0.2f)
            {
                _pantTimer -= Time.deltaTime;
                if (_pantTimer <= 0f)
                {
                    _pantTimer = 1.2f;
                    NoiseSystem.Emit(transform.position, 5f, this);
                }
            }
        }

        void UpdateBreath(GameInput input)
        {
            _breathCooldown -= Time.deltaTime;
            bool wants = IsHidden && input.CrouchHeld && _breathCooldown <= 0f;
            if (wants && Breath > 0f)
            {
                HoldingBreath = true;
                // Aguantar la respiración dura 3 veces más que el valor base.
                Breath = Mathf.Max(0f, Breath - breathDrain / 3f * Time.deltaTime);
                if (Breath <= 0f)
                {
                    // Se acabó el aire: bocanada que se oye desde fuera del casillero.
                    HoldingBreath = false;
                    _breathCooldown = 2.5f;
                    NoiseSystem.Emit(transform.position, 8f, _hiddenIn);
                    GameUI.Toast("¡Te quedaste sin aire!");
                }
            }
            else
            {
                HoldingBreath = false;
                Breath = Mathf.Min(1f, Breath + breathRegen * Time.deltaTime);
            }
        }

        void SetCrouch(bool crouch)
        {
            if (!crouch && Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.up, _standHeight - 0.4f, ~0, QueryTriggerInteraction.Ignore))
                return; // no hay espacio para levantarse
            IsCrouching = crouch;
            float h = crouch ? _crouchHeight : _standHeight;
            _cc.height = h;
            _cc.center = new Vector3(0f, h / 2f, 0f);
            _pivot.localPosition = new Vector3(0f, h - 0.15f, 0f);
        }

        void UpdateBattery()
        {
            if (Recording)
            {
                Battery = Mathf.Max(0f, Battery - batteryDrain * recordDrainMultiplier * Time.deltaTime);
                if (Battery <= 0f)
                {
                    Recording = false;
                    GameUI.Toast("Batería agotada");
                }
            }
            if (FlashlightOn)
            {
                Battery = Mathf.Max(0f, Battery - batteryDrain * Time.deltaTime);
                // Parpadea cuando queda poca batería.
                Flashlight.intensity = Battery < 0.15f && Random.value < 0.08f ? 0.4f : 3.2f;
                if (Battery <= 0f) Flashlight.enabled = false;
            }
            else if (!Recording)
            {
                Battery = Mathf.Min(1f, Battery + batteryRegen * Time.deltaTime);
            }
        }

        public void AddBattery(float amount) => Battery = Mathf.Clamp01(Battery + amount);

        void UpdateFocus()
        {
            Focus = null;
            // Con ayuda para apuntar: no hace falta mirar el objeto exacto.
            Focus = InteractAim.Find(new Ray(Cam.transform.position, Cam.transform.forward), interactRange);
        }

        public void Hide(HidingSpot spot)
        {
            _hiddenIn = spot;
            _posBeforeHide = transform.position;
            if (IsCrouching) SetCrouch(false);
            _cc.enabled = false;
            Cam.transform.SetParent(spot.viewPoint, false);
            Cam.transform.localPosition = Vector3.zero;
            Cam.transform.localRotation = Quaternion.identity;
            _pitch = 0f;
            Focus = null;
            GameManager.Instance.OnPlayerHid(spot);
        }

        public void Unhide()
        {
            if (_hiddenIn == null) return;
            var spot = _hiddenIn;
            _hiddenIn = null;
            HoldingBreath = false;
            Cam.transform.SetParent(_pivot, false);
            Cam.transform.localPosition = Vector3.zero;
            Cam.transform.localRotation = Quaternion.identity;
            // Sale delante del casillero, mirando hacia afuera.
            var exit = spot.viewPoint.position + spot.viewPoint.forward * 0.6f;
            exit.y = _posBeforeHide.y;
            transform.SetPositionAndRotation(exit, Quaternion.Euler(0f, spot.viewPoint.eulerAngles.y, 0f));
            _cc.enabled = true;
        }

        public HidingSpot HiddenIn => _hiddenIn;
    }
}
