using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.UI
{
    /// <summary>
    /// Variantes de un GUIStyle (otro tamaño, negritas, alineación, color) guardadas para no crear un estilo nuevo
    /// en cada cuadro dentro de OnGUI: eso generaba basura de memoria todo el tiempo y tirones en teléfonos.
    /// Uso: <c>StyleCache.Get(_small, size: 14, align: TextAnchor.MiddleCenter)</c> en vez de
    /// <c>new GUIStyle(_small) { fontSize = 14, alignment = TextAnchor.MiddleCenter }</c>.
    /// El estilo devuelto es compartido: no lo modifiques después de pedirlo.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class StyleCache
    {
        readonly struct Key : System.IEquatable<Key>
        {
            readonly GUIStyle _base;
            readonly int _size, _font, _align, _wrap, _rich, _clip;
            readonly Color32 _color;
            readonly bool _hasColor;

            public Key(GUIStyle b, int size, int font, int align, int wrap, int rich, int clip, Color? color)
            {
                _base = b; _size = size; _font = font; _align = align; _wrap = wrap; _rich = rich; _clip = clip;
                _hasColor = color.HasValue;
                _color = color.HasValue ? (Color32)color.Value : default;
            }

            public bool Equals(Key o) =>
                ReferenceEquals(_base, o._base) && _size == o._size && _font == o._font && _align == o._align && _wrap == o._wrap &&
                _rich == o._rich && _clip == o._clip && _hasColor == o._hasColor &&
                _color.r == o._color.r && _color.g == o._color.g && _color.b == o._color.b && _color.a == o._color.a;

            public override bool Equals(object obj) => obj is Key k && Equals(k);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = _base != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_base) : 0;
                    h = h * 31 + _size; h = h * 31 + _font; h = h * 31 + _align; h = h * 31 + _wrap; h = h * 31 + _rich; h = h * 31 + _clip;
                    if (_hasColor) h = h * 31 + (_color.r | (_color.g << 8) | (_color.b << 16) | (_color.a << 24));
                    return h;
                }
            }
        }

        static Dictionary<Key, GUIStyle> _cache;

        /// <summary>Copia guardada de <paramref name="baseStyle"/> con los cambios indicados (los que se omiten quedan igual).</summary>
        public static GUIStyle Get(GUIStyle baseStyle, int size = 0, FontStyle? font = null, TextAnchor? align = null,
                                   bool? wrap = null, Color? color = null, bool? rich = null, TextClipping? clip = null)
        {
            if (baseStyle == null) return GUIStyle.none;
            _cache ??= new Dictionary<Key, GUIStyle>();
            var key = new Key(baseStyle, size, font.HasValue ? (int)font.Value : -1, align.HasValue ? (int)align.Value : -1,
                              wrap.HasValue ? (wrap.Value ? 1 : 0) : -1, rich.HasValue ? (rich.Value ? 1 : 0) : -1,
                              clip.HasValue ? (int)clip.Value : -1, color);
            if (_cache.TryGetValue(key, out var st)) return st;
            // Tope de seguridad: tamaños que dependen de la pantalla podrían llenar la tabla al cambiar de resolución.
            if (_cache.Count > 600) _cache.Clear();
            st = new GUIStyle(baseStyle);
            if (size > 0) st.fontSize = size;
            if (font.HasValue) st.fontStyle = font.Value;
            if (align.HasValue) st.alignment = align.Value;
            if (wrap.HasValue) st.wordWrap = wrap.Value;
            if (rich.HasValue) st.richText = rich.Value;
            if (clip.HasValue) st.clipping = clip.Value;
            if (color.HasValue) st.normal.textColor = color.Value;
            _cache[key] = st;
            return st;
        }

        static GUIContent _content;

        /// <summary>Un GUIContent reusado para medir textos (CalcSize, CalcHeight) sin crear uno nuevo cada vez.</summary>
        public static GUIContent Content(string text)
        {
            _content ??= new GUIContent();
            _content.text = text;
            return _content;
        }
    }
}
