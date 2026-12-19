namespace Sotano6.Core
{
    /// <summary>Traducciones al inglés del modo escape: pantallas, nota, mapa, salidas, cuartos y avisos.</summary>
    public static partial class Loc
    {
        static partial void AddEscapeUiPartial(System.Action<string, string> add)
        {
            var A = add;
            // ---- Selección, final y HUD ----
            A("ESCAPA DE LA CASA DE FEDE", "ESCAPE FEDE'S HOUSE");
            A("Elige quién despierta y la dificultad. Cada partida cambian las salidas abiertas, los acertijos y el payaso.",
              "Choose who wakes up and the difficulty. Every game changes the open exits, the puzzles and the clown.");
            A("Dificultad:", "Difficulty:");
            A("Fácil", "Easy");
            A("Difícil", "Hard");
            A("6 noches. Payasos más lentos y despistados; despiertas lejos de ellos.", "6 nights. Slower, clumsier clowns; you wake up far from them.");
            A("3 noches. Payasos rápidos que ven y oyen más lejos; te cansas antes y hay más sustos.", "3 nights. Fast clowns that see and hear farther; you tire sooner and there are more scares.");
            A("5 noches. La experiencia pensada.", "5 nights. The intended experience.");
            A("EMPEZAR CON {0}", "START AS {0}");
            A("BLOQUEADO", "LOCKED");
            A("RETO DEL DÍA", "DAILY CHALLENGE");
            A("Tu mejor tiempo de hoy: {0}", "Your best time today: {0}");
            A("La misma casa para todos hoy", "The same house for everyone today");
            A("Escapes: {0} · Finales: {1}/{2}", "Escapes: {0} · Endings: {1}/{2}");
            A(" · Récord: {0}", " · Record: {0}");
            A("Volver", "Back");
            A("Velocidad", "Speed");
            A("Sigilo", "Stealth");
            A("Aguante", "Stamina");
            A("Batería", "Battery");
            A("Fuerza", "Strength");
            A("Escapa 1 vez para desbloquear", "Escape once to unlock");
            A("Escapa {0} veces para desbloquear", "Escape {0} times to unlock");
            A("Conoce la casa", "Knows the house");
            A("Siempre sabe en qué cuarto está y dónde quedaron las cosas que soltó.", "Always knows which room he's in and where he dropped things.");
            A("Sprint largo", "Long sprint");
            A("Corre más rápido y se cansa menos al correr.", "Runs faster and tires less when running.");
            A("Técnico", "Technician");
            A("Su linterna dura el doble.", "His flashlight lasts twice as long.");
            A("Pasos silenciosos", "Silent steps");
            A("Casi no hace ruido al caminar ni al abrir puertas.", "Barely makes noise walking or opening doors.");
            A("Carga 2 objetos a la vez.", "Carries 2 items at once.");
            A("Intuición", "Intuition");
            A("Siente cuando el payaso está cerca, aunque no lo vea.", "Senses when the clown is near, even without seeing it.");
            A(" · Reto del día", " · Daily challenge");
            A("Noche {0} de {1}", "Night {0} of {1}");
            A("noche {0} de {1}", "night {0} of {1}");
            A("Llevas{0}: {1}", "Carrying{0}: {1}");
            A("Manos vacías{0}", "Empty hands{0}");
            A("{0}: quedó en {1}", "{0}: left in {1}");
            A("Lo sientes cerca…", "You sense it nearby…");
            A("{0} te atrapó", "{0} caught you");
            A("Se acabaron las noches", "No nights left");
            A("Ahora empieza la noche {0} de {1}", "Now night {0} of {1} begins");
            A("¡ESCAPASTE!", "YOU ESCAPED!");
            A(" · ¡sin que te atrapara!", " · without getting caught!");
            A(" · te atrapó 1 vez", " · caught once");
            A(" · te atrapó {0} veces", " · caught {0} times");
            A(" · ¡RÉCORD DEL DÍA!", " · DAILY RECORD!");
            A(" · ¡NUEVO RÉCORD!", " · NEW RECORD!");
            A("Finales descubiertos: {0} de {1}", "Endings found: {0} of {1}");
            A("  (¡nuevo!)", "  (new!)");
            A("¡Desbloqueaste a {0}!", "You unlocked {0}!");
            A("¡Desbloqueaste el modo extra: Sótano infinito!", "You unlocked the extra mode: Endless Basement!");
            A("NO ESCAPASTE", "YOU DIDN'T ESCAPE");
            A("{0} te atrapó las {1} noches", "{0} caught you all {1} nights");
            A("aguantaste {0}", "you lasted {0}");
            A(" · piezas puestas: {0} de {1}", " · parts placed: {0} of {1}");
            A("Cada partida cambian las salidas abiertas, los acertijos y el payaso. Hay 4 finales distintos.",
              "Every game changes the open exits, the puzzles and the clown. There are 4 different endings.");
            A("Repetir el reto", "Retry the challenge");
            A("Jugar otra vez", "Play again");
            A("Cambiar integrante", "Change character");
            A("Menú", "Menu");

            // ---- Historia, nota y mapa ----
            A("un payaso", "a clown");
            A("La grabación terminó tarde y todos se quedaron a dormir en la casa de Fede.\n\n" +
              "{0} despierta a mitad de la noche. La casa está en silencio, las luces parpadean " +
              "y las puertas están cerradas por dentro… pero no fue nadie del grupo.\n\n" +
              "Alguien dejó entrar a {1}. Anda caminando por la casa, de piso en piso, buscándote.\n\n" +
              "No hay señal. Nadie va a venir. Tienes que salir tú solo antes de que te encuentre.\n\n" +
              "Junto a ti flota una nota. Léela.",
              "The recording ended late and everyone stayed over at Fede's house.\n\n" +
              "{0} wakes up in the middle of the night. The house is silent, the lights flicker " +
              "and the doors are locked from the inside… but nobody in the group did it.\n\n" +
              "Someone let {1} in. It's walking around the house, floor by floor, looking for you.\n\n" +
              "There's no signal. Nobody is coming. You have to get out on your own before it finds you.\n\n" +
              "A note is floating next to you. Read it.");
            A("Si encontraste esto, ya despertaste. No hagas ruido.", "If you found this, you're awake. Don't make a sound.");
            A("Esta noche hay DOS salidas abiertas (las demás están bloqueadas):", "Tonight there are TWO open exits (the rest are blocked):");
            A("• PUERTA PRINCIPAL (planta baja): un candado de 3 números (cada número está en un papel como este, en pisos distintos), " +
              "un seguro que se abre al poner 2 {0} en la {1} ({2}) y la llave.",
              "• FRONT DOOR (ground floor): a 3-number padlock (each number is on a paper like this one, on different floors), " +
              "a latch that opens when you put 2 {0} in the {1} ({2}), and the key.");
            A("• {0} ({1}): necesita {2}. Están repartidos por toda la casa.", "• {0} ({1}): needs {2}. They're spread around the whole house.");
            A("• ESCALERA DE BOMBEROS (azotea → jardín): está trabada. Busca la PALANCA y ponla en el mecanismo de la azotea para bajarla.",
              "• FIRE ESCAPE (roof → garden): it's locked. Find the LEVER and put it in the mechanism on the roof to lower it.");
            A("Tienes {0} noches. Si te atrapa, despiertas en la noche siguiente y el payaso se vuelve más fuerte, pero lo que ya hiciste se queda.",
              "You have {0} nights. If it catches you, you wake up the next night and the clown gets stronger, but what you already did stays done.");
            A("Duffy TIENE OÍDO FINO: te oye desde muy lejos. Camina despacio y agáchate. En la oscuridad le cuesta verte.",
              "Duffy HAS SHARP EARS: he hears you from far away. Walk slowly and crouch. He has trouble seeing you in the dark.");
            A("Mini Mini VE EN LA OSCURIDAD: apagar la linterna no te esconde. Y a veces imita la voz de un amigo… no le hagas caso.",
              "Mini Mini SEES IN THE DARK: turning off your flashlight won't hide you. And sometimes he imitates a friend's voice… ignore it.");
            A("Mini Mini es GIGANTE y ATACA DE FRENTE: no se esconde a acecharte y ve en la oscuridad. A veces imita la voz de un amigo… no le hagas caso.",
              "Mini Mini is a GIANT who ATTACKS HEAD-ON: he doesn't hide to stalk you and he sees in the dark. Sometimes he imitates a friend's voice… ignore it.");
            A("Bufo SE MUEVE A SACUDIDAS: de pronto se frena y de pronto se lanza. No te confíes aunque se vea lejos.",
              "Bufo MOVES IN JERKS: suddenly he stops, suddenly he lunges. Don't relax even if he looks far away.");
            A("Roxy MUEVE COSAS SIN TOCARLAS: un portazo o algo que se cae cerca de ti quiere decir que anda en tu piso.",
              "Roxy MOVES THINGS WITHOUT TOUCHING THEM: a slammed door or something falling near you means she's on your floor.");
            A("Mini Mini es GIGANTE y ATACA DE FRENTE: ve en la oscuridad y sus pisadas retumban aunque esté en otro piso. Casi no revisa escondites. A veces imita la voz de un amigo… no le hagas caso.",
              "Mini Mini is a GIANT who ATTACKS HEAD-ON: he sees in the dark and his footsteps rumble even from another floor. He rarely checks hiding spots. Sometimes he imitates a friend's voice… ignore it.");
            A("Roxy MUEVE COSAS SIN TOCARLAS: portazos y cosas que caen quieren decir que anda en tu piso, y se oye su cajita de música. Si te ve, te apaga la linterna. Deja cajitas en el piso: si suenan, ciérralas rápido.",
              "Roxy MOVES THINGS WITHOUT TOUCHING THEM: slammed doors and falling things mean she's on your floor, and you can hear her music box. If she sees you, she kills your flashlight. She leaves music boxes on the floor: if one plays, close it fast.");
            A("Bufo SE MUEVE A SACUDIDAS y lleva CASCABELES: se le oye venir, pero si dejan de sonar cerca, está quieto acechándote. Si te pierde hace una rabieta y busca más rápido. Deja cascabeles y juguetes con bocina en el piso.",
              "Bufo MOVES IN JERKS and wears JINGLE BELLS: you hear him coming, but if they go quiet nearby, he's standing still stalking you. If he loses you he throws a tantrum and searches faster. He leaves bells and honking toys on the floor.");
            A("Bufo hace una rabieta", "Bufo throws a tantrum");
            A("Pisadas pesadas arriba", "Heavy footsteps upstairs");
            A("Pisadas pesadas abajo", "Heavy footsteps downstairs");
            A("Una cajita de música", "A music box");
            A("Roxy te encontró", "Roxy found you");
            A("¡Mini Mini te vio!", "Mini Mini saw you!");
            A("Un susurro detrás de ti", "A whisper behind you");
            A("Pasos en el piso de arriba", "Footsteps on the floor above");
            A("Pasos en el piso de abajo", "Footsteps on the floor below");
            A("Alguien sacude una perilla", "Someone rattles a doorknob");
            A("Cascabeles a lo lejos", "Jingle bells in the distance");
            A("Roxy te apagó la linterna", "Roxy killed your flashlight");
            A("«¡{0}! ¡Por acá!»  …suena como {1}", "\"{0}! Over here!\"  …it sounds like {1}");
            A("Beta PONE TRAMPAS de globos por la casa: si revientas uno, te escucha. En la oscuridad le cuesta verte.",
              "Beta SETS balloon TRAPS around the house: if you pop one, he hears you. He has trouble seeing you in the dark.");
            A("Algo aparece y desaparece por los pasillos", "Something appears and disappears in the hallways");
            A("Hay globos por la casa. Si revientan, te va a oír", "There are balloons around the house. If they pop, it will hear you");
            A("PRIMER NÚMERO DEL CANDADO", "FIRST PADLOCK NUMBER");
            A("SEGUNDO NÚMERO DEL CANDADO", "SECOND PADLOCK NUMBER");
            A("TERCER NÚMERO DEL CANDADO", "THIRD PADLOCK NUMBER");
            A("(Haz la cuenta.)", "(Do the math.)");
            A("(Cuenta las rayitas.)", "(Count the lines.)");
            A("cero", "zero");
            A("CÁMARAS DE SEGURIDAD", "SECURITY CAMERAS");
            A("¡MOVIMIENTO!", "MOTION!");
            A("Toca para salir · el payaso sigue moviéndose", "Tap to exit · the clown keeps moving");
            A("E, Esc o clic para salir · el payaso sigue moviéndose", "E, Esc or click to exit · the clown keeps moving");
            A("NOCHE {0} DE {1}", "NIGHT {0} OF {1}");
            A("RETO DEL DÍA · NOCHE 1 DE {0}", "DAILY CHALLENGE · NIGHT 1 OF {0}");
            A("Toca para empezar", "Tap to start");
            A("Presiona E, Enter o haz clic para empezar", "Press E, Enter or click to start");
            A("Lee la nota que flota enfrente de ti", "Read the note floating in front of you");
            A("El tiempo empezó a correr. La nota sigue donde despertaste", "Time is running. The note is still where you woke up");
            A("SALIDAS ABIERTAS", "OPEN EXITS");
            A("Puerta principal", "Front door");
            A("Candado: abierto", "Padlock: open");
            A("Candado: ", "Padlock: ");
            A("Seguro: abierto", "Latch: open");
            A("Seguro: {0} {1}/{2}", "Latch: {0} {1}/{2}");
            A("Llave: ¡la tienes!", "Key: you have it!");
            A("Llave: sin encontrar", "Key: not found");
            A("¡Lista para escapar!", "Ready to escape!");
            A("Falta: ", "Missing: ");
            A("NOTA Y MAPA", "NOTE AND MAP");
            A("NOTA (Tab) · MAPA (M)", "NOTE (Tab) · MAP (M)");
            A("¿CÓMO SALIR DE LA CASA?", "HOW DO I GET OUT?");
            A("Voltear: instrucciones", "Flip: instructions");
            A("Voltear: mapa", "Flip: map");
            A("Cerrar (E)", "Close (E)");
            A("MAPA · ", "MAP · ");
            A("Puerta de gis", "Chalk door");
            A("Puerta de gis → casa", "Chalk door → house");
            A("SALIDA", "EXIT");
            A("bloqueada", "blocked");
            A("TÚ", "YOU");
            A("ZONAS DE LA CASA", "AREAS OF THE HOUSE");
            A("hay algo aquí", "something here");
            A("nada pendiente", "nothing left");
            A("entrada: puerta de gis ({0})", "entrance: chalk door ({0})");
            A("entrada: tobogán azul de los backrooms", "entrance: blue slide in the backrooms");
            A("CANDADO DE LA PUERTA", "DOOR PADLOCK");
            A("Tus papeles: ", "Your papers: ");

            // ---- Salidas y objetos ----
            A("Portón de la cochera", "Garage gate");
            A("Puerta blindada del búnker", "Bunker blast door");
            A("Radio de emergencia de la azotea", "Rooftop emergency radio");
            A("candado de 3 números + seguro + llave", "3-number padlock + latch + key");
            A("control del portón, pilas, pinzas para la cadena y fusible del motor", "gate remote, batteries, pliers for the chain and motor fuse");
            A("volante, aceite, tarjeta de acceso y manivela", "wheel, oil, access card and crank");
            A("radio, antena, bengala y encendedor", "radio, antenna, flare and lighter");
            A("POR LA PUERTA PRINCIPAL", "THROUGH THE FRONT DOOR");
            A("POR EL PORTÓN DE LA COCHERA", "THROUGH THE GARAGE GATE");
            A("POR EL BÚNKER", "THROUGH THE BUNKER");
            A("DESDE LA AZOTEA", "FROM THE ROOF");
            A("Abriste las tres cerraduras y saliste corriendo a la calle. Detrás de ti, la puerta se cerró sola…",
              "You opened all three locks and ran out into the street. Behind you, the door closed by itself…");
            A("El portón subió rechinando y saliste rodando por debajo. El payaso se quedó mirándote desde la oscuridad de la cochera.",
              "The gate creaked up and you rolled out underneath. The clown stayed watching you from the darkness of the garage.");
            A("Giraste el volante y la puerta blindada se abrió a un túnel que sale a la calle de atrás. Nadie sabía que existía…",
              "You turned the wheel and the blast door opened onto a tunnel to the back street. Nobody knew it existed…");
            A("Encendiste la bengala y por la radio alguien contestó: «Ya vamos por ti». Un helicóptero iluminó la azotea.",
              "You lit the flare and someone answered on the radio: \"We're coming for you\". A helicopter lit up the roof.");
            A("Control del portón", "Gate remote");
            A("Pilas", "Batteries");
            A("Pinzas", "Pliers");
            A("Fusible del motor", "Motor fuse");
            A("Volante", "Wheel");
            A("Aceite", "Oil");
            A("Tarjeta de acceso", "Access card");
            A("Manivela", "Crank");
            A("Radio", "Radio");
            A("Antena", "Antenna");
            A("Bengala", "Flare");
            A("Encendedor", "Lighter");
            A("Palanca", "Lever");
            A("Llave de la puerta principal", "Front door key");
            A("objeto", "item");
            A("Caja de fusibles", "Fuse box");
            A("Fusible", "Fuse");
            A("fusibles", "fuses");
            A("Reloj de cucú", "Cuckoo clock");
            A("Engrane", "Gear");
            A("engranes", "gears");
            A("Caja sorpresa del payaso", "Clown jack-in-the-box");
            A("Nariz roja", "Red nose");
            A("narices rojas", "red noses");
            A("Volvió la corriente: el seguro eléctrico de la puerta principal se abrió", "The power came back: the front door's electric latch opened");
            A("El reloj dio las 3:33… y algo hizo clic en la puerta principal", "The clock struck 3:33… and something clicked in the front door");
            A("La caja sorpresa se abrió de golpe y soltó el seguro de la puerta principal", "The jack-in-the-box sprang open and released the front door latch");
            A("el candado de 3 números", "the 3-number padlock");
            A("el seguro ({0} en la {1})", "the latch ({0} in the {1})");
            A("la llave", "the key");
            A("Recoger: {0}", "Pick up: {0}");
            A("Tomaste: {0}", "You took: {0}");
            A("Soltaste: {0}. Tomaste: {1}", "You dropped: {0}. You took: {1}");
            A("Leer la nota", "Read the note");
            A("Leer el papel", "Read the paper");
            A("Leer el papel otra vez", "Read the paper again");
            A("Anotaste el número en tu nota (Tab para verla)", "You wrote the number on your note (Tab to see it)");
            A("{0}: listo", "{0}: done");
            A("Poner {0} ({1}/{2})", "Place {0} ({1}/{2})");
            A("{0}: faltan {1} {2}", "{0}: {1} {2} missing");
            A("Le faltan {0} {1}. Búscalos por la casa", "It needs {0} more {1}. Look around the house");
            A("Pusiste {0} ({1}/{2})", "You placed {0} ({1}/{2})");
            A("Pusiste: {0} ({1}/{2})", "You placed: {0} ({1}/{2})");
            A("{0}: bloqueada esta noche", "{0}: blocked tonight");
            A("Escapar: {0}", "Escape: {0}");
            A("Usar {0} ({1}/{2})", "Use {0} ({1}/{2})");
            A("{0}: falta {1}", "{0}: missing {1}");
            A("Falta {0}", "Missing {0}");
            A("Esta noche está bloqueada. Mira en tu nota cuáles salidas están abiertas", "It's blocked tonight. Check your note for the open exits");
            A("¡Listo! Ya puedes escapar por {0}", "Done! You can now escape through the {0}");
            A("Abrir la puerta", "Open the door");
            A("Cerrar la puerta", "Close the door");
            A("Puerta principal: tapiada esta noche", "Front door: boarded up tonight");
            A("Candado de la puerta: escribir los 3 números", "Door padlock: enter the 3 numbers");
            A("Abrir la puerta principal y escapar", "Open the front door and escape");
            A("Puerta principal: falta {0}", "Front door: missing {0}");
            A("Esta noche la tapiaron con tablas. Mira en tu nota cuáles salidas están abiertas", "Tonight it was boarded up. Check your note for the open exits");
            A("No abre. Falta {0}", "It won't open. Missing {0}");
            A("¡El candado se abrió! Ya puedes salir", "The padlock opened! You can get out now");
            A("¡El candado se abrió! Falta {0}", "The padlock opened! Still missing {0}");
            A("Ese no es el código. Busca los 3 papeles con números", "That's not the code. Find the 3 papers with numbers");
            A("Ver las cámaras de seguridad", "Watch the security cameras");

            // ---- Escalera de bomberos ----
            A("La escalera de bomberos ya está abajo", "The fire escape is already down");
            A("Poner la palanca y bajar la escalera de bomberos", "Insert the lever and lower the fire escape");
            A("Escalera de bomberos trabada: falta una palanca", "Fire escape locked: a lever is missing");
            A("Está trabada. Hace falta una palanca para soltarla", "It's locked. You need a lever to release it");
            A("Escalera de bomberos trabada: busca una palanca", "Fire escape locked: find a lever");
            A("La escalera de bomberos está recogida allá arriba", "The fire escape is pulled up up there");
            A("Bajar al jardín por la escalera de bomberos", "Climb down to the garden by the fire escape");
            A("Subir a la azotea por la escalera de bomberos", "Climb up to the roof by the fire escape");
            A("Está recogida arriba. Alguien tiene que bajarla desde la azotea", "It's pulled up. Someone has to lower it from the roof");
            A("¡La escalera de bomberos bajó al jardín! Ya puedes usarla", "The fire escape dropped to the garden! You can use it now");

            // ---- Avisos de la noche ----
            A("Despertaste en: {0}. Lee la nota que flota enfrente de ti", "You woke up in: {0}. Read the note floating in front of you");
            A("Despertaste en: {0}. {1}", "You woke up in: {0}. {1}");
            A("Despertaste en: {0}. {1}. El payaso recogió la escalera de bomberos y escondió la palanca en otro lugar",
              "You woke up in: {0}. {1}. The clown pulled up the fire escape and hid the lever somewhere else");
            A("Es la última noche", "It's the last night");
            A("Te quedan {0} noches", "{0} nights left");
            A("Última noche. El payaso está furioso.", "Last night. The clown is furious.");
            A("El payaso es más rápido esta noche.", "The clown is faster tonight.");
            A("otro payaso", "another clown");
            A("{0}: aquí vive {1}. Busca rápido y regresa por la puerta de gis", "{0}: {1} lives here. Search fast and go back through the chalk door");
            A("Se oyen pasos en la escalera…", "Footsteps on the stairs…");
            A("Se abrió una escotilla…", "A hatch opened…");
            A("La puerta de gis se iluminó…", "The chalk door lit up…");
            A("Algo bajó por el tobogán…", "Something came down the slide…");
            A("Se abrió una puerta…", "A door opened…");
            A("Algo se movió arriba… te oyó", "Something moved upstairs… it heard you");
            A("Algo se movió abajo… te oyó", "Something moved downstairs… it heard you");
            A("Algo se movió allá afuera… te oyó", "Something moved outside… it heard you");
            A("Una cámara te vio. Los payasos saben dónde estás", "A camera saw you. The clowns know where you are");

            // ---- Zonas, cuartos y pasos ----
            A("Planta baja", "Ground floor");
            A("Planta alta", "Upstairs");
            A("Azotea", "Roof");
            A("Jardín", "Garden");
            A("Sótano", "Basement");
            A("Búnker", "Bunker");
            A("Cuartos de alberca", "Pool rooms");
            A("Entrada", "Entrance");
            A("Vestíbulo", "Hall");
            A("Sala", "Living room");
            A("Cocina", "Kitchen");
            A("Comedor", "Dining room");
            A("Cochera", "Garage");
            A("Baño de visitas", "Guest bathroom");
            A("Baño de arriba", "Upstairs bathroom");
            A("Cuarto de lavado", "Laundry room");
            A("Estudio de grabación", "Recording studio");
            A("Oficina", "Office");
            A("Bodega", "Storage room");
            A("Recámara de Fede", "Fede's bedroom");
            A("Vestidor", "Walk-in closet");
            A("Cuarto de juegos", "Game room");
            A("Cuarto de las pintas", "Graffiti room");
            A("Cuarto del muro roto", "Broken wall room");
            A("Cuarto secreto", "Secret room");
            A("Pasillo de arriba", "Upstairs hallway");
            A("Escalera de servicio", "Service stairs");
            A("Zona de tinacos", "Water tank area");
            A("Terraza", "Terrace");
            A("Cimientos", "Foundations");
            A("Túnel", "Tunnel");
            A("Nivel 0", "Level 0");
            A("Pasillo infinito", "Endless hallway");
            A("Cuarto amarillo", "Yellow room");
            A("Cuarto de toboganes", "Slide room");
            A("Alberca grande", "Big pool");
            A("Pasillo encharcado", "Flooded hallway");
            A("Sala de columnas", "Pillar hall");
            A("Cuarto del tragaluz", "Skylight room");
            A("Pasillo de azulejo", "Tiled hallway");
            A("Alberca de escalones", "Stepped pool");
            A("Subir por la escalera flotante", "Go up the floating stairs");
            A("Bajar a la sala", "Go down to the living room");
            A("Salir a la terraza", "Go out to the terrace");
            A("Entrar a la sala", "Go into the living room");
            A("Bajar por la escotilla", "Go down through the hatch");
            A("Subir por la escotilla", "Go up through the hatch");
            A("Subir a la azotea por la escotilla", "Go up to the roof through the hatch");
            A("Subir a la caseta del jardín", "Go up to the garden shed");
            A("Entrar a la caseta azul", "Go into the blue shed");
            A("Cruzar la puerta pintada con gis", "Go through the chalk-drawn door");
            A("Cruzar la puerta de gis de regreso a la casa", "Go back to the house through the chalk door");
            A("Tirarse por el tobogán azul", "Jump down the blue slide");
            A("Salir por la puerta EXIT", "Leave through the EXIT door");

            // ---- Jugador y sótano infinito (modo extra) ----
            A("Batería agotada", "Battery dead");
            A("Grabación detenida", "Recording stopped");
            A("● REC: la cámara del celular ve marcas ocultas", "● REC: the phone camera sees hidden marks");
            A("¡Te quedaste sin aire!", "You ran out of breath!");
            A("La energía se acaba: busca un generador o un fusible", "Power is running out: find a generator or a fuse");
            A("¡APAGÓN!", "BLACKOUT!");
            A("Encender vela", "Light candle");
            A("Vela encendida", "Candle lit");
            A("Velas encendidas", "Candles lit");
            A("Recoger fusible", "Pick up fuse");
            A("Recoger pelota", "Pick up ball");
            A("Girar la manivela (hace ruido)", "Turn the crank (makes noise)");
            A("Sin combustible", "Out of fuel");
            A("Candado: escribir el código", "Padlock: enter the code");
            A("¡Código correcto!", "Correct code!");
            A("Código incorrecto. La alarma sonó…", "Wrong code. The alarm went off…");
            A("No hay energía: usa un generador", "No power: use a generator");
            A("Bajar al sótano", "Go down to the basement");
            A("Bajar al piso -", "Go down to floor -");
            A("Fusibles", "Fuses");
            A("Pelotas en el agujero", "Balls in the hole");
            A("Encuentra la salida", "Find the exit");
            A("Encuentra los fusibles y enciende el ascensor", "Find the fuses and power the elevator");
            A("Enciende las cuatro velas del templo", "Light the four candles of the temple");
            A("Lleva las pelotas rojas y azules al agujero del escenario", "Take the red and blue balls to the hole on the stage");
            A("El ascensor pide un código de 3 cifras. Graba con el celular (R) para ver marcas ocultas", "The elevator asks for a 3-digit code. Record with your phone (R) to see hidden marks");
            A("Algo se mueve en la casa… busca el ropero de la entrada secreta", "Something is moving in the house… find the wardrobe with the secret entrance");
            // ---- HUD del hilo de arte (GameUI.Skin / EscapeUI.Skin) ----
            A("(llevas {0})", "(carrying {0})");
            A("Aire", "Air");
            A("Aliento", "Breath");
            A("Batería {0}%", "Battery {0}%");
            A("CASA DE FEDE", "FEDE'S HOUSE");
            A("Candado:", "Padlock:");
            A("Cerrar", "Close");
            A("Conteniendo…", "Holding…");
            A("El ascensor pide un código: graba (R) para ver las cifras ocultas", "The elevator asks for a code: record (R) to see the hidden digits");
            A("El payaso", "The clown");
            A("Energía", "Power");
            A("Manos", "Hands");
            A("Mantén AGACHAR", "Hold CROUCH");
            A("Mantén [Ctrl]", "Hold [Ctrl]");
            A("Noche", "Night");
            A("PISO", "FLOOR");
            A("Puerta del búnker", "Bunker door");
            A("Radio de la azotea", "Rooftop radio");
            A("Reto del día", "Daily challenge");
            A("Ruido", "Noise");
            A("Toca la pantalla para salir", "Tap the screen to exit");
            A("Toca para cerrar", "Tap to close");
            A("Toca:", "Tap:");
            A("Voltear: nota", "Flip: note");
            A("[E] para salir", "[E] to exit");
            A("agacharse", "crouch");
            A("correr", "run");
            A("grabar", "record");
            A("linterna (apagada)", "flashlight (off)");
            A("linterna", "flashlight");
            A("pararse", "stand up");
            A("usar", "use");
            A("vacía", "empty");
            A("¡Contén la respiración!", "Hold your breath!");
            A("¡Lista!", "Ready!");
            A("¡Mucho ruido!", "Too much noise!");
            A("¡{0} TE VIO!", "{0} SAW YOU!");
            A("¿Cómo salir de la casa?", "How do I get out?");
        }
    }
}
