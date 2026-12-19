#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Sotano6.EditorTools
{
    /// <summary>
    /// Freno de compilación (19 dic): la versión web solo se compila con WebGL como plataforma activa.
    /// URP decide qué variantes de shader quitar según la plataforma ACTIVA del editor, no la de la compilación.
    /// La versión web compilada con PC activo usó el asset de URP de PC (PC_RPAsset), quitó todas las variantes de
    /// UberPost y en el navegador el post (desenfoque, color, grano) dejó de funcionar.
    /// Solución: cambiar primero la plataforma activa (Build Profiles) y luego compilar.
    /// </summary>
    public class Sotano6BuildTargetGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => int.MinValue + 10;

        public void OnPreprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            var active = EditorUserBuildSettings.activeBuildTarget;
            if (target == BuildTarget.WebGL && target != active)
                throw new BuildFailedException(
                    $"[Sotano6] Se pidió compilar para {target} pero la plataforma activa es {active}. " +
                    "URP quitaría shaders con los ajustes de la otra plataforma (en web se pierde UberPost). " +
                    "Cambia primero la plataforma activa y vuelve a compilar.");
        }
    }
}
#endif
