using Sotano6.Core;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Fusible que hay que llevar al ascensor. Flota y gira para que se vea en la oscuridad.</summary>
    public class Fuse : Interactable
    {
        Vector3 _basePos;
        float _phase;

        public override string Prompt => "Recoger fusible";

        void Start()
        {
            _basePos = transform.position;
            _phase = Random.value * 10f;
        }

        void Update()
        {
            transform.position = _basePos + Vector3.up * (Mathf.Sin((Time.time + _phase) * 2f) * 0.06f);
            transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
        }

        public override void Interact(PlayerController player)
        {
            GameManager.Instance.CollectFuse(this);
            Destroy(gameObject);
        }
    }
}
