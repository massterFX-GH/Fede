using System.Collections;
using System.Collections.Generic;
using Sotano6.Audio;
using Sotano6.Escape;
using Sotano6.Generation;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// La escalera de bomberos (ver <see cref="FireLadder"/>), la palanca que la suelta y la pantalla de cámaras
    /// del cuarto donde despiertas.
    /// </summary>
    public partial class GameManager
    {
        FireLadder _fireLadder;
        bool _escapeCutscene;

        /// <summary>Hay una escena (la escalera cayendo): sin HUD ni control.</summary>
        public bool EscapeCutscene => _escapeCutscene;

        /// <summary>La palanca va en cualquier zona menos la azotea (y menos <paramref name="avoidArea"/>).</summary>
        void EscapePlaceLever(System.Random rng, string avoidArea)
        {
            var run = _escapeRun;
            var areas = new List<HouseArea>();
            foreach (var a in HouseArea.All)
                if (a.Id != HouseArea.Roof && a.Id != avoidArea && !a.NoItems) areas.Add(a);
            if (areas.Count == 0) return;
            var area = areas[rng.Next(areas.Count)];
            var pos = EscapePuzzles.FreeSpot(rng, area, '\0', new HashSet<string>());
            var it = run.Item(FireLadder.LeverId);
            if (it == null)
            {
                it = new ItemState { Id = FireLadder.LeverId, Name = FireLadder.LeverName, Color = FireLadder.LeverColor };
                run.Items.Add(it);
            }
            it.Area = area.Id;
            it.Position = pos;
            it.Held = false;
            it.Used = false;
            it.Dropped = false;
        }

        /// <summary>Pone la palanca en el mecanismo: escena desde el jardín viendo caer la escalera, y de vuelta a tu vista.</summary>
        public void EscapeDropLadder()
        {
            if (!EscapeActive || State != GameState.Playing || _fireLadder == null || _escapeCutscene) return;
            var run = _escapeRun;
            var lever = run.Item(FireLadder.LeverId);
            if (lever == null || !lever.Held || lever.Used) return;
            lever.Used = true;
            run.LadderDown = true;
            HorrorAudio.PlayAt("sfx_interruptor", FireLadder.RoofStand, 1f);
            StartCoroutine(LadderCutscene());
        }

        IEnumerator LadderCutscene()
        {
            _escapeCutscene = true;
            _player.enabled = false;
            var prevState = State;
            State = GameState.Transition;
            var camGo = new GameObject("Cámara: escalera de bomberos");
            var cam = camGo.AddComponent<Camera>();
            var pc = _player.Cam;
            cam.depth = pc != null ? pc.depth + 10 : 10;
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            if (pc != null) { cam.clearFlags = pc.clearFlags; cam.backgroundColor = pc.backgroundColor; }
            // Desde el jardín, mirando hacia la fachada y la azotea.
            // Desde el jardín, de lado (la pérgola queda fuera del cuadro).
            var from = new Vector3(24.6f, 1.8f, 26.2f);
            var at = new Vector3(20.6f, 3.3f, 20.55f);
            camGo.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            // Lo que tape la escalera desde ahí (pérgola, muro de la terraza, árboles) se esconde durante la escena.
            var hidden = new List<Renderer>();
            var ladderRoot = _fireLadder.transform;
            // Lo que se ve en el cuadro (desde donde empieza y donde acaba el acercamiento).
            var planesA = GeometryUtility.CalculateFrustumPlanes(cam);
            camGo.transform.position = from + (at - from).normalized * 1.5f;
            var planesB = GeometryUtility.CalculateFrustumPlanes(cam);
            camGo.transform.position = from;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || r.transform.IsChildOf(ladderRoot)) continue;
                var b = r.bounds;
                // Las vigas, postes y vidrio de la pérgola que crucen el cuadro, entre la cámara y la fachada.
                string n = r.gameObject.name;
                if ((n.StartsWith("Viga") || n.StartsWith("Poste") || n.StartsWith("Vidrio")) && b.center.z > 20.3f
                    && (b.center - from).sqrMagnitude < 30f * 30f
                    && (GeometryUtility.TestPlanesAABB(planesA, b) || GeometryUtility.TestPlanesAABB(planesB, b)))
                {
                    r.enabled = false;
                    hidden.Add(r);
                    continue;
                }
                // Ni el piso, ni mallas enormes (muros combinados: esconderlas dejaría ver el vacío), ni donde está la cámara.
                if (b.max.y < 0.25f || b.size.magnitude > 14f || b.Contains(from)) continue;
                for (float y = 0.3f; y <= 7.5f; y += 0.6f)
                {
                    var target = new Vector3(20.6f, y, 20.6f);
                    var ray = new Ray(from, target - from);
                    if (b.IntersectRay(ray, out var dist) && dist < Vector3.Distance(from, target) - 0.35f)
                    {
                        r.enabled = false;
                        hidden.Add(r);
                        break;
                    }
                }
            }
            var spot = new GameObject("Luz").AddComponent<Light>();
            spot.transform.SetParent(camGo.transform, false);
            spot.type = LightType.Spot;
            spot.spotAngle = 40f;
            spot.range = 25f;
            spot.intensity = 3f;
            spot.color = new Color(0.8f, 0.85f, 1f);

            // Sin barra de batería ni avisos encima de la escena.
            var gameUi = FindAnyObjectByType<GameUI>();
            bool uiWasOn = gameUi != null && gameUi.enabled;
            if (gameUi != null) gameUi.enabled = false;

            float t = 0f;
            bool dropped = false;
            while (t < 3.6f)
            {
                t += Time.unscaledDeltaTime;
                if (!dropped && t > 0.5f) { dropped = true; _fireLadder.SetDown(true); }
                // Un acercamiento lento.
                camGo.transform.position = Vector3.Lerp(from, from + (at - from).normalized * 1.5f, t / 3.6f);
                yield return null;
            }
            Destroy(camGo);
            foreach (var r in hidden) if (r != null) r.enabled = true;
            if (gameUi != null) gameUi.enabled = uiWasOn;
            if (State == GameState.Transition) State = prevState;
            _player.enabled = true;
            _escapeCutscene = false;
            GameUI.Toast("¡La escalera de bomberos bajó al jardín! Ya puedes usarla");
        }

        /// <summary>Bajar de la azotea al jardín (o subir) por la escalera: el jugador va por el pasillo y los peldaños.</summary>
        public void EscapeClimbLadder(bool down)
        {
            if (!EscapeActive || State != GameState.Playing || _fireLadder == null || !_fireLadder.Down || _escapeBusy) return;
            StartCoroutine(ClimbRoutine(down));
        }

        IEnumerator ClimbRoutine(bool down)
        {
            _escapeBusy = true;
            var cc = _player.GetComponent<CharacterController>();
            _player.enabled = false;
            if (cc != null) cc.enabled = false;
            var path = new List<Vector3>
            {
                FireLadder.RoofStand,
                new Vector3(19.2f, 7.95f, 16.2f),
                new Vector3(19.2f, 7.0f, 20.0f),
                new Vector3(20.6f, 7.0f, 20.1f),
                new Vector3(20.6f, 6.6f, 21.0f),
                new Vector3(20.6f, 0.05f, 21.0f),
                FireLadder.YardStand,
            };
            if (!down) path.Reverse();
            path.Insert(0, _player.transform.position);
            HorrorAudio.PlayAt("sfx_paso_concreto", _player.transform.position, 0.7f);
            for (int i = 1; i < path.Count; i++)
            {
                var a = path[i - 1];
                var b = path[i];
                bool ladder = Mathf.Abs(b.y - a.y) > 2f;
                float speed = ladder ? 2.2f : 2.6f;
                float dur = Mathf.Max(0.15f, Vector3.Distance(a, b) / speed);
                float t = 0f;
                float stepT = 0f;
                var face = new Vector3(b.x - a.x, 0f, b.z - a.z);
                // En la escalera mira hacia la pared.
                if (ladder) face = Vector3.back;
                if (face.sqrMagnitude > 0.01f) _player.transform.rotation = Quaternion.LookRotation(face);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    _player.transform.position = Vector3.Lerp(a, b, t / dur);
                    stepT += Time.deltaTime;
                    if (ladder && stepT > 0.35f) { stepT = 0f; HorrorAudio.PlayAt("sfx_tabla_suelo", _player.transform.position, 0.35f); }
                    yield return null;
                }
            }
            // Al llegar, mirando hacia el jardín (al bajar) o hacia la azotea (al subir), no a la pared.
            _player.transform.rotation = Quaternion.LookRotation(down ? Vector3.forward : Vector3.back);
            if (cc != null) cc.enabled = true;
            _player.enabled = true;
            _escapeBusy = false;
            // La zona cambia sola al pisar el jardín o la azotea (EscapeTick).
        }

        /// <summary>Al atraparte: el payaso recoge la escalera y esconde la palanca en otro lugar.</summary>
        void EscapeRetractLadder(System.Random rng)
        {
            var run = _escapeRun;
            var lever = run.Item(FireLadder.LeverId);
            if (!run.LadderDown || lever == null) return;
            run.LadderDown = false;
            run.LadderRetracted = true;
            if (_fireLadder != null) _fireLadder.SetDown(false);
            EscapePlaceLever(rng, lever.Area);
            if (_house.TryGetValue(lever.Area, out var f) && f.Root != null) HouseBuilder.SpawnItem(lever, f.Root.transform);
        }

        /// <summary>La pantalla de cámaras del cuarto donde despiertas: junto a ti, viéndote.</summary>
        void EscapePlaceWakeScreen(HouseArea area, Vector2Int cell, float yaw)
        {
            if (_securityCams == null || area == null) return;
            var center = AreaUp(area.Id) + FloorBuilder.CellCenter(cell);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            // A la derecha y un poco adelante (la nota flota justo al frente).
            var pos = center + rot * new Vector3(1.25f, 0f, 1.0f);
            // Si el cuarto ya tiene pantalla de cámaras, no se pone otra (una sola por cuarto).
            var room = area.RoomAt(cell);
            if (room != null && _securityCams.RoomHasScreen(area.Id, room.Key)) { _securityCams.HideWakeScreen(); return; }
            _securityCams.PlaceWakeScreen(pos, center);
        }
    }
}
