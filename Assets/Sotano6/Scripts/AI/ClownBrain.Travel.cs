using System.Collections.Generic;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Escape;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Casa completa (modo escape): todas las zonas están armadas a la vez, cada una a su altura, y el payaso
    /// se mueve entre ellas por las escaleras, escotillas y puertas igual que el jugador.
    /// - Patrulla toda su "región" (la casa, o los backrooms): de vez en cuando se va a otra zona.
    /// - Si te ve irte por un paso, te sigue por ese mismo paso.
    /// - Si haces mucho ruido en otra zona, va hacia allá (tarda lo que tarda en llegar).
    /// </summary>
    public partial class ClownBrain
    {
        /// <summary>Zona de la casa donde está (null fuera del modo escape).</summary>
        public string AreaId { get; private set; }
        /// <summary>Lo construido de su zona (escondites, raíz para trampas).</summary>
        public BuiltFloor HomeFloor { get; private set; }
        /// <summary>Zonas por las que patrulla normalmente.</summary>
        public readonly HashSet<string> Region = new HashSet<string>();
        /// <summary>Id del payaso (Duffy, MiniMini, Beta) para rehacer su perfil cada noche.</summary>
        public string ClownId;

        string _travelTo;
        Vector3 _travelInvestigate;
        bool _travelHasPoint;
        bool _travelHurry;
        AreaLink _travelLink;
        float _roamTimer = -1f;
        float _crossRetryAt;
        float _crossWaited;
        /// <summary>Esquina (0,0) de su zona en el mundo: la casa está armada en su lugar real.</summary>
        Vector3 _origin;
        /// <summary>Va subiendo o bajando una escalera (o cruzando el túnel), punto por punto.</summary>
        Vector3[] _crossPath;
        int _crossIndex;
        string _crossTo;

        Vector3 Center(Vector2Int c) => FloorBuilder.CellCenter(c) + _origin;
        Vector2Int Cell(Vector3 world) => FloorBuilder.WorldToCell(world - _origin);

        /// <summary>Va por una escalera o un túnel entre dos zonas.</summary>
        public bool Crossing => _crossPath != null;

        /// <summary>Va con prisa (te persigue o te oyó), no solo dando una vuelta.</summary>
        public bool TravelHurry => _travelHurry;

        public bool Traveling => Current == State.Travel;
        /// <summary>Hacia qué zona va (o null).</summary>
        public string TravelTarget => Current == State.Travel ? _travelTo : null;

        /// <summary>El jugador está en su misma zona.</summary>
        public bool SameAreaAsPlayer
        {
            get
            {
                if (_player == null) return false;
                var gm = GameManager.Instance;
                if (gm != null && gm.EscapeActive && !string.IsNullOrEmpty(AreaId))
                    return !Crossing && gm.EscapeArea != null && gm.EscapeArea.Id == AreaId;
                return Mathf.Abs(_player.transform.position.y - transform.position.y) < 20f;
            }
        }

        public void SetArea(string areaId, BuiltFloor floor)
        {
            AreaId = areaId;
            HomeFloor = floor;
            if (floor != null) _layout = floor.Layout;
            _origin = floor != null && floor.Root != null ? floor.Root.transform.position : Vector3.zero;
            _crossPath = null;
            _path.Clear();
            _pathIndex = 0;
        }

        /// <summary>Lo pone en otra zona de golpe (al despertar tras ser atrapado), quieto unos segundos.</summary>
        public void Relocate(string areaId, BuiltFloor floor, Vector3 position, float waitSeconds)
        {
            SetArea(areaId, floor);
            transform.position = position;
            _waitUntil = Time.time + waitSeconds;
            Current = State.Waiting;
            _travelTo = null;
            _roamTimer = Random.Range(30f, 60f);
        }

        /// <summary>Va a otra zona por el camino más corto de pasos. Con un punto, al llegar va a revisarlo.</summary>
        public void TravelTo(string areaId, Vector3? investigate, bool hurry)
        {
            var gm = GameManager.Instance;
            if (gm == null || string.IsNullOrEmpty(AreaId) || string.IsNullOrEmpty(areaId)) return;
            _travelTo = areaId;
            _travelHasPoint = investigate.HasValue;
            _travelInvestigate = investigate ?? Vector3.zero;
            _travelHurry = hurry;
            if (areaId == AreaId)
            {
                FinishTravel();
                return;
            }
            var link = gm.EscapeNextLink(AreaId, areaId);
            if (link == null) { _travelTo = null; return; }
            TravelVia(link, areaId, investigate, hurry);
        }

        /// <summary>Va a un paso concreto (el que vio usar al jugador) y lo cruza.</summary>
        public void TravelVia(AreaLink link, string finalArea, Vector3? investigate, bool hurry)
        {
            _travelLink = link;
            _travelTo = finalArea;
            _travelHasPoint = investigate.HasValue;
            _travelInvestigate = investigate ?? Vector3.zero;
            _travelHurry = hurry;
            SetState(State.Travel);
            _stateTimer = 0f;
            _crossWaited = 0f;
            _crossPath = null;
            PathTo(LinkStandPoint(link));
        }

        Vector3 LinkStandPoint(AreaLink link)
        {
            // Escalera de verdad: el primer punto de su camino, ya dentro de la zona.
            var m = LinkModule.For(link);
            if (m != null && m.Path != null && m.Path.Length > 0) return m.PathFrom(link)[0];
            return Center(link.Cell) + DirUtil.Forward(link.Side) * (FloorBuilder.CellSize / 2f - 0.9f);
        }

        /// <summary>El GameManager le da el camino de la escalera; al terminar de recorrerlo llega a la otra zona.</summary>
        public void BeginCross(Vector3[] path, string toArea)
        {
            _crossPath = path;
            _crossIndex = 1;
            _crossTo = toArea;
        }

        /// <summary>Avanza por la escalera, subiendo o bajando de verdad. Devuelve true al llegar al final.</summary>
        bool StepCross(float speed)
        {
            while (_crossIndex < _crossPath.Length)
            {
                var to = _crossPath[_crossIndex] - transform.position;
                if (to.magnitude < 0.05f) { _crossIndex++; continue; }
                var flat = new Vector3(to.x, 0f, to.z);
                if (flat.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), profile.turnSpeed * Time.deltaTime);
                // En la rampa avanza lo mismo en el plano: sube o baja a la par.
                float stepLen = speed * Time.deltaTime;
                float flatLen = flat.magnitude;
                if (flatLen < 0.01f || stepLen >= flatLen) transform.position = _crossPath[_crossIndex];
                else transform.position += to * (stepLen / flatLen);
                return false;
            }
            return true;
        }

        void TickTravel()
        {
            _stateTimer += Time.deltaTime;
            float speed = _travelHurry ? profile.investigateSpeed : profile.patrolSpeed;
            if (_crossPath != null)
            {
                if (StepCross(speed))
                {
                    _crossPath = null;
                    var gm2 = GameManager.Instance;
                    if (gm2 != null) gm2.EscapeClownFinishCross(this, _crossTo);
                }
                return;
            }
            if (FollowPath(speed) || _stateTimer > 60f)
            {
                if (Time.time < _crossRetryAt) return;
                var gm = GameManager.Instance;
                if (gm == null || _travelLink == null) { StartPatrol(); return; }
                // Si al otro lado estás justo junto al paso, espera un poco (y se le oye venir) en vez de caerte encima.
                if (gm.EscapeClownCrossLink(this, _travelLink, _crossWaited)) _crossWaited = 0f;
                else
                {
                    _crossRetryAt = Time.time + 2f;
                    _crossWaited += 2f;
                }
            }
        }

        /// <summary>Lo llama el GameManager después de pasarlo al otro lado del paso.</summary>
        public void ArrivedThroughLink()
        {
            if (_travelTo == null || AreaId == _travelTo) FinishTravel();
            else TravelTo(_travelTo, _travelHasPoint ? _travelInvestigate : (Vector3?)null, _travelHurry);
        }

        void FinishTravel()
        {
            bool point = _travelHasPoint;
            var at = _travelInvestigate;
            _travelTo = null;
            _travelLink = null;
            _roamTimer = Random.Range(40f, 80f);
            if (point) ForceInvestigate(at);
            else StartPatrol();
        }

        /// <summary>Desde la patrulla: cada tanto se va a otra zona de su región. Devuelve true si se fue.</summary>
        bool TryRoam()
        {
            if (string.IsNullOrEmpty(AreaId)) return false;
            if (_roamTimer < 0f) _roamTimer = Random.Range(40f, 80f);
            _roamTimer -= Time.deltaTime;
            if (_roamTimer > 0f) return false;
            _roamTimer = Random.Range(45f, 90f);
            var gm = GameManager.Instance;
            var to = gm != null ? gm.EscapePickRoamArea(this) : null;
            if (string.IsNullOrEmpty(to) || to == AreaId) return false;
            TravelTo(to, null, false);
            return Current == State.Travel;
        }
    }
}
