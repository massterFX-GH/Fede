using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Acecho y "te vio":
    /// - De vez en cuando el payaso deja de patrullar y se va a un rincón oscuro cerca del jugador
    ///   (una esquina, junto a una puerta o un pasillo), donde se le pueda alcanzar a ver, y se queda quieto
    ///   mirando, con los ojos brillando (<see cref="ClownEyes"/>).
    /// - Si te ve, o te acercas demasiado, suena un golpe estridente y va hacia ti caminando; si te sigue viendo
    ///   más de 2 s, camina rápido (ver ChaseWalkSpeed).
    /// </summary>
    public partial class ClownBrain
    {
        [Tooltip("Segundos mínimos entre un acecho y el siguiente.")]
        public float stalkGap = 25f;
        [Tooltip("Si el jugador se acerca a menos de esto mientras acecha, se lanza aunque no lo vea.")]
        public float stalkNoticeDistance = 4.5f;

        float _stalkCooldown;
        float _stalkFor;
        bool _stalkArrived;
        bool _stalkSeenByPlayer;
        float _lastSpotted = -999f;
        ClownEyes _eyes;
        readonly System.Collections.Generic.List<Vector2Int> _stalkPath = new System.Collections.Generic.List<Vector2Int>();

        /// <summary>Está quieto acechando (o yendo a su rincón).</summary>
        public bool Stalking => Current == State.Stalk;
        /// <summary>Ya llegó a su rincón y está quieto mirando.</summary>
        public bool StalkingStill => Current == State.Stalk && _stalkArrived;

        float _seenFor;
        float _unseenFor;
        bool _fastChase;

        /// <summary>Ya te vio más de 2 s seguidos: camina rápido hasta perderte.</summary>
        public bool FastChase => _fastChase;

        /// <summary>Persecución caminando: lento al principio y rápido tras verte 2 s seguidos (sin correr ni gatear).</summary>
        float ChaseWalkSpeed
        {
            get
            {
                if (profile.stareTime > 0f)
                {
                    // Modo escape: 3 veces su caminar lento, pero nunca tan rápido como tú corriendo.
                    float cap = _player != null ? _player.runSpeed * 0.9f : 5f;
                    return _fastChase ? Mathf.Min(profile.chaseSpeed, cap) : profile.patrolSpeed;
                }
                return _fastChase ? profile.chaseSpeed * 0.8f : profile.investigateSpeed * 0.85f;
            }
        }

        void TickSeenTimer(bool sees)
        {
            if (sees)
            {
                _seenFor += Time.deltaTime;
                _unseenFor = 0f;
            }
            else
            {
                _unseenFor += Time.deltaTime;
                if (_unseenFor > 1f) _seenFor = 0f;
            }
            if (_seenFor > (profile.stareTime > 0f ? profile.stareTime : 2f) && Current == State.Chase) _fastChase = true;
        }

        void InitStalk()
        {
            _stalkCooldown = Time.time + Random.Range(18f, 30f);
            _eyes = ClownEyes.Attach(this);
        }

        /// <summary>Desde la patrulla: a veces se va a acechar. Devuelve true si empezó.</summary>
        bool TryStartStalk()
        {
            if (!profile.canStalk) return false;
            if (Time.time < _stalkCooldown || _player == null || _player.IsHidden || !SameAreaAsPlayer) return false;
            // Si no encuentra rincón, lo vuelve a intentar en un rato.
            _stalkCooldown = Time.time + Random.Range(6f, 10f);
            if (!FindStalkSpot(out var spot)) return false;

            _stalkCooldown = Time.time + Random.Range(stalkGap, stalkGap + 20f);
            SetState(State.Stalk);
            _stalkArrived = false;
            _stalkSeenByPlayer = false;
            PathTo(spot);
            return true;
        }

        void TickStalk()
        {
            _stateTimer += Time.deltaTime;
            var toPlayer = Flat(_player.transform.position - transform.position);
            float dist = toPlayer.magnitude;

            // Te acercaste demasiado: aunque no te vea de frente, te siente y se lanza.
            if (!_player.IsHidden && dist < stalkNoticeDistance && Mathf.Abs(_player.transform.position.y - transform.position.y) < 1.5f)
            {
                SpotPlayer();
                return;
            }

            if (!_stalkArrived)
            {
                // Camina despacio a su rincón; si tarda demasiado, lo deja.
                if (FollowPath(profile.patrolSpeed * 0.9f))
                {
                    _stalkArrived = true;
                    _stateTimer = 0f;
                    _stalkFor = Random.Range(12f, 22f);
                }
                else if (_stateTimer > 30f) StartPatrol();
                return;
            }

            // Quieto, girando muy despacio hacia donde estás.
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 35f * Time.deltaTime);

            // La primera vez que lo alcanzas a ver, un susurro.
            if (!_stalkSeenByPlayer && dist < 24f && IsVisibleToPlayer())
            {
                _stalkSeenByPlayer = true;
                HorrorAudio.PlayOn(_voice, "sfx_payaso_susurro", 0.7f);
                Caption("Susurro", 30f, 3f);
            }

            if (_stateTimer > _stalkFor)
            {
                _stalkCooldown = Time.time + Random.Range(stalkGap, stalkGap + 20f);
                StartPatrol();
            }
        }

        /// <summary>Lo vio estando cerca: va directo hacia el jugador.</summary>
        void SpotPlayer()
        {
            var gm = GameManager.Instance;
            var pos = _player.transform.position;
            OnSpotted(Current == State.Stalk);
            if (gm != null)
            {
                float radius = profile.rule == ClownRule.Summon ? 999f : profile.alertRadius;
                gm.AlertClowns(this, pos, radius);
            }
            LastSawPlayerTime = Time.time;
            _prevSeenPos = pos;
            _lastKnown = pos;
            SetState(State.Chase);
        }

        /// <summary>
        /// El momento en que te ve: golpe estridente (una vez cada tanto, para que no canse),
        /// risa cerca, ojos que se encienden y un arranque más rápido.
        /// </summary>
        void OnSpotted(bool fromStalk)
        {
            if (_eyes != null) _eyes.Flare();

            if (Time.time - _lastSpotted > 6f)
            {
                HorrorAudio.Play2D("sfx_bocina_payaso", 0.9f);
                Caption("¡Bocina! Te vio", 40f, 3f);
                if (HorrorAudio.File("sfx_payaso_risa_cerca") != null) HorrorAudio.PlayOn(_voice, "sfx_payaso_risa_cerca", 1f);
                else HorrorAudio.PlayOn(_voice, HorrorAudio.Clip.Laugh, 1f);
                var gm = GameManager.Instance;
                if (gm != null) gm.NotifyClownSpotted(this);
            }
            _lastSpotted = Time.time;
        }

        /// <summary>
        /// Busca un rincón a 2-5 celdas de camino del jugador: oscuro (lejos de lámparas), en esquina, pasillo
        /// o junto a una puerta, y desde donde el jugador lo pueda alcanzar a ver (pero no justo enfrente ahora).
        /// </summary>
        bool FindStalkSpot(out Vector3 spot)
        {
            spot = Vector3.zero;
            var playerCell = Cell(_player.transform.position);
            var myCell = Cell(transform.position);
            if (!_layout.InBounds(playerCell) || !_layout.InBounds(myCell)) return false;
            var fromPlayer = _layout.DistanceMap(playerCell);
            var fromMe = _layout.DistanceMap(myCell);
            var head = _player.HeadPosition;
            var look = _player.Cam != null ? _player.Cam.transform.forward : _player.transform.forward;

            float best = float.MinValue;
            bool found = false;
            for (int x = 0; x < _layout.Width; x++)
            for (int y = 0; y < _layout.Height; y++)
            {
                int dp = fromPlayer[x, y], dm = fromMe[x, y];
                if (dp < 2 || dp > 5 || dm < 0 || dm > 12) continue;
                var cell = new Vector2Int(x, y);

                // Rincón dentro de la celda: la esquina libre desde donde mejor se le ve.
                var center = Center(cell);
                Vector3 bestCorner = center;
                bool cornerSeen = false;
                for (int k = 0; k < 4; k++)
                {
                    var off = new Vector3(k < 2 ? -1.25f : 1.25f, 0f, k % 2 == 0 ? -1.25f : 1.25f);
                    if (Physics.Raycast(center + Vector3.up, off.normalized, off.magnitude + 0.45f, ~0, QueryTriggerInteraction.Ignore))
                        continue;
                    var c = center + off;
                    bool seen = SeenFrom(head, c + Vector3.up * 1.4f);
                    if (seen && !cornerSeen) { bestCorner = c; cornerSeen = true; }
                    else if (!cornerSeen && bestCorner == center) bestCorner = c;
                }

                float score = Random.value * 0.8f;
                score += Mathf.Min(LightDistance(cell), 3) * 0.9f;           // oscuro
                int open = DirUtil.Count(_layout.Open[x, y]);
                if (open <= 2) score += 1f;                                 // esquina, pasillo o puerta
                if (!_layout.Room[x, y]) score += 0.4f;
                if (cornerSeen) score += 1.5f;                              // que lo puedas ver
                var to = bestCorner + Vector3.up * 1.4f - head;
                if (Vector3.Angle(look, to) < 40f) score -= 1.2f;           // no llegar justo enfrente de ti
                if (score <= best) continue;
                // Que el camino a su rincón no pase junto al jugador (si no, lo ve al pasar y se arruina el acecho).
                if (!GridPath.Find(_layout, myCell, cell, _stalkPath)) continue;
                bool nearPlayer = false;
                foreach (var pc in _stalkPath)
                    if (fromPlayer[pc.x, pc.y] < 2) { nearPlayer = true; break; }
                if (nearPlayer) continue;
                best = score; spot = bestCorner; found = true;
            }
            return found;
        }

        static bool SeenFrom(Vector3 eye, Vector3 point)
        {
            var to = point - eye;
            float d = to.magnitude;
            if (d < 0.1f || d > 26f) return false;
            return !Physics.Raycast(eye, to / d, d - 0.4f, ~0, QueryTriggerInteraction.Ignore);
        }

        int LightDistance(Vector2Int cell)
        {
            int best = 3;
            foreach (var l in _layout.Lights)
                best = Mathf.Min(best, Mathf.Abs(l.x - cell.x) + Mathf.Abs(l.y - cell.y));
            return best;
        }
    }
}
