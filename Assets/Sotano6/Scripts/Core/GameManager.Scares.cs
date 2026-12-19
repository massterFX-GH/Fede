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
    /// Sustos al azar del modo escape. Cada cuánto depende de la dificultad; nunca durante una persecución, ni
    /// en los 25 s después de una, ni con el tiempo detenido.
    /// 19 dic (pedido: "sustos menos predecibles"): el intervalo varía mucho más, a veces llegan dos seguidos,
    /// nunca se repite ninguno de los dos anteriores, y hay sustos nuevos: susurro detrás de ti, pasos en el piso
    /// de arriba o de abajo (apagados, como a través del techo), una perilla que alguien sacude y el sonido propio
    /// del payaso de la noche (cascabeles y bocina de Bufo, cajita de Roxy, pisadas de Mini Mini).
    /// </summary>
    public partial class GameManager
    {
        float _scareTimer;
        bool _scareBlackout;
        int _lastScare = -1, _lastScare2 = -1;
        float _lastChaseSeen = -999f;
        float _doubleScareAt = -1f;

        const int ScareKinds = 8;

        void EscapeResetScares()
        {
            _scareTimer = Random.Range(30f, 75f);
            _scareBlackout = false;
            _doubleScareAt = -1f;
            _lastScare = _lastScare2 = -1;
        }

        void EscapeTickScares()
        {
            if (_escapeRun == null || _escapeArea == null || _player == null || _escapeBusy || _scareBlackout) return;
            foreach (var c in _clowns)
                if (c != null && c.SameAreaAsPlayer && c.Current == ClownBrain.State.Chase) { _lastChaseSeen = Time.time; return; }
            // Después de una persecución, un respiro: el susto siguiente pega más si antes hubo calma.
            if (Time.time - _lastChaseSeen < 25f) return;

            if (_doubleScareAt > 0f && Time.time >= _doubleScareAt)
            {
                _doubleScareAt = -1f;
                RunScare(PickScare());
                return;
            }

            _scareTimer -= Time.deltaTime;
            if (_scareTimer > 0f) return;
            _scareTimer = EscapeDifficulty.ScareEvery(_escapeRun.Difficulty) * Random.Range(0.45f, 1.6f);
            // De vez en cuando, uno justo detrás del otro.
            if (Random.value < 0.15f) _doubleScareAt = Time.time + Random.Range(4f, 9f);
            RunScare(PickScare());
        }

        /// <summary>Uno al azar (con pesos), distinto de los dos anteriores.</summary>
        int PickScare()
        {
            bool house = !IsBackroomsArea(_escapeArea.Id);
            float total = 0f;
            for (int i = 0; i < ScareKinds; i++) total += ScareWeight(i, house);
            float r = Random.value * total;
            int pick = 0;
            for (int i = 0; i < ScareKinds; i++)
            {
                float w = ScareWeight(i, house);
                if (w <= 0f) continue;
                pick = i;
                if (r < w) break;
                r -= w;
            }
            _lastScare2 = _lastScare;
            _lastScare = pick;
            return pick;
        }

        float ScareWeight(int kind, bool house)
        {
            if (kind == _lastScare || kind == _lastScare2) return 0f;
            switch (kind)
            {
                case 4: return 0.6f;            // susurro detrás: raro, para que no pierda fuerza
                case 5: return house ? 1.2f : 0f; // pasos arriba/abajo: solo en la casa
                case 7: return 1.6f;            // el sonido del payaso de la noche
                default: return 1f;
            }
        }

        void RunScare(int kind)
        {
            switch (kind)
            {
                case 0: StartCoroutine(ScareBlackout()); break;
                case 1: ScareLaugh(); break;
                case 2: if (!ScareSlam()) ScareLaugh(); break;
                case 3: ScareFall(); break;
                case 4: ScareWhisper(); break;
                case 5: ScareStepsOtherFloor(); break;
                case 6: if (!ScareRattle()) ScareFall(); break;
                default: StartCoroutine(ScareClownSignature()); break;
            }
        }

        /// <summary>Alguien susurra justo detrás de ti.</summary>
        void ScareWhisper()
        {
            var t = _player.transform;
            var pos = _player.HeadPosition - t.forward * 1.3f + t.right * Random.Range(-0.5f, 0.5f);
            HorrorAudio.PlayAt("sfx_payaso_susurro", pos, 0.75f, 6f);
            Captions.Show("Un susurro detrás de ti", pos, 3f);
            Haptics.Pulse(0.3f, 60);
        }

        /// <summary>Pasos en el piso de arriba (o de abajo): se oyen apagados, como a través del techo.</summary>
        void ScareStepsOtherFloor()
        {
            bool up = Random.value < 0.6f;
            if (_escapeArea.Id == HouseArea.Roof) up = false;
            if (_escapeArea.Id == HouseArea.Basement) up = true;
            var p = _player.transform.position + Vector3.up * (up ? HouseArea.StoryHeight : -HouseArea.StoryHeight)
                    + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(2f, 6f);
            PlayMuffled(Random.value < 0.3f ? "sfx_payaso_corre" : "sfx_payaso_pasos", p, 0.9f, 4f);
            Captions.Show(up ? "Pasos en el piso de arriba" : "Pasos en el piso de abajo", null, 4f);
        }

        /// <summary>La perilla de una puerta cerrada cerca de ti: alguien intenta abrirla.</summary>
        bool ScareRattle()
        {
            if (!_house.TryGetValue(_escapeArea.Id, out var f) || f.Root == null) return false;
            var p = _player.transform.position;
            foreach (var d in f.Root.GetComponentsInChildren<HouseDoor>())
            {
                if (d.IsOpen) continue;
                float dist = Vector3.Distance(d.transform.position, p);
                if (dist < 3f || dist > 12f) continue;
                HorrorAudio.PlayAt("sfx_puerta_bloqueada", d.transform.position, 1f, 18f);
                Captions.Show("Alguien sacude una perilla", d.transform.position, 3f);
                return true;
            }
            return false;
        }

        /// <summary>El sonido propio del payaso de esta noche, lejos o en otro piso (aunque no esté ahí).</summary>
        IEnumerator ScareClownSignature()
        {
            var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            var far = _player.transform.position + dir * Random.Range(8f, 14f);
            switch (ClownProfile.Final(_escapeRun.ClownId))
            {
                case "Roxy":
                    HorrorAudio.PlayAt("sfx_caja_musical", far, 0.8f, 30f);
                    Captions.Show("Una cajita de música", far, 4f);
                    break;
                case "MiniMini":
                    var above = _player.transform.position + Vector3.up * HouseArea.StoryHeight + dir * 3f;
                    Captions.Show("Pisadas pesadas arriba", null, 3f);
                    for (int i = 0; i < 4; i++)
                    {
                        PlayMuffled("sfx_tabla_suelo", above + dir * i * 1.2f, 1f, 1.2f);
                        Haptics.Pulse(0.2f, 50);
                        yield return new WaitForSeconds(0.85f);
                    }
                    break;
                default:
                    HorrorAudio.PlayAt(Random.value < 0.5f ? "sfx_cascabeles" : "sfx_bocina_payaso", far, 0.8f, 30f);
                    Captions.Show("Cascabeles a lo lejos", far, 3f);
                    break;
            }
        }

        /// <summary>Un sonido 3D apagado (filtro de graves), como si viniera del otro lado de una losa.</summary>
        static void PlayMuffled(string name, Vector3 pos, float volume, float seconds)
        {
            var clip = HorrorAudio.File(name);
            if (clip == null) return;
            var go = new GameObject("Sfx_apagado_" + name);
            go.transform.position = pos;
            var s = HorrorAudio.Make3DSource(go, 14f);
            var lp = go.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 650f;
            s.pitch = Random.Range(0.92f, 1.04f);
            s.PlayOneShot(clip, volume);
            Destroy(go, Mathf.Min(clip.length, seconds + 1f) + 0.2f);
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
            Haptics.Pulse(0.3f, 120);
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
            if (bestD < 9f) Haptics.Pulse(0.3f, 90);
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
