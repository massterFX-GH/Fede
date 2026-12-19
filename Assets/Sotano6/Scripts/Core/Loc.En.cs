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
            A("Calidad gráfica", "Graphics quality");
            A("Baja", "Low");
            A("Media", "Medium");
            A("Alta", "High");
            A("Ultra", "Ultra");
            A("Desenfoque de movimiento", "Motion blur");
            A("Apagado", "Off");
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

            // ---- Menú principal, pausa y HUD del sótano (GameUI local) ----
            A("UN PAYASO", "A CLOWN");
            A("Clic, Espacio o E para seguir", "Click, Space or E to continue");
            A("Saltar historia", "Skip story");
            A("E, Esc o clic para cerrar", "E, Esc or click to close");
            A("CÓMO SE JUEGA", "HOW TO PLAY");
            A("CÓDIGO DEL ASCENSOR", "ELEVATOR CODE");
            A("Salir", "Exit");
            A("Borrar", "Clear");
            A("Escapa de la casa de Fede", "Escape Fede's house");
            A("Escapes: {0} · Finales: {1} de {2}", "Escapes: {0} · Endings: {1} of {2}");
            A("JUGAR", "PLAY");
            A("Cómo se juega", "How to play");
            A("Modo extra: Sótano infinito", "Extra mode: Endless basement");
            A("Sótano infinito: escapa una vez", "Endless basement: escape once to unlock");
            A("Récord del sótano: piso -{0}", "Basement record: floor -{0}");
            A("Izquierda: moverse · Derecha: mirar · Toca un objeto para usarlo · Botones: correr, agacharse, luz, grabar",
              "Left: move · Right: look · Tap an object to use it · Buttons: run, crouch, light, record");
            A("WASD moverse · Ratón mirar · Shift correr · Ctrl agacharse (en el casillero: contener la respiración) · E usar · F linterna · R grabar · Esc pausa",
              "WASD move · Mouse look · Shift run · Ctrl crouch (in a locker: hold your breath) · E use · F flashlight · R record · Esc pause");
            A("PAUSA", "PAUSED");
            A("Continuar", "Resume");
            A("¡{0} TE ATRAPÓ!", "{0} GOT YOU!");
            A("Llegaste al piso -{0}   ·   Récord: -{1}", "You reached floor -{0}   ·   Record: -{1}");
            A("Reintentar", "Retry");
            A("Correr", "Run");
            A("Pararse", "Stand");
            A("Agachar", "Crouch");
            A("Usar", "Use");
            A("Grabar", "Record");
            A("Luz", "Light");
            A("¡Viene a revisar!", "It's coming to check!");
            A("Oficina abandonada", "Abandoned office");
            A("Normal", "Normal");
            A("Backrooms", "Backrooms");

            // ---- Récords, consejos y pintadas (18 dic) ----
            A("Récords", "Records");
            A("RÉCORDS", "RECORDS");
            A("Álbum", "Album");
            A("Escapes", "Escapes");
            A("Finales encontrados", "Endings found");
            A("{0} de {1}", "{0} of {1}");
            A("Noches jugadas", "Nights played");
            A("Veces que te atraparon", "Times you got caught");
            A("Mejor tiempo", "Best time");
            A("Racha del reto del día", "Daily challenge streak");
            A("{0} días (mejor: {1})", "{0} days (best: {1})");
            A("Hoy ya ganaste el reto. ¡Vuelve mañana!", "You already won today's challenge. Come back tomorrow!");
            A("Gana el reto de hoy para no perder la racha.", "Win today's challenge to keep your streak.");
            A("Por integrante", "By character");
            A("{0} escapes · mejor {1}", "{0} escapes · best {1}");
            A("Consejo", "Tip");
            A("Consejos para principiantes", "Beginner tips");
            A("Muévete con el lado izquierdo de la pantalla y mira con el derecho.", "Move with the left side of the screen and look with the right side.");
            A("Muévete con WASD y mira con el ratón. Shift para correr (hace ruido).", "Move with WASD and look with the mouse. Shift to run (it makes noise).");
            A("Busca objetos que sirvan para escapar. Tócalos para recogerlos.", "Look for things that help you escape. Tap them to pick them up.");
            A("Busca objetos que sirvan para escapar. Apunta y presiona E para recogerlos.", "Look for things that help you escape. Aim and press E to pick them up.");
            A("¡Bien! Lo llevas en las manos. Abre la nota para ver dónde se usa.", "Nice! It's in your hands. Open the note to see where it goes.");
            A("¡Bien! Lo llevas en las manos. Presiona Tab para ver la nota y saber dónde se usa.", "Nice! It's in your hands. Press Tab to check the note and see where it goes.");
            A("Un payaso anda cerca. No corras: escóndete en un clóset o bajo la cama hasta que se vaya.", "A clown is nearby. Don't run: hide in a closet or under the bed until it leaves.");
            A("Si viene a revisar tu escondite, mantén el botón de agacharte para aguantar la respiración.", "If it comes to check your hiding spot, hold the crouch button to hold your breath.");
            A("Si viene a revisar tu escondite, mantén Ctrl para aguantar la respiración.", "If it comes to check your hiding spot, hold Ctrl to hold your breath.");
            A("La linterna se está gastando. Apágala cuando no la necesites.", "Your flashlight is running low. Turn it off when you don't need it.");
            A("La linterna se está gastando. Apágala con F cuando no la necesites.", "Your flashlight is running low. Press F to turn it off when you don't need it.");
            A("Te atrapó, pero aún tienes más noches. Lo que llevabas se quedó donde te atrapó.", "It caught you, but you still have more nights. What you were carrying stayed where you got caught.");
            A("NO ESTÁS SOLO", "YOU ARE NOT ALONE");
            A("ÉL TE ESCUCHA", "HE CAN HEAR YOU");
            A("NO CORRAS", "DON'T RUN");
            A("SALGAN DEL SÓTANO", "GET OUT OF THE BASEMENT");
            A("¿QUIÉN APAGÓ LA LUZ?", "WHO TURNED OFF THE LIGHTS?");
            A("LA PUERTA DE GIS NO ESTABA AYER", "THE CHALK DOOR WASN'T HERE YESTERDAY");
            A("NO ABRAS LOS OJOS", "DON'T OPEN YOUR EYES");
            A("CUENTA HASTA 6", "COUNT TO 6");
            A("AQUÍ NADIE DUERME", "NOBODY SLEEPS HERE");
            A("ALFA ESTÁ MIRANDO", "ALFA IS WATCHING");
            A("YO SÍ ESCAPÉ", "I DID ESCAPE");
            A("NO MIRES ATRÁS", "DON'T LOOK BACK");

            // ---- Nombres propios: se quedan igual (así no se reportan como faltantes) ----
            foreach (var n in new[] { "SÓTANO 6", "Fede", "Ian Lucas", "Iván", "Óscar", "Boom", "Arenovitz", "Beta", "Alfa",
                                      "Duffy", "Mini Mini", "Dindon", "Colorín", "Mini Mini.exe", "Club Misterio", "Bufo", "Roxy" })
                if (!d.ContainsKey(n)) A(n, n);

            AddEscapeUi(A);
            return d;
        }

        /// <summary>Textos de las pantallas del modo escape (EscapeUI, acertijos, salidas). Ver Loc.En.Escape.cs.</summary>
        static partial void AddEscapeUiPartial(System.Action<string, string> add);

        static void AddEscapeUi(System.Action<string, string> add) => AddEscapeUiPartial(add);
    }
}
