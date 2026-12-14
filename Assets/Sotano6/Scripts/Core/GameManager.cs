using System.Collections;
using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.Player;
using Sotano6.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Dirige la partida: arma cada piso, coloca al jugador y a los payasos, cuenta fusibles,
    /// baja de piso y termina la partida cuando atrapan al jugador.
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

        [Header("Biomas por profundidad: -6 a -9, -10 a -19, -20 a -29, -30 en adelante")]
        public ModuleCatalog[] biomeKits = new ModuleCatalog[4];

        [Header("Payasos (si está vacío se usa Duffy provisional)")]
        public ClownProfile[] clownProfiles;

        [Header("Pruebas")]
        [Tooltip("0 = semilla al azar. Otro número = siempre los mismos pisos.")]
        public int debugSeed;
        [Tooltip("Segundos de calma al empezar cada piso antes de que se muevan los payasos.")]
        public float graceSeconds = 6f;

        public GameState State { get; private set; } = GameState.Menu;
        public int Depth { get; private set; } = MazeGenerator.FirstDepth;
        public int BestDepth { get; private set; }
        public int FusesCollected { get; private set; }
        public int FusesRequired { get; private set; }
        public int RunSeed { get; private set; }
        public string CaughtBy { get; private set; }
        public PlayerController Player => _player;
        public IReadOnlyList<ClownBrain> Clowns => _clowns;
        public BuiltFloor Floor => _floor;

        const string BestKey = "sotano6_best_depth";

        PlayerController _player;
        BuiltFloor _floor;
        readonly List<ClownBrain> _clowns = new List<ClownBrain>();
        Transform _clownRoot;
        ClownProfile _fallbackClown;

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

            // La escena de juego no lleva luz direccional: todo es oscuro salvo lámparas y linterna.
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) l.enabled = false;

            var playerGo = new GameObject("Fede");
            _player = playerGo.AddComponent<PlayerController>();
            _clownRoot = new GameObject("Payasos").transform;

            BestDepth = PlayerPrefs.GetInt(BestKey, MazeGenerator.FirstDepth);

            // De fondo del menú se arma un piso sin payasos.
            RunSeed = Random.Range(1, int.MaxValue);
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
            if (input.PausePressed)
            {
                if (State == GameState.Playing) Pause(true);
                else if (State == GameState.Paused) Pause(false);
            }

            // En PC, un clic vuelve a capturar el ratón si se perdió (por ejemplo tras Alt+Tab).
            if (State == GameState.Playing && !input.TouchMode && Cursor.lockState != CursorLockMode.Locked && ClickedThisFrame())
                SetCursorLocked(true);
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
            Depth = MazeGenerator.FirstDepth;
            RunSeed = debugSeed != 0 ? debugSeed : Random.Range(1, int.MaxValue);
            BuildFloor(spawnClowns: true);
            State = GameState.Playing;
            SetCursorLocked(true);
            GameUI.Toast("Encuentra los fusibles y enciende el ascensor");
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
            BuildFloor(spawnClowns: false);
        }

        void BuildFloor(bool spawnClowns)
        {
            if (_floor != null) Destroy(_floor.Root);
            foreach (var c in _clowns) if (c != null) Destroy(c.gameObject);
            _clowns.Clear();

            int seed = unchecked(RunSeed + Depth * 1013);
            var layout = MazeGenerator.Generate(seed, Depth);
            _floor = FloorBuilder.Build(layout, KitFor(Depth));

            FusesRequired = layout.Fuses.Count;
            FusesCollected = 0;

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

            if (spawnClowns) SpawnClowns(layout);
            GetComponent<TensionDirector>().ResetForFloor();
        }

        void SpawnClowns(FloorLayout layout)
        {
            int count = Mathf.Min(1 + (Depth - MazeGenerator.FirstDepth) / 3, 5);
            var rng = new System.Random(layout.Seed ^ 0xC10C);
            var cells = new List<Vector2Int>(layout.ClownSpawns);
            for (int i = 0; i < count && cells.Count > 0; i++)
            {
                int idx = rng.Next(cells.Count);
                var cell = cells[idx];
                cells.RemoveAt(idx);

                var profile = PickProfile(rng);
                var go = profile.Spawn(FloorBuilder.CellCenter(cell), _clownRoot);
                var brain = go.AddComponent<ClownBrain>();
                brain.Init(layout, _player, profile, graceSeconds + i * 2.5f);
                _clowns.Add(brain);
            }
        }

        ClownProfile PickProfile(System.Random rng)
        {
            if (clownProfiles != null && clownProfiles.Length > 0)
            {
                var p = clownProfiles[rng.Next(clownProfiles.Length)];
                if (p != null) return p;
            }
            if (_fallbackClown == null) _fallbackClown = ClownProfile.CreateDuffy();
            return _fallbackClown;
        }

        ModuleCatalog KitFor(int depth)
        {
            if (biomeKits == null || biomeKits.Length == 0) return null;
            int band = depth < 10 ? 0 : depth < 20 ? 1 : depth < 30 ? 2 : 3;
            band = Mathf.Min(band, biomeKits.Length - 1);
            return biomeKits[band];
        }

        // ---------- Eventos del juego ----------

        public void CollectFuse(Fuse fuse)
        {
            FusesCollected++;
            if (FusesCollected >= FusesRequired)
            {
                _floor.Elevator.SetPowered(true);
                GameUI.Toast("¡El ascensor tiene energía! Vuelve y baja");
            }
            else
            {
                GameUI.Toast($"Fusible {FusesCollected}/{FusesRequired}");
            }
        }

        public void Descend()
        {
            if (State != GameState.Playing) return;
            StartCoroutine(DescendRoutine());
        }

        IEnumerator DescendRoutine()
        {
            State = GameState.Transition;
            yield return GameUI.Fade(1f, 0.6f);
            Depth++;
            if (Depth > BestDepth)
            {
                BestDepth = Depth;
                PlayerPrefs.SetInt(BestKey, BestDepth);
                PlayerPrefs.Save();
            }
            BuildFloor(spawnClowns: true);
            State = GameState.Playing;
            GameUI.Toast($"Piso -{Depth}");
            yield return GameUI.Fade(0f, 0.6f);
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
            // Si un payaso lo vio entrar hace un instante, sabe dónde está.
            foreach (var c in _clowns)
                if (c != null && Time.time - c.LastSawPlayerTime < 0.8f)
                    c.GoCheckHidingSpot(spot);
        }

        public void AlertClowns(ClownBrain source, Vector3 position, float radius)
        {
            foreach (var c in _clowns)
            {
                if (c == null || c == source) continue;
                if ((c.transform.position - source.transform.position).sqrMagnitude <= radius * radius)
                    c.Investigate(position);
            }
        }

        void SetCursorLocked(bool locked)
        {
            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            Cursor.lockState = locked && !touch ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked || touch;
        }
    }
}
