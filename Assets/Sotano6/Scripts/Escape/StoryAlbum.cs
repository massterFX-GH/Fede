using System.Collections.Generic;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.Player;
using Sotano6.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    public enum StoryKind { Note, Photo, Tape }

    public class StoryPiece
    {
        public string Id;
        public StoryKind Kind;
        public string Title;
        public string Text;
    }

    /// <summary>Una pista de la historia tirada en la casa esta noche.</summary>
    public class StoryDrop
    {
        public string PieceId;
        public string Area;
        public Vector3 Position;
        public bool Taken;
    }

    /// <summary>
    /// Pistas de la historia de la casa (notas, fotos y cintas VHS). Cada noche aparecen algunas que aún no
    /// tienes; al recogerlas se guardan para siempre en el Álbum (menú de "Escapa de la casa").
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class StoryAlbum
    {
        const string Key = "sotano6_album_";
        public const int PerNight = 3;

        static StoryPiece[] _all;
        public static StoryPiece[] All => _all ??= Build();

        static StoryPiece P(string id, StoryKind k, string title, string text) => new StoryPiece { Id = id, Kind = k, Title = title, Text = text };

        static StoryPiece[] Build() => new[]
        {
            P("mudanza", StoryKind.Note, "Nota de la mudanza",
                "Nos mudamos un martes. El señor de la mudanza no quiso bajar al sótano: dijo que escuchó a alguien tararear allá abajo."),
            P("cumple", StoryKind.Photo, "Foto del cumpleaños",
                "Una fiesta en el jardín. Detrás de los globos hay un payaso que nadie contrató. Atrás dice: \"¿Quién lo invitó?\""),
            P("no_abrir", StoryKind.Tape, "Cinta: NO ABRIR",
                "Pura estática. Se oye una caja musical y una voz que cuenta hasta seis. Al final alguien susurra: \"Sótano 6\"."),
            P("super", StoryKind.Note, "Lista del súper",
                "Leche, pan, pilas, MÁS pilas. Y cinta para tapar la cámara del pasillo: de noche se mueve sola."),
            P("azotea", StoryKind.Photo, "Foto de la azotea",
                "La antena apunta al cielo. En la esquina, una mano con guante blanco se asoma por el barandal."),
            P("club", StoryKind.Note, "Carta del Club Misterio",
                "Si encuentras esto, el Club Misterio ya estuvo aquí. Regla 1: no corras si no hace falta. Regla 2: si oyes cascabeles, escóndete."),
            P("bunker", StoryKind.Tape, "Cinta: cámara del búnker",
                "La puerta blindada se abre sola a las 3:33. Un globo rojo flota hacia adentro y la puerta se vuelve a cerrar."),
            P("alberca", StoryKind.Photo, "Foto de la alberca",
                "Una alberca de azulejo blanco que no existe en ninguna casa de la calle. El agua es verde y en la orilla hay huellas de zapatos enormes."),
            P("diario12", StoryKind.Note, "Diario, página 12",
                "Hoy encontré una puerta dibujada con gis en la pared. Ayer no estaba. Mañana la voy a abrir."),
            P("diario13", StoryKind.Note, "Diario, página 13",
                "Del otro lado hay pasillos amarillos que no se acaban. Huele a alfombra mojada. Regresé corriendo."),
            P("alfa", StoryKind.Tape, "Cinta: transmisión de Alfa",
                "Pantalla negra con letras: \"ALFA ESTÁ MIRANDO\". Luego aparece la casa desde arriba, como si alguien la grabara desde el cielo."),
            P("beta", StoryKind.Photo, "Foto de Beta",
                "Un payaso alto mira a la cámara con la sonrisa pintada hasta las orejas. La foto tiene la fecha de mañana."),
            P("escalera", StoryKind.Note, "Instrucciones de la escalera",
                "La escalera de bomberos se destraba con la palanca del mecanismo. Si el payaso te atrapa, la vuelve a subir. Siempre."),
            P("dibujo", StoryKind.Note, "Dibujo con crayones",
                "La casa, cinco payasos tomados de la mano y un niño saliendo por la puerta. Abajo dice: \"yo sí escapé\"."),
            P("ultima", StoryKind.Tape, "Cinta: la última noche",
                "El pasillo de la planta baja. Las luces parpadean. Alguien corre hacia la puerta principal… y la cinta se corta."),
        };

        static readonly Dictionary<string, string> _keys = new Dictionary<string, string>();
        static string Pref(string id)
        {
            if (!_keys.TryGetValue(id, out var k)) { k = Key + id; _keys[id] = k; }
            return k;
        }
        public static bool Found(string id) => PlayerPrefs.GetInt(Pref(id), 0) == 1;

        public static int FoundCount
        {
            get
            {
                int n = 0;
                foreach (var p in All) if (Found(p.Id)) n++;
                return n;
            }
        }

        public static StoryPiece Get(string id)
        {
            foreach (var p in All) if (p.Id == id) return p;
            return null;
        }

        public static string KindName(StoryKind k) => Loc.T(k == StoryKind.Note ? "Nota" : k == StoryKind.Photo ? "Foto" : "Cinta VHS");

        /// <summary>Sortea las pistas de esta noche (las que aún no tienes) en cuartos de la casa.</summary>
        public static void Setup(EscapeRun run, System.Random rng)
        {
            run.Story.Clear();
            var missing = new List<StoryPiece>();
            foreach (var p in All) if (!Found(p.Id)) missing.Add(p);
            if (missing.Count == 0) return;
            var areas = new List<HouseArea>();
            foreach (var a in HouseArea.All)
                if (!a.NoItems && HouseArea.IsHouse(a.Id)) areas.Add(a);
            if (areas.Count == 0) return;

            // No en la misma celda que algo de los acertijos o de las salidas.
            var used = new HashSet<string>();
            foreach (var it in run.Items) used.Add(EscapePuzzles.CellKey(it.Area ?? "", FloorBuilder.WorldToCell(it.Position)));
            foreach (var c in run.Clues) used.Add(EscapePuzzles.CellKey(c.Area ?? "", FloorBuilder.WorldToCell(c.Position)));

            for (int i = 0; i < PerNight && missing.Count > 0; i++)
            {
                int k = rng.Next(missing.Count);
                var piece = missing[k];
                missing.RemoveAt(k);
                var area = areas[rng.Next(areas.Count)];
                run.Story.Add(new StoryDrop { PieceId = piece.Id, Area = area.Id, Position = EscapePuzzles.FreeSpot(rng, area, '\0', used) });
            }
        }

        public static void Spawn(EscapeRun run, HouseArea area, Transform root)
        {
            foreach (var d in run.Story)
                if (d.Area == area.Id && !d.Taken) SpawnDrop(d, root);
        }

        static void SpawnDrop(StoryDrop d, Transform root)
        {
            var piece = Get(d.PieceId);
            if (piece == null) return;
            var go = new GameObject("Pista: " + piece.Id);
            go.transform.SetParent(root, false);
            go.transform.localPosition = d.Position;
            go.transform.localRotation = Quaternion.Euler(0f, (piece.Id.GetHashCode() & 255) * 1.4f, 0f);

            var white = Placeholder.Mat("story_paper", new Color(0.92f, 0.9f, 0.82f), smoothness: 0.1f);
            var ink = Placeholder.Mat("story_ink", new Color(0.15f, 0.15f, 0.2f));
            GameObject body;
            switch (piece.Kind)
            {
                case StoryKind.Photo:
                    body = Placeholder.Box("Foto", go.transform, new Vector3(0f, 0.004f, 0f), new Vector3(0.11f, 0.004f, 0.13f), white, collider: false);
                    Placeholder.Box("Imagen", go.transform, new Vector3(0f, 0.0065f, 0.01f), new Vector3(0.09f, 0.001f, 0.09f),
                        Placeholder.Mat("story_photo", new Color(0.25f, 0.2f, 0.18f), smoothness: 0.6f), collider: false);
                    break;
                case StoryKind.Tape:
                    body = Placeholder.Box("Cinta VHS", go.transform, new Vector3(0f, 0.0125f, 0f), new Vector3(0.19f, 0.025f, 0.105f),
                        Placeholder.Mat("story_vhs", new Color(0.05f, 0.05f, 0.05f), smoothness: 0.5f), collider: false);
                    Placeholder.Box("Etiqueta", go.transform, new Vector3(0f, 0.0255f, 0f), new Vector3(0.12f, 0.001f, 0.05f), white, collider: false);
                    break;
                default:
                    body = Placeholder.Box("Nota", go.transform, new Vector3(0f, 0.002f, 0f), new Vector3(0.21f, 0.003f, 0.28f), white, collider: false);
                    for (int i = 0; i < 5; i++)
                        Placeholder.Box("Renglón", go.transform, new Vector3(-0.01f, 0.0038f, 0.09f - i * 0.04f), new Vector3(0.15f, 0.0005f, 0.006f), ink, collider: false);
                    break;
            }
            // Un brillito para que se note en lo oscuro.
            var l = new GameObject("Brillo").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.85f, 0.55f);
            l.intensity = 0.5f;
            l.range = 1.3f;
            l.shadows = LightShadows.None;

            // Zona para apuntar más grande que el objeto (es chiquito).
            var hit = new GameObject("Para recoger");
            hit.transform.SetParent(go.transform, false);
            hit.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            var box = hit.AddComponent<BoxCollider>();
            box.size = new Vector3(0.45f, 0.3f, 0.45f);
            box.isTrigger = true;
            hit.AddComponent<StoryPickup>().Init(d);
            _ = body;
        }

        /// <summary>La recoges: se guarda en el álbum y la puedes leer en pantalla.</summary>
        public static void Collect(StoryDrop d)
        {
            if (d == null || d.Taken) return;
            d.Taken = true;
            PlayerPrefs.SetInt(Key + d.PieceId, 1);
            PlayerPrefs.Save();
            var piece = Get(d.PieceId);
            HorrorAudio.Play2D("sfx_recoger_objeto", 0.8f);
            GameUI.Toast(Loc.F("Nueva pista en el álbum ({0}/{1})", FoundCount, All.Length));
            EscapeUI.ShowStory(piece);
        }
    }

    public class StoryPickup : Interactable
    {
        StoryDrop _drop;

        public void Init(StoryDrop d) => _drop = d;

        public override string Prompt
        {
            get
            {
                var p = _drop != null ? StoryAlbum.Get(_drop.PieceId) : null;
                return p == null ? Loc.T("Recoger") : Loc.F("Recoger {0}", StoryAlbum.KindName(p.Kind).ToLower());
            }
        }

        public override bool CanInteract(PlayerController player) => _drop != null && !_drop.Taken;

        public override void Interact(PlayerController player)
        {
            StoryAlbum.Collect(_drop);
            Destroy(transform.parent.gameObject);
        }
    }
}
