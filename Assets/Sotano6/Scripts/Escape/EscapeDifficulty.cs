using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Escape
{
    public enum Difficulty { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>
    /// Las 3 dificultades del modo escape. Cada una multiplica casi todo: qué tan rápido caminan los payasos,
    /// qué tan lejos ven y oyen, cuánto tardan en perderte, cuánto se te quedan viendo antes de venir por ti,
    /// cuántas noches tienes, la batería y el cansancio, qué tan lejos están al despertar y cada cuánto hay sustos.
    /// </summary>
    public static class EscapeDifficulty
    {
        const string Key = "sotano6_dificultad";

        public static Difficulty Current
        {
            get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Difficulty.Normal), 0, 2);
            set { PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); }
        }

        static float Pick(Difficulty d, float easy, float normal, float hard) => d == Difficulty.Easy ? easy : d == Difficulty.Hard ? hard : normal;

        public static string Name(Difficulty d) => Loc.T(d == Difficulty.Easy ? "Fácil" : d == Difficulty.Hard ? "Difícil" : "Normal");

        public static string Blurb(Difficulty d) => Loc.T(d == Difficulty.Easy
            ? "6 noches. Payasos más lentos y despistados; despiertas lejos de ellos."
            : d == Difficulty.Hard
                ? "3 noches. Payasos rápidos que ven y oyen más lejos; te cansas antes y hay más sustos."
                : "5 noches. La experiencia pensada.");

        /// <summary>Velocidad al caminar de los payasos (lento y rápido).</summary>
        public static float ClownSpeed(Difficulty d) => Pick(d, 0.85f, 1f, 1.12f);
        public static float Sight(Difficulty d) => Pick(d, 0.8f, 1f, 1.2f);
        public static float Hearing(Difficulty d) => Pick(d, 0.75f, 1f, 1.3f);
        /// <summary>Segundos que te siguen buscando cuando te pierden de vista.</summary>
        public static float LoseSight(Difficulty d) => Pick(d, 0.7f, 1f, 1.4f);
        /// <summary>Segundos que se quedan quietos viéndote antes de caminar rápido hacia ti.</summary>
        public static float Stare(Difficulty d) => Pick(d, 2.6f, 2f, 1.4f);
        public static int Lives(Difficulty d) => d == Difficulty.Easy ? 6 : d == Difficulty.Hard ? 3 : 5;
        /// <summary>Batería de la linterna al empezar.</summary>
        public static float Battery(Difficulty d) => Pick(d, 0.85f, 0.65f, 0.45f);
        public static float StaminaDrain(Difficulty d) => Pick(d, 0.8f, 1f, 1.2f);
        public static float Noise(Difficulty d) => Pick(d, 0.85f, 1f, 1.15f);
        /// <summary>Zonas de distancia mínima entre tú y el payaso al despertar.</summary>
        public static int WakeHops(Difficulty d) => d == Difficulty.Easy ? 3 : d == Difficulty.Hard ? 1 : 2;
        /// <summary>Segundos que el payaso espera sin moverse al despertar tú.</summary>
        public static float WakeWait(Difficulty d) => Pick(d, 22f, 12f, 6f);
        /// <summary>Segundos promedio entre sustos (apagón, risa, portazo).</summary>
        public static float ScareEvery(Difficulty d) => Pick(d, 150f, 100f, 65f);
        public static float StalkGap(Difficulty d) => Pick(d, 1.4f, 1f, 0.7f);
        public static float LockerCheck(Difficulty d) => Pick(d, -0.1f, 0f, 0.15f);
    }
}
