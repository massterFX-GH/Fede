using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Progreso guardado entre partidas (PlayerPrefs; en la web queda en el navegador).
    /// Lo que ya se guardaba en otros lados sigue igual: escapes y desbloqueos (Characters), finales y
    /// mejores tiempos (EscapeExits), álbum (StoryAlbum), dificultad. Aquí se agrega: último integrante,
    /// noches jugadas, veces atrapado, escapes y mejor tiempo por integrante y racha del reto del día.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Progress
    {
        const string P = "sotano6_pr_";

        public static string LastCharacter
        {
            get => PlayerPrefs.GetString(P + "last_char", "");
            set { PlayerPrefs.SetString(P + "last_char", value ?? ""); PlayerPrefs.Save(); }
        }

        public static int RunsPlayed => PlayerPrefs.GetInt(P + "runs", 0);
        public static int TimesCaught => PlayerPrefs.GetInt(P + "caught", 0);
        public static int CharEscapes(string id) => PlayerPrefs.GetInt(P + "esc_" + id, 0);
        public static float CharBest(string id) => PlayerPrefs.GetFloat(P + "best_" + id, 0f);
        public static int BestStreak => PlayerPrefs.GetInt(P + "streak_best", 0);

        /// <summary>Días seguidos ganando el reto del día. Si ayer no se ganó, la racha ya se perdió (0).</summary>
        public static int DailyStreak
        {
            get
            {
                string last = PlayerPrefs.GetString(P + "streak_day", "");
                if (last != Today && last != Yesterday) return 0;
                return PlayerPrefs.GetInt(P + "streak", 0);
            }
        }

        public static bool DailyWonToday => PlayerPrefs.GetString(P + "streak_day", "") == Today;

        static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        static string Yesterday => DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

        public static void RunStarted(EscapeRun run)
        {
            PlayerPrefs.SetInt(P + "runs", RunsPlayed + 1);
            if (run.Character != null) PlayerPrefs.SetString(P + "last_char", run.Character.Id);
            PlayerPrefs.Save();
        }

        public static void Caught()
        {
            PlayerPrefs.SetInt(P + "caught", TimesCaught + 1);
            PlayerPrefs.Save();
        }

        public static void Won(EscapeRun run, float seconds)
        {
            if (run.Character != null)
            {
                string id = run.Character.Id;
                PlayerPrefs.SetInt(P + "esc_" + id, CharEscapes(id) + 1);
                float best = CharBest(id);
                if (best <= 0f || seconds < best) PlayerPrefs.SetFloat(P + "best_" + id, seconds);
            }
            if (run.Daily && !DailyWonToday)
            {
                int streak = DailyStreak + 1;
                PlayerPrefs.SetInt(P + "streak", streak);
                PlayerPrefs.SetString(P + "streak_day", Today);
                if (streak > BestStreak) PlayerPrefs.SetInt(P + "streak_best", streak);
            }
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SaveOnQuit() => Application.quitting += PlayerPrefs.Save;
    }
}
