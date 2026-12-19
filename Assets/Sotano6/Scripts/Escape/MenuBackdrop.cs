using Sotano6.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Fondo del menú principal y de la pantalla de carga (historia de la noche): una foto de la casa que se
    /// mueve muy despacio, oscurecida, con una frase pintada como las pintadas de las paredes.
    /// Las fotos van en Resources/Sotano6/UI/Fondos/ (solo en la PC; se cambian dejando otras imágenes ahí).
    /// Si no hay fotos, el menú se queda como estaba (la escena 3D de fondo).
    /// </summary>
    [AutoStaticsCleanup]
    public partial class MenuBackdrop : MonoBehaviour
    {
        static Texture2D[] _photos;
        static bool _loaded;
        static int _photo = -1, _phrase = -1;
        static float _since;

        /// <summary>Frases pintadas (se traducen con Loc).</summary>
        static string[] _phrases;
        static string[] Phrases => _phrases ??= new[]
        {
            "NO ESTÁS SOLO", "ÉL TE ESCUCHA", "NO CORRAS", "SALGAN DEL SÓTANO", "¿QUIÉN APAGÓ LA LUZ?",
            "LA PUERTA DE GIS NO ESTABA AYER", "NO ABRAS LOS OJOS", "CUENTA HASTA 6", "AQUÍ NADIE DUERME",
            "ALFA ESTÁ MIRANDO", "YO SÍ ESCAPÉ", "NO MIRES ATRÁS",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<MenuBackdrop>() != null) return;
            var go = new GameObject("Sotano6_MenuBackdrop");
            DontDestroyOnLoad(go);
            go.AddComponent<MenuBackdrop>().useGUILayout = false; // sin GUILayout: se salta la pasada de Layout
        }

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _photos = Resources.LoadAll<Texture2D>("Sotano6/UI/Fondos");
        }

        public static bool HasPhotos { get { Load(); return _photos != null && _photos.Length > 0; } }

        /// <summary>Elige otra foto y otra frase (al abrir el menú o empezar una noche).</summary>
        public static void Shuffle()
        {
            Load();
            if (HasPhotos) _photo = (_photo + 1 + Random.Range(0, Mathf.Max(1, _photos.Length - 1))) % _photos.Length;
            _phrase = (_phrase + 1 + Random.Range(0, Phrases.Length - 1)) % Phrases.Length;
            _since = Time.unscaledTime;
        }

        /// <summary>Dibuja la foto (si hay) cubriendo la pantalla, oscurecida, con el paneo lento.</summary>
        public static void DrawPhoto(Rect screen, float darkness)
        {
            if (!HasPhotos) return;
            if (_photo < 0) Shuffle();
            var tex = _photos[_photo];
            if (tex == null) return;
            float t = (Time.unscaledTime - _since) / 30f;
            float zoom = 1.08f + 0.06f * Mathf.Sin(t * 1.3f);
            float aspect = tex.width / (float)tex.height, sa = screen.width / screen.height;
            float tw = 1f / zoom, th = 1f / zoom;
            if (aspect > sa) tw *= sa / aspect; else th *= aspect / sa;
            float ox = (1f - tw) * (0.5f + 0.4f * Mathf.Sin(t)), oy = (1f - th) * (0.5f + 0.3f * Mathf.Cos(t * 0.7f));
            GUI.DrawTextureWithTexCoords(screen, tex, new Rect(ox, oy, tw, th));
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, darkness);
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Frase pintada en rojo, ladeada, en la esquina que se pida.</summary>
        public static void DrawPhrase(Rect area, float alpha, int fontSize)
        {
            if (_phrase < 0) Shuffle();
            string text = Loc.T(Phrases[_phrase]);
            // Estilo guardado (texto blanco) y el color en GUI.color, que lo multiplica: mismo resultado sin crear un estilo por cuadro.
            var st = Sotano6.UI.StyleCache.Get(GUI.skin.label, size: fontSize, font: FontStyle.BoldAndItalic, align: TextAnchor.MiddleCenter, wrap: true, color: Color.white);
            var m = GUI.matrix;
            var oc = GUI.color;
            GUIUtility.RotateAroundPivot(-4f, area.center);
            // Pintura corrida: la misma frase un poco desplazada y más tenue.
            GUI.color = oc * new Color(0.45f, 0.02f, 0.02f, alpha * 0.55f);
            GUI.Label(new Rect(area.x + 3, area.y + 4, area.width, area.height), text, st);
            GUI.color = oc * new Color(0.78f, 0.06f, 0.05f, alpha);
            GUI.Label(area, text, st);
            GUI.color = oc;
            GUI.matrix = m;
        }

        GameManager.GameState _last = GameManager.GameState.Playing;

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.State != _last)
            {
                if (gm.State == GameManager.GameState.Menu) Shuffle();
                _last = gm.State;
            }
            // Solo en el menú principal (no en la elección de integrante, que tiene su propio fondo).
            if (gm.State != GameManager.GameState.Menu || EscapeUI.Selecting || !HasPhotos) return;
            GUI.depth = 50; // detrás del menú
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            DrawPhoto(screen, 0.55f);
            float h = Screen.height;
            DrawPhrase(new Rect(Screen.width * 0.72f, h * 0.70f, Screen.width * 0.26f, h * 0.14f), 0.85f, Mathf.RoundToInt(h * 0.045f));
        }
    }
}
