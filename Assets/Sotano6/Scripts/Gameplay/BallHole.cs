using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Player;

namespace Sotano6.Gameplay
{
    /// <summary>El agujero del centro del escenario de "El mundo de Fede": ahí van las pelotas.</summary>
    public class BallHole : Interactable
    {
        public override string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                return gm.CarriedBalls > 0 ? $"Meter {gm.CarriedBalls} pelota(s) en el agujero" : "Aquí van las pelotas rojas y azules";
            }
        }

        public override bool CanInteract(PlayerController player) => GameManager.Instance.CarriedBalls > 0;

        public override void Interact(PlayerController player)
        {
            HorrorAudio.PlayAt(HorrorAudio.Clip.Pop, transform.position, 0.8f);
            GameManager.Instance.DepositBalls();
        }
    }
}
