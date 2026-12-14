namespace Sotano6.Core
{
    /// <summary>
    /// Textos de la historia: la intro, la nota de cada escenario y la frase que aparece al llegar a cada piso.
    /// Todo en un solo sitio para que el equipo (y Fede) lo pueda revisar y cambiar sin tocar el resto del código.
    /// </summary>
    public static class Story
    {
        /// <summary>Pantallas de la intro, antes de la casa.</summary>
        public static readonly string[] Intro =
        {
            "Hace años, los payasos de la Deep Web llegaron a la casa de Fede.\nLos echamos. Pensamos que no iban a volver.",
            "Esta noche, al volver del show, la casa estaba a oscuras.\nNadie contesta el teléfono. Nadie del equipo está.",
            "En la pared del pasillo había una sola palabra pintada:\n\nVOLVEREMOS",
            "Y en el celular, un mensaje de un número desconocido:\n\n\"Están todos abajo. Te esperamos en el Sótano 6.\"\n— A.",
            "Esta vez no vas a esperar a que vengan ellos.\n\nVas a bajar tú.",
        };

        /// <summary>Nota que se encuentra al llegar a cada escenario.</summary>
        public static string NoteFor(string scenarioId)
        {
            switch (scenarioId)
            {
                case "casa":
                    return "Fede:\n\nSi estás leyendo esto, ya entraste. Bien.\n" +
                           "La entrada al sótano está detrás del ropero.\n" +
                           "Dejé mis huellas para que no te pierdas,\npero solo se ven con la cámara del celular.\n\n" +
                           "No hagas ruido. No están solos.\n\n— A.";
                case "sotano":
                    return "Fede:\n\nEl ascensor no tiene corriente.\n" +
                           "Busca los fusibles y no dejes que se acabe la energía:\n" +
                           "a oscuras, ellos ven mejor que tú.\n\n— A.";
                case "tuneles":
                    return "Estos túneles conectan todas las casas del barrio.\n" +
                           "Alguien los cavó a mano, de noche, durante años.\n\n" +
                           "Si oyes tu propia voz llamándote… no vayas.";
                case "hospital":
                    return "INFORME DMD — Sótano 6\n\n" +
                           "Sujetos: 5. Estado: fuera de control.\n" +
                           "Recomendación: cerrar el piso y no volver a abrirlo.\n\n" +
                           "(Las cámaras siguen encendidas.)";
                case "edificio":
                    return "Nadie vive aquí desde hace años.\n" +
                           "Pero las luces se encienden solas cada noche\n" +
                           "y alguien sigue inflando globos.";
                case "hotel":
                    return "HOTEL — Habitación 6\n\n" +
                           "Bienvenido, Fede. Su fiesta ya empezó.\n" +
                           "Todas las habitaciones están ocupadas.\n\n— La gerencia";
                case "alfa":
                    return "Llegaste más lejos que nadie.\n" +
                           "Ahora ya sé cómo piensas, cómo corres y dónde te escondes.\n\n— A.";
                case "templo":
                    return "Cuatro velas para abrir el camino.\n" +
                           "Cada vez que enciendas una, ellos sabrán dónde estás.";
                case "show":
                    return "El escenario del show, pero sin público.\n" +
                           "Mete las pelotas en el agujero como en el juego de siempre.\n\n" +
                           "Esta vez el que te está esperando es Beta.";
                default:
                    return "…";
            }
        }

        /// <summary>Frase corta que aparece bajo el título del piso.</summary>
        public static string LineFor(string scenarioId)
        {
            switch (scenarioId)
            {
                case "casa": return "Algo se mueve en la casa.";
                case "sotano": return "Aquí empezó todo… y nunca terminó.";
                case "tuneles": return "Túneles bajo las casas del barrio.";
                case "hospital": return "El lugar de donde salieron.";
                case "edificio": return "Nadie vive aquí. Nadie debería.";
                case "hotel": return "Todas las habitaciones están ocupadas.";
                case "alfa": return "Ya sabe que estás aquí.";
                case "templo": return "Enciende las velas antes de que te encuentren.";
                case "show": return "Sin público. Beta te espera.";
                default: return "";
            }
        }
    }
}
