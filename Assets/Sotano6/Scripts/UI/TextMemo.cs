using System.Collections.Generic;
using Sotano6.Core;

namespace Sotano6.UI
{
    /// <summary>
    /// Textos del HUD que se arman con datos (reloj, contadores, nombres) pero cambian poco: se guarda el último
    /// resultado y solo se vuelve a armar si cambia algún dato o el idioma. Así OnGUI no crea texto nuevo cada cuadro.
    /// Los datos de texto se comparan por referencia (Loc.T devuelve siempre la misma cadena para la misma clave).
    /// </summary>
    public sealed class TextMemo
    {
        object _a, _b, _c;
        long _n0 = long.MinValue, _n1, _n2;
        bool _en;
        string _value;

        public string Value => _value;

        /// <summary>True si los datos son los mismos que la última vez (y <see cref="Value"/> sigue sirviendo).</summary>
        public bool Same(object a = null, object b = null, object c = null, long n0 = 0, long n1 = 0, long n2 = 0)
        {
            bool en = Loc.English;
            if (_value != null && ReferenceEquals(a, _a) && ReferenceEquals(b, _b) && ReferenceEquals(c, _c)
                && n0 == _n0 && n1 == _n1 && n2 == _n2 && en == _en) return true;
            _a = a; _b = b; _c = c; _n0 = n0; _n1 = n1; _n2 = n2; _en = en;
            _value = null;
            return false;
        }

        public string Set(string value) => _value = value;

        /// <summary>Olvida el texto guardado (también lo usa la limpieza automática de estáticos al entrar a Play).</summary>
        public void Clear()
        {
            _a = _b = _c = null;
            _n0 = long.MinValue; _n1 = _n2 = 0;
            _value = null;
        }

        static readonly Dictionary<string, string> _upper = new Dictionary<string, string>();

        /// <summary>ToUpper recordado: el mismo texto en mayúsculas sin crearlo de nuevo cada cuadro.</summary>
        public static string Upper(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (!_upper.TryGetValue(s, out var u))
            {
                if (_upper.Count > 512) _upper.Clear();
                u = s.ToUpper();
                _upper[s] = u;
            }
            return u;
        }
    }
}
