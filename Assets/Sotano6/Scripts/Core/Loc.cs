using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Idiomas: el juego está escrito en español y cada texto visible pasa por <see cref="T"/>. En inglés se
    /// busca la traducción en la tabla (Loc.En.cs); si falta, se queda en español (y se avisa una vez en consola).
    /// Para textos con datos: <see cref="F"/>("Noche {0} de {1}", n, total).
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Loc
    {
        static Dictionary<string, string> _en;
        static HashSet<string> _missing;

        public static bool English => GameOptions.Language == Language.English;

        public static string T(string spanish)
        {
            if (string.IsNullOrEmpty(spanish) || !English) return spanish;
            _en ??= BuildEnglish();
            if (_en.TryGetValue(spanish, out var en)) return en;
            _missing ??= new HashSet<string>();
            if (_missing.Add(spanish)) Debug.Log($"[Sotano6] Falta traducir: \"{spanish}\"");
            return spanish;
        }

        public static string F(string spanishFormat, params object[] args) => string.Format(T(spanishFormat), args);
    }
}
