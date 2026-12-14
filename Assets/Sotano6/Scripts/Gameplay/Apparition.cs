using Sotano6.Audio;
using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>
    /// Aparición: un payaso quieto al fondo de un pasillo que desaparece cuando lo miras.
    /// Se usa en la casa de Fede (el prólogo) para asustar sin persecuciones.
    /// </summary>
    public class Apparition : MonoBehaviour
    {
        float _lookedAt;
        float _life = 25f;

        void Update()
        {
            var gm = GameManager.Instance;
            var player = gm != null ? gm.Player : null;
            _life -= Time.deltaTime;
            if (player == null || _life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            var cam = player.Cam.transform;
            var head = transform.position + Vector3.up * 1.8f;
            var to = head - cam.position;
            transform.rotation = Quaternion.LookRotation(new Vector3(-to.x, 0f, -to.z));

            bool looking = Vector3.Angle(cam.forward, to) < 18f &&
                           !Physics.Raycast(cam.position, to.normalized, to.magnitude - 0.5f, ~0, QueryTriggerInteraction.Ignore);
            if (looking) _lookedAt += Time.deltaTime;
            if (_lookedAt > 0.35f)
            {
                HorrorAudio.Play2D(HorrorAudio.Clip.Stinger, 0.7f);
                Destroy(gameObject);
            }
        }
    }
}
