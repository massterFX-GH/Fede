using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Puerta de un cuarto de la casa. Se abre hacia el lado contrario de quien la empuja; hace ruido
    /// (menos con sigilo alto). El payaso las abre solo al pasar.
    /// </summary>
    public class HouseDoor : Interactable
    {
        public string Id;
        Transform _hinge;
        bool _open;
        float _angle;
        float _target;

        public bool IsOpen => _open;

        public override string Prompt => _open ? "Cerrar la puerta" : "Abrir la puerta";

        public void Init(string id, Transform hinge, bool open)
        {
            Id = id;
            _hinge = hinge;
            _open = open;
            _target = _angle = open ? 95f : 0f;
            _hinge.localRotation = Quaternion.Euler(0f, _angle, 0f);
        }

        public override void Interact(PlayerController player)
        {
            SetOpen(!_open, player.transform.position);
            var gm = GameManager.Instance;
            float factor = gm != null && gm.Escape != null ? Characters.NoiseFactor(gm.Escape.Character) : 1f;
            NoiseSystem.Emit(transform.position, 7f * factor, this);
            HorrorAudio.PlayAt(_open ? "sfx_puerta_abrir" : "sfx_puerta_cerrar", transform.position, 0.6f * factor);
        }

        /// <summary>Susto: se cierra de golpe sola.</summary>
        public void SlamShut()
        {
            if (!_open) return;
            SetOpen(false, transform.position);
            HorrorAudio.PlayAt("sfx_puerta_cerrar", transform.position, 1f, 30f);
        }

        void SetOpen(bool open, Vector3 from)
        {
            _open = open;
            if (open)
            {
                // Se abre alejándose de quien empuja.
                float side = Vector3.Dot(from - _hinge.position, _hinge.parent.forward);
                _target = side > 0f ? 95f : -95f;
            }
            else _target = 0f;

            var run = GameManager.Instance != null ? GameManager.Instance.Escape : null;
            if (run != null)
            {
                if (open) run.OpenDoors.Add(Id);
                else run.OpenDoors.Remove(Id);
            }
        }

        void Update()
        {
            if (_hinge == null) return;
            if (!Mathf.Approximately(_angle, _target))
            {
                _angle = Mathf.MoveTowards(_angle, _target, 260f * Time.deltaTime);
                _hinge.localRotation = Quaternion.Euler(0f, _angle, 0f);
            }

            // El payaso abre de un empujón las puertas cerradas que tiene delante.
            if (_open) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            var center = transform.position;
            foreach (var c in gm.Clowns)
            {
                if (c == null) continue;
                var d = c.transform.position - center;
                // Solo un payaso de este piso (no el que pasa justo arriba o abajo).
                if (Mathf.Abs(d.y) > 2f) continue;
                d.y = 0f;
                if (d.sqrMagnitude < 1.8f * 1.8f)
                {
                    // Le cuesta abrirla: se queda un momento forcejeando (más en fácil).
                    var run = gm.Escape;
                    float pause = run == null ? 1.2f : run.Difficulty == Difficulty.Easy ? 2.2f : run.Difficulty == Difficulty.Hard ? 0.9f : 1.5f;
                    c.BlockedByDoor(pause);
                    SetOpen(true, c.transform.position);
                    HorrorAudio.PlayAt("sfx_puerta_abrir", center, 0.9f);
                    break;
                }
            }
        }
    }

    /// <summary>Objeto que se recoge (llaves, herramientas...). Brilla un poco para encontrarlo a oscuras.</summary>
    public class EscapeItemPickup : Interactable
    {
        public ItemState State;
        Vector3 _base;
        float _phase;

        public override string Prompt => Loc.F("Recoger: {0}", Loc.T(State != null ? State.Name : "objeto"));

        void Start()
        {
            _base = transform.position;
            _phase = Random.value * 6f;
        }

        void Update()
        {
            transform.position = _base + Vector3.up * (0.04f + Mathf.Sin((Time.time + _phase) * 2f) * 0.03f);
            transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
        }

        public override void Interact(PlayerController player)
        {
            var gm = GameManager.Instance;
            if (gm == null || State == null) return;
            gm.EscapePickup(this);
        }
    }

    /// <summary>Escalera o puerta que lleva a otra zona de la casa.</summary>
    public class AreaLinkDoor : Interactable
    {
        public AreaLink Link;

        public override string Prompt => Link != null ? Loc.T(Link.Prompt) : "";

        public override void Interact(PlayerController player)
        {
            if (Link != null && GameManager.Instance != null) GameManager.Instance.EscapeUseLink(Link);
        }
    }

    /// <summary>
    /// Puerta principal: la salida. Tiene tres cerraduras (ver <see cref="EscapePuzzles"/>):
    /// el candado de 3 números, el seguro que abre el aparato de la noche y la llave.
    /// </summary>
    public class FrontDoor : Interactable
    {
        float _rattleCooldown;

        public override string Prompt
        {
            get
            {
                var run = GameManager.Instance != null ? GameManager.Instance.Escape : null;
                if (run == null) return "Puerta principal";
                if (!run.FrontOpen) return "Puerta principal: tapiada esta noche";
                if (!run.CodeOpen) return "Candado de la puerta: escribir los 3 números";
                var missing = EscapePuzzles.Missing(run);
                if (missing.Count == 0) return "Abrir la puerta principal y escapar";
                return Loc.F("Puerta principal: falta {0}", EscapePuzzles.Join(missing));
            }
        }

        public override void Interact(PlayerController player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Escape == null) return;
            var run = gm.Escape;
            if (!run.FrontOpen)
            {
                if (Time.time < _rattleCooldown) return;
                _rattleCooldown = Time.time + 1.5f;
                NoiseSystem.Emit(transform.position, 14f, this);
                HorrorAudio.PlayAt("sfx_puerta_bloqueada", transform.position, 1f);
                GameUI.Toast("Esta noche la tapiaron con tablas. Mira en tu nota cuáles salidas están abiertas");
                return;
            }
            if (!run.CodeOpen)
            {
                EscapeUI.OpenPadlock(TryCode);
                return;
            }
            var missing = EscapePuzzles.Missing(run);
            if (missing.Count == 0)
            {
                gm.EscapeWin(EscapeExits.Front);
                return;
            }
            if (Time.time < _rattleCooldown) return;
            _rattleCooldown = Time.time + 1.5f;
            // Forcejear con la puerta hace mucho ruido.
            NoiseSystem.Emit(transform.position, 14f, this);
            HorrorAudio.PlayAt("sfx_puerta_bloqueada", transform.position, 1f);
            GameUI.Toast(Loc.F("No abre. Falta {0}", EscapePuzzles.Join(missing)));
        }

        void TryCode(string entered)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Escape == null) return;
            var run = gm.Escape;
            if (entered == run.Code)
            {
                run.CodeOpen = true;
                HorrorAudio.Play2D("sfx_candado", 1f);
                var missing = EscapePuzzles.Missing(run);
                GameUI.Toast(missing.Count == 0 ? Loc.T("¡El candado se abrió! Ya puedes salir") : Loc.F("¡El candado se abrió! Falta {0}", EscapePuzzles.Join(missing)));
            }
            else
            {
                HorrorAudio.Play2D("sfx_codigo_error", 0.9f);
                NoiseSystem.Emit(transform.position, 14f, this);
                GameUI.Toast("Ese no es el código. Busca los 3 papeles con números");
            }
        }
    }
}
