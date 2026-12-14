using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>
    /// Cámara de seguridad: en la saga, los payasos miran las cámaras de la casa desde sus monitores.
    /// Barre de lado a lado; si te ve, se pone roja y avisa a todos los payasos dónde estás.
    /// Sin energía se apaga.
    /// </summary>
    public class SecurityCamera : MonoBehaviour
    {
        public Transform head;
        public Light warningLight;
        public Renderer led;
        public float sweepAngle = 50f;
        public float sweepSpeed = 0.35f;
        public float range = 10f;
        public float halfAngle = 22f;

        float _seenFor;
        float _cooldown;
        float _phase;

        void Start() => _phase = Random.value * 10f;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameManager.GameState.Playing || head == null) return;

            bool powered = gm.Power == null || !gm.Power.Enabled || !gm.Power.Blackout;
            if (led != null) led.enabled = powered;
            if (!powered)
            {
                if (warningLight != null) warningLight.enabled = false;
                return;
            }

            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            else head.localRotation = Quaternion.Euler(20f, Mathf.Sin((Time.time + _phase) * sweepSpeed) * sweepAngle, 0f);

            var player = gm.Player;
            bool sees = player != null && !player.IsHidden && Sees(player);
            _seenFor = sees ? _seenFor + Time.deltaTime : 0f;
            if (warningLight != null) warningLight.enabled = sees || _cooldown > 0f;

            if (_seenFor > 0.6f && _cooldown <= 0f)
            {
                _cooldown = 8f;
                head.rotation = Quaternion.LookRotation(player.HeadPosition - head.position);
                HorrorAudio.PlayAt(HorrorAudio.Clip.Alarm, transform.position, 0.8f);
                GameUI.Toast("Una cámara te vio. Los payasos saben dónde estás");
                NoiseSystem.Emit(player.transform.position, 60f, this);
            }
        }

        bool Sees(PlayerController player)
        {
            var to = player.HeadPosition - head.position;
            float dist = to.magnitude;
            float r = player.IsCrouching && !player.FlashlightOn ? range * 0.6f : range;
            if (dist > r || Vector3.Angle(head.forward, to) > halfAngle) return false;
            if (Physics.Raycast(head.position + head.forward * 0.2f, to / dist, out var hit, dist, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerController>() == player;
            return false;
        }
    }
}
