using Unity.Scripting.LifecycleManagement;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
#endif

namespace Sotano6.Player
{
    /// <summary>
    /// Une teclado y ratón, mando y pantalla táctil en un solo estado que lee el jugador.
    /// En el teléfono: mitad izquierda = joystick, mitad derecha = mirar, y botones en la esquina inferior derecha.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        [Header("Sensibilidad")]
        public float mouseSensitivity = 0.12f;
        public float gamepadLookSpeed = 160f;
        public float touchLookSensitivity = 0.18f;
        [Tooltip("Fuerza los controles táctiles en el editor, para probarlos con el Device Simulator.")]
        public bool forceTouchControls;

        // Estado leído por el jugador en cada frame.
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; } // grados este frame
        public bool RunHeld { get; private set; }
        public bool CrouchPressed { get; private set; }
        /// <summary>Agacharse mantenido: dentro de un casillero sirve para contener la respiración.</summary>
        public bool CrouchHeld { get; private set; }
        /// <summary>Activa o quita el modo grabar del celular (ve marcas ocultas).</summary>
        public bool RecordPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        /// <summary>En el teléfono: un toque corto en la pantalla (fuera de los botones) usa lo que tocaste.</summary>
        public bool TapPressed { get; private set; }
        public Vector2 TapPosition { get; private set; }
        public bool FlashlightPressed { get; private set; }
        public bool PausePressed { get; private set; }

        public bool TouchMode => forceTouchControls || Application.isMobilePlatform;

        // Botones táctiles (en coordenadas de pantalla con origen abajo a la izquierda).
        public enum TouchButton { Run, Crouch, Interact, Flashlight, Record }
        // Sin botón de usar: en el teléfono se usa algo con un toque sobre él.
        public static readonly TouchButton[] Buttons = { TouchButton.Run, TouchButton.Crouch, TouchButton.Flashlight, TouchButton.Record };

        // Joystick visible para el HUD.
        public bool JoystickActive { get; private set; }
        public Vector2 JoystickOrigin { get; private set; }
        public Vector2 JoystickKnob { get; private set; }
        public float JoystickRadius => Screen.height * 0.12f;

#if ENABLE_INPUT_SYSTEM
        int _moveFinger = -1;
        int _lookFinger = -1;
        int _runFinger = -1;
        int _crouchFinger = -1;
        int _tapFinger = -1;
        // Correr y agacharse se mantienen con el pulgar derecho, el mismo que gira la vista: si ese dedo se arrastra,
        // también gira la cámara (sigues corriendo o agachado mientras no lo sueltes).
        Vector2 _runOrigin, _crouchOrigin;
        bool _runDrag, _crouchDrag;
        float _tapStart;
        Vector2 _tapOrigin;
        float _tapTravel;
        bool _tapNow;
        Vector2 _tapPos;
#endif

        void Awake()
        {
            Instance = this;
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Enable();
#endif
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Rectángulo de un botón táctil, con origen abajo a la izquierda.</summary>
        public static Rect ButtonRect(TouchButton b)
        {
            float s = Screen.height * 0.13f;
            float m = Screen.height * 0.03f;
            float right = Screen.width - m - s;
            switch (b)
            {
                case TouchButton.Interact: return new Rect(right, m, s, s);
                case TouchButton.Run: return new Rect(right - s - m, m, s, s);
                case TouchButton.Crouch: return new Rect(right - 2 * (s + m), m, s, s);
                case TouchButton.Record: return new Rect(right - s - m, m * 2 + s, s, s);
                default: return new Rect(right, m * 2 + s, s, s); // Linterna
            }
        }

        void Update()
        {
            Vector2 move = Vector2.zero, look = Vector2.zero;
            bool run = false, crouch = false, interact = false, flash = false, pause = false, crouchHeld = false, record = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed) move.x -= 1;
                run |= kb.leftShiftKey.isPressed;
                crouch |= kb.leftCtrlKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame;
                crouchHeld |= kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                record |= kb.rKey.wasPressedThisFrame;
                interact |= kb.eKey.wasPressedThisFrame;
                flash |= kb.fKey.wasPressedThisFrame;
                pause |= kb.escapeKey.wasPressedThisFrame;
            }

            var mouse = Mouse.current;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                look += mouse.delta.ReadValue() * mouseSensitivity;
                // Clic izquierdo también usa/agarra (además de E).
                interact |= mouse.leftButton.wasPressedThisFrame;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                move += pad.leftStick.ReadValue();
                look += pad.rightStick.ReadValue() * gamepadLookSpeed * Time.deltaTime;
                run |= pad.leftTrigger.isPressed;
                crouch |= pad.buttonEast.wasPressedThisFrame;
                crouchHeld |= pad.buttonEast.isPressed;
                record |= pad.buttonNorth.wasPressedThisFrame;
                interact |= pad.buttonSouth.wasPressedThisFrame;
                flash |= pad.rightTrigger.wasPressedThisFrame;
                pause |= pad.startButton.wasPressedThisFrame;
            }

            _tapNow = false;
            if (TouchMode) ReadTouches(ref move, ref look, ref run, ref crouch, ref interact, ref flash, ref crouchHeld, ref record);
            TapPressed = _tapNow;
            TapPosition = _tapPos;
#else
            move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Cursor.lockState == CursorLockMode.Locked)
                look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f;
            run = Input.GetKey(KeyCode.LeftShift);
            crouch = Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C);
            interact = Input.GetKeyDown(KeyCode.E);
            flash = Input.GetKeyDown(KeyCode.F);
            pause = Input.GetKeyDown(KeyCode.Escape);
            crouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            record = Input.GetKeyDown(KeyCode.R);
#endif

            Move = Vector2.ClampMagnitude(move, 1f);
            Look = look * Sotano6.Core.GameOptions.Sensitivity;
            RunHeld = run;
            CrouchPressed = crouch;
            CrouchHeld = crouchHeld;
            RecordPressed = record;
            InteractPressed = interact;
            FlashlightPressed = flash;
            PausePressed = pause;
        }

#if ENABLE_INPUT_SYSTEM
        void ReadTouches(ref Vector2 move, ref Vector2 look, ref bool run, ref bool crouch, ref bool interact, ref bool flash, ref bool crouchHeld, ref bool record)
        {
            bool moveSeen = false, lookSeen = false, runSeen = false, crouchSeen = false;

            foreach (var t in ETouch.activeTouches)
            {
                int id = t.touchId;
                var pos = t.screenPosition;

                if (t.phase == TouchPhase.Began)
                {
                    bool consumed = false;
                    foreach (var b in Buttons)
                    {
                        if (!ButtonRect(b).Contains(pos)) continue;
                        consumed = true;
                        switch (b)
                        {
                            case TouchButton.Run: _runFinger = id; _runOrigin = pos; _runDrag = false; break;
                            case TouchButton.Crouch: crouch = true; _crouchFinger = id; _crouchOrigin = pos; _crouchDrag = false; break;
                            case TouchButton.Record: record = true; break;
                            case TouchButton.Interact: interact = true; break;
                            case TouchButton.Flashlight: flash = true; break;
                        }
                    }

                    if (!consumed)
                    {
                        // Puede ser un toque corto para usar algo.
                        if (_tapFinger < 0)
                        {
                            _tapFinger = id;
                            _tapStart = Time.unscaledTime;
                            _tapOrigin = pos;
                            _tapTravel = 0f;
                        }
                        if (pos.x < Screen.width * 0.5f && _moveFinger < 0)
                        {
                            _moveFinger = id;
                            JoystickOrigin = pos;
                        }
                        else if (pos.x >= Screen.width * 0.5f && _lookFinger < 0)
                        {
                            _lookFinger = id;
                        }
                    }
                }

                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;

                if (id == _tapFinger)
                {
                    _tapTravel = Mathf.Max(_tapTravel, (pos - _tapOrigin).magnitude);
                    if (ended)
                    {
                        if (t.phase == TouchPhase.Ended && Time.unscaledTime - _tapStart < 0.3f && _tapTravel < Screen.height * 0.035f)
                        {
                            _tapNow = true;
                            _tapPos = pos;
                        }
                        _tapFinger = -1;
                    }
                }

                if (id == _moveFinger)
                {
                    moveSeen = !ended;
                    var delta = Vector2.ClampMagnitude(pos - JoystickOrigin, JoystickRadius);
                    JoystickKnob = JoystickOrigin + delta;
                    if (!ended) move += delta / JoystickRadius;
                }
                else if (id == _lookFinger)
                {
                    lookSeen = !ended;
                    if (!ended) look += t.delta * touchLookSensitivity;
                }
                else if (id == _runFinger)
                {
                    runSeen = !ended;
                    if (!ended) { run = true; look += ButtonDragLook(t, pos, _runOrigin, ref _runDrag); }
                }
                else if (id == _crouchFinger)
                {
                    crouchSeen = !ended;
                    if (!ended) { crouchHeld = true; look += ButtonDragLook(t, pos, _crouchOrigin, ref _crouchDrag); }
                }
            }

            if (_tapFinger >= 0 && Time.unscaledTime - _tapStart > 1f) _tapFinger = -1;
            if (!moveSeen) _moveFinger = -1;
            if (!lookSeen) _lookFinger = -1;
            if (!runSeen) _runFinger = -1;
            if (!crouchSeen) _crouchFinger = -1;
            JoystickActive = _moveFinger >= 0;
        }

        /// <summary>Giro de vista de un dedo que mantiene un botón: empieza al alejarse un poco (para que el temblor del
        /// pulgar no mueva la cámara) y desde ahí sigue el dedo igual que la zona de vista.</summary>
        Vector2 ButtonDragLook(ETouch t, Vector2 pos, Vector2 origin, ref bool dragging)
        {
            if (!dragging && (pos - origin).magnitude > Screen.height * 0.02f) dragging = true;
            return dragging ? t.delta * touchLookSensitivity : Vector2.zero;
        }
#endif
    }
}
