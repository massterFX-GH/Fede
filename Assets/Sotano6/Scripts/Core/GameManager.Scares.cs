using System.Collections;
using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Escape;
using Sotano6.Gameplay;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Sustos al azar del modo escape: un apagón en tu piso, una risa en otro piso, una puerta que se cierra de
    /// golpe sola o algo que se cae en el cuarto de al lado. Cada cuánto depende de la dificultad; nunca durante
    /// una persecución ni con el tiempo detenido.
    /// </summary>
    public partial class GameManager
    {
        float _scareTimer;
        bool _scareBlackout;
        int _lastScare = -1;

        void EscapeResetScares()
        {
            _scareTimer = Random.Range(35f, 70f);
            _scareBlackout = false;
        }

        void EscapeTickScares()
        {
            if (_escapeRun == null || _escapeArea == null || _player == null || _escapeBusy || _scareBlackout) return;
            foreach (var c in _clowns)
                if (c != null && c.SameAreaAsPlayer && c.Current == ClownBrain.State.Chase) return;
            _scareTimer -= Time.deltaTime;
            if (_scareTimer > 0f) return;
            _scareTimer = EscapeDifficulty.ScareEvery(_escapeRun.Difficulty) * Random.Range(0.6f, 1.4f);

            // Uno distinto al anterior.
            int pick = Random.Range(0, 4);
            if (pick == _lastScare) pick = (pick + 1) % 4;
            _lastScare = pick;
            switch (pick)
            {
                case 0: StartCoroutine(ScareBlackout()); break;
                case 1: ScareLaugh(); break;
                case 2: if (!ScareSlam()) ScareLaugh(); break;
                default: ScareFall(); break;
            }
        }

        /// <summary>Se van las luces de tu piso unos segundos (y regresan parpadeando).</summary>
        IEnumerator ScareBlackout()
        {
            if (!_areaLights.TryGetValue(_escapeArea.Id, out var lights) || lights.Count == 0) { ScareLaugh(); yield break; }
            _scareBlackout = true;
            var off = new List<(Light, FlickerLight, bool)>();
            foreach (var (l, fl) in lights)
            {
                if (l == null || !l.enabled) continue;
                off.Add((l, fl, fl != null && fl.enabled));
                if (fl != null) fl.enabled = false;
                l.enabled = false;
            }
            HorrorAudio.Play2D("sfx_apagon", 0.9f);
            GameUI.Toast(Loc.T("Se fue la luz…"));
            Captions.Show("Se fue la luz");
            yield return new WaitForSeconds(Random.Range(3.5f, 6.5f));
            HorrorAudio.Play2D("sfx_luces_parpadeo", 0.7f);
            // Regresa parpadeando.
            for (int i = 0; i < 4; i++)
            {
                foreach (var (l, _, _) in off) if (l != null) l.enabled = i % 2 == 1;
                yield return new WaitForSeconds(Random.Range(0.06f, 0.18f));
            }
            foreach (var (l, fl, flOn) in off)
            {
                if (l != null) l.enabled = true;
                if (fl != null) fl.enabled = flOn;
            }
            _scareBlackout = false;
        }

        /// <summary>Una risa en el piso de arriba o de abajo (aunque no haya nadie ahí).</summary>
        void ScareLaugh()
        {
            bool up = Random.value < 0.5f;
            if (_escapeArea.Id == HouseArea.Roof) up = false;
            if (_escapeArea.Id == HouseArea.Basement) up = true;
            HorrorAudio.Play2D(Random.value < 0.5f ? "sfx_payaso_risa_lejos" : "sfx_payaso_tararea", 0.45f);
            Captions.Show(IsBackroomsArea(_escapeArea.Id) ? "Risa a lo lejos" : up ? "Risa en el piso de arriba" : "Risa en el piso de abajo", null, 4f);
        }

        /// <summary>Una puerta abierta de tu piso se cierra de golpe sola.</summary>
        bool ScareSlam()
        {
            if (!_house.TryGetValue(_escapeArea.Id, out var f) || f.Root == null) return false;
            HouseDoor best = null;
            float bestD = float.MaxValue;
            var p = _player.transform.position;
            foreach (var d in f.Root.GetComponentsInChildren<HouseDoor>())
            {
                if (!d.IsOpen) continue;
                float dist = Vector3.Distance(d.transform.position, p);
                if (dist < 3f || dist > 16f) continue;
                if (dist < bestD) { bestD = dist; best = d; }
            }
            if (best == null) return false;
            best.SlamShut();
            Captions.Show("Portazo", best.transform.position);
            return true;
        }

        /// <summary>Roxy (telequinesis): cierra de golpe una puerta cerca de ti o tira algo en el cuarto de al lado.</summary>
        public void EscapeTelekinesis(ClownBrain clown)
        {
            if (_escapeRun == null || _escapeArea == null || _player == null || _escapeBusy) return;
            if (Random.value < 0.6f && ScareSlam()) return;
            ScareFall();
        }

        /// <summary>Algo se cae en el cuarto de al lado.</summary>
        void ScareFall()
        {
            var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            HorrorAudio.PlayAt("sfx_objeto_cae", _player.transform.position + dir * 7f, 1f, 30f);
            Captions.Show("Algo se cayó", _player.transform.position + dir * 7f);
        }
    }
}
