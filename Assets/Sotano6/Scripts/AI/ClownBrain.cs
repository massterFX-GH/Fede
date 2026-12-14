using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// IA común de los payasos: patrulla, sospecha, búsqueda, persecución y pérdida.
    /// Cada payaso cambia sus valores (y, más adelante, su regla propia) desde <see cref="ClownProfile"/>.
    /// </summary>
    public class ClownBrain : MonoBehaviour
    {
        public enum State { Waiting, Patrol, Suspicious, Search, Chase, GoToHiding }

        public ClownProfile profile;
        public State Current { get; private set; } = State.Waiting;
        public float LastSawPlayerTime { get; private set; } = -999f;

        FloorLayout _layout;
        PlayerController _player;
        readonly List<Vector2Int> _path = new List<Vector2Int>();
        int _pathIndex;
        Vector3 _target;
        Vector3 _lastKnown;
        float _stateTimer;
        float _repathTimer;
        float _waitUntil;
        int _searchHops;
        HidingSpot _hidingTarget;
        Vector3 _desired;

        const float EyeHeight = 1.8f;

        public void Init(FloorLayout layout, PlayerController player, ClownProfile clownProfile, float waitSeconds)
        {
            _layout = layout;
            _player = player;
            profile = clownProfile;
            _waitUntil = Time.time + waitSeconds;
            Current = State.Waiting;
            _desired = transform.forward;
        }

        void OnEnable() => NoiseSystem.OnNoise += HandleNoise;
        void OnDisable() => NoiseSystem.OnNoise -= HandleNoise;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameManager.GameState.Playing || _layout == null) return;

            if (Current == State.Waiting)
            {
                if (Time.time >= _waitUntil) StartPatrol();
                return;
            }

            bool sees = CanSeePlayer();
            if (sees)
            {
                if (Current != State.Chase) gm.AlertClowns(this, _player.transform.position, profile.alertRadius);
                LastSawPlayerTime = Time.time;
                _lastKnown = _player.transform.position;
                if (Current != State.GoToHiding) SetState(State.Chase);
            }

            switch (Current)
            {
                case State.Patrol: TickPatrol(); break;
                case State.Suspicious: TickTravel(profile.investigateSpeed, onArrive: () => StartSearch(_target)); break;
                case State.Search: TickSearch(); break;
                case State.Chase: TickChase(sees); break;
                case State.GoToHiding: TickGoToHiding(); break;
            }

            TryCatch();
        }

        // ---------- Estados ----------

        void SetState(State s)
        {
            if (Current == s) return;
            Current = s;
            _stateTimer = 0f;
            _repathTimer = 0f;
        }

        void StartPatrol()
        {
            SetState(State.Patrol);
            PathTo(FloorBuilder.CellCenter(GridPath.RandomCell(_layout)));
        }

        void TickPatrol()
        {
            if (FollowPath(profile.patrolSpeed)) PathTo(FloorBuilder.CellCenter(GridPath.RandomCell(_layout)));
        }

        /// <summary>Si vio al jugador en el último frame.</summary>
        public bool CanSeeNow => Time.time - LastSawPlayerTime < 0.2f;

        /// <summary>El director lo saca de una persecución para dar un respiro.</summary>
        public void ForceInvestigate(Vector3 point)
        {
            if (Current == State.GoToHiding) return;
            SetState(State.Suspicious);
            PathTo(point);
        }

        /// <summary>Oyó o le avisaron de algo: va a mirar.</summary>
        public void Investigate(Vector3 point)
        {
            if (Current == State.Chase || Current == State.GoToHiding || Current == State.Waiting) return;
            SetState(State.Suspicious);
            PathTo(point);
        }

        void TickTravel(float speed, System.Action onArrive)
        {
            if (FollowPath(speed)) onArrive();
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
            var c = FloorBuilder.WorldToCell(_lastKnown);
            // Revisa celdas vecinas a la última posición conocida.
            for (int i = 0; i < 4; i++)
            {
                var candidate = c + new Vector2Int(Random.Range(-2, 3), Random.Range(-2, 3));
                if (!_layout.InBounds(candidate)) continue;
                PathTo(FloorBuilder.CellCenter(candidate));
                return;
            }
            PathTo(FloorBuilder.CellCenter(c));
        }

        void TickSearch()
        {
            if (!FollowPath(profile.investigateSpeed)) return;
            _searchHops--;
            if (_searchHops <= 0) StartPatrol();
            else NextSearchHop();
        }

        void TickChase(bool sees)
        {
            _stateTimer += Time.deltaTime;
            if (sees) _stateTimer = 0f;

            if (_stateTimer > profile.loseSightTime)
            {
                StartSearch(_lastKnown);
                return;
            }

            var flatDist = Flat(_player.transform.position - transform.position).magnitude;
            if (sees && flatDist < 7f)
            {
                // Cerca y a la vista: va directo.
                Steer(Flat(_player.transform.position - transform.position).normalized, profile.chaseSpeed);
                return;
            }

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                PathTo(_lastKnown);
                _repathTimer = 0.4f;
            }
            FollowPath(profile.chaseSpeed);
        }

        /// <summary>Vio al jugador meterse en el escondite: va a sacarlo.</summary>
        public void GoCheckHidingSpot(HidingSpot spot)
        {
            _hidingTarget = spot;
            SetState(State.GoToHiding);
            PathTo(spot.viewPoint.position);
        }

        void TickGoToHiding()
        {
            if (_hidingTarget == null || !_player.IsHidden || _player.HiddenIn != _hidingTarget)
            {
                StartSearch(_lastKnown);
                return;
            }
            if (FollowPath(profile.chaseSpeed) ||
                Flat(_hidingTarget.viewPoint.position - transform.position).magnitude < 1.4f)
            {
                GameManager.Instance.PlayerCaught(this);
            }
        }

        // ---------- Sentidos ----------

        bool CanSeePlayer()
        {
            if (_player == null || _player.IsHidden) return false;

            var eye = transform.position + Vector3.up * EyeHeight;
            var head = _player.HeadPosition;
            var toPlayer = head - eye;
            float dist = toPlayer.magnitude;

            float range = profile.sightRange;
            if (_player.FlashlightOn) range += profile.flashlightBonus;
            else if (_player.IsCrouching) range *= 0.5f;
            if (dist > range) return false;

            bool veryClose = dist < 2.5f;
            if (!veryClose && Vector3.Angle(transform.forward, Flat(toPlayer)) > profile.sightHalfAngle) return false;

            if (Physics.Raycast(eye, toPlayer / dist, out var hit, dist + 0.5f, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerController>() == _player;
            return false;
        }

        void HandleNoise(Vector3 pos, float radius, object source)
        {
            if (_layout == null) return;
            if (Flat(pos - transform.position).magnitude > radius) return;
            Investigate(pos);
        }

        void TryCatch()
        {
            if (_player.IsHidden) return;
            var d = _player.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 1.5f && Flat(d).magnitude < profile.catchDistance)
                GameManager.Instance.PlayerCaught(this);
        }

        // ---------- Movimiento ----------

        void PathTo(Vector3 worldTarget)
        {
            _target = worldTarget;
            _pathIndex = 0;
            if (!GridPath.Find(_layout, FloorBuilder.WorldToCell(transform.position), FloorBuilder.WorldToCell(worldTarget), _path))
                _path.Clear();
        }

        /// <summary>Avanza por el camino. Devuelve true al llegar al destino final.</summary>
        bool FollowPath(float speed)
        {
            Vector3 waypoint;
            bool last = _pathIndex >= _path.Count - 1;
            if (_path.Count == 0 || _pathIndex >= _path.Count) waypoint = _target;
            else waypoint = last ? _target : FloorBuilder.CellCenter(_path[_pathIndex]);

            var to = Flat(waypoint - transform.position);
            if (to.magnitude < 0.35f)
            {
                if (_pathIndex >= _path.Count - 1) return true;
                _pathIndex++;
                return false;
            }

            Steer(to.normalized, speed);
            return false;
        }

        /// <summary>
        /// Gira con velocidad limitada y avanza más lento cuanto más tiene que girar.
        /// Así los payasos son rápidos en línea recta y lentos en las esquinas (la regla de Duffy, exagerada en su perfil).
        /// </summary>
        void Steer(Vector3 dir, float speed)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            _desired = dir;
            var targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, profile.turnSpeed * Time.deltaTime);
            float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, dir));
            float factor = Mathf.Lerp(profile.cornerSpeedFactor, 1f, alignment * alignment);
            transform.position += dir * (speed * factor * Time.deltaTime);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
