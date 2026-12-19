using System.Collections;
using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Escape;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Modo escape: despiertas en un cuarto de la casa de Fede y tienes que salir antes de que el payaso
    /// de la noche te atrape. Toda la casa está armada a la vez (cada zona a su altura, ver
    /// <see cref="EscapeAreaHeight"/>): el payaso la recorre de verdad por escaleras y escotillas, te sigue
    /// si te ve irte y baja o sube a buscarte si haces mucho ruido. Los backrooms (detrás de la puerta de gis)
    /// tienen su propio payaso.
    /// Va en un archivo aparte para no tocar el GameManager principal.
    /// </summary>
    public partial class GameManager
    {
        EscapeRun _escapeRun;
        BuiltFloor _escapeFloor;
        HouseArea _escapeArea;
        readonly Dictionary<string, BuiltFloor> _house = new Dictionary<string, BuiltFloor>();
        float _escapeUpstairsTimer;
        bool _escapeSawBackrooms;
        bool _escapeBusy;
        bool _escapeTitlePending;
        /// <summary>Te alejaste de donde despertaste sin leer la nota: el tiempo ya corre (ver EscapeTimeStopped).</summary>
        bool _escapeClockForced;
        Vector3 _escapeWakePos;
        /// <summary>Escaleras, escotillas y túnel de verdad entre las zonas de la casa.</summary>
        GameObject _houseLinks;
        SecurityCams _securityCams;

        /// <summary>Cámaras de seguridad de la noche (las pantallas de la casa las muestran).</summary>
        public SecurityCams EscapeCams => EscapeActive ? _securityCams : null;
        /// <summary>Luces de cada zona que quedaron prendidas al armarla (se apagan si estás lejos, para que no traspasen losas).</summary>
        readonly Dictionary<string, List<(Light light, FlickerLight flicker)>> _areaLights = new Dictionary<string, List<(Light, FlickerLight)>>();

        const string EscapeLastClownKey = "sotano6_last_clown";
        const string EscapeNightKey = "sotano6_nights";

        public EscapeRun Escape => _escapeRun;

        /// <summary>Hay una noche del modo escape en curso (la zona armada es de la casa).</summary>
        public bool EscapeActive => _escapeRun != null && _floor != null && _floor == _escapeFloor;

        public HouseArea EscapeArea => EscapeActive ? _escapeArea : null;

        /// <summary>
        /// El tiempo está detenido: desde que empieza la noche hasta que terminas de leer la nota por primera vez.
        /// Los payasos no se mueven ni te pueden atrapar. Las siguientes lecturas ya no lo detienen.
        /// </summary>
        public bool EscapeTimeStopped => EscapeActive && _escapeRun != null && ((!_escapeRun.IntroRead && !_escapeClockForced) || EscapeUI.FirstNoteOpen || _escapeCutscene);

        /// <summary>Cuarto donde está el jugador ahora.</summary>
        public string EscapeRoomName
        {
            get
            {
                if (!EscapeActive || _player == null) return "";
                var room = _escapeArea.RoomAt(FloorBuilder.WorldToCell(_player.transform.position - _escapeArea.Origin));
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
            var diff = EscapeDifficulty.Current;
            var run = new EscapeRun { Character = character, Seed = seed, StartTime = Time.time, Daily = daily, DailyKey = dailyKey, Difficulty = diff };
            run.Lives = run.MaxLives = EscapeDifficulty.Lives(diff);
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
            // La puerta de gis cambia de pared y los backrooms se generan al azar cada noche.
            HouseArea.SetupRun(seed);

            EscapePickWake(rng, null, '\0', out var area, out var cell, out var roomName);
            float wakeYaw = (float)rng.NextDouble() * 360f;
            // La nota de instrucciones cae enfrente de ti; los acertijos se reparten uno por zona.
            var introPos = FloorBuilder.CellCenter(cell) + Quaternion.Euler(0f, wakeYaw, 0f) * Vector3.forward * 1.6f + Vector3.up * 0.02f;
            EscapePuzzles.Setup(run, rng, area, introPos);
            // La palanca de la escalera de bomberos: en cualquier zona menos la azotea.
            EscapePlaceLever(rng, null);
            // Pistas de la historia para el álbum (las que aún no tienes).
            StoryAlbum.Setup(run, rng);

            _escapeBusy = false;
            _escapeSawBackrooms = false;
            EscapeResetScares();
            EscapeResetTraps();
            _escapeUpstairsTimer = 10f;

            Characters.Apply(_player, character);
            // La dificultad: cansancio y ruido.
            _player.staminaDrain *= EscapeDifficulty.StaminaDrain(diff);
            _player.walkNoise *= EscapeDifficulty.Noise(diff);
            _player.runNoise *= EscapeDifficulty.Noise(diff);
            // La linterna empieza a medias (más llena en fácil, más vacía en difícil).
            _player.AddBattery(-1f);
            _player.AddBattery(EscapeDifficulty.Battery(diff));
            Progress.RunStarted(run);
            Sotano6.Escape.Tutorial.Begin(run);
            MenuBackdrop.Shuffle();

            EscapeBuildHouse();
            EscapeEnterArea(area, FloorBuilder.CellCenter(cell) + Vector3.up * 0.05f, wakeYaw);
            EscapePlaceWakeScreen(area, cell, wakeYaw);
            _escapeClockForced = false;
            _escapeCutscene = false;
            _escapeWakePos = _player.transform.position;
            EscapeSpawnClowns(rng, area);
            // Mira casi al frente: la nota flota enfrente, a media altura.
            _player.SetPitch(6f);
            State = GameState.Playing;
            // Primero la pantalla negra que cuenta qué pasa; luego despiertas (el tiempo sigue detenido hasta leer la nota).
            // El letrero de la noche sale hasta cerrar la nota, para no taparla.
            _escapeTitlePending = true;
            EscapeUI.OpenStory(() => GameUI.Toast(Loc.F("Despertaste en: {0}. Lee la nota que flota enfrente de ti", Loc.T(roomName))));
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

        // ---------- La casa completa ----------

        /// <summary>
        /// Altura de cada zona. La casa está armada en su lugar real (la planta alta arriba de la baja, el sótano
        /// abajo, el jardín al lado); los backrooms y la alberca quedan muy abajo, aparte.
        /// </summary>
        public static float EscapeAreaHeight(string id) => HouseArea.OriginOf(id).y;

        static Vector3 AreaUp(string id) => HouseArea.OriginOf(id);

        /// <summary>Los backrooms y la alberca: otro nivel, con su propio payaso.</summary>
        static bool IsBackroomsArea(string id) => id == HouseArea.Backrooms || id == HouseArea.Pools;

        void EscapeBuildHouse()
        {
            if (_floor != null && !_house.ContainsValue(_floor)) Destroy(_floor.Root);
            EscapeDestroyHouse();
            foreach (var c in _clowns) if (c != null) Destroy(c.gameObject);
            _clowns.Clear();
            if (_apparition != null) Destroy(_apparition);

            foreach (var a in HouseArea.All)
            {
                int salt = 0;
                foreach (char ch in a.Id) salt = salt * 31 + ch;
                var f = HouseBuilder.Build(a, _escapeRun, unchecked(_escapeRun.Seed + salt));
                f.Root.transform.position = AreaUp(a.Id);
                var lights = new List<(Light, FlickerLight)>();
                foreach (var l in f.Root.GetComponentsInChildren<Light>(true))
                    if (l.enabled) lights.Add((l, l.GetComponent<FlickerLight>()));
                _areaLights[a.Id] = lights;
                f.Root.SetActive(false);
                _house[a.Id] = f;
            }
            _houseLinks = HouseBuilder.BuildWalkableLinks();
            _securityCams = SecurityCams.Build(_escapeRun, _house, _houseLinks.transform);
            _fireLadder = FireLadder.Build(_houseLinks.transform, _escapeRun);

            // Desfase contra el parpadeo (z-fighting) de toda la casa junta: zonas, escaleras y pasos entre ellas.
            EscapeZFightGuard();
            _houseZGuardPending = true; // y otra vez la primera vez que se prende, ya con todo armado
        }

        bool _houseZGuardPending;

        void EscapeZFightGuard()
        {
            if (_houseLinks == null) return;
            var roots = new List<Transform> { _houseLinks.transform };
            foreach (var f in _house.Values) if (f != null && f.Root != null) roots.Add(f.Root.transform);
            ZFightGuard.Run(roots.ToArray());
        }

        /// <summary>
        /// Enciende las zonas: en la casa, todas (se ve por las escaleras de un piso a otro); en los backrooms,
        /// solo esa. Las luces de otras zonas solo se quedan prendidas cerca de un paso hacia la tuya.
        /// </summary>
        void EscapeShowAreas(HouseArea area)
        {
            bool inHouse = HouseArea.IsHouse(area.Id);
            foreach (var kv in _house)
                if (kv.Value != null && kv.Value.Root != null)
                    kv.Value.Root.SetActive(inHouse ? HouseArea.IsHouse(kv.Key) : kv.Key == area.Id);
            if (_houseLinks != null) _houseLinks.SetActive(inHouse);
            if (_houseZGuardPending && inHouse) { _houseZGuardPending = false; EscapeZFightGuard(); }

            var doors = new List<Vector3>();
            foreach (var link in area.Links)
            {
                var m = LinkModule.For(link);
                if (m == null) continue;
                foreach (var d in m.Doors) doors.Add(d.Center);
                foreach (var p in m.Solids) doors.Add(p.center);
            }
            foreach (var kv in _areaLights)
            {
                bool mine = kv.Key == area.Id;
                foreach (var (light, flicker) in kv.Value)
                {
                    if (light == null) continue;
                    bool on = mine;
                    if (!on && inHouse && HouseArea.IsHouse(kv.Key))
                        foreach (var d in doors)
                            if ((light.transform.position - d).sqrMagnitude < 8f * 8f) { on = true; break; }
                    light.enabled = on;
                    if (flicker != null) flicker.enabled = on;
                }
            }
        }

        void EscapeDestroyHouse()
        {
            foreach (var f in _house.Values)
                if (f != null && f.Root != null) Destroy(f.Root);
            _house.Clear();
            _areaLights.Clear();
            if (_houseLinks != null) Destroy(_houseLinks);
            _houseLinks = null;
        }

        /// <summary>Pone al jugador en una zona: enciende solo esa, su luz y su niebla.</summary>
        void EscapeEnterArea(HouseArea area, Vector3 localPos, float yaw)
        {
            EscapeSetArea(area);

            // Antes de moverlo, la cámara no puede quedarse en un escondite de otra zona.
            _player.EnsureCamera();
            _player.Teleport(localPos + AreaUp(area.Id), yaw);
            _player.EnsureCamera();
            // El susto gira la cámara hacia el payaso; al despertar tiene que volver a mirar al frente.
            _player.Cam.transform.localRotation = Quaternion.identity;
        }

        /// <summary>Cambia la zona actual (al despertar, al cruzar la puerta de gis o al subir una escalera caminando).</summary>
        void EscapeSetArea(HouseArea area)
        {
            EscapeShowAreas(area);
            _floor = _house[area.Id];
            _escapeFloor = _floor;
            _escapeArea = area;
            _escapeRun.Area = area.Id;
            FloorBuilder.ApplyAmbienceFor(_floor.Scenario);

            HidesThisFloor = 0;
            CarriedBalls = 0;
            ObjectiveDone = 0;
            ObjectiveRequired = 0;
            Power.ResetForFloor(0.7f, enabled: false);
            GetComponent<TensionDirector>().ResetForFloor();
        }

        /// <summary>
        /// El jugador subió o bajó caminando a otra zona. Si un payaso lo venía persiguiendo (o lo acaba de ver),
        /// se va detrás por la misma escalera.
        /// </summary>
        void EscapeWalkedInto(HouseArea area)
        {
            var from = _escapeArea;
            AreaLink via = null;
            if (from != null)
                foreach (var l in from.Links)
                    if (l.ToArea == area.Id && LinkModule.For(l) != null) { via = l; break; }
            if (via != null)
                foreach (var c in _clowns)
                {
                    if (c == null || c.AreaId != from.Id || c.Crossing) continue;
                    if (c.Current != ClownBrain.State.Chase && Time.time - c.LastSawPlayerTime > 4f) continue;
                    if (!c.Region.Contains(area.Id)) continue;
                    c.TravelVia(via, area.Id, _player.transform.position, hurry: true);
                }
            EscapeSetArea(area);
            GameUI.Toast(area.Name);
        }

        /// <summary>
        /// El payaso de la noche empieza en otra zona de la casa (nunca en la tuya) y en los backrooms vive otro.
        /// </summary>
        void EscapeSpawnClowns(System.Random rng, HouseArea playerArea)
        {
            var houseAreas = new List<string>();
            foreach (var a in HouseArea.All)
                if (!IsBackroomsArea(a.Id) && a.Id != playerArea.Id) houseAreas.Add(a.Id);
            var start = EscapeFarArea(rng, houseAreas, playerArea.Id);
            var house = EscapeSpawnClown(_escapeRun.ClownId, start ?? playerArea.Id, EscapeDifficulty.WakeWait(_escapeRun.Difficulty));
            foreach (var a in HouseArea.All)
                if (!IsBackroomsArea(a.Id)) house.Region.Add(a.Id);

            var others = new List<string>(EscapeRun.ClownPool);
            others.Remove(_escapeRun.ClownId);
            var otherId = others.Count > 0 ? others[rng.Next(others.Count)] : _escapeRun.ClownId;
            var back = EscapeSpawnClown(otherId, HouseArea.Backrooms, 0f);
            // En los backrooms vive lejos de la puerta de gis de regreso.
            var gisBack = HouseArea.Get(HouseArea.Backrooms).Link(HouseArea.ChalkBackId);
            if (gisBack != null && _house.TryGetValue(HouseArea.Backrooms, out var bf))
            {
                var far = EscapeFarCell(bf.Layout, gisBack.Cell, 3);
                back.Relocate(HouseArea.Backrooms, bf, FloorBuilder.CellCenter(far) + AreaUp(HouseArea.Backrooms), 0f);
            }
            back.Region.Add(HouseArea.Backrooms);
            back.Region.Add(HouseArea.Pools);
        }

        ClownBrain EscapeSpawnClown(string clownId, string areaId, float wait)
        {
            var floor = _house[areaId];
            var cell = GridPath.RandomCell(floor.Layout);
            var profile = EscapeClownProfile(clownId, _escapeRun.NightNumber, _escapeRun.Difficulty);
            var go = profile.Spawn(FloorBuilder.CellCenter(cell) + AreaUp(areaId), _clownRoot);
            var brain = go.AddComponent<ClownBrain>();
            brain.Init(floor.Layout, _player, profile, wait);
            brain.SetArea(areaId, floor);
            brain.ClownId = clownId;
            brain.stalkGap *= EscapeDifficulty.StalkGap(_escapeRun.Difficulty);
            _clowns.Add(brain);
            return brain;
        }

        /// <summary>Al despertar, cada payaso queda lejos: en otra zona de su región o al otro lado de la tuya.</summary>
        void EscapeScatterClowns(System.Random rng, string playerArea, Vector2Int playerCell)
        {
            foreach (var c in _clowns)
            {
                if (c == null) continue;
                // Cada noche es un poco más rápido, ve y oye más lejos.
                if (!string.IsNullOrEmpty(c.ClownId)) c.profile = EscapeClownProfile(c.ClownId, _escapeRun.NightNumber, _escapeRun.Difficulty);
                var options = new List<string>();
                foreach (var a in c.Region) if (a != playerArea && _house.ContainsKey(a)) options.Add(a);
                // Qué tan lejos queda depende de la dificultad (en fácil, a varias zonas de ti).
                string target = EscapeFarArea(rng, options, playerArea) ?? playerArea;
                if (!_house.TryGetValue(target, out var floor)) continue;
                var cell = target == playerArea ? EscapeFarCell(floor.Layout, playerCell, 4) : GridPath.RandomCell(floor.Layout);
                c.Relocate(target, floor, FloorBuilder.CellCenter(cell) + AreaUp(target), EscapeDifficulty.WakeWait(_escapeRun.Difficulty));
            }
        }

        /// <summary>Al salir del modo escape (menú, otro modo) se borran las zonas que quedaron armadas.</summary>
        void EscapeCleanupAfterLeaving()
        {
            foreach (var f in _house.Values)
                if (f != null && f.Root != null && f != _floor) Destroy(f.Root);
            _house.Clear();
            _areaLights.Clear();
            if (_houseLinks != null) Destroy(_houseLinks);
            _houseLinks = null;
        }

        /// <summary>
        /// Copia del perfil del payaso con su regla del modo escape, la dificultad elegida y la de la noche
        /// (cada noche es un poco más rápido, ve y oye más lejos y revisa más escondites).
        /// Pedido del usuario: siempre caminan lento (también al verte); al verte se quedan quietos mirándote
        /// unos 2 s y, si te siguen viendo, caminan hacia ti 3 veces más rápido. Corriendo no te alcanzan
        /// (ver <see cref="ClownBrain"/>: lo rápido nunca pasa del 90 % de tu carrera), pero cansado sí.
        /// </summary>
        static ClownProfile EscapeClownProfile(string id, int night, Difficulty diff)
        {
            id = ClownProfile.Final(id);
            var p = Object.Instantiate(ClownProfile.Get(id));
            switch (id)
            {
                case "Bufo":
                    // Espasmódico: arranques erráticos (ver ClownBrain.Erratic.cs). Oye bien.
                    p.hearingMul = 1.3f;
                    p.darkSightMul = 0.6f;
                    break;
                case "Roxy":
                    // Telequinesis: portazos y cosas que caen cerca de ti cuando anda en tu piso.
                    p.hearingMul = 1.15f;
                    p.darkSightMul = 0.7f;
                    break;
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
            float slow = 1.35f * EscapeDifficulty.ClownSpeed(diff) * (1f + 0.05f * k);
            p.patrolSpeed = slow;
            p.investigateSpeed = slow * 1.15f;
            p.chaseSpeed = slow * 3f;
            p.stareTime = EscapeDifficulty.Stare(diff);
            // Mini Mini ataca de frente: casi no se detiene a mirarte.
            if (id == "MiniMini") p.stareTime = Mathf.Max(0.5f, p.stareTime * 0.35f);
            p.sightRange *= EscapeDifficulty.Sight(diff) * (1f + 0.06f * k);
            p.hearingMul *= EscapeDifficulty.Hearing(diff) * (1f + 0.1f * k);
            p.loseSightTime *= EscapeDifficulty.LoseSight(diff);
            p.lockerCheckChance = Mathf.Clamp(p.lockerCheckChance + 0.08f * k + EscapeDifficulty.LockerCheck(diff), 0.05f, 0.85f);
            return p;
        }

        /// <summary>
        /// Una zona de <paramref name="options"/> a por lo menos las zonas de distancia que pide la dificultad;
        /// si ninguna llega, la más lejana. Null si no hay opciones.
        /// </summary>
        string EscapeFarArea(System.Random rng, List<string> options, string playerArea)
        {
            if (options == null || options.Count == 0) return null;
            int need = EscapeDifficulty.WakeHops(_escapeRun.Difficulty);
            var ok = new List<string>();
            string best = null;
            int bestHops = -1;
            foreach (var a in options)
            {
                int hops = EscapeHops(a, playerArea);
                if (hops < 0) hops = 9;
                if (hops >= need) ok.Add(a);
                if (hops > bestHops) { bestHops = hops; best = a; }
            }
            return ok.Count > 0 ? ok[rng.Next(ok.Count)] : best;
        }

        static Vector2Int EscapeFarCell(FloorLayout l, Vector2Int from, int minDistance)
        {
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

        // ---------- Caminos entre zonas ----------

        /// <summary>Primer paso del camino más corto entre dos zonas (o null si no hay camino).</summary>
        public AreaLink EscapeNextLink(string from, string to)
        {
            if (from == to) return null;
            var prev = new Dictionary<string, (string, AreaLink)>();
            var q = new Queue<string>();
            q.Enqueue(from);
            prev[from] = (null, null);
            while (q.Count > 0)
            {
                var a = q.Dequeue();
                if (a == to) break;
                var area = HouseArea.Get(a);
                if (area == null) continue;
                foreach (var l in area.Links)
                {
                    if (prev.ContainsKey(l.ToArea) || !_house.ContainsKey(l.ToArea)) continue;
                    prev[l.ToArea] = (a, l);
                    q.Enqueue(l.ToArea);
                }
            }
            if (!prev.ContainsKey(to)) return null;
            var cur = to;
            AreaLink first = null;
            while (cur != from)
            {
                var (p, l) = prev[cur];
                first = l;
                cur = p;
            }
            return first;
        }

        /// <summary>Cuántos pasos hay entre dos zonas (-1 si no hay camino).</summary>
        int EscapeHops(string from, string to)
        {
            int hops = 0;
            var cur = from;
            while (cur != to && hops < 8)
            {
                var l = EscapeNextLink(cur, to);
                if (l == null) return -1;
                cur = l.ToArea;
                hops++;
            }
            return cur == to ? hops : -1;
        }

        /// <summary>Hacia dónde se va el payaso a dar una vuelta: a veces a tu zona, a veces a otra de su región.</summary>
        public string EscapePickRoamArea(ClownBrain c)
        {
            if (c == null || c.Region.Count == 0) return null;
            if (!c.Region.Contains(c.AreaId)) foreach (var a in c.Region) return a; // se salió de su región: regresa
            if (_escapeArea != null && c.Region.Contains(_escapeArea.Id) && _escapeArea.Id != c.AreaId && Random.value < 0.35f)
                return _escapeArea.Id;
            // Lo más común: una zona pegada a la suya (sube o baja un piso).
            var area = HouseArea.Get(c.AreaId);
            var near = new List<string>();
            if (area != null)
                foreach (var l in area.Links)
                    if (c.Region.Contains(l.ToArea) && !near.Contains(l.ToArea)) near.Add(l.ToArea);
            if (near.Count > 0 && Random.value < 0.75f) return near[Random.Range(0, near.Count)];
            var all = new List<string>(c.Region);
            all.Remove(c.AreaId);
            return all.Count > 0 ? all[Random.Range(0, all.Count)] : null;
        }

        /// <summary>
        /// El payaso cruza un paso. Si llega a tu zona se le oye. Si va sin prisa y tú estás junto a la llegada,
        /// espera un poco (devuelve false) para no caerte encima de golpe.
        /// </summary>
        public bool EscapeClownCrossLink(ClownBrain c, AreaLink link, float waited)
        {
            var toArea = HouseArea.Get(link.ToArea);
            var arrive = toArea != null ? toArea.Link(link.ToLink) : null;
            if (arrive == null || !_house.TryGetValue(toArea.Id, out var floor))
            {
                c.TravelTo(c.AreaId, null, false);
                return true;
            }
            HouseBuilder.LinkArrival(arrive, out var pos, out var yaw);
            var arrivalWorld = pos + AreaUp(toArea.Id);
            var module = LinkModule.For(link);
            Vector3[] walk = module != null ? module.PathFrom(link) : null;
            if (walk != null) arrivalWorld = walk[walk.Length - 1];
            bool intoYours = _escapeArea != null && toArea.Id == _escapeArea.Id;

            // Sin prisa espera (hasta 12 s) si estás a menos de 10 m de la llegada. Con prisa (te viene siguiendo)
            // solo se detiene 2 s si estás encima de la llegada: se le oye y te da chance de moverte.
            float nearArrival = Vector3.Distance(_player.transform.position, arrivalWorld);
            bool holdBack = c.TravelHurry ? nearArrival < 4f && waited < 2f : nearArrival < 10f && waited < 12f;
            if (intoYours && holdBack)
            {
                if (waited <= 0f)
                {
                    HorrorAudio.PlayAt(LinkSound(arrive.Style), arrivalWorld, 0.8f, 30f);
                    GameUI.Toast(ArrivalHint(arrive.Style));
                }
                return false;
            }

            if (walk != null)
            {
                // Sube o baja de verdad: se le ve y se le oye en la escalera.
                if (link.Style == LinkStyle.HatchDown || link.Style == LinkStyle.HatchUp || link.Style == LinkStyle.ShedDoor)
                    HorrorAudio.PlayAt(LinkSound(link.Style), c.transform.position, 0.9f, 30f);
                c.BeginCross(walk, toArea.Id);
                return true;
            }

            if (_escapeArea != null && c.AreaId == _escapeArea.Id)
                HorrorAudio.PlayAt(LinkSound(link.Style), c.transform.position, 0.9f, 30f);
            c.SetArea(toArea.Id, floor);
            c.transform.SetPositionAndRotation(arrivalWorld, Quaternion.Euler(0f, yaw, 0f));
            if (intoYours)
            {
                HorrorAudio.PlayAt(LinkSound(arrive.Style), arrivalWorld, 1f, 40f);
                if (waited <= 0f) GameUI.Toast(ArrivalHint(arrive.Style));
            }
            c.ArrivedThroughLink();
            return true;
        }

        /// <summary>El payaso terminó de subir o bajar la escalera: ya está en la otra zona.</summary>
        public void EscapeClownFinishCross(ClownBrain c, string toArea)
        {
            if (c == null || string.IsNullOrEmpty(toArea) || !_house.TryGetValue(toArea, out var floor))
            {
                if (c != null) c.TravelTo(c.AreaId, null, false);
                return;
            }
            c.SetArea(toArea, floor);
            c.ArrivedThroughLink();
        }

        static string ArrivalHint(LinkStyle style)
        {
            switch (style)
            {
                case LinkStyle.FloatingStairs:
                case LinkStyle.StairsUp:
                case LinkStyle.StairsDown: return "Se oyen pasos en la escalera…";
                case LinkStyle.HatchDown:
                case LinkStyle.HatchUp: return "Se abrió una escotilla…";
                case LinkStyle.ChalkDoor: return "La puerta de gis se iluminó…";
                case LinkStyle.Slide: return "Algo bajó por el tobogán…";
                default: return "Se abrió una puerta…";
            }
        }

        static bool AreasTouch(string a, string b)
        {
            var area = HouseArea.Get(a);
            if (area == null) return false;
            foreach (var l in area.Links) if (l.ToArea == b) return true;
            return false;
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
            if (arrive == null || !_house.ContainsKey(target.Id))
            {
                State = GameState.Playing;
                _escapeBusy = false;
                yield break;
            }
            HouseBuilder.LinkArrival(arrive, out var pos, out var yaw);

            // Si un payaso te persigue o te acaba de ver, se va detrás de ti por el mismo paso (caminando hasta él).
            // Al nivel de los backrooms (o de regreso a la casa) no siempre se anima a seguirte.
            foreach (var c in _clowns)
            {
                if (c == null || !c.SameAreaAsPlayer) continue;
                if (c.Current != ClownBrain.State.Chase && Time.time - c.LastSawPlayerTime > 4f) continue;
                if (!c.Region.Contains(target.Id) && Random.value > 0.6f) continue;
                c.TravelVia(link, target.Id, pos + AreaUp(target.Id), hurry: true);
            }

            HorrorAudio.Play2D(LinkSound(link.Style), 0.6f);
            yield return GameUI.Fade(1f, 0.3f);
            EscapeEnterArea(target, pos, yaw);
            State = GameState.Playing;
            _escapeBusy = false;
            if (IsBackroomsArea(target.Id) && !_escapeSawBackrooms)
            {
                _escapeSawBackrooms = true;
                string other = Loc.T("otro payaso");
                foreach (var c in _clowns)
                    if (c != null && c.Region.Contains(HouseArea.Backrooms) && c.profile != null) other = c.profile.displayName;
                GameUI.Toast(Loc.F("{0}: aquí vive {1}. Busca rápido y regresa por la puerta de gis", Loc.T(target.Name), other));
            }
            else GameUI.Toast(Loc.T(target.Name));
            yield return GameUI.Fade(0f, 0.3f);
        }

        // ---------- Cada cuadro (lo llama EscapeUI) ----------

        public void EscapeTick()
        {
            if (_escapeRun == null) return;
            if (!EscapeActive)
            {
                if (_house.Count > 0) EscapeCleanupAfterLeaving();
                return;
            }
            if (State != GameState.Playing) return;
            // Con el tiempo detenido (antes de leer la nota) el reloj de la noche no corre.
            // 19 dic (iPhone: "los payasos están parados aunque me vean"): si te vas del lugar donde despertaste sin
            // leer la nota, el tiempo empieza a correr; si no, los payasos se quedaban quietos toda la noche.
            if (!_escapeRun.IntroRead && !_escapeClockForced && _player != null && !EscapeUI.Blocking)
            {
                var moved = _player.transform.position - _escapeWakePos;
                moved.y = 0f;
                if (moved.magnitude > 5f || Mathf.Abs(_player.transform.position.y - _escapeWakePos.y) > 2f)
                {
                    _escapeClockForced = true;
                    GameUI.Toast(Loc.T("El tiempo empezó a correr. La nota sigue donde despertaste"));
                }
            }
            if (EscapeTimeStopped) _escapeRun.StartTime += Time.deltaTime;
            else if (_escapeTitlePending && _escapeRun.IntroRead)
            {
                _escapeTitlePending = false;
                GameUI.ShowTitle(_escapeRun.Daily ? Loc.F("RETO DEL DÍA · NOCHE 1 DE {0}", _escapeRun.MaxLives) : Loc.F("NOCHE {0} DE {1}", 1, _escapeRun.MaxLives),
                    EscapeRun.HintFor(_escapeRun.ClownId));
            }
            if (!EscapeTimeStopped) EscapeTickScares();
            if (!EscapeTimeStopped) EscapeTickHiding();

            // Subir o bajar caminando: la zona cambia en cuanto pisas el otro piso.
            if (_escapeArea != null && HouseArea.IsHouse(_escapeArea.Id) && !_escapeBusy)
            {
                var at = HouseArea.HouseAreaAt(_player.transform.position);
                if (at != null && at != _escapeArea) EscapeWalkedInto(at);
            }

            // Si el payaso anda en la zona de arriba o de abajo, de vez en cuando se le oye.
            _escapeUpstairsTimer -= Time.deltaTime;
            if (_escapeUpstairsTimer > 0f) return;
            _escapeUpstairsTimer = Random.Range(8f, 15f);
            foreach (var c in _clowns)
            {
                if (c == null || c.SameAreaAsPlayer || string.IsNullOrEmpty(c.AreaId)) continue;
                if (c.Current == ClownBrain.State.Waiting || !AreasTouch(_escapeArea.Id, c.AreaId)) continue;
                bool busy = c.Traveling || c.Current == ClownBrain.State.Chase || c.Current == ClownBrain.State.Search;
                HorrorAudio.Play2D(busy ? "sfx_tabla_suelo" : "sfx_paso_madera", busy ? 0.35f : 0.2f);
                break;
            }
        }

        /// <summary>
        /// Un ruido fuerte (correr, tirar algo, una trampa) se oye a una zona de distancia, o a dos si es muy fuerte:
        /// el payaso que está ahí se viene a buscar, caminando por la casa.
        /// </summary>
        public void EscapeHeardNoise(float radius, Vector3 position)
        {
            if (!EscapeActive || State != GameState.Playing || radius < 9f) return;
            foreach (var c in _clowns)
            {
                if (c == null || c.SameAreaAsPlayer || string.IsNullOrEmpty(c.AreaId)) continue;
                if (c.Current == ClownBrain.State.Waiting) continue;
                if (c.Traveling && c.TravelTarget == _escapeArea.Id) continue;
                if (!c.Region.Contains(_escapeArea.Id)) continue;
                int hops = EscapeHops(c.AreaId, _escapeArea.Id);
                float reach = (radius >= 14f ? 2f : 1f) * Mathf.Max(1f, c.profile.hearingMul);
                if (hops < 0 || hops > reach) continue;
                c.TravelTo(_escapeArea.Id, position, hurry: true);
                HorrorAudio.Play2D("sfx_payaso_risa_lejos", 0.35f);
                float dy = EscapeAreaHeight(c.AreaId) - EscapeAreaHeight(_escapeArea.Id);
                GameUI.Toast(dy > 1f ? "Algo se movió arriba… te oyó" : dy < -1f ? "Algo se movió abajo… te oyó" : "Algo se movió allá afuera… te oyó");
            }
        }

        /// <summary>Trampa de globos de Beta: en la zona donde está el payaso, no en la del jugador.</summary>
        public void SpawnBalloonTrapFor(ClownBrain c)
        {
            var floor = c.HomeFloor ?? _floor;
            if (floor == null || floor.Root == null) return;
            var cell = FloorBuilder.WorldToCell(c.transform.position - floor.Root.transform.position);
            if (!floor.Layout.InBounds(cell)) return;
            FloorBuilder.BuildBalloonTrap(FloorBuilder.CellCenter(cell) + floor.Root.transform.position, floor.Root.transform);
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
                    GameUI.Toast(Loc.F("Soltaste: {0}. Tomaste: {1}", Loc.T(it.Name), Loc.T(st.Name)));
                    break;
                }
            }
            else GameUI.Toast(Loc.F("Tomaste: {0}", Loc.T(st.Name)));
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
            Progress.Won(run, run.EndTime - run.StartTime);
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
                case LinkStyle.ChalkDoor: return "sfx_tv_estatica";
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
            CaughtBy = clown != null && clown.profile != null ? clown.profile.displayName : Loc.T("un payaso");
            GameUI.Jumpscare(clown);
            StartCoroutine(EscapeCaughtRoutine());
        }

        IEnumerator EscapeCaughtRoutine()
        {
            var run = _escapeRun;
            var where = _player.transform.position;
            if (_player.IsHidden && _player.HiddenIn != null)
                where = _player.HiddenIn.viewPoint.position + _player.HiddenIn.viewPoint.forward * 0.7f;
            var origin = _escapeArea.Origin;
            var room = _escapeArea.RoomAt(FloorBuilder.WorldToCell(where - origin));

            // Suelta lo que llevaba donde lo atraparon.
            int i = 0;
            foreach (var it in run.Items)
            {
                if (!it.Held || it.Used) continue;
                it.Held = false;
                it.Dropped = true;
                it.Area = run.Area;
                it.Position = new Vector3(where.x - origin.x + 0.3f * i++, 0.02f, where.z - origin.z);
                // La zona ya no se vuelve a armar: el objeto se pone ahí mismo.
                if (_house.TryGetValue(run.Area, out var dropFloor) && dropFloor.Root != null) HouseBuilder.SpawnItem(it, dropFloor.Root.transform);
            }
            run.Lives--;
            run.Catches++;
            Progress.Caught();
            Sotano6.Escape.Tutorial.OnCaught();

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
            float yaw = (float)rng.NextDouble() * 360f;
            EscapeEnterArea(area, FloorBuilder.CellCenter(cell) + Vector3.up * 0.05f, yaw);
            EscapePlaceWakeScreen(area, cell, yaw);
            // El payaso recoge la escalera de bomberos y esconde la palanca en otro lugar.
            EscapeRetractLadder(rng);
            // Los payasos quedan lejos: en otra zona o al otro lado de la casa. Nunca encima de ti al despertar.
            EscapeScatterClowns(rng, area.Id, cell);
            State = GameState.Playing;
            SetCursorLocked(true);
            string left = run.Lives == 1 ? Loc.T("Es la última noche") : Loc.F("Te quedan {0} noches", run.Lives);
            GameUI.ShowTitle(Loc.F("NOCHE {0} DE {1}", run.NightNumber, run.MaxLives), Loc.T(run.Lives == 1 ? "Última noche. El payaso está furioso." : "El payaso es más rápido esta noche."));
            if (run.LadderRetracted)
            {
                run.LadderRetracted = false;
                GameUI.Toast(Loc.F("Despertaste en: {0}. {1}. El payaso recogió la escalera de bomberos y escondió la palanca en otro lugar", Loc.T(roomName), left));
            }
            else GameUI.Toast(Loc.F("Despertaste en: {0}. {1}", Loc.T(roomName), left));
            yield return GameUI.Fade(0f, 0.8f);
        }
    }
}
