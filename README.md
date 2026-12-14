# Sótano 6

Juego de terror en primera persona para móvil y PC, hecho en Unity 6.7 LTS con URP. Bajas al sótano de Fede y entras en un laberinto infinito que se arma solo, mientras los payasos de Beta te persiguen.

Diseño completo: [Sótano 6: documento de diseño](https://claude.ai/artifact/U52BRskFS8FQ3fATZ8m6AT)

## Primera vez: armar el proyecto

1. En Unity Hub, instala **Unity 6.7 LTS** con los módulos *Android Build Support*, *iOS Build Support* (solo en Mac) y *Windows/Mac Build Support*.
2. En Unity Hub, ve a **New project → Universal 3D**, ponle de nombre `sotano-6`, créalo y cierra Unity cuando termine de abrir.
3. En una terminal, dentro de la carpeta del proyecto recién creado:
   ```bash
   git lfs install
   git init
   git remote add origin https://github.com/massterFX-GH/Fede.git
   git fetch origin main
   git checkout -b main --track origin/main
   ```
4. Abre el proyecto en Unity y pulsa **Play** en cualquier escena: si no tiene el juego, se crea solo. Para tener una escena propia del juego, usa el menú **Sótano 6 → Crear o abrir la escena de juego**.
5. Sube la configuración que creó Unity, para que el resto del equipo tenga el mismo proyecto:
   ```bash
   git add -A
   git commit -m "Configuración del proyecto Unity"
   git push
   ```

## Controles

| Acción | PC | Mando | Móvil |
| --- | --- | --- | --- |
| Moverse | WASD | Stick izquierdo | Mitad izquierda de la pantalla |
| Mirar | Ratón | Stick derecho | Arrastrar en la mitad derecha |
| Correr | Shift | Gatillo izquierdo | Botón "Correr" (mantener) |
| Agacharse | Ctrl o C | B / Círculo | Botón "Agachar" |
| Usar / esconderse | E | A / Cruz | Botón "Usar" |
| Linterna | F | Gatillo derecho | Botón "Luz" |
| Grabar (ve marcas ocultas) | R | Y / Triángulo | Botón "Grabar" |
| Contener la respiración (en el casillero) | Mantener Ctrl o C | Mantener B / Círculo | Mantener "Agachar" |
| Pausa | Esc | Start | Botón "II" |

Para probar los controles táctiles en el editor, activa **Force Touch Controls** en el componente `GameInput` (dentro del objeto `Sotano6_Juego` en Play) y usa el *Device Simulator*.

## Niveles: los escenarios de Fede

Cada tramo de pisos recrea un escenario de los videos y del show (`ScenarioLibrary`):

| Pisos | Escenario | Objetivo | Payasos | Trampas |
| --- | --- | --- | --- | --- |
| Prólogo (-5) | Casa de Fede | Encontrar el ropero de la entrada secreta | Solo apariciones | Caja de música |
| -6 a -9 | Sótano de Fede | Fusibles | Duffy | Cámaras |
| -10 a -14 | Túneles bajo las casas | Fusibles | Duffy, Mini Mini | Globos |
| -15 a -19 | Hospital DMD · Sótano 6 | Fusibles | Duffy, Mini Mini, Dindon | Cámaras |
| -20 a -24 | Edificio abandonado | Fusibles | Dindon, Duffy | Globos, cámaras |
| -25 a -29 | Hotel de los Payasos | Fusibles | Colorín, Duffy | Globos, caja de música |
| -30 en adelante | Piso de Alfa | Fusibles | Duffy, Mini Mini, Dindon, Colorín | Todas |
| Terminados en 5 (desde -15) | Templo de los payasos | Encender 4 velas | Duffy, Dindon | Globos |
| Terminados en 0 | El mundo de Fede · después del show | Pelotas rojas y azules al agujero del escenario | Beta (jefe), Duffy | Cámaras, globos |

Para cambiar un escenario: **Create → Sótano 6 → Escenario**, ponle el mismo id (`casa`, `sotano`, `tuneles`, `hospital`, `edificio`, `hotel`, `alfa`, `templo`, `show`), ajústalo y añádelo a **Scenario Overrides** en `Sotano6_Juego`. Para probar un escenario, cambia **Start Depth**.

## Qué hay hecho

- **Pisos infinitos** (`MazeGenerator`): cada escenario tiene su forma (túneles largos, cuartos de hotel, casa, sala central del show o del templo), con escondites, lámparas, generadores, trampas y zonas de payasos.
- **Energía** (`PowerGrid`): se gasta sola. Con poca, las luces parpadean; a cero hay apagón y los payasos corren más. Los fusibles y los generadores de manivela (hacen ruido) la recargan. El ascensor necesita un mínimo.
- **Payasos con cabeza** (`ClownBrain`): ven y oyen, predicen hacia dónde corres, se reparten para cortarte el paso, revisan casilleros (más cuanto más te escondes), vigilan el ascensor cuando se enciende y cada uno tiene su regla: Mini Mini imita la voz de Fede y te embosca, Dindon aparece cerca cuando no lo miras, Colorín deja trampas de globos y Beta llama a todos.
- **Trampas**: cámaras de seguridad que avisan a los payasos, globos que explotan si no pasas agachado y baldosas que hacen sonar una caja de música hasta que la cierras.
- **Acertijo**: en algunos pisos el ascensor pide un código de 3 cifras. Las cifras están pintadas en paredes y solo se ven grabando con el celular, que gasta batería. Un código mal puesto hace sonar la alarma.
- **Casilleros**: si un payaso viene a revisar, contén la respiración. Si se te acaba el aire, te oyen.
- **Terror**: post-proceso (viñeta, grano, aberración, color lavado) que sube con el peligro, latido que se acelera, borde rojo, apariciones en la casa y sonidos generados por código (`HorrorAudio`).
- Jugador, controles (teclado y ratón, mando, táctil), director de tensión, récord guardado e interfaz provisional.

## Para los artistas

Todo lo provisional se reemplaza solo si pones el archivo con el nombre correcto en `Assets/Sotano6/Resources/`:

| Qué | Ruta | Nombres |
| --- | --- | --- |
| Objetos de decoración (prefab) | `Resources/Sotano6/Props/` | Los de `PropKind`: `Gurney`, `Wardrobe`, `Plush`, `Altar`, `Crown`, `LightTower`… |
| Payasos (prefab) | `Resources/Sotano6/Clowns/` | `Duffy`, `MiniMini`, `Dindon`, `Colorin`, `Beta` |
| Sonidos (AudioClip) | `Resources/Sotano6/Audio/` | `Drone`, `Heartbeat`, `Laugh`, `Step`, `Pop`, `MusicBox`, `Mimic`, `Stinger`, `Generator`, `Alarm`, `Candle`, `Blackout` |

Los objetos miran hacia +Z con la espalda contra la pared y el pivote en el suelo. Los payasos llevan el pivote en los pies, miran hacia +Z y no necesitan colliders.

### Piezas del laberinto
1. Clic derecho en Project → **Create → Sótano 6 → Kit de bioma** y asígnalo al campo **Kit** del escenario.
2. Arrastra los prefabs de cada forma a su lista: sin salida, recta, esquina, T y cruce. Si pones varias piezas en una lista, el juego elige una al azar.

Reglas de las piezas:
- Cada celda mide 4 × 4 m y el techo está a 3 m. El pivote va en el centro de la celda, a nivel del suelo.
- Cada pieza se modela en su orientación base, donde N es +Z:
  - Sin salida: abierta solo al N.
  - Recta: abierta al N y al S.
  - Esquina: abierta al N y al E.
  - T: abierta al N, al E y al O (cerrada al S).
  - Cruce: abierta a los cuatro lados.
- Las aberturas van en el centro de cada lado, con 1,5 m de ancho y 2,2 m de alto.
- Cada pieza trae su propio suelo, techo y paredes, con colliders.

Si a un kit le falta alguna forma, el juego usa paredes provisionales en todo el piso y lo avisa en la consola.

## Estructura del código

```
Assets/Sotano6/
  Scripts/
    Core/        GameManager (partida), PowerGrid (energía), HorrorPostFX (miedo), Placeholder
    Generation/  Scenario (escenarios), FloorLayout, MazeGenerator, FloorBuilder, PropFactory, ModuleCatalog
    Player/      PlayerController, GameInput
    AI/          ClownBrain, ClownProfile, GridPath, NoiseSystem, TensionDirector
    Gameplay/    Elevator, Pickup, BallHole, Candle, PowerGenerator, SecurityCamera, NoiseTrap,
                 HiddenMark, Apparition, HidingSpot, FlickerLight, Interactable
    Audio/       HorrorAudio
    UI/          GameUI
  Editor/        Menú "Sótano 6"
```

## Pruebas

- En `Sotano6_Juego`, cambia **Debug Seed** a un número distinto de 0 para repetir siempre los mismos pisos. Sirve para reproducir errores.
- **Grace Seconds** son los segundos de calma al empezar cada piso, antes de que se muevan los payasos.
