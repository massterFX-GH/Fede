using System.Collections;
using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.Player;
using Sotano6.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Dirige la partida: elige el escenario de cada piso, lo arma, coloca al jugador y a los payasos,
    /// lleva el objetivo y la energía, baja de piso y termina la partida cuando atrapan al jugador.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class GameManager : MonoBehaviour
    {
        /// <summary>
        /// Si la escena no tiene GameManager, se crea uno al pulsar Play.
        /// Así el juego arranca en cualquier escena, también en la SampleScene de la plantilla.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (FindAnyObjectByType<GameManager>() == null)
                new GameObject("Sotano6_Juego").AddComponent<GameManager>();
        }

        public enum GameState { Menu, Playing, Paused, Transition, GameOver }

        public static GameManager Instance { get; private set; }

        [Header("Escenarios (opcional): assets con el mismo id que los de ScenarioLibrary los reemplazan")]
        public ScenarioDefinition[] scenarioOverrides;

        [Header("Pruebas")]
        [Tooltip("0 = semilla al azar. Otro número = siempre los mismos pisos.")]
        public int debugSeed;
        [Tooltip("Piso con el que empieza la partida. 5 = la casa de Fede (prólogo).")]
        public int startDepth = MazeGenerator.FirstDepth;
        [Tooltip("Segundos de calma al empezar cada piso antes de que se muevan los payasos.")]
        public float graceSeconds = 6f;

        public GameState State { get; private set; } = GameState.Menu;
        public int Depth { get; private set; } = MazeGenerator.FirstDepth;
        public int BestDepth { get; private set; }
        public int RunSeed { get; private set; }
        public string CaughtBy { get; private set; }
        public PlayerController Player => _player;
        public List<ClownBrain> Clowns => _clowns; // lista (no interfaz) para que foreach no cree basura cada cuadro; no la modifiques desde fuera
        public BuiltFloor Floor => _floor;
        public ScenarioDefinition Scenario => _floor != null ? _floor.Scenario : null;
        public PowerGrid Power { get; private set; }
        public bool IsPrologue => Scenario != null && Scenario.objective == ObjectiveType.FindExit;

        /// <summary>Veces que el jugador se escondió en este piso: los payasos sospechan más de los casilleros.</summary>
        public int HidesThisFloor { get; private set; }
        public int ObjectiveDone { get; private set; }
        public int ObjectiveRequired { get; private set; }
        public int CarriedBalls { get; private set; }

        public string ObjectiveLabel
        {
            get
            {
                if (Scenario == null) return "";
                switch (Scenario.objective)
                {
                    case ObjectiveType.Fuses: return "Fusibles";
                    case ObjectiveType.Balls: return "Pelotas en el agujero";
                    case ObjectiveType.Candles: return "Velas encendidas";
                    default: return "Encuentra la salida";
                }
            }
        }

        public string ObjectiveHint
        {
            get
            {
                if (Scenario == null) return "";
                switch (Scenario.objective)
                {
                    case ObjectiveType.Fuses: return "Encuentra los fusibles y enciende el ascensor";
                    case ObjectiveType.Balls: return "Lleva las pelotas rojas y azules al agujero del escenario";
                    case ObjectiveType.Candles: return "Enciende las cuatro velas del templo";
                    default: return "Algo se mueve en la casa… busca el ropero de la entrada secreta";
                }
            }
        }

        const string BestKey = "sotano6_best_depth";

        PlayerController _player;
        BuiltFloor _floor;
        readonly List<ClownBrain> _clowns = new List<ClownBrain>();
        Transform _clownRoot;
        float _apparitionTimer;
        GameObject _apparition;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = Application.isMobilePlatform ? 30 : 60;

            if (GameInput.Instance == null) gameObject.AddComponent<GameInput>();
            if (GetComponent<GameUI>() == null) gameObject.AddComponent<GameUI>();
            if (GetComponent<TensionDirector>() == null) gameObject.AddComponent<TensionDirector>();
            Power = GetComponent<PowerGrid>();
            if (Power == null) Power = gameObject.AddComponent<PowerGrid>();
            if (GetComponent<HorrorPostFX>() == null) gameObject.AddComponent<HorrorPostFX>();

            // La escena de juego no lleva luz direccional: todo es oscuro salvo lámparas y linterna.
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) l.enabled = false;

            var playerGo = new GameObject("Fede");
            _player = playerGo.AddComponent<PlayerController>();
            _clownRoot = new GameObject("Payasos").transform;

            BestDepth = PlayerPrefs.GetInt(BestKey, MazeGenerator.FirstDepth);

            // De fondo del menú se arma un piso del sótano, sin payasos.
            RunSeed = Random.Range(1, int.MaxValue);
            Depth = MazeGenerator.FirstDepth + 1;
            BuildFloor(spawnClowns: false);
            State = GameState.Menu;
            SetCursorLocked(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            var input = GameInput.Instance;
            if (input == null) return;
            if (input.PausePressed && !GameUI.KeypadOpen)
            {
                if (State == GameState.Playing) Pause(true);
                else if (State == GameState.Paused) Pause(false);
            }

            // En PC, un clic vuelve a capturar el ratón si se perdió (por ejemplo tras Alt+Tab).
            if (State == GameState.Playing && !GameUI.KeypadOpen && !input.TouchMode && Cursor.lockState != CursorLockMode.Locked && ClickedThisFrame())
                SetCursorLocked(true);

            if (State == GameState.Playing && IsPrologue) UpdateApparitions();
        }

        static bool ClickedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            return m != null && m.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        // ---------- Partida ----------

        public void StartRun()
        {
            Time.timeScale = 1f;
            Depth = Mathf.Max(MazeGenerator.FirstDepth, startDepth);
            RunSeed = debugSeed != 0 ? debugSeed : Random.Range(1, int.MaxValue);
            BuildFloor(spawnClowns: true);
            State = GameState.Playing;
            SetCursorLocked(true);
            GameUI.Toast(ObjectiveHint);
        }

        public void Pause(bool paused)
        {
            State = paused ? GameState.Paused : GameState.Playing;
            Time.timeScale = paused ? 0f : 1f;
            SetCursorLocked(!paused);
        }

        public void BackToMenu()
        {
            Time.timeScale = 1f;
            State = GameState.Menu;
            SetCursorLocked(false);
            Depth = MazeGenerator.FirstDepth + 1;
            BuildFloor(spawnClowns: false);
        }

        void BuildFloor(bool spawnClowns)
        {
            if (_floor != null) Destroy(_floor.Root);
            foreach (var c in _clowns) if (c != null) Destroy(c.gameObject);
            _clowns.Clear();
            if (_apparition != null) Destroy(_apparition);

            var scenario = ScenarioLibrary.For(Depth, scenarioOverrides);
            int seed = unchecked(RunSeed + Depth * 1013);
            var layout = MazeGenerator.Generate(seed, Depth, scenario);
            _floor = FloorBuilder.Build(layout, scenario);

            HidesThisFloor = 0;
            CarriedBalls = 0;
            ObjectiveDone = 0;
            ObjectiveRequired = scenario.objective == ObjectiveType.Candles
                ? (layout.Arena.width > 0 ? 4 : layout.ObjectiveItems.Count)
                : layout.ObjectiveItems.Count;
            if (scenario.objective == ObjectiveType.FindExit) ObjectiveRequired = 0;
            _apparitionTimer = 8f;

            // Energía: empieza más baja cuanto más hondo. La casa no tiene contador.
            int level = Mathf.Max(0, Depth - 6);
            Power.ResetForFloor(Mathf.Clamp(0.75f - level * 0.01f, 0.45f, 0.75f), enabled: !IsPrologue);
            Power.drainPerSecond = 0.0035f + level * 0.00008f;

            // El jugador mira hacia una salida de su celda.
            float yaw = 0f;
            foreach (var d in DirUtil.Cardinals)
                if (layout.IsOpen(layout.Spawn, d))
                {
                    var f = DirUtil.Forward(d);
                    yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                    break;
                }
            _player.Teleport(FloorBuilder.CellCenter(layout.Spawn) + Vector3.up * 0.05f, yaw);

            if (spawnClowns && scenario.hasClowns) SpawnClowns(layout, scenario);
            GetComponent<TensionDirector>().ResetForFloor();
        }

        void SpawnClowns(FloorLayout layout, ScenarioDefinition scenario)
        {
            int count = Mathf.Clamp(1 + (Depth - 6) / 3, 1, 5);
            var rng = new System.Random(layout.Seed ^ 0xC10C);
            var cells = new List<Vector2Int>(layout.ClownSpawns);
            var ids = scenario.clowns != null && scenario.clowns.Length > 0 ? scenario.clowns : new[] { "Duffy" };
            for (int i = 0; i < count && cells.Count > 0; i++)
            {
                int idx = rng.Next(cells.Count);
                var cell = cells[idx];
                cells.RemoveAt(idx);

                // El primero es siempre el payaso propio del escenario (en el show, Beta).
                var profile = ClownProfile.Get(i == 0 ? ids[0] : ids[rng.Next(ids.Length)]);
                var go = profile.Spawn(FloorBuilder.CellCenter(cell), _clownRoot);
                var brain = go.AddComponent<ClownBrain>();
                brain.Init(layout, _player, profile, graceSeconds + i * 2.5f);
                _clowns.Add(brain);
            }
        }

        /// <summary>Prólogo: no hay persecución, pero algo aparece al fondo de los pasillos.</summary>
        void UpdateApparitions()
        {
            if (_apparition != null) return;
            _apparitionTimer -= Time.deltaTime;
            if (_apparitionTimer > 0f) return;
            _apparitionTimer = Random.Range(14f, 24f);

            var layout = _floor.Layout;
            var from = FloorBuilder.WorldToCell(_player.transform.position);
            if (!layout.InBounds(from)) return;
            var dist = layout.DistanceMap(from);
            var options = new List<Vector2Int>();
            for (int x = 0; x < layout.Width; x++)
                for (int y = 0; y < layout.Height; y++)
                    if (dist[x, y] >= 3 && dist[x, y] <= 6) options.Add(new Vector2Int(x, y));
            if (options.Count == 0) return;
            var cell = options[Random.Range(0, options.Count)];
            _apparition = ClownProfile.Get("Duffy").Spawn(FloorBuilder.CellCenter(cell), _floor.Root.transform);
            _apparition.AddComponent<Apparition>();
        }

        // ---------- Objetivos ----------

        public void CollectFuse()
        {
            ObjectiveDone++;
            Power.Add(0.2f);
            if (ObjectiveDone >= ObjectiveRequired) PowerExit("¡El ascensor tiene energía! Vuelve y baja");
            else GameUI.Toast($"Fusible {ObjectiveDone}/{ObjectiveRequired} (+energía)");
        }

        public void CollectBall()
        {
            CarriedBalls++;
            GameUI.Toast($"Llevas {CarriedBalls} pelota(s): llévalas al agujero del escenario");
        }

        public void DepositBalls()
        {
            ObjectiveDone += CarriedBalls;
            CarriedBalls = 0;
            // El público invisible "grita": hace ruido en el centro.
            NoiseSystem.Emit(_floor.Hole != null ? _floor.Hole.transform.position : _player.transform.position, 20f, this);
            if (ObjectiveDone >= ObjectiveRequired) PowerExit("¡Ganaste el juego del show! El ascensor se abrió");
            else GameUI.Toast($"Pelotas {ObjectiveDone}/{ObjectiveRequired}");
        }

        public void LightCandle()
        {
            ObjectiveDone++;
            if (ObjectiveDone >= ObjectiveRequired) PowerExit("Las velas están encendidas… el ascensor despertó");
            else GameUI.Toast($"Vela {ObjectiveDone}/{ObjectiveRequired}");
        }

        void PowerExit(string message)
        {
            _floor.Elevator.SetPowered(true);
            Power.Add(0.1f);
            GameUI.Toast(message);
            if (!string.IsNullOrEmpty(_floor.Layout.Code))
                GameUI.Toast("El ascensor pide un código de 3 cifras. Graba con el celular (R) para ver marcas ocultas");

            // Los payasos no son tontos: el más cercano va a vigilar el ascensor.
            var exit = _floor.Elevator.transform.position;
            ClownBrain nearest = null;
            float best = float.MaxValue;
            foreach (var c in _clowns)
            {
                if (c == null || c.Current == ClownBrain.State.Chase) continue;
                float d = (c.transform.position - exit).sqrMagnitude;
                if (d < best) { best = d; nearest = c; }
            }
            if (nearest != null)
            {
                nearest.Guard(exit, 25f);
                HorrorAudio.PlayAt(HorrorAudio.Clip.Laugh, nearest.transform.position, 0.8f);
            }
        }

        public void SpawnBalloonTrap(Vector3 position)
        {
            if (_floor == null) return;
            var cell = FloorBuilder.WorldToCell(position);
            if (!_floor.Layout.InBounds(cell)) return;
            FloorBuilder.BuildBalloonTrap(FloorBuilder.CellCenter(cell), _floor.Root.transform);
        }

        public void Descend()
        {
            if (State != GameState.Playing) return;
            StartCoroutine(DescendRoutine());
        }

        IEnumerator DescendRoutine()
        {
            State = GameState.Transition;
            HorrorAudio.Play2D(HorrorAudio.Clip.Generator, 0.6f);
            yield return GameUI.Fade(1f, 0.8f);
            Depth++;
            if (Depth > BestDepth)
            {
                BestDepth = Depth;
                PlayerPrefs.SetInt(BestKey, BestDepth);
                PlayerPrefs.Save();
            }
            BuildFloor(spawnClowns: true);
            State = GameState.Playing;
            GameUI.ShowTitle($"PISO -{Depth}", Scenario.displayName);
            GameUI.Toast(ObjectiveHint);
            yield return GameUI.Fade(0f, 0.8f);
        }

        public void PlayerCaught(ClownBrain clown)
        {
            if (State != GameState.Playing) return;
            State = GameState.GameOver;
            CaughtBy = clown != null && clown.profile != null ? clown.profile.displayName : "un payaso";
            SetCursorLocked(false);
            GameUI.Jumpscare(clown);
        }

        public void OnPlayerHid(HidingSpot spot)
        {
            HidesThisFloor++;
            // Si un payaso lo vio entrar hace un instante, sabe dónde está.
            foreach (var c in _clowns)
                if (c != null && Time.time - c.LastSawPlayerTime < 0.8f)
                    c.GoCheckHidingSpot(spot);
        }

        public void AlertClowns(ClownBrain source, Vector3 position, float radius)
        {
            bool sourceChasing = source != null && source.Current == ClownBrain.State.Chase;
            foreach (var c in _clowns)
            {
                if (c == null || c == source) continue;
                if ((c.transform.position - source.transform.position).sqrMagnitude > radius * radius) continue;
                // Si otro ya lo persigue, este intenta cortarle el paso por el otro lado.
                if (sourceChasing) c.Flank(position, source.transform.position);
                else c.Investigate(position);
            }
        }

        public void SetCursorLocked(bool locked)
        {
            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            Cursor.lockState = locked && !touch ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked || touch;
        }
    }
}
