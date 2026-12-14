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
| Pausa | Esc | Start | Botón "II" |

Para probar los controles táctiles en el editor, activa **Force Touch Controls** en el componente `GameInput` (dentro del objeto `Sotano6_Juego` en Play) y usa el *Device Simulator*.

## Qué hay hecho

- Generador de pisos infinito y aleatorio con semillas (`MazeGenerator`): laberinto con bucles, habitaciones de 2 × 2, ascensor lejos de la llegada, fusibles repartidos, escondites, lámparas y zonas de aparición de payasos.
- Construcción del piso (`FloorBuilder`) con las piezas de un kit de bioma o, si faltan, con paredes provisionales.
- Jugador en primera persona (`PlayerController`): caminar, correr con aliento, agacharse, linterna con batería, usar objetos y esconderse en casilleros.
- Controles unificados (`GameInput`): teclado y ratón, mando y pantalla táctil.
- Payasos (`ClownBrain`): patrullan, oyen ruidos, ven con un cono de visión (más lejos si llevas la linterna), persiguen, se avisan entre sí, buscan y te sacan del casillero si te vieron entrar. Son rápidos en línea recta y lentos en las esquinas.
- Director de tensión (`TensionDirector`): acerca un payaso si llevas mucho rato en calma y da un respiro tras una persecución larga.
- Bucle completo: fusibles → ascensor → piso siguiente, más grande y con más payasos. Récord guardado en el dispositivo.
- Interfaz provisional (`GameUI`): menú, HUD, controles táctiles, pausa y fin de partida.

## Para los artistas

### Piezas del laberinto
1. Clic derecho en Project → **Create → Sótano 6 → Kit de bioma**. Crea uno por bioma: amarillo, fiesta, hospital y templo.
2. Arrastra los prefabs de cada forma a su lista: sin salida, recta, esquina, T y cruce. Si pones varias piezas en una lista, el juego elige una al azar.
3. En el objeto `Sotano6_Juego`, asigna los kits a **Biome Kits** en este orden: amarillo, fiesta, hospital y templo.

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

### Payasos
1. **Create → Sótano 6 → Perfil de payaso**. Asígnale el modelo y ajusta sus velocidades y sentidos.
2. Añade el perfil a **Clown Profiles** en `Sotano6_Juego`.
3. El modelo no debe tener colliders, porque el juego los desactiva. Su pivote va en los pies y debe mirar hacia +Z.

## Estructura del código

```
Assets/Sotano6/
  Scripts/
    Core/        GameManager (partida), Placeholder (formas provisionales)
    Generation/  FloorLayout, MazeGenerator, FloorBuilder, ModuleCatalog
    Player/      PlayerController, GameInput
    AI/          ClownBrain, ClownProfile, GridPath, NoiseSystem, TensionDirector
    Gameplay/    Fuse, Elevator, HidingSpot, FlickerLight, Interactable
    UI/          GameUI
  Editor/        Menú "Sótano 6"
```

## Pruebas

- En `Sotano6_Juego`, cambia **Debug Seed** a un número distinto de 0 para repetir siempre los mismos pisos. Sirve para reproducir errores.
- **Grace Seconds** son los segundos de calma al empezar cada piso, antes de que se muevan los payasos.
