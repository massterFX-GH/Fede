using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Opciones del jugador (se guardan en el equipo): sensibilidad de la vista, brillo, subtítulos de los
    /// sonidos, vibración en el celular e idioma.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class GameOptions
    {
        const string P = "sotano6_op_";

        public static float Sensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(P + "sens", 1f), 0.25f, 2.5f);
            set { PlayerPrefs.SetFloat(P + "sens", Mathf.Clamp(value, 0.25f, 2.5f)); PlayerPrefs.Save(); }
        }

        /// <summary>1 = normal. Se aplica como exposición (paso de cámara) sobre la imagen final.</summary>
        public static float Brightness
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(P + "brillo", 1f), 0.5f, 2f);
            set { PlayerPrefs.SetFloat(P + "brillo", Mathf.Clamp(value, 0.5f, 2f)); PlayerPrefs.Save(); }
        }

        public static float ExposureOffset => Mathf.Log(Brightness, 2f);

        public static bool Subtitles
        {
            get => PlayerPrefs.GetInt(P + "subs", 1) == 1;
            set { PlayerPrefs.SetInt(P + "subs", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(P + "vibra", 1) == 1;
            set { PlayerPrefs.SetInt(P + "vibra", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Consejos para principiantes (tutorial de la primera noche). Al volver a prenderlos se repiten.</summary>
        public static bool Tips
        {
            get => PlayerPrefs.GetInt(P + "consejos", 1) == 1;
            set
            {
                if (value == Tips) return;
                PlayerPrefs.SetInt(P + "consejos", value ? 1 : 0);
                if (value) PlayerPrefs.SetInt(P + "consejos_ver", TipsVersion + 1);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Calidad gráfica. Hasta que el jugador elige una, la recomendada para su equipo.</summary>
        public static QualityLevel Quality
        {
            get
            {
                int v = PlayerPrefs.GetInt(P + "calidad", -1);
                return v < 0 ? GameQuality.Recommended : (QualityLevel)Mathf.Clamp(v, 0, 3);
            }
            set { PlayerPrefs.SetInt(P + "calidad", (int)value); PlayerPrefs.Save(); GameQuality.Apply(); }
        }

        /// <summary>
        /// Desenfoque de movimiento al girar la vista, de 0 (apagado) a 1. Por defecto va apagado en calidad Baja
        /// y en teléfonos, y a la mitad en lo demás.
        /// </summary>
        public static float MotionBlur
        {
            get
            {
                float v = PlayerPrefs.GetFloat(P + "desenfoque", -1f);
                if (v < 0f) return Application.isMobilePlatform || Quality == QualityLevel.Low ? 0f : 0.5f;
                return Mathf.Clamp01(v);
            }
            set { PlayerPrefs.SetFloat(P + "desenfoque", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Sube cada vez que se vuelven a prender los consejos: el tutorial los muestra otra vez.</summary>
        public static int TipsVersion => PlayerPrefs.GetInt(P + "consejos_ver", 0);

        /// <summary>Idioma: la primera vez se toma el del sistema (español si no es inglés).</summary>
        public static Language Language
        {
            get
            {
                int v = PlayerPrefs.GetInt(P + "idioma", -1);
                if (v < 0) return Application.systemLanguage == SystemLanguage.English ? Language.English : Language.Spanish;
                return v == 1 ? Language.English : Language.Spanish;
            }
            set { PlayerPrefs.SetInt(P + "idioma", (int)value); PlayerPrefs.Save(); }
        }
    }

    public enum Language { Spanish = 0, English = 1 }

    /// <summary>
    /// Vibración en el celular: cuando el payaso está cerca y cuando te atrapa. En PC no hace nada.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Haptics
    {
        static float _next;

        public static void Pulse(float minGap = 0.8f)
        {
            if (!GameOptions.Vibration || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + minGap;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        /// <summary>Latido: entre más cerca el payaso, más seguido vibra (de 2 s a 0.5 s).</summary>
        public static void Heartbeat(float closeness01)
        {
            if (closeness01 <= 0.05f) return;
            Pulse(Mathf.Lerp(2f, 0.5f, Mathf.Clamp01(closeness01)));
        }
    }
}
