using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Objeto del objetivo que se recoge: fusible (da energía) o pelota del show (se lleva al agujero).</summary>
    public class Pickup : Interactable
    {
        public enum Kind { Fuse, Ball }

        public Kind kind = Kind.Fuse;
        Vector3 _basePos;
        float _phase;

        public override string Prompt => kind == Kind.Fuse ? "Recoger fusible" : "Recoger pelota";

        void Start()
        {
            _basePos = transform.position;
            _phase = Random.value * 10f;
        }

        void Update()
        {
            if (kind != Kind.Fuse) return;
            transform.position = _basePos + Vector3.up * (Mathf.Sin((Time.time + _phase) * 2f) * 0.06f);
            transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
        }

        public override void Interact(PlayerController player)
        {
            HorrorAudio.Play2D(HorrorAudio.Clip.Candle, 0.6f);
            if (kind == Kind.Fuse) GameManager.Instance.CollectFuse();
            else GameManager.Instance.CollectBall();
            Destroy(gameObject);
        }
    }
}
