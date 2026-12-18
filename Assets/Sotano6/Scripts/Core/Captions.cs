using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Subtítulos de los sonidos importantes ("[Risa arriba]", "[Pasos cerca, a la izquierda]"). Los dibuja
    /// EscapeUI abajo al centro si el jugador los tiene encendidos en Opciones.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Captions
    {
        public struct Line
        {
            public string Text;
            public float Until;
            public Vector3? At;
        }

        static List<Line> _lines;
        public static List<Line> Lines => _lines ??= new List<Line>();

        /// <summary>Muestra un subtítulo (texto en español; se traduce solo). Con posición, dice de qué lado viene.</summary>
        public static void Show(string spanish, Vector3? worldPos = null, float seconds = 3f)
        {
            if (!GameOptions.Subtitles || string.IsNullOrEmpty(spanish)) return;
            var text = spanish;
            var list = Lines;
            // El mismo sonido repetido solo alarga el que ya está.
            for (int i = 0; i < list.Count; i++)
                if (list[i].Text == text)
                {
                    var l = list[i];
                    l.Until = Time.unscaledTime + seconds;
                    l.At = worldPos;
                    list[i] = l;
                    return;
                }
            list.Add(new Line { Text = text, Until = Time.unscaledTime + seconds, At = worldPos });
            if (list.Count > 4) list.RemoveAt(0);
        }

        /// <summary>De qué lado suena algo respecto a la cámara: izquierda, derecha, atrás, arriba o abajo.</summary>
        public static string Direction(Vector3 worldPos)
        {
            var cam = Camera.main;
            if (cam == null) return "";
            var to = worldPos - cam.transform.position;
            if (to.y > 2.6f) return Loc.T("arriba");
            if (to.y < -2.6f) return Loc.T("abajo");
            var local = cam.transform.InverseTransformDirection(to);
            if (local.z < -Mathf.Abs(local.x)) return Loc.T("atrás");
            if (local.x < -0.4f * Mathf.Abs(local.z)) return Loc.T("a la izquierda");
            if (local.x > 0.4f * Mathf.Abs(local.z)) return Loc.T("a la derecha");
            return Loc.T("enfrente");
        }

        /// <summary>El texto que se ve: "[Risa, arriba]" (traducido; el lado se calcula al dibujar).</summary>
        public static string Render(Line l)
        {
            var label = Loc.T(l.Text);
            return l.At.HasValue ? $"[{label}, {Direction(l.At.Value)}]" : $"[{label}]";
        }

        public static void Prune()
        {
            var list = Lines;
            for (int i = list.Count - 1; i >= 0; i--)
                if (Time.unscaledTime > list[i].Until) list.RemoveAt(i);
        }

        public static void Clear() => Lines.Clear();
    }
}
