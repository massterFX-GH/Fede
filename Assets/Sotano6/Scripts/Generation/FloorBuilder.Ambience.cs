using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Generation
{
    public static partial class FloorBuilder
    {
        /// <summary>
        /// Vuelve a poner la luz ambiente y la niebla de un escenario. En el modo escape todas las zonas de la casa
        /// están armadas a la vez, así que al pasar de una a otra hay que volver a poner su ambiente.
        /// </summary>
        public static void ApplyAmbienceFor(ScenarioDefinition scenario)
        {
            if (scenario != null) ApplyAmbience(scenario);
        }
    }
}
