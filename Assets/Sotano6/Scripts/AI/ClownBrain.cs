using System.Collections.Generic;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// IA de los payasos. Estados comunes: patrulla, sospecha, búsqueda, persecución, revisar escondites,
    /// vigilar el ascensor y emboscada. Además:
    /// - predicen hacia dónde corres cuando te pierden de vista;
    /// - cuando uno te persigue, los que llegan por el aviso intentan cortarte el paso por otro lado;
    /// - abren casilleros mientras buscan, más a menudo cuanto más te escondes;
    /// - cada uno tiene su regla propia (ver <see cref="ClownRule"/>).
    /// </summary>
    public partial class ClownBrain : MonoBehaviour
    {
        public enum State { Waiting, Patrol, Suspicious, Search, Chase, GoToHiding, CheckLocker, Guard, Ambush, Stalk, Travel }

        public ClownProfile profile;
        public State Current { get; private set; } = State.Waiting;
        public float LastSawPlayerTime { get; private set; } = -999f;

        /// <summary>Si vio al jugador hace un instante.</summary>
        public bool CanSeeNow => Time.time - LastSawPlayerTime < 0.2f;

        FloorLayout _layout;
        PlayerController _player;
        readonly List<Vector2Int> _path = new List<Vector2Int>();
        int _pathIndex;
        Vector3 _target;
        Vector3 _lastKnown;
        Vector3 _prevSeenPos;
        Vector3 _playerVel;
        float _stateTimer;
        float _repathTimer;
        float _waitUntil;
        int _searchHops;
        HidingSpot _spotTarget;
        float _ruleTimer;
        float _unseenByPlayer;
        float _stepTimer;
        AudioSource _voice;
        AudioSource _feet;
        float _vocalTimer;

        public void Init(FloorLayout layout, PlayerController player, ClownProfile clownProfile, float waitSeconds)
        {
            _layout = layout;
            _player = player;
            profile = clownProfile;
            _waitUntil = Time.time + waitSeconds;
            Current = State.Waiting;
            _ruleTimer = Random.Range(15f, 30f);
            _voice = HorrorAudio.Make3DSource(gameObject, 22f);
            _feet = HorrorAudio.Make3DSource(gameObject, 18f);
            _feet.loop = true;
            _vocalTimer = Random.Range(10f, 25f);
            InitStalk();
            InitPersonality();
        }

        void OnEnable() => NoiseSystem.OnNoise += HandleNoise;
        void OnDisable() => NoiseSystem.OnNoise -= HandleNoise;

        /// <summary>Modo escape y el jugador está en otra zona (o el payaso va por una escalera).</summary>
        bool ElsewhereInHouse
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.EscapeActive && !string.IsNullOrEmpty(AreaId) && !SameAreaAsPlayer;
            }
        }

        float SpeedMul => GameManager.Instance != null && GameManager.Instance.Power != null && GameManager.Instance.Power.Blackout ? 1.15f : 1f;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameManager.GameState.Playing || _layout == null)
            {
                if (_feet != null && _feet.isPlaying) _feet.Pause();
                return;
            }

            // Tiempo detenido (leyendo la primera nota): nadie se mueve ni atrapa.
            if (gm.EscapeTimeStopped)
            {
                _waitUntil += Time.deltaTime;
                if (_feet != null && _feet.isPlaying) _feet.Pause();
                return;
            }

            if (Current == State.Waiting)
            {
                if (Time.time >= _waitUntil) StartPatrol();
                return;
            }

            // Se topó con una puerta cerrada: tarda en abrirla (cerrar puertas sirve para escapar).
            if (Time.time < _doorPauseUntil)
            {
                TickSeenTimer(!ElsewhereInHouse && !Crossing && CanSeePlayer());
                UpdateHeadLook(false);
                return;
            }

            // En la casa armada solo ve al jugador si están en la misma zona (no a través de losas ni escaleras).
            bool sees = !ElsewhereInHouse && !Crossing && CanSeePlayer();
            // Mientras se mete a su rincón va sigiloso: solo se lanza si estás cerca (TickStalk lo revisa).
            if (sees && Current == State.Stalk && !_stalkArrived) sees = false;
            TickSeenTimer(sees);
            if (sees)
            {
                var pos = _player.transform.position;
                float dt = Mathf.Max(Time.deltaTime, 0.001f);
                if (Time.time - LastSawPlayerTime < 0.3f)
                    _playerVel = Vector3.Lerp(_playerVel, (pos - _prevSeenPos) / dt, 0.2f);
                _prevSeenPos = pos;

                if (Current != State.Chase && Current != State.GoToHiding)
                {
                    OnSpotted(Current == State.Stalk);
                    float radius = profile.rule == ClownRule.Summon ? 999f : profile.alertRadius;
                    gm.AlertClowns(this, pos, radius);
                }
                LastSawPlayerTime = Time.time;
                _lastKnown = pos;
                if (Current != State.GoToHiding && Current != State.CheckLocker) SetState(State.Chase);
            }

            switch (Current)
            {
                case State.Patrol: TickPatrol(); break;
                case State.Suspicious: if (FollowPath(profile.investigateSpeed)) StartSearch(_target); break;
                case State.Search: if (!Raging) TickSearch(); break;
                case State.Chase: TickChase(sees); break;
                case State.GoToHiding: TickSpot(alwaysCatch: true); break;
                case State.CheckLocker: TickSpot(alwaysCatch: false); break;
                case State.Guard: TickGuard(); break;
                case State.Ambush: TickAmbush(); break;
                case State.Stalk: TickStalk(); break;
                case State.Travel: TickTravel(); break;
            }

            TickRule();
            TickPersonality();
            TickFootsteps();
            UpdateHeadLook(sees);
            TickErratic();
            TickStoop();
            TryCatch();
        }

        float _doorPauseUntil;

        /// <summary>Una puerta cerrada lo detiene un momento mientras la abre de un empujón.</summary>
        public void BlockedByDoor(float seconds)
        {
            _doorPauseUntil = Mathf.Max(_doorPauseUntil, Time.time + seconds);
        }

        ClownAnimator _animCache;
        bool _animLooked;

        /// <summary>Mientras te ve, gira la cabeza siguiéndote.</summary>
        void UpdateHeadLook(bool sees)
        {
            if (!_animLooked) { _animCache = GetComponent<ClownAnimator>(); _animLooked = true; }
            if (_animCache == null) return;
            _animCache.LookTarget = sees && _player != null && (Current == State.Chase || Current == State.Stalk) ? _player.HeadPosition : (Vector3?)null;
            // Acechando va agachado (toma Stalk_crouch).
            _animCache.Stalking = Current == State.Stalk;
            _animCache.ForceRun = profile.floatWhenSeen && (Current == State.Chase || CanSeeNow);
        }

        // ---------- Estados ----------

        void SetState(State s)
        {
            if (Current == s) return;
            if (s != State.Chase) _fastChase = false;
            // 19 dic (iPhone: "los payasos están parados aunque me vean"): la pausa de mirarte es solo la primera vez.
            // Si te vuelve a ver poco después de haberte visto, ya no se queda quieto: va rápido por ti.
            else if (profile != null && profile.stareTime > 0f && Time.time - _lastEncounter < RecentEncounter) _fastChase = true;
            Current = s;
            _stateTimer = 0f;
            _repathTimer = 0f;
        }

        void StartPatrol()
        {
            SetState(State.Patrol);
            PathTo(Center(GridPath.RandomCell(_layout)));
        }

        void TickPatrol()
        {
            if (TryStartStalk()) return;
            if (TryRoam()) return;
            if (FollowPath(profile.patrolSpeed)) PathTo(Center(GridPath.RandomCell(_layout)));
        }

        /// <summary>Oyó o le avisaron de algo: va a mirar.</summary>
        public void Investigate(Vector3 point)
        {
            if (ElsewhereInHouse) return;
            if (Current == State.Chase || Current == State.GoToHiding || Current == State.CheckLocker || Current == State.Waiting) return;
            SetState(State.Suspicious);
            PathTo(point);
        }

        /// <summary>
        /// Otro payaso persigue al jugador: este intenta cortarle el paso llegando por el lado contrario.
        /// </summary>
        public void Flank(Vector3 playerPos, Vector3 chaserPos)
        {
            if (ElsewhereInHouse) return;
            if (Current == State.Chase || Current == State.GoToHiding || Current == State.CheckLocker || Current == State.Waiting) return;
            var pc = Cell(playerPos);
            var fromChaser = _layout.DistanceMap(Cell(chaserPos));
            var best = pc;
            int bestScore = int.MinValue;
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    var c = pc + new Vector2Int(dx, dy);
                    if (!_layout.InBounds(c) || fromChaser[c.x, c.y] < 0) continue;
                    int score = fromChaser[c.x, c.y] - (Mathf.Abs(dx) + Mathf.Abs(dy));
                    if (score > bestScore) { bestScore = score; best = c; }
                }
            SetState(State.Suspicious);
            PathTo(Center(best));
        }

        /// <summary>El director lo saca de una persecución para dar un respiro.</summary>
        public void ForceInvestigate(Vector3 point)
        {
            if (Current == State.GoToHiding || Current == State.CheckLocker) return;
            SetState(State.Suspicious);
            PathTo(point);
        }

        /// <summary>Se queda vigilando un punto (por ejemplo, el ascensor cuando ya tiene energía).</summary>
        public void Guard(Vector3 point, float seconds)
        {
            if (Current == State.Chase || Current == State.GoToHiding || Current == State.CheckLocker) return;
            SetState(State.Guard);
            _stateTimer = -seconds;
            PathTo(point);
        }

        void TickGuard()
        {
            _stateTimer += Time.deltaTime;
            if (FollowPath(profile.investigateSpeed))
                transform.Rotate(0f, 40f * Time.deltaTime, 0f); // mira alrededor
            if (_stateTimer >= 0f) StartPatrol();
        }

        void StartSearch(Vector3 around)
        {
            SetState(State.Search);
            _lastKnown = around;
            _searchHops = profile.searchHops;
            NextSearchHop();
        }

        void NextSearchHop()
        {
            var c = Cell(_lastKnown);
            for (int i = 0; i < 6; i++)
            {
                var candidate = c + new Vector2Int(Random.Range(-2, 3), Random.Range(-2, 3));
                if (!_layout.InBounds(candidate)) continue;
                PathTo(Center(candidate));
                return;
            }
            PathTo(Center(c));
        }

        void TickSearch()
        {
            if (!FollowPath(profile.investigateSpeed)) return;

            // Al llegar a cada punto puede abrir un escondite cercano.
            var gm = GameManager.Instance;
            float chance = Mathf.Min(0.8f, profile.lockerCheckChance + 0.1f * gm.HidesThisFloor);
            if (Random.value < chance)
            {
                var spot = NearestHidingSpot(8f);
                if (spot != null)
                {
                    CheckLocker(spot);
                    return;
                }
            }

            _searchHops--;
            if (_searchHops <= 0) StartPatrol();
            else NextSearchHop();
        }

        HidingSpot NearestHidingSpot(float maxDistance)
        {
            HidingSpot best = null;
            float bestD = maxDistance * maxDistance;
            var floor = HomeFloor ?? GameManager.Instance.Floor;
            foreach (var s in floor.HidingSpots)
            {
                if (s == null) continue;
                float d = (s.viewPoint.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        void TickChase(bool sees)
        {
            _stateTimer += Time.deltaTime;
            if (sees) { _stateTimer = 0f; _lastEncounter = Time.time; }

            if (_stateTimer > profile.loseSightTime)
            {
                // Lo perdió: busca donde cree que fue, no donde lo vio.
                var predicted = _lastKnown + Vector3.ClampMagnitude(_playerVel, 6f) * profile.predictionSeconds;
                var cell = Cell(predicted);
                if (!_layout.InBounds(cell)) predicted = _lastKnown;
                StartSearch(predicted);
                return;
            }

            // Modo escape (pedido del usuario): al verte se queda quieto mirándote, girando la cabeza, unos 2 s.
            // Si te deja de ver, va caminando lento a buscarte; si te sigue viendo, camina rápido hacia ti.
            if (profile.stareTime > 0f && !_fastChase)
            {
                var to = Flat(_player.transform.position - transform.position);
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized), 60f * Time.deltaTime);
                if (!sees && _stateTimer > 1.2f) StartSearch(_lastKnown);
                return;
            }

            // Pedido del usuario: aunque te vea camina lento; si te ve más de 2 s seguidos, camina rápido.
            float speed = ChaseWalkSpeed * SpeedMul;
            if (profile.stareTime > 0f)
            {
                // Nunca más rápido que tu carrera (ni con apagón) ni que lo que su animación aguanta sin patinar.
                if (_player != null) speed = Mathf.Min(speed, _player.runSpeed * 0.9f);
                if (!_animLooked) { _animCache = GetComponent<ClownAnimator>(); _animLooked = true; }
                if (_animCache != null) speed = Mathf.Min(speed, _animCache.MaxNaturalSpeed);
            }
            var flatDist = Flat(_player.transform.position - transform.position).magnitude;
            if (sees && flatDist < 7f)
            {
                Steer(Flat(_player.transform.position - transform.position).normalized, speed);
                return;
            }

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                var aim = _lastKnown + Vector3.ClampMagnitude(_playerVel, 6f) * Mathf.Min(_stateTimer, profile.predictionSeconds);
                if (!_layout.InBounds(Cell(aim))) aim = _lastKnown;
                PathTo(aim);
                _repathTimer = 0.4f;
            }
            // Llegó a donde te vio por última vez y ya no te ve: no se queda ahí parado (antes esperaba
            // loseSightTime, 3 s, quieto): sigue buscando hacia donde cree que fuiste.
            if (FollowPath(speed) && !sees && _stateTimer > 0.3f)
            {
                var predicted = _lastKnown + Vector3.ClampMagnitude(_playerVel, 6f) * profile.predictionSeconds;
                StartSearch(_layout.InBounds(Cell(predicted)) ? predicted : _lastKnown);
            }
        }

        /// <summary>Segundos en los que, si te vuelve a ver, ya no se detiene a mirarte (ver SetState).</summary>
        const float RecentEncounter = 15f;
        float _lastEncounter = -999f;

        /// <summary>Vio al jugador meterse en el escondite: va a sacarlo.</summary>
        public void GoCheckHidingSpot(HidingSpot spot)
        {
            if (ElsewhereInHouse) return;
            _spotTarget = spot;
            SetState(State.GoToHiding);
            PathTo(spot.viewPoint.position + spot.viewPoint.forward * 0.8f);
        }

        /// <summary>Va a abrir un escondite por si acaso.</summary>
        public void CheckLocker(HidingSpot spot)
        {
            if (Current == State.GoToHiding) return;
            _spotTarget = spot;
            SetState(State.CheckLocker);
            PathTo(spot.viewPoint.position + spot.viewPoint.forward * 0.8f);
        }

        /// <summary>Payaso que va hacia el casillero donde está escondido el jugador (para el aviso en pantalla).</summary>
        public bool IsComingFor(HidingSpot spot) =>
            spot != null && _spotTarget == spot && (Current == State.GoToHiding || Current == State.CheckLocker);

        void TickSpot(bool alwaysCatch)
        {
            if (_spotTarget == null)
            {
                StartSearch(transform.position);
                return;
            }

            if (_stateTimer <= 0f)
            {
                bool arrived = FollowPath(alwaysCatch ? profile.chaseSpeed : profile.investigateSpeed) ||
                               Flat(_spotTarget.viewPoint.position - transform.position).magnitude < 1.4f;
                if (!arrived) return;
                _stateTimer = 0.0001f; // empieza a "abrir"
                transform.rotation = Quaternion.LookRotation(Flat(_spotTarget.viewPoint.position - transform.position));
                return;
            }

            // Tarda un momento en abrir: el jugador lo ve venir por la rendija.
            _stateTimer += Time.deltaTime;
            if (_stateTimer < 1.3f) return;

            bool playerInside = _player.IsHidden && _player.HiddenIn == _spotTarget;
            if (playerInside && (alwaysCatch || !_player.HoldingBreath))
            {
                Catch();
                return;
            }

            _spotTarget = null;
            StartSearch(transform.position);
        }

        void TickAmbush()
        {
            _stateTimer += Time.deltaTime;
            transform.Rotate(0f, 25f * Mathf.Sin(Time.time) * Time.deltaTime, 0f);
            if (_stateTimer > 15f) StartPatrol();
        }

        // ---------- Reglas propias ----------

        void TickRule()
        {
            _ruleTimer -= Time.deltaTime;
            // Modo escape: todos (menos Colorín, que ya deja globos) van dejando trampas al patrullar.
            if (Current == State.Patrol && profile.rule != ClownRule.Balloons && GameManager.Instance != null)
                GameManager.Instance.EscapeTrapTick(this);
            switch (profile.rule)
            {
                case ClownRule.Mimic:
                    if (Current == State.Patrol && _ruleTimer <= 0f)
                    {
                        _ruleTimer = Random.Range(25f, 40f);
                        // Imita a un amigo del Club que no eres tú, y te llama por tu nombre.
                        var run = GameManager.Instance != null ? GameManager.Instance.Escape : null;
                        var me = run != null ? run.Character : null;
                        var all = Sotano6.Escape.Characters.All;
                        var friend = all[Random.Range(0, all.Length)];
                        if (me != null && friend.Id == me.Id) friend = all[(System.Array.IndexOf(all, friend) + 1) % all.Length];
                        HorrorAudio.PlayOn(_voice, HorrorAudio.Clip.Mimic, 1f);
                        Caption("Una voz te llama", 30f, 3f);
                        if (!ElsewhereInHouse && Vector3.Distance(transform.position, _player.transform.position) < 30f)
                            GameUI.Toast(Loc.F("«¡{0}! ¡Por acá!»  …suena como {1}", me != null ? me.Name : "Fede", friend.Name));
                        SetState(State.Ambush);
                    }
                    break;

                case ClownRule.Teleport:
                    if (IsVisibleToPlayer()) _unseenByPlayer = 0f;
                    else _unseenByPlayer += Time.deltaTime;
                    if ((Current == State.Patrol || Current == State.Search) && _unseenByPlayer > 12f &&
                        Flat(_player.transform.position - transform.position).magnitude > 16f)
                    {
                        _unseenByPlayer = 0f;
                        TeleportNearPlayer();
                    }
                    break;

                case ClownRule.Telekinesis:
                    if ((Current == State.Patrol || Current == State.Search) && _ruleTimer <= 0f && SameAreaAsPlayer &&
                        Flat(_player.transform.position - transform.position).magnitude < 22f)
                    {
                        _ruleTimer = Random.Range(22f, 38f);
                        GameManager.Instance.EscapeTelekinesis(this);
                    }
                    break;

                case ClownRule.Balloons:
                    if (Current == State.Patrol && _ruleTimer <= 0f)
                    {
                        _ruleTimer = 18f;
                        GameManager.Instance.SpawnBalloonTrapFor(this);
                    }
                    break;
            }
        }

        void TeleportNearPlayer()
        {
            var pc = Cell(_player.transform.position);
            for (int i = 0; i < 12; i++)
            {
                var c = pc + new Vector2Int(Random.Range(-5, 6), Random.Range(-5, 6));
                if (!_layout.InBounds(c)) continue;
                int manhattan = Mathf.Abs(c.x - pc.x) + Mathf.Abs(c.y - pc.y);
                if (manhattan < 3) continue;
                var pos = Center(c);
                if (PlayerCouldSee(pos + Vector3.up * 1.5f)) continue;
                transform.position = pos;
                HorrorAudio.PlayOn(_voice, HorrorAudio.Clip.Laugh, 0.7f);
                Caption("Risa de payaso", 30f, 3f);
                StartSearch(pos);
                return;
            }
        }

        // ---------- Sentidos ----------

        bool CanSeePlayer()
        {
            if (_player == null || _player.IsHidden) return false;

            var eye = transform.position + Vector3.up * profile.eyeHeight * profile.scale;
            var head = _player.HeadPosition;
            var toPlayer = head - eye;
            float dist = toPlayer.magnitude;

            float range = profile.sightRange;
            if (_player.FlashlightOn) range += profile.flashlightBonus;
            else
            {
                range *= profile.darkSightMul;
                if (_player.IsCrouching) range *= 0.5f;
            }
            if (dist > range) return false;

            bool veryClose = dist < 2.5f;
            if (!veryClose && Vector3.Angle(transform.forward, Flat(toPlayer)) > profile.sightHalfAngle) return false;

            if (Physics.Raycast(eye, toPlayer / dist, out var hit, dist + 0.5f, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerController>() == _player;
            // El rayo no choca con el CharacterController del jugador: si nada se interpone, sí lo ve.
            return true;
        }

        bool IsVisibleToPlayer() => PlayerCouldSee(transform.position + Vector3.up * profile.eyeHeight * profile.scale * 0.8f);

        bool PlayerCouldSee(Vector3 point)
        {
            if (_player == null || _player.Cam == null) return false;
            var cam = _player.Cam.transform;
            var to = point - cam.position;
            if (to.magnitude > 30f || Vector3.Angle(cam.forward, to) > 45f) return false;
            return !Physics.Raycast(cam.position, to.normalized, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore);
        }

        void HandleNoise(Vector3 pos, float radius, object source)
        {
            if (_layout == null) return;
            // Otra zona de la casa: desde ahí no se oye directo; de eso se encarga el GameManager.
            if (ElsewhereInHouse || Mathf.Abs(pos.y - transform.position.y) > 20f) return;
            if (Flat(pos - transform.position).magnitude > radius * profile.hearingMul) return;
            // Un jadeo dentro de un casillero delata el escondite.
            if (source is HidingSpot spot)
            {
                CheckLocker(spot);
                return;
            }
            Investigate(pos);
        }

        /// <summary>Atrapa al jugador: lo mira, hace su animación de susto y avisa al juego.</summary>
        /// <summary>Subtítulo del sonido del payaso, solo si está en tu zona y lo bastante cerca para oírlo.</summary>
        void Caption(string label, float maxDistance, float seconds)
        {
            if (_player == null || ElsewhereInHouse) return;
            if (Vector3.Distance(transform.position, _player.transform.position) > maxDistance) return;
            Captions.Show(label, transform.position + Vector3.up * 1.2f, seconds);
        }

        void Catch()
        {
            Haptics.Pulse(0f, 450);
            var to = Flat(_player.transform.position - transform.position);
            if (to.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(to);
                // En el susto se le tiene que ver la cara: los altos se quedan a 1.4 m (pegados solo se ve el torso)
                // y los bajitos (Mini Mini) saltan a la cara del jugador.
                float drop = _player.Cam.transform.position.y - (transform.position.y + profile.eyeHeight * profile.scale);
                float minDist = drop > 0.4f ? 1.2f : 1.4f;
                var pos = transform.position;
                if (to.magnitude < minDist)
                    pos = new Vector3(_player.transform.position.x, pos.y, _player.transform.position.z) - to.normalized * minDist;
                if (drop > 0.4f) pos.y += drop; // a la altura de los ojos: el susto lo inclina hacia abajo
                transform.position = pos;
            }
            HorrorAudio.Play2D("sfx_payaso_atrapa", 1f);
            var anim = GetComponent<ClownAnimator>();
            if (anim != null) anim.PlayCatch(_player.IsHidden ? null : _player.Cam.transform);
            GameManager.Instance.OnClownCatch(this);
        }

        void TryCatch()
        {
            if (_player.IsHidden) return;
            if (ElsewhereInHouse && !Crossing) return;
            var d = _player.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 1.5f && Flat(d).magnitude < profile.catchDistance * profile.scale && !WallBetweenPlayer())
                Catch();
        }

        /// <summary>
        /// ¿Hay una pared (o cualquier cosa sólida) entre el payaso y el jugador? Así no te atrapa a través de la
        /// pared de un cuarto vecino (pasaba en los backrooms: te atrapaba sin que se viera).
        /// </summary>
        // Búfer compartido para los rayos (RaycastAll creaba un arreglo nuevo en cada consulta).
        static readonly RaycastHit[] _rayHits = new RaycastHit[64];

        bool WallBetweenPlayer()
        {
            var from = transform.position + Vector3.up * 1.0f;
            var to = _player.transform.position + Vector3.up * 1.0f;
            var dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.05f) return false;
            int n = Physics.RaycastNonAlloc(from, dir / dist, _rayHits, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = _rayHits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<PlayerController>() == _player) continue;
                if (h.collider.GetComponentInParent<ClownBrain>() != null) continue;
                return true;
            }
            return false;
        }

        void TickFootsteps()
        {
            bool stalkWalk = Current == State.Stalk && !_stalkArrived;
            bool moving = Current == State.Chase || Current == State.Patrol || Current == State.Search || Current == State.Suspicious || stalkWalk ||
                          Current == State.Travel;
            bool chase = Current == State.Chase && _fastChase;

            // Tararea, cascabeles o risa lejana de vez en cuando mientras patrulla: se le oye antes de verlo.
            if (Current == State.Patrol || Current == State.Search)
            {
                _vocalTimer -= Time.deltaTime;
                if (_vocalTimer <= 0f)
                {
                    _vocalTimer = Random.Range(18f, 35f);
                    string[] idle = { "sfx_payaso_tararea", "sfx_cascabeles", "sfx_payaso_risa_lejos" };
                    int pick = Random.Range(0, idle.Length);
                    HorrorAudio.PlayOn(_voice, idle[pick], 0.8f);
                    Caption(pick == 0 ? "Alguien tararea" : pick == 1 ? "Cascabeles" : "Risa de payaso", 22f, 3f);
                }
            }

            // Pasos con zapatos de payaso en bucle (archivos de ElevenLabs); si no están, los pasos generados.
            var feet = HorrorAudio.File(chase ? "sfx_payaso_corre" : "sfx_payaso_pasos");
            if (feet != null && _feet != null)
            {
                float target = moving ? (chase ? 0.9f : stalkWalk ? 0.22f : 0.45f) : 0f;
                if (_feet.clip != feet)
                {
                    _feet.clip = feet;
                    _feet.time = Random.value * feet.length * 0.9f;
                }
                if (target > 0f && !_feet.isPlaying) _feet.Play();
                if (target > 0f) Caption(chase ? "Pasos rápidos" : "Pasos", chase ? 18f : 12f, 0.8f);
                if (chase && !ElsewhereInHouse)
                    Haptics.Heartbeat(1f - Vector3.Distance(transform.position, _player.transform.position) / 10f);
                _feet.volume = Mathf.MoveTowards(_feet.volume, target, Time.deltaTime * 2f);
                if (target <= 0f && _feet.volume <= 0.01f && _feet.isPlaying) _feet.Pause();
                return;
            }

            if (!moving) return;
            _stepTimer -= Time.deltaTime;
            if (_stepTimer > 0f) return;
            _stepTimer = Current == State.Chase ? 0.32f : 0.6f;
            HorrorAudio.PlayOn(_voice, HorrorAudio.Clip.Step, Current == State.Chase ? 0.9f : 0.5f);
        }

        // ---------- Movimiento ----------

        void PathTo(Vector3 worldTarget)
        {
            _target = worldTarget;
            _pathIndex = 0;
            if (!GridPath.Find(_layout, Cell(transform.position), Cell(worldTarget), _path))
                _path.Clear();
        }

        /// <summary>Avanza por el camino. Devuelve true al llegar al destino final.</summary>
        bool FollowPath(float speed)
        {
            Vector3 waypoint;
            bool last = _pathIndex >= _path.Count - 1;
            if (_path.Count == 0 || _pathIndex >= _path.Count) waypoint = _target;
            else waypoint = last ? _target : Center(_path[_pathIndex]);

            var to = Flat(waypoint - transform.position);
            if (to.magnitude < 0.35f)
            {
                if (_pathIndex >= _path.Count - 1) return true;
                _pathIndex++;
                return false;
            }

            Steer(to.normalized, speed * SpeedMul);
            return false;
        }

        /// <summary>
        /// Gira con velocidad limitada y avanza más lento cuanto más tiene que girar:
        /// rápido en línea recta, lento en las esquinas.
        /// </summary>
        void Steer(Vector3 dir, float speed)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            var targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, profile.turnSpeed * Time.deltaTime);
            float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, dir));
            float factor = Mathf.Lerp(profile.cornerSpeedFactor, 1f, alignment * alignment);
            transform.position += dir * (speed * factor * ErraticSpeedMul() * RageSpeedMul * Time.deltaTime);
            // En los cuartos de alberca el piso tiene albercas hundidas: el payaso baja al agua y vuelve a subir.
            if (AreaId == Sotano6.Escape.HouseArea.Pools) FollowFloor();
        }

        void FollowFloor()
        {
            var p = transform.position;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, _rayHits, 3f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var h = _rayHits[i];
                if (h.collider is CharacterController || h.collider.transform.IsChildOf(transform)) continue;
                if (h.point.y > best) best = h.point.y;
            }
            if (float.IsNegativeInfinity(best)) return;
            p.y = Mathf.MoveTowards(p.y, best, 2.5f * Time.deltaTime);
            transform.position = p;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
