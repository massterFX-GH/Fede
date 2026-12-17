using System.Collections;
using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Escape;
using Sotano6.Generation;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Modo escape: despiertas en un cuarto de la casa de Fede y tienes que salir antes de que el payaso
    /// de la noche te atrape 3 veces. Solo hay una zona de la casa armada a la vez (planta baja, alta o patio);
    /// el payaso puede estar en otra zona, seguirte por la escalera o llegar cuando haces mucho ruido.
    /// Va en un archivo aparte para no tocar el GameManager principal.
    /// </summary>
    public partial class GameManager
    {
        EscapeRun _escapeRun;
        BuiltFloor _escapeFloor;
        HouseArea _escapeArea;
        string _escapeClownArea;
        float _escapeClownTimer;
        float _escapeFollowAt = -1f;
        AreaLink _escapeFollowLink;
        string _escapeFollowArea;
        bool _escapeComeNext;
        bool _escapeBusy;

        const string EscapeLastClownKey = "sotano6_last_clown";
        const string EscapeNightKey = "sotano6_nights";

        public EscapeRun Escape => _escapeRun;

        /// <summary>Hay una noche del modo escape en curso (la zona armada es de la casa).</summary>
        public bool EscapeActive => _escapeRun != null && _floor != null && _floor == _escapeFloor;

        public HouseArea EscapeArea => EscapeActive ? _escapeArea : null;

        /// <summary>Cuarto donde está el jugador ahora.</summary>
        public string EscapeRoomName
        {
            get
            {
                if (!EscapeActive || _player == null) return "";
                var room = _escapeArea.RoomAt(FloorBuilder.WorldToCell(_player.transform.position));
                return room != null ? room.Name : _escapeArea.Name;
            }
        }

        /// <summary>Distancia al payaso si está en esta zona; infinito si no.</summary>
        public float EscapeClownDistance
        {
            get
            {
                float best = float.PositiveInfinity;
                if (_player == null) return best;
                foreach (var c in _clowns)
                    if (c != null) best = Mathf.Min(best, Vector3.Distance(c.transform.position, _player.transform.position));
                return best;
            }
        }

        // ---------- Empezar ----------

        /// <param name="daily">Reto del día: la casa, las salidas y el payaso salen de la fecha, iguales para todos.</param>
        public void StartEscape(CharacterDef character, bool daily = false)
        {
            Time.timeScale = 1f;
            string dailyKey = EscapeExits.TodayKey;
            int seed = debugSeed != 0 ? debugSeed : daily ? EscapeExits.DailySeed(dailyKey) : Random.Range(1, int.MaxValue);
            var rng = new System.Random(seed);
            var run = new EscapeRun { Character = character, Seed = seed, StartTime = Time.time, Daily = daily, DailyKey = dailyKey };
            run.Night = PlayerPrefs.GetInt(EscapeNightKey, 0) + 1;
            PlayerPrefs.SetInt(EscapeNightKey, run.Night);

            // Un payaso distinto al de la partida anterior (en el reto del día, el que toque por la fecha).
            var pool = new List<string>(EscapeRun.ClownPool);
            var last = PlayerPrefs.GetString(EscapeLastClownKey, "");
            if (!daily && pool.Count > 1) pool.Remove(last);
            run.ClownId = pool[rng.Next(pool.Count)];
            if (!daily) PlayerPrefs.SetString(EscapeLastClownKey, run.ClownId);
            PlayerPrefs.Save();
            _escapeRun = run;

            EscapePickWake(rng, null, '\0', out var area, out var cell, out var roomName);
            float wakeYaw = (float)rng.NextDouble() * 360f;
            // La nota de instrucciones cae enfrente de ti; los acertijos se reparten uno por zona.
            var introPos = FloorBuilder.CellCenter(cell) + Quaternion.Euler(0f, wakeYaw, 0f) * Vector3.forward * 1.6f + Vector3.up * 0.02f;
            EscapePuzzles.Setup(run, rng, area, introPos);

            // El payaso empieza en otra zona o lejos de ti.
            _escapeClownArea = rng.NextDouble() < 0.5 ? area.Id : EscapeOtherArea(area.Id, rng);
            _escapeClownTimer = 45f;
            _escapeFollowAt = -1f;
            _escapeComeNext = false;
            _escapeBusy = false;

            Characters.Apply(_player, character);
            // La linterna empieza a medias.
            _player.AddBattery(-1f);
            _player.AddBattery(0.65f);

            EscapeBuild(area, FloorBuilder.CellCenter(cell) + Vector3.up * 0.05f, wakeYaw, 12f);
            // Mira un poco hacia abajo para ver la nota en el piso.
            _player.SetPitch(30f);
            State = GameState.Playing;
            SetCursorLocked(true);
            GameUI.ShowTitle(daily ? $"RETO DEL DÍA · NOCHE 1 DE {EscapeRun.StartLives}" : $"NOCHE 1 DE {EscapeRun.StartLives}", EscapeRun.HintFor(run.ClownId));
            GameUI.Toast($"Despertaste en: {roomName}. Hay una nota en el piso: léela");
        }

        /// <summary>Elige un cuarto donde despertar (distinto de <paramref name="avoidRoom"/>).</summary>
        void EscapePickWake(System.Random rng, string avoidArea, char avoidRoom, out HouseArea area, out Vector2Int cell, out string roomName)
        {
            var options = new List<(HouseArea, HouseRoom)>();
            foreach (var a in HouseArea.All)
                foreach (var r in a.Rooms.Values)
                    if (r.WakeUp && !(a.Id == avoidArea && r.Key == avoidRoom)) options.Add((a, r));
            var (pa, pr) = options[rng.Next(options.Count)];
            var cells = pa.CellsOf(pr.Key);
            area = pa;
            cell = cells[rng.Next(cells.Count)];
            roomName = pr.Name;
        }

        void EscapePlaceItem(System.Random rng, string id, string name, Color color, string avoidArea, char avoidRoom)
        {
            var options = new List<(HouseArea, HouseRoom)>();
            foreach (var a in HouseArea.All)
                foreach (var r in a.Rooms.Values)
                    if (!a.NoItems && r.Type != RoomType.Hall && r.Type != RoomType.Tunnel && !(a.Id == avoidArea && r.Key == avoidRoom)) options.Add((a, r));
            var (pa, pr) = options[rng.Next(options.Count)];
            var cells = pa.CellsOf(pr.Key);
            var c = cells[rng.Next(cells.Count)];
            var offset = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f);
            _escapeRun.Items.Add(new ItemState
            {
                Id = id,
                Name = name,
                Color = color,
                Area = pa.Id,
                Position = FloorBuilder.CellCenter(c) + offset + Vector3.up * 0.02f,
            });
        }

        static string EscapeOtherArea(string id, System.Random rng)
        {
            var list = new List<string>();
            foreach (var a in HouseArea.All) if (a.Id != id) list.Add(a.Id);
            return list.Count == 0 ? id : list[rng.Next(list.Count)];
        }

        // ---------- Armar una zona ----------

        void EscapeBuild(HouseArea area, Vector3 playerPos, float yaw, float clownGrace)
        {
            // Antes de borrar la zona, la cámara no puede quedarse dentro (por ejemplo, en un escondite).
            _player.EnsureCamera();
            if (_floor != null) Destroy(_floor.Root);
            foreach (var c in _clowns) if (c != null) Destroy(c.gameObject);
            _clowns.Clear();
            if (_apparition != null) Destroy(_apparition);

            _escapeArea = area;
            _escapeRun.Area = area.Id;
            int areaSalt = 0;
            foreach (char ch in area.Id) areaSalt = areaSalt * 31 + ch;
            _floor = HouseBuilder.Build(area, _escapeRun, unchecked(_escapeRun.Seed + areaSalt));
            _escapeFloor = _floor;

            HidesThisFloor = 0;
            CarriedBalls = 0;
            ObjectiveDone = 0;
            ObjectiveRequired = 0;
            Power.ResetForFloor(0.7f, enabled: false);

            _player.Teleport(playerPos, yaw);
            _player.EnsureCamera();
            // El susto gira la cámara hacia el payaso; al despertar tiene que volver a mirar al frente.
            _player.Cam.transform.localRotation = Quaternion.identity;
            if (_escapeClownArea == area.Id)
                EscapeSpawnClown(EscapeFarCell(FloorBuilder.WorldToCell(playerPos), 4), clownGrace);
            GetComponent<TensionDirector>().ResetForFloor();
        }

        ClownBrain EscapeSpawnClown(Vector2Int cell, float wait)
        {
            var profile = EscapeClownProfile(_escapeRun.ClownId, _escapeRun.NightNumber);
            var go = profile.Spawn(FloorBuilder.CellCenter(cell), _clownRoot);
            var brain = go.AddComponent<ClownBrain>();
            brain.Init(_floor.Layout, _player, profile, wait);
            _clowns.Add(brain);
            return brain;
        }

        /// <summary>
        /// Copia del perfil del payaso con su regla del modo escape y la dificultad de la noche
        /// (cada noche es un poco más rápido, ve y oye más lejos y revisa más escondites).
        /// </summary>
        static ClownProfile EscapeClownProfile(string id, int night)
        {
            var p = Object.Instantiate(ClownProfile.Get(id));
            switch (id)
            {
                case "MiniMini":
                    // Ve en la oscuridad: la linterna no cambia nada.
                    p.darkSightMul = 1f;
                    p.flashlightBonus = 0f;
                    p.sightRange = Mathf.Max(p.sightRange, 12f);
                    break;
                case "Beta":
                    // Pone trampas de globos (en la casa no hay otros payasos a quién llamar).
                    p.rule = ClownRule.Balloons;
                    p.darkSightMul = 0.6f;
                    break;
                default:
                    // Duffy: oído fino.
                    p.hearingMul = 1.7f;
                    p.darkSightMul = 0.6f;
                    break;
            }
            float k = night - 1;
            p.patrolSpeed *= 1f + 0.06f * k;
            p.investigateSpeed *= 1f + 0.06f * k;
            p.chaseSpeed *= 1f + 0.05f * k;
            p.sightRange *= 1f + 0.06f * k;
            p.hearingMul *= 1f + 0.1f * k;
            p.lockerCheckChance = Mathf.Min(0.8f, p.lockerCheckChance + 0.08f * k);
            return p;
        }

        Vector2Int EscapeFarCell(Vector2Int from, int minDistance)
        {
            var l = _floor.Layout;
            if (!l.InBounds(from)) from = Vector2Int.zero;
            var dist = l.DistanceMap(from);
            var far = new List<Vector2Int>();
            var best = from;
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    if (dist[x, y] >= minDistance) far.Add(new Vector2Int(x, y));
                    if (dist[x, y] > dist[best.x, best.y]) best = new Vector2Int(x, y);
                }
            return far.Count > 0 ? far[Random.Range(0, far.Count)] : best;
        }

        // ---------- Pasar a otra zona ----------

        public void EscapeUseLink(AreaLink link)
        {
            if (!EscapeActive || State != GameState.Playing || _escapeBusy) return;
            StartCoroutine(EscapeLinkRoutine(link));
        }

        IEnumerator EscapeLinkRoutine(AreaLink link)
        {
            _escapeBusy = true;
            State = GameState.Transition;
            var target = HouseArea.Get(link.ToArea);
            var arrive = target != null ? target.Link(link.ToLink) : null;
            if (arrive == null)
            {
                State = GameState.Playing;
                _escapeBusy = false;
                yield break;
            }

            // Si el payaso te estaba persiguiendo o te acaba de ver, te sigue.
            bool follow = false;
            foreach (var c in _clowns)
                if (c != null && (c.Current == ClownBrain.State.Chase || Time.time - c.LastSawPlayerTime < 4f)) follow = true;
            if (follow)
            {
                _escapeClownArea = null;
                _escapeFollowAt = Time.time + Random.Range(4f, 7f);
                _escapeFollowLink = arrive;
                _escapeFollowArea = target.Id;
            }

            HorrorAudio.Play2D(LinkSound(link.Style), 0.6f);
            yield return GameUI.Fade(1f, 0.45f);
            HouseBuilder.LinkArrival(arrive, out var pos, out var yaw);
            EscapeBuild(target, pos, yaw, 5f);
            State = GameState.Playing;
            _escapeBusy = false;
            GameUI.Toast(target.Name);
            yield return GameUI.Fade(0f, 0.45f);
        }

        // ---------- Cada cuadro (lo llama EscapeUI) ----------

        public void EscapeTick()
        {
            if (!EscapeActive || State != GameState.Playing) return;

            // El payaso que te seguía llega por la escalera o la puerta.
            if (_escapeFollowAt > 0f && Time.time >= _escapeFollowAt)
            {
                _escapeFollowAt = -1f;
                _escapeClownArea = _escapeFollowArea;
                if (_escapeFollowArea == _escapeArea.Id) EscapeClownEnters(_escapeFollowLink, "¡Te siguió!");
                return;
            }
            if (_escapeClownArea == null) return;

            _escapeClownTimer -= Time.deltaTime;
            if (_escapeClownTimer > 0f) return;
            _escapeClownTimer = Random.Range(35f, 70f);

            if (_escapeClownArea != _escapeArea.Id)
            {
                // Está en otra zona: a veces viene a la tuya, a veces se va a otra.
                if (_escapeComeNext || Random.value < 0.55f) EscapeClownEnters(null, "Se abrió una puerta en algún lugar de la casa…");
                else _escapeClownArea = EscapeOtherArea(_escapeClownArea, new System.Random(Random.Range(1, int.MaxValue)));
                _escapeComeNext = false;
                return;
            }

            // Está en tu zona patrullando lejos: a veces se va a otra.
            foreach (var c in _clowns)
            {
                if (c == null || c.Current != ClownBrain.State.Patrol) continue;
                if (Vector3.Distance(c.transform.position, _player.transform.position) < 14f || Random.value > 0.35f) continue;
                Destroy(c.gameObject);
                _clowns.Clear();
                _escapeClownArea = EscapeOtherArea(_escapeArea.Id, new System.Random(Random.Range(1, int.MaxValue)));
                break;
            }
        }

        /// <summary>El payaso entra a la zona del jugador por un paso (o por uno al azar).</summary>
        void EscapeClownEnters(AreaLink via, string message)
        {
            if (_clowns.Count > 0) return;
            _escapeClownArea = _escapeArea.Id;
            if (via == null && _escapeArea.Links.Count > 0) via = _escapeArea.Links[Random.Range(0, _escapeArea.Links.Count)];
            var cell = via != null ? via.Cell : EscapeFarCell(FloorBuilder.WorldToCell(_player.transform.position), 4);
            if (Vector3.Distance(FloorBuilder.CellCenter(cell), _player.transform.position) < 7f)
                cell = EscapeFarCell(FloorBuilder.WorldToCell(_player.transform.position), 3);
            var brain = EscapeSpawnClown(cell, 1.5f);
            // Va a mirar cerca de donde estás, sin ir directo: se le oye venir.
            var near = FloorBuilder.WorldToCell(_player.transform.position) + new Vector2Int(Random.Range(-1, 2), Random.Range(-1, 2));
            var l = _floor.Layout;
            near.x = Mathf.Clamp(near.x, 0, l.Width - 1);
            near.y = Mathf.Clamp(near.y, 0, l.Height - 1);
            brain.ForceInvestigate(FloorBuilder.CellCenter(near));
            HorrorAudio.PlayAt("sfx_payaso_risa_lejos", brain.transform.position, 0.9f, 40f);
            GameUI.Toast(message);
        }

        /// <summary>Un ruido fuerte en otra zona hace que el payaso venga antes.</summary>
        public void EscapeHeardNoise(float radius)
        {
            if (!EscapeActive || _escapeClownArea == null || _escapeClownArea == _escapeArea.Id) return;
            if (radius < 10f) return;
            _escapeComeNext = true;
            _escapeClownTimer = Mathf.Min(_escapeClownTimer, 6f);
        }

        // ---------- Objetos y salida ----------

        public void EscapePickup(EscapeItemPickup pickup)
        {
            if (!EscapeActive || State != GameState.Playing) return;
            var run = _escapeRun;
            var st = pickup.State;
            if (run.HeldCount >= run.Character.Slots)
            {
                // Manos llenas: suelta lo primero que llevaba justo ahí.
                foreach (var it in run.Items)
                {
                    if (!it.Held || it.Used) continue;
                    it.Held = false;
                    it.Dropped = true;
                    it.Area = run.Area;
                    it.Position = st.Position;
                    HouseBuilder.SpawnItem(it, _floor.Root.transform);
                    GameUI.Toast($"Soltaste: {it.Name}. Tomaste: {st.Name}");
                    break;
                }
            }
            else GameUI.Toast("Tomaste: " + st.Name);
            st.Held = true;
            HorrorAudio.Play2D("sfx_recoger_objeto", 0.8f);
            Destroy(pickup.gameObject);
        }

        public void EscapeWin(string exitId = EscapeExits.Front)
        {
            if (!EscapeActive || State != GameState.Playing) return;
            var run = _escapeRun;
            run.Finished = true;
            run.Won = true;
            run.EndTime = Time.time;
            run.ExitUsed = exitId;
            EscapeExits.Record(run, exitId, run.EndTime - run.StartTime);
            var key = run.Item(EscapeRun.FrontKey);
            if (key != null) key.Used = true;
            HorrorAudio.Play2D("sfx_porton_cochera", 0.8f);
            State = GameState.GameOver;
            Characters.AddEscape();
            SetCursorLocked(false);
            HorrorAudio.Play2D("sfx_cerradura_abrir", 1f);
        }

        /// <summary>Sonido al pasar de una zona a otra, según cómo se pasa.</summary>
        static string LinkSound(LinkStyle style)
        {
            switch (style)
            {
                case LinkStyle.Elevator: return "sfx_elevador_llega";
                case LinkStyle.HatchDown:
                case LinkStyle.HatchUp: return "sfx_armario";
                case LinkStyle.Door:
                case LinkStyle.GlassDoor:
                case LinkStyle.ShedDoor:
                case LinkStyle.ExitDoor: return "sfx_puerta_abrir";
                case LinkStyle.Slide: return "sfx_tabla_suelo";
                default: return "sfx_tabla_suelo";
            }
        }

        // ---------- Atrapado ----------

        /// <summary>Los payasos llaman aquí al atraparte: en el modo escape pierdes una oportunidad.</summary>
        public void OnClownCatch(ClownBrain clown)
        {
            if (EscapeActive) EscapeCaught(clown);
            else PlayerCaught(clown);
        }

        void EscapeCaught(ClownBrain clown)
        {
            if (State != GameState.Playing) return;
            State = GameState.GameOver;
            CaughtBy = clown != null && clown.profile != null ? clown.profile.displayName : "un payaso";
            GameUI.Jumpscare(clown);
            StartCoroutine(EscapeCaughtRoutine());
        }

        IEnumerator EscapeCaughtRoutine()
        {
            var run = _escapeRun;
            var where = _player.transform.position;
            if (_player.IsHidden && _player.HiddenIn != null)
                where = _player.HiddenIn.viewPoint.position + _player.HiddenIn.viewPoint.forward * 0.7f;
            var room = _escapeArea.RoomAt(FloorBuilder.WorldToCell(where));

            // Suelta lo que llevaba donde lo atraparon.
            int i = 0;
            foreach (var it in run.Items)
            {
                if (!it.Held || it.Used) continue;
                it.Held = false;
                it.Dropped = true;
                it.Area = run.Area;
                it.Position = new Vector3(where.x + 0.3f * i++, 0.02f, where.z);
            }
            run.Lives--;

            yield return new WaitForSecondsRealtime(2.2f);
            if (run.Lives <= 0)
            {
                run.Finished = true;
                run.Won = false;
                run.EndTime = Time.time;
                SetCursorLocked(false);
                yield break;
            }

            yield return GameUI.Fade(1f, 0.6f);
            var rng = new System.Random(Random.Range(1, int.MaxValue));
            EscapePickWake(rng, run.Area, room != null ? room.Key : '\0', out var area, out var cell, out var roomName);
            // El payaso se queda lejos un rato: en otra zona o al otro lado de la casa.
            _escapeClownArea = rng.NextDouble() < 0.6 ? EscapeOtherArea(area.Id, rng) : area.Id;
            _escapeFollowAt = -1f;
            _escapeClownTimer = 40f;
            EscapeBuild(area, FloorBuilder.CellCenter(cell) + Vector3.up * 0.05f, (float)rng.NextDouble() * 360f, 10f);
            State = GameState.Playing;
            SetCursorLocked(true);
            string left = run.Lives == 1 ? "Es la última noche" : $"Te quedan {run.Lives} noches";
            GameUI.ShowTitle($"NOCHE {run.NightNumber} DE {EscapeRun.StartLives}", run.Lives == 1 ? "Última noche. El payaso está furioso." : "El payaso es más rápido esta noche.");
            GameUI.Toast($"Despertaste en: {roomName}. {left}");
            yield return GameUI.Fade(0f, 0.8f);
        }
    }
}
