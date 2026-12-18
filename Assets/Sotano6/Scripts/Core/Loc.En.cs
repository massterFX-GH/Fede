using System.Collections.Generic;

namespace Sotano6.Core
{
    /// <summary>Traducciones al inglés (español → inglés). Agregar aquí cada texto nuevo que se vea en pantalla.</summary>
    public static partial class Loc
    {
        static Dictionary<string, string> BuildEnglish()
        {
            var d = new Dictionary<string, string>();
            void A(string es, string en) => d[es] = en;

            // ---- Opciones, álbum, subtítulos ----
            A("Opciones", "Options");
            A("OPCIONES", "OPTIONS");
            A("Cerrar", "Close");
            A("Sensibilidad de la vista", "Look sensitivity");
            A("Brillo", "Brightness");
            A("El cuadro oscuro debe verse apenas", "The dark square should be barely visible");
            A("Subtítulos de sonidos (risas, pasos, portazos…)", "Sound subtitles (laughs, footsteps, slams…)");
            A("Vibración en el celular cuando el payaso está cerca", "Phone vibration when the clown is near");
            A("Idioma", "Language");
            A("Álbum {0}/{1}", "Album {0}/{1}");
            A("ÁLBUM DE LA CASA", "HOUSE ALBUM");
            A("Pistas encontradas: {0} de {1}. Cada noche aparecen algunas nuevas en la casa.", "Clues found: {0} of {1}. New ones appear in the house every night.");
            A("Nueva pista en el álbum ({0}/{1})", "New clue in the album ({0}/{1})");
            A("Recoger", "Pick up");
            A("Recoger {0}", "Pick up {0}");
            A("Nota", "Note");
            A("Foto", "Photo");
            A("Cinta VHS", "VHS tape");
            A("arriba", "above");
            A("abajo", "below");
            A("atrás", "behind");
            A("a la izquierda", "to the left");
            A("a la derecha", "to the right");
            A("enfrente", "ahead");
            A("Se fue la luz", "Power outage");
            A("Se fue la luz…", "The lights went out…");
            A("Risa a lo lejos", "Laughter in the distance");
            A("Risa en el piso de arriba", "Laughter upstairs");
            A("Risa en el piso de abajo", "Laughter downstairs");
            A("Portazo", "Door slams");
            A("Algo se cayó", "Something fell");
            A("Alguien tararea", "Someone humming");
            A("Cascabeles", "Jingle bells");
            A("Risa de payaso", "Clown laughter");
            A("Pasos", "Footsteps");
            A("Pasos rápidos", "Fast footsteps");
            A("Pasos que se acercan", "Footsteps coming closer");
            A("Una voz te llama", "A voice calls you");
            A("Susurro", "Whisper");
            A("¡Bocina! Te vio", "Honk! It saw you");
            A("Globo reventado", "Balloon popped");
            A("Juguete chillón", "Squeaky toy");
            A("Caja de música", "Music box");

            // ---- Trampas y escondites ----
            A("¡POP! Agáchate para pasar bajo los globos", "POP! Crouch to pass under the balloons");
            A("¡Cascabeles! Agachado pasas sin que suenen", "Bells! Crouch to sneak past without ringing them");
            A("¡Pisaste un juguete chillón! Fíjate dónde pisas", "You stepped on a squeaky toy! Watch your step");
            A("Pisaste una baldosa suelta: ¡cierra la caja de música!", "You stepped on a loose tile: close the music box!");
            A("Cerrar la caja de música", "Close the music box");
            A("Esconderse", "Hide");
            A("Esconderse bajo la cama", "Hide under the bed");
            A("Aguantando la respiración…", "Holding your breath…");
            A("¡Viene a revisar! Mantén Ctrl para aguantar la respiración", "It's coming to check! Hold Ctrl to hold your breath");
            A("¡Viene a revisar! Mantén el botón de agacharte para aguantar la respiración", "It's coming to check! Hold the crouch button to hold your breath");

            // ---- Pistas de la historia ----
            A("Nota de la mudanza", "Moving day note");
            A("Nos mudamos un martes. El señor de la mudanza no quiso bajar al sótano: dijo que escuchó a alguien tararear allá abajo.",
              "We moved in on a Tuesday. The moving guy refused to go down to the basement: he said he heard someone humming down there.");
            A("Foto del cumpleaños", "Birthday photo");
            A("Una fiesta en el jardín. Detrás de los globos hay un payaso que nadie contrató. Atrás dice: \"¿Quién lo invitó?\"",
              "A party in the garden. Behind the balloons there's a clown nobody hired. On the back it says: \"Who invited him?\"");
            A("Cinta: NO ABRIR", "Tape: DO NOT OPEN");
            A("Pura estática. Se oye una caja musical y una voz que cuenta hasta seis. Al final alguien susurra: \"Sótano 6\".",
              "Pure static. You hear a music box and a voice counting to six. At the end someone whispers: \"Basement 6\".");
            A("Lista del súper", "Shopping list");
            A("Leche, pan, pilas, MÁS pilas. Y cinta para tapar la cámara del pasillo: de noche se mueve sola.",
              "Milk, bread, batteries, MORE batteries. And tape to cover the hallway camera: at night it moves by itself.");
            A("Foto de la azotea", "Rooftop photo");
            A("La antena apunta al cielo. En la esquina, una mano con guante blanco se asoma por el barandal.",
              "The antenna points at the sky. In the corner, a white-gloved hand peeks over the railing.");
            A("Carta del Club Misterio", "Mystery Club letter");
            A("Si encuentras esto, el Club Misterio ya estuvo aquí. Regla 1: no corras si no hace falta. Regla 2: si oyes cascabeles, escóndete.",
              "If you find this, the Mystery Club was already here. Rule 1: don't run unless you have to. Rule 2: if you hear bells, hide.");
            A("Cinta: cámara del búnker", "Tape: bunker camera");
            A("La puerta blindada se abre sola a las 3:33. Un globo rojo flota hacia adentro y la puerta se vuelve a cerrar.",
              "The armored door opens by itself at 3:33. A red balloon floats inside and the door closes again.");
            A("Foto de la alberca", "Pool photo");
            A("Una alberca de azulejo blanco que no existe en ninguna casa de la calle. El agua es verde y en la orilla hay huellas de zapatos enormes.",
              "A white-tiled pool that doesn't exist in any house on the street. The water is green and there are huge shoe prints at the edge.");
            A("Diario, página 12", "Diary, page 12");
            A("Hoy encontré una puerta dibujada con gis en la pared. Ayer no estaba. Mañana la voy a abrir.",
              "Today I found a door drawn in chalk on the wall. It wasn't there yesterday. Tomorrow I'm going to open it.");
            A("Diario, página 13", "Diary, page 13");
            A("Del otro lado hay pasillos amarillos que no se acaban. Huele a alfombra mojada. Regresé corriendo.",
              "On the other side there are yellow hallways that never end. It smells like wet carpet. I ran back.");
            A("Cinta: transmisión de Alfa", "Tape: Alfa's broadcast");
            A("Pantalla negra con letras: \"ALFA ESTÁ MIRANDO\". Luego aparece la casa desde arriba, como si alguien la grabara desde el cielo.",
              "Black screen with letters: \"ALFA IS WATCHING\". Then the house appears from above, as if someone filmed it from the sky.");
            A("Foto de Beta", "Photo of Beta");
            A("Un payaso alto mira a la cámara con la sonrisa pintada hasta las orejas. La foto tiene la fecha de mañana.",
              "A tall clown stares at the camera with a smile painted ear to ear. The photo is dated tomorrow.");
            A("Instrucciones de la escalera", "Ladder instructions");
            A("La escalera de bomberos se destraba con la palanca del mecanismo. Si el payaso te atrapa, la vuelve a subir. Siempre.",
              "The fire escape unlocks with the mechanism's lever. If the clown catches you, he pulls it back up. Always.");
            A("Dibujo con crayones", "Crayon drawing");
            A("La casa, cinco payasos tomados de la mano y un niño saliendo por la puerta. Abajo dice: \"yo sí escapé\".",
              "The house, five clowns holding hands and a kid walking out the door. Below it says: \"I did escape\".");
            A("Cinta: la última noche", "Tape: the last night");
            A("El pasillo de la planta baja. Las luces parpadean. Alguien corre hacia la puerta principal… y la cinta se corta.",
              "The ground floor hallway. The lights flicker. Someone runs toward the front door… and the tape cuts out.");

            AddEscapeUi(A);
            return d;
        }

        /// <summary>Textos de las pantallas del modo escape (EscapeUI, acertijos, salidas). Ver Loc.En.Escape.cs.</summary>
        static partial void AddEscapeUiPartial(System.Action<string, string> add);

        static void AddEscapeUi(System.Action<string, string> add) => AddEscapeUiPartial(add);
    }
}
