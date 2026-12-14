using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>Ruidos que los payasos pueden oír: pasos, objetos lanzados, globos que explotan.</summary>
    [AutoStaticsCleanup]
    public static partial class NoiseSystem
    {
        /// <summary>Posición, radio en metros y quién lo hizo (puede ser null).</summary>
        public static event Action<Vector3, float, object> OnNoise;

        public static void Emit(Vector3 position, float radius, object source = null) => OnNoise?.Invoke(position, radius, source);
    }
}
