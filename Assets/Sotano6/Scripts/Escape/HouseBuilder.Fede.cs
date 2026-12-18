using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Lo que hace que la casa se parezca a la de Fede: recubrimientos (piedra de la entrada, fachada blanca,
    /// losa de la terraza), luces de color de cada cuarto (estudio azul, cuarto de juegos morado, cuarto de las
    /// pintas rojo), pintas en las paredes, el ritual del sótano, la alberca de los backrooms y los pasos especiales
    /// (escalera flotante, escotillas, elevador, tobogán, cancel de vidrio, caseta azul).
    /// Referencias: Sotano6_art/Referencias/notas_*.md
    /// </summary>
    public static partial class HouseBuilder
    {
        static Material Plain(string key, Color c, float smooth = 0.3f) => Placeholder.Mat("fede_" + key, c, smoothness: smooth);
        static Material Glow(string key, Color c, float k = 2f) => Placeholder.Mat("fede_glow_" + key, c, c * k, 0.5f);

        // ---------- Pasos entre zonas ----------

        static void LinkDecor(AreaLink link, Transform go)
        {
            var steel = Plain("steel", new Color(0.62f, 0.63f, 0.64f), 0.7f);
            var black = Plain("black", new Color(0.04f, 0.04f, 0.045f), 0.4f);
            var hole = Placeholder.Mat("black", Color.black);
            switch (link.Style)
            {
                case LinkStyle.FloatingStairs:
                    HouseFurniture.Create(HouseProp.FloatingStairs, go, go.position, go.rotation);
                    // Hueco de la doble altura arriba de la escalera.
                    Placeholder.Box("Hueco del techo", go, new Vector3(0f, WallH - 0.005f, 0.6f), new Vector3(3.8f, 0.02f, 1.1f), hole, collider: false);
                    break;

                case LinkStyle.HatchDown:
                    // Escotilla de 70 × 70 cm en el piso, con la tapa de acero abierta contra la pared.
                    Placeholder.Box("Marco", go, new Vector3(0f, 0.015f, 0.85f), new Vector3(0.95f, 0.03f, 0.95f), steel, collider: false);
                    Placeholder.Box("Hueco", go, new Vector3(0f, 0.02f, 0.85f), new Vector3(0.75f, 0.03f, 0.75f), hole, collider: false);
                    for (int i = 0; i < 2; i++)
                        Placeholder.Box("Peldaño", go, new Vector3(0f, 0.03f, 0.62f + i * 0.04f), new Vector3(0.5f, 0.02f, 0.03f), steel, collider: false);
                    var lid = Placeholder.Box("Tapa", go, new Vector3(0f, 0.42f, 0.32f), new Vector3(0.8f, 0.8f, 0.03f), steel, collider: false);
                    lid.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                    break;

                case LinkStyle.HatchUp:
                    // Escalera marina blanca hasta una escotilla en el techo (túnel del techo, escotilla del búnker).
                    var white = Plain("white_steel", new Color(0.85f, 0.85f, 0.83f), 0.5f);
                    for (int s = -1; s <= 1; s += 2)
                        Placeholder.Box("Riel", go, new Vector3(s * 0.25f, WallH / 2f, 0.2f), new Vector3(0.05f, WallH, 0.05f), white, collider: false);
                    for (float y = 0.3f; y < WallH - 0.1f; y += 0.3f)
                        Placeholder.Box("Peldaño", go, new Vector3(0f, y, 0.2f), new Vector3(0.5f, 0.03f, 0.03f), white, collider: false);
                    Placeholder.Box("Escotilla", go, new Vector3(0f, WallH - 0.005f, 0.4f), new Vector3(0.75f, 0.02f, 0.75f), hole, collider: false);
                    Placeholder.Box("Marco", go, new Vector3(0f, WallH - 0.01f, 0.4f), new Vector3(0.9f, 0.015f, 0.9f), steel, collider: false);
                    break;

                case LinkStyle.GlassDoor:
                {
                    // Cancel corredizo de vidrio con perfil negro. Del otro lado: noche (jardín) o la sala encendida.
                    bool toOutside = HouseArea.Get(link.ToArea) is HouseArea to && to.OpenSky;
                    var behind = toOutside
                        ? Placeholder.Mat("night_garden", new Color(0.02f, 0.03f, 0.05f), new Color(0.015f, 0.025f, 0.05f))
                        : Placeholder.Mat("warm_inside", new Color(0.9f, 0.8f, 0.6f), new Color(0.5f, 0.42f, 0.3f));
                    Placeholder.Box("Del otro lado", go, new Vector3(0f, 1.3f, 0.01f), new Vector3(3f, 2.6f, 0.01f), behind, collider: false);
                    var glass = SurfaceMaterials.Glass("cancel", new Color(0.6f, 0.75f, 0.8f, 0.25f));
                    Placeholder.Box("Vidrio", go, new Vector3(-0.75f, 1.3f, 0.06f), new Vector3(1.5f, 2.6f, 0.02f), glass, collider: false);
                    Placeholder.Box("Vidrio", go, new Vector3(0.7f, 1.3f, 0.1f), new Vector3(1.5f, 2.6f, 0.02f), glass, collider: false);
                    foreach (var x in new[] { -1.5f, 0f, 1.5f })
                        Placeholder.Box("Perfil", go, new Vector3(x, 1.3f, 0.08f), new Vector3(0.05f, 2.6f, 0.06f), black, collider: false);
                    Placeholder.Box("Perfil", go, new Vector3(0f, 2.62f, 0.08f), new Vector3(3.05f, 0.05f, 0.06f), black, collider: false);
                    Placeholder.Box("Perfil", go, new Vector3(0f, 0.02f, 0.08f), new Vector3(3.05f, 0.04f, 0.06f), black, collider: false);
                    break;
                }

                case LinkStyle.ShedDoor:
                    // La caseta azul de puerta amarilla del jardín (en los videos está con candado: es la entrada al búnker).
                    HouseFurniture.Create(HouseProp.BlueShed, go, go.position, go.rotation);
                    break;

                case LinkStyle.Elevator:
                {
                    // Puertas de acero cepillado, marco de madera oscura y la botonera con los pisos escritos a mano.
                    var wood = SurfaceMaterials.Textured("fede_walnut", new Vector2(2f, 2.6f), new Color(0.3f, 0.2f, 0.12f), 0.3f, 0.7f);
                    Placeholder.Box("Marco", go, new Vector3(0f, 1.3f, 0.03f), new Vector3(2f, 2.6f, 0.05f), wood, collider: false);
                    Placeholder.Box("Hoja", go, new Vector3(-0.31f, 1.08f, 0.07f), new Vector3(0.6f, 2.14f, 0.04f), steel, collider: false);
                    Placeholder.Box("Hoja", go, new Vector3(0.31f, 1.08f, 0.07f), new Vector3(0.6f, 2.14f, 0.04f), steel, collider: false);
                    Placeholder.Box("Junta", go, new Vector3(0f, 1.08f, 0.092f), new Vector3(0.012f, 2.14f, 0.01f), hole, collider: false);
                    Placeholder.Box("Botonera", go, new Vector3(0.82f, 1.3f, 0.07f), new Vector3(0.2f, 0.5f, 0.03f), black, collider: false);
                    for (int i = 0; i < 6; i++)
                        Placeholder.Shape(PrimitiveType.Sphere, "Botón", go, new Vector3(0.82f, 1.48f - i * 0.07f, 0.09f), new Vector3(0.03f, 0.03f, 0.015f),
                            i == 0 ? Glow("elev_btn", new Color(1f, 0.8f, 0.2f)) : steel);
                    var t = FloorBuilder.Text(go, "-1 BACKROOMS", go.TransformPoint(new Vector3(0f, 2.4f, 0.1f)), go.rotation * Quaternion.Euler(0f, 180f, 0f), new Color(0.9f, 0.9f, 0.85f), 0.012f);
                    t.name = "Letrero";
                    break;
                }

                case LinkStyle.Slide:
                {
                    // La boca del tobogán azul con la carita triste (y a un lado la rosa, con la carita feliz).
                    SlideMouth(go, new Vector3(0f, 0f, 0f), new Color(0.2f, 0.4f, 0.95f), sad: true);
                    SlideMouth(go, new Vector3(-1.4f, 0f, 0f), new Color(0.95f, 0.45f, 0.7f), sad: false);
                    break;
                }

                case LinkStyle.ChalkDoor:
                    ChalkDoor(go);
                    break;

                case LinkStyle.ExitDoor:
                {
                    // En la alberca, a un lado de la puerta EXIT sale el tobogán azul por el que caíste.
                    if (link.ToLink == "tobogan_azul") SlideOutlet(go, new Vector3(1.7f, 0f, 0f));
                    var door = Plain("exit_door", new Color(0.55f, 0.57f, 0.58f), 0.4f);
                    Placeholder.Box("Puerta", go, new Vector3(0f, 1.08f, 0.04f), new Vector3(1.1f, 2.14f, 0.06f), door, collider: false);
                    Placeholder.Box("Barra", go, new Vector3(0f, 1.0f, 0.12f), new Vector3(0.9f, 0.06f, 0.08f), steel, collider: false);
                    Placeholder.Box("Letrero", go, new Vector3(0f, 2.45f, 0.08f), new Vector3(0.6f, 0.22f, 0.06f), Glow("exit", new Color(0.1f, 0.9f, 0.3f), 3f), collider: false);
                    var t = FloorBuilder.Text(go, "EXIT", go.TransformPoint(new Vector3(0f, 2.45f, 0.115f)), go.rotation * Quaternion.Euler(0f, 180f, 0f), Color.white, 0.02f);
                    t.name = "EXIT";
                    var l = AddLight(go, new Vector3(0f, 2.3f, 0.6f), new Color(0.2f, 1f, 0.4f), 1.5f, 4f);
                    l.name = "Luz EXIT";
                    break;
                }
            }
        }

        /// <summary>
        /// Puerta dibujada con gis en la pared: el contorno, la perilla y unos rayones. Por dentro brilla apenas,
        /// como si del otro lado hubiera luz amarilla (los backrooms).
        /// </summary>
        static void ChalkDoor(Transform go)
        {
            var chalk = Placeholder.Mat("fede_glow_chalk", new Color(0.92f, 0.92f, 0.88f), new Color(0.35f, 0.35f, 0.33f), 0.1f);
            var inside = Placeholder.Mat("fede_glow_chalk_in", new Color(0.05f, 0.045f, 0.02f), new Color(0.12f, 0.1f, 0.03f), 0.1f);
            const float z = 0.012f, w = 1.0f, h = 2.0f, t = 0.045f;
            Placeholder.Box("Del otro lado", go, new Vector3(0f, h / 2f, z * 0.5f), new Vector3(w, h, 0.004f), inside, collider: false);
            Placeholder.Box("Gis", go, new Vector3(-w / 2f, h / 2f, z), new Vector3(t, h, 0.005f), chalk, collider: false);
            Placeholder.Box("Gis", go, new Vector3(w / 2f, h / 2f, z), new Vector3(t, h, 0.005f), chalk, collider: false);
            // Arco de arriba en 6 trazos.
            for (int i = 0; i < 6; i++)
            {
                float a0 = Mathf.PI * i / 6f, a1 = Mathf.PI * (i + 1) / 6f;
                var p0 = new Vector3(Mathf.Cos(a0) * w / 2f, h + Mathf.Sin(a0) * 0.3f, z);
                var p1 = new Vector3(Mathf.Cos(a1) * w / 2f, h + Mathf.Sin(a1) * 0.3f, z);
                var seg = Placeholder.Box("Gis", go, (p0 + p1) / 2f, new Vector3((p1 - p0).magnitude + 0.02f, t, 0.005f), chalk, collider: false);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg);
            }
            Placeholder.Box("Gis", go, new Vector3(0f, 0.02f, z), new Vector3(w + 0.1f, t, 0.005f), chalk, collider: false);
            Placeholder.Shape(PrimitiveType.Sphere, "Perilla de gis", go, new Vector3(0.32f, 1.0f, z), new Vector3(0.09f, 0.09f, 0.005f), chalk);
            // Rayones de niño alrededor.
            for (int i = 0; i < 5; i++)
            {
                var r = Placeholder.Box("Rayón", go, new Vector3(-0.75f + i * 0.37f, 2.55f + (i % 2) * 0.08f, z), new Vector3(0.18f, 0.025f, 0.005f), chalk, collider: false);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 25f : -30f);
            }
            var l = AddLight(go, new Vector3(0f, 1.2f, 0.5f), new Color(1f, 0.9f, 0.55f), 0.35f, 2.5f);
            l.name = "Brillo de la puerta de gis";
        }

        static void SlideMouth(Transform go, Vector3 at, Color color, bool sad)
        {
            var body = Plain("slide_" + (sad ? "blue" : "pink"), color, 0.6f);
            // Un tubo que sale de la pared con el hoyo oscuro adentro: se ve la profundidad del tobogán.
            SlideTube(go, at + new Vector3(0f, 0.9f, 0f), Quaternion.identity, 0.6f, 0.85f, body);
            var face = Placeholder.Mat("face_black", new Color(0.03f, 0.03f, 0.03f));
            var plate = Glow("face_plate_" + (sad ? "s" : "h"), Color.Lerp(color, Color.white, 0.6f), 0.6f);
            Placeholder.Box("Letrero", go, at + new Vector3(0f, 2.05f, 0.04f), new Vector3(0.5f, 0.5f, 0.03f), plate, collider: false);
            for (int s = -1; s <= 1; s += 2)
                Placeholder.Shape(PrimitiveType.Sphere, "Ojo", go, at + new Vector3(s * 0.09f, 2.13f, 0.06f), new Vector3(0.05f, 0.05f, 0.02f), face);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.05f;
                float y = 1.95f + (sad ? 1f : -1f) * (0.04f - Mathf.Abs(i) * 0.018f) * (Mathf.Abs(i) == 2 ? 1.6f : 1f);
                Placeholder.Box("Boca", go, at + new Vector3(x, y, 0.06f), new Vector3(0.05f, 0.02f, 0.01f), face, collider: false);
            }
        }

        /// <summary>
        /// Tubo de tobogán: por fuera del color del tobogán y por dentro oscuro, cada vez más negro hacia el fondo
        /// (el hoyo). <paramref name="rot"/> orienta el tubo; su boca queda hacia +z local.
        /// </summary>
        static void SlideTube(Transform parent, Vector3 mouthBase, Quaternion rot, float radius, float length, Material body)
        {
            var t = new GameObject("Tubo del tobogán").transform;
            t.SetParent(parent, false);
            t.localPosition = mouthBase;
            t.localRotation = rot;
            var outer = new GameObject("Por fuera");
            outer.transform.SetParent(t, false);
            outer.AddComponent<MeshFilter>().sharedMesh = TubeMesh(radius, length, false);
            outer.AddComponent<MeshRenderer>().sharedMaterial = body;
            // Por dentro: anillos que se oscurecen hacia el fondo y un fondo negro (no se ve dónde termina).
            const int rings = 6;
            for (int i = 0; i < rings; i++)
            {
                float k = i / (rings - 1f);
                var inner = new GameObject("Por dentro");
                inner.transform.SetParent(t, false);
                inner.transform.localPosition = new Vector3(0f, 0f, length * (1f - (i + 1f) / rings));
                inner.AddComponent<MeshFilter>().sharedMesh = TubeMesh(radius - 0.03f, length / rings, true);
                var c = Color.Lerp(new Color(0.18f, 0.2f, 0.26f), Color.black, k);
                inner.AddComponent<MeshRenderer>().sharedMaterial = Placeholder.Mat("slide_inside_" + i, c, smoothness: 0.6f);
            }
            var back = Placeholder.Shape(PrimitiveType.Cylinder, "Fondo", t, new Vector3(0f, 0f, 0.01f), new Vector3(radius * 2f, 0.005f, radius * 2f), Placeholder.Mat("black", Color.black));
            back.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Labio en la boca: una rondana plana que tapa el canto entre el tubo de afuera y el de adentro.
            var lip = new GameObject("Borde");
            lip.transform.SetParent(t, false);
            lip.transform.localPosition = new Vector3(0f, 0f, length);
            lip.AddComponent<MeshFilter>().sharedMesh = RingMesh(radius - 0.035f, radius + 0.06f);
            lip.AddComponent<MeshRenderer>().sharedMaterial = body;
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, length / 2f);
            col.size = new Vector3(radius * 2f, radius * 2f, length);
        }

        static Dictionary<(float, float, bool), Mesh> _tubes;

        /// <summary>Tubo abierto (sin tapas) a lo largo de +z, con las caras hacia afuera o hacia adentro.</summary>
        static Mesh TubeMesh(float radius, float length, bool inward)
        {
            var key = (radius, length, inward);
            if (_tubes == null) _tubes = new Dictionary<(float, float, bool), Mesh>();
            if (_tubes.TryGetValue(key, out var m) && m != null) return m;
            const int seg = 24;
            var v = new Vector3[(seg + 1) * 2];
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            // De los dos lados (así no importa desde dónde se mire); la luz usa la normal de afuera o de adentro.
            var tri = new int[seg * 12];
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v[i * 2] = d * radius;
                v[i * 2 + 1] = d * radius + Vector3.forward * length;
                n[i * 2] = n[i * 2 + 1] = inward ? -d : d;
                uv[i * 2] = new Vector2(i / (float)seg, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)seg, 1f);
            }
            for (int i = 0; i < seg; i++)
            {
                int a0 = i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3, k = i * 12;
                tri[k] = a0; tri[k + 1] = a1; tri[k + 2] = b0; tri[k + 3] = b0; tri[k + 4] = a1; tri[k + 5] = b1;
                tri[k + 6] = a0; tri[k + 7] = b0; tri[k + 8] = a1; tri[k + 9] = b0; tri[k + 10] = b1; tri[k + 11] = a1;
            }
            m = new Mesh { name = "Tubo", vertices = v, normals = n, uv = uv, triangles = tri };
            m.RecalculateBounds();
            _tubes[key] = m;
            return m;
        }

        static Dictionary<(float, float), Mesh> _rings;

        /// <summary>Rondana plana en z = 0 (de los dos lados), entre dos radios.</summary>
        static Mesh RingMesh(float inner, float outer)
        {
            var key = (inner, outer);
            if (_rings == null) _rings = new Dictionary<(float, float), Mesh>();
            if (_rings.TryGetValue(key, out var m) && m != null) return m;
            const int seg = 24;
            var v = new Vector3[(seg + 1) * 4];
            var n = new Vector3[v.Length];
            var tri = new int[seg * 12];
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                // 0,1: cara hacia +z; 2,3: cara hacia -z.
                v[i * 4] = v[i * 4 + 2] = d * inner;
                v[i * 4 + 1] = v[i * 4 + 3] = d * outer;
                n[i * 4] = n[i * 4 + 1] = Vector3.forward;
                n[i * 4 + 2] = n[i * 4 + 3] = Vector3.back;
            }
            for (int i = 0; i < seg; i++)
            {
                int a0 = i * 4, a1 = a0 + 1, b0 = a0 + 4, b1 = a0 + 5, k = i * 12;
                tri[k] = a0; tri[k + 1] = b0; tri[k + 2] = a1; tri[k + 3] = a1; tri[k + 4] = b0; tri[k + 5] = b1;
                int c0 = a0 + 2, c1 = a0 + 3, d0 = a0 + 6, d1 = a0 + 7;
                tri[k + 6] = c0; tri[k + 7] = c1; tri[k + 8] = d0; tri[k + 9] = c1; tri[k + 10] = d1; tri[k + 11] = d0;
            }
            m = new Mesh { name = "Rondana", vertices = v, normals = n, triangles = tri };
            m.RecalculateBounds();
            _rings[key] = m;
            return m;
        }

        /// <summary>Donde caes en la alberca: el tubo azul sale de la pared con una rampa que baja al agua.</summary>
        static void SlideOutlet(Transform go, Vector3 at)
        {
            var body = Plain("slide_blue", new Color(0.2f, 0.4f, 0.95f), 0.6f);
            SlideTube(go, at + new Vector3(0f, 1.5f, 0f), Quaternion.Euler(15f, 0f, 0f), 0.55f, 0.7f, body);
            // Rampa: canal azul que baja de la boca del tubo hasta el piso.
            var ramp = Placeholder.Box("Rampa del tobogán", go, at + new Vector3(0f, 0.85f, 1.35f), new Vector3(1.0f, 0.06f, 1.6f), body, collider: false);
            ramp.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                var side = Placeholder.Box("Borde", go, at + new Vector3(s * 0.5f, 0.98f, 1.35f), new Vector3(0.05f, 0.22f, 1.6f), body, collider: false);
                side.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            }
        }

        // ---------- Vestir cada cuarto ----------

        static void Dress(HouseArea area, HouseRoom room, FloorLayout l, Transform parent, System.Random rng,
            HashSet<(Vector2Int, Dir)> taken, List<Vector3> items)
        {
            var cells = area.CellsOf(room.Key);
            if (cells.Count == 0) return;
            var mid = Vector3.zero;
            foreach (var c in cells) mid += FloorBuilder.CellCenter(c);
            mid /= cells.Count;
            var rt = new GameObject(room.Name).transform;
            rt.SetParent(parent, false);

            // Muebles del centro: lejos de la llave para no taparla.
            foreach (var p in CenterFor(room.Type))
            {
                var at = mid;
                foreach (var it in items)
                    if (Vector3.Distance(Flat(it), Flat(at)) < 2.2f) at += (Flat(at) - Flat(it)).normalized * 2.4f + Vector3.right * 0.01f;
                if (cells.Count == 1 && p == HouseProp.Car) continue;
                var go = HouseFurniture.CreateCentered(p, rt, at, Quaternion.Euler(0f, rng.Next(2) * 180f, 0f));
                if (p == HouseProp.Ritual) AddLight(go.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.55f, 0.2f), 1.6f, 5f).gameObject.AddComponent<CandleFlicker>();
            }

            switch (room.Type)
            {
                case RoomType.Entrance:
                    // Pasillo de entrada forrado de piedra gris en franjas.
                    CladWalls(area, room, l, rt, taken, "fede_stone", new Color(0.45f, 0.45f, 0.44f), 0.2f, 1f);
                    break;
                case RoomType.Bath:
                    CladWalls(area, room, l, rt, taken, "slate_tile", new Color(0.4f, 0.4f, 0.4f), 0.5f, 1.3f, height: 2.2f);
                    break;
                case RoomType.Bunker:
                    CladWalls(area, room, l, rt, taken, "pool_tile", new Color(0.88f, 0.9f, 0.9f), 0.5f, 1f);
                    FloorPatch(rt, cells, "pool_tile", new Color(0.88f, 0.9f, 0.9f), 0.4f);
                    break;
                case RoomType.Terrace:
                    FloorPatch(rt, cells, "slate_tile", new Color(0.25f, 0.25f, 0.26f), 0.35f);
                    // La fachada trasera de la casa: muro blanco con ventanas encendidas y la pérgola de vidrio.
                    foreach (var c in cells)
                        if (!l.IsOpen(c, Dir.S) && !taken.Contains((c, Dir.S))) Facade(c, Dir.S, rt);
                    Pergola(rt, cells);
                    break;
                case RoomType.Garage:
                    FloorPatch(rt, cells, "concrete_wall", new Color(0.5f, 0.5f, 0.48f), 0.2f);
                    break;
                case RoomType.Studio:
                    AccentLight(rt, mid, new Color(0.2f, 0.28f, 1f), 3.5f);
                    AccentLight(rt, mid + new Vector3(1.5f, 0f, 0f), new Color(0.55f, 0.2f, 1f), 1.8f);
                    break;
                case RoomType.GameRoom:
                    AccentLight(rt, mid, new Color(0.55f, 0.15f, 1f), 3.5f);
                    StringLights(rt, cells, l, rng, new Color(0.6f, 0.2f, 1f));
                    break;
                case RoomType.SecretRoom:
                    AccentLight(rt, mid, new Color(1f, 0.25f, 0.75f), 2.8f);
                    StringLights(rt, cells, l, rng, null);
                    break;
                case RoomType.PaintRoom:
                    AccentLight(rt, mid, new Color(1f, 0.2f, 0.35f), 2f);
                    Graffiti(area, room, l, rt, taken, rng, new[] { "A", "ALFA", "A" }, new Color(0.75f, 0.05f, 0.05f), big: true);
                    break;
                case RoomType.BrokenRoom:
                    AccentLight(rt, mid, new Color(1f, 0.45f, 0.15f), 1.8f);
                    Graffiti(area, room, l, rt, taken, rng, new[] { "VOLVEREMOS" }, new Color(0.7f, 0.04f, 0.04f), big: false);
                    BrokenHole(area, room, l, rt, taken, rng);
                    break;
                case RoomType.Kitchen:
                    // LED verde bajo los gabinetes (house tour con muebles).
                    AccentLight(rt, mid + Vector3.down * 1.2f, new Color(0.25f, 1f, 0.45f), 1.2f);
                    break;
                case RoomType.Dining:
                    AccentLight(rt, mid, new Color(1f, 0.75f, 0.45f), 1f);
                    break;
                case RoomType.Basement:
                    Beams(rt, cells);
                    break;
                case RoomType.Tunnel:
                    // Túnel de tepetate: vigas de madera y unos focos pelones.
                    for (int i = 0; i < cells.Count; i += 2)
                    {
                        var p = FloorBuilder.CellCenter(cells[i]) + Vector3.up * (WallH - 0.35f);
                        Placeholder.Shape(PrimitiveType.Sphere, "Foco", rt, p, Vector3.one * 0.09f, Glow("bulb", new Color(1f, 0.7f, 0.35f), 3f));
                        AddLight(rt, p - Vector3.up * 0.1f, new Color(1f, 0.6f, 0.3f), 1.3f, 5f);
                    }
                    Beams(rt, cells);
                    break;
                case RoomType.Garden:
                    StakeLights(rt, cells, rng);
                    Grave(rt, cells, rng, items);
                    break;
                case RoomType.WaterTanks:
                    WaterTanks(rt, cells);
                    break;
                case RoomType.Hall:
                    if (area.Id == HouseArea.Ground || area.Id == HouseArea.Upper)
                    {
                        // Cámaras de seguridad tipo domo en el techo.
                        var dome = HouseFurniture.CreateCentered(HouseProp.CctvDome, rt, FloorBuilder.CellCenter(cells[0]) + new Vector3(1.2f, 0f, 1.2f), Quaternion.identity);
                        dome.transform.position += Vector3.up * (WallH - 0.13f);
                    }
                    break;
                case RoomType.Pool:
                    // Los cuartos de alberca de los backrooms se arman aparte (HouseBuilder.Pools.cs).
                    if (area.Id != HouseArea.Pools) Pool(rt, cells, mid);
                    break;
                case RoomType.Backrooms:
                    if (room.Name.Contains("infinito")) FakeDoors(area, room, l, rt, taken, rng);
                    break;
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static Light AddLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = localPos;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        static void AccentLight(Transform parent, Vector3 worldPos, Color color, float intensity)
        {
            var l = AddLight(parent, Vector3.zero, color, intensity, 7f);
            l.name = "LED de color";
            l.transform.position = worldPos + Vector3.up * 2.3f;
            // Tira LED visible en la unión del muro con el techo.
            Placeholder.Box("Tira LED", parent, parent.InverseTransformPoint(worldPos + Vector3.up * (WallH - 0.05f)), new Vector3(1.6f, 0.03f, 0.06f), Glow("led_" + ColorUtility.ToHtmlStringRGB(color), color, 3f), collider: false);
        }

        /// <summary>Recubre los muros libres de un cuarto (piedra, azulejo) con un tablero delgado.</summary>
        static void CladWalls(HouseArea area, HouseRoom room, FloorLayout l, Transform parent, HashSet<(Vector2Int, Dir)> taken,
            string tex, Color fallback, float smooth, float gain, float height = WallH)
        {
            var mat = SurfaceMaterials.Textured(tex, new Vector2(Cell - WallT, height), fallback, smooth, gain);
            foreach (var c in area.CellsOf(room.Key))
                foreach (var d in DirUtil.Cardinals)
                {
                    if (l.IsOpen(c, d) || taken.Contains((c, d))) continue;
                    AgainstWall(c, d, 0f, out var pos, out var rot);
                    var go = Placeholder.Box("Recubrimiento", parent, Vector3.zero, new Vector3(Cell - WallT - 0.02f, height, 0.03f), mat, collider: false);
                    go.transform.SetPositionAndRotation(pos + rot * new Vector3(0f, height / 2f, 0.016f), rot);
                }
        }

        static void FloorPatch(Transform parent, List<Vector2Int> cells, string tex, Color fallback, float smooth)
        {
            var mat = SurfaceMaterials.Textured(tex, new Vector2(Cell, Cell), fallback, smooth);
            foreach (var c in cells)
            {
                var go = Placeholder.Box("Piso", parent, Vector3.zero, new Vector3(Cell, 0.02f, Cell), mat, collider: false);
                go.transform.position = FloorBuilder.CellCenter(c) + Vector3.up * 0.011f;
            }
        }

        static void Facade(Vector2Int c, Dir side, Transform parent)
        {
            AgainstWall(c, side, 0f, out var pos, out var rot);
            var wall = SurfaceMaterials.Textured("fede_wall", new Vector2(Cell, WallH), new Color(0.86f, 0.85f, 0.82f), 0.15f);
            var go = Placeholder.Box("Fachada", parent, Vector3.zero, new Vector3(Cell - 0.02f, WallH, 0.03f), wall, collider: false);
            go.transform.SetPositionAndRotation(pos + rot * new Vector3(0f, WallH / 2f, 0.016f), rot);
            var win = Placeholder.Box("Ventana", parent, Vector3.zero, new Vector3(2.6f, 1.5f, 0.02f),
                Placeholder.Mat("facade_window", new Color(0.9f, 0.8f, 0.6f), new Color(0.55f, 0.45f, 0.3f)), collider: false);
            win.transform.SetPositionAndRotation(pos + rot * new Vector3(0f, 1.7f, 0.035f), rot);
            var frame = Plain("black", new Color(0.04f, 0.04f, 0.045f), 0.4f);
            foreach (var (x, y, w, h) in new[] { (0f, 2.47f, 2.7f, 0.06f), (0f, 0.93f, 2.7f, 0.06f), (-1.33f, 1.7f, 0.06f, 1.6f), (1.33f, 1.7f, 0.06f, 1.6f), (0f, 1.7f, 0.04f, 1.5f) })
            {
                var f = Placeholder.Box("Perfil", parent, Vector3.zero, new Vector3(w, h, 0.05f), frame, collider: false);
                f.transform.SetPositionAndRotation(pos + rot * new Vector3(x, y, 0.045f), rot);
            }
        }

        /// <summary>Pérgola de vigas negras con techo de vidrio sobre la terraza.</summary>
        static void Pergola(Transform parent, List<Vector2Int> cells)
        {
            var beam = Plain("black", new Color(0.04f, 0.04f, 0.045f), 0.4f);
            var glass = SurfaceMaterials.Glass("pergola", new Color(0.7f, 0.8f, 0.85f, 0.12f));
            foreach (var c in cells)
            {
                var p = FloorBuilder.CellCenter(c);
                Placeholder.Box("Viga", parent, p + new Vector3(0f, WallH - 0.1f, 0f), new Vector3(0.12f, 0.16f, Cell), beam, collider: false);
                Placeholder.Box("Vidrio", parent, p + new Vector3(0f, WallH, 0f), new Vector3(Cell, 0.02f, Cell), glass, collider: false);
            }
            foreach (var c in cells)
            {
                var p = FloorBuilder.CellCenter(c) + new Vector3(-Cell / 2f, 0f, Cell / 2f - 0.15f);
                Placeholder.Box("Poste", parent, p + Vector3.up * (WallH / 2f), new Vector3(0.12f, WallH, 0.12f), beam);
            }
        }

        static void StringLights(Transform parent, List<Vector2Int> cells, FloorLayout l, System.Random rng, Color? only)
        {
            var colors = new[] { new Color(1f, 0.2f, 0.2f), new Color(0.2f, 1f, 0.3f), new Color(0.3f, 0.5f, 1f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.3f, 0.9f) };
            foreach (var c in cells)
                foreach (var d in DirUtil.Cardinals)
                {
                    if (l.IsOpen(c, d)) continue;
                    AgainstWall(c, d, 0.05f, out var pos, out var rot);
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -1.8f + i * 0.45f;
                        float y = WallH - 0.25f - Mathf.Sin(i / 8f * Mathf.PI) * 0.25f;
                        var col = only ?? colors[rng.Next(colors.Length)];
                        var b = Placeholder.Shape(PrimitiveType.Sphere, "Foquito", parent, Vector3.zero, Vector3.one * 0.05f, Glow("string_" + ColorUtility.ToHtmlStringRGB(col), col, 4f));
                        b.transform.position = pos + rot * new Vector3(x, y, 0.02f);
                    }
                }
        }

        /// <summary>Pintas rojas escurridas en un muro libre del cuarto.</summary>
        static void Graffiti(HouseArea area, HouseRoom room, FloorLayout l, Transform parent, HashSet<(Vector2Int, Dir)> taken,
            System.Random rng, string[] words, Color color, bool big)
        {
            var free = new List<(Vector2Int, Dir)>();
            foreach (var c in area.CellsOf(room.Key))
                foreach (var d in DirUtil.Cardinals)
                    if (!l.IsOpen(c, d) && !taken.Contains((c, d))) free.Add((c, d));
            var drip = Placeholder.Mat("paint_drip_" + ColorUtility.ToHtmlStringRGB(color), color);
            for (int w = 0; w < words.Length && free.Count > 0; w++)
            {
                int k = rng.Next(free.Count);
                var (c, d) = free[k];
                free.RemoveAt(k);
                AgainstWall(c, d, 0.03f, out var pos, out var rot);
                float size = big && words[w].Length == 1 ? 0.2f : 0.045f;
                var at = pos + rot * new Vector3(0f, big && words[w].Length == 1 ? 1.55f : 1.75f, 0f);
                FloorBuilder.Text(parent, words[w], at, rot * Quaternion.Euler(0f, 180f, 0f), color, size);
                // Escurridos.
                for (int i = 0; i < 9; i++)
                {
                    float x = ((float)rng.NextDouble() - 0.5f) * (big ? 1.6f : 2.6f);
                    float len = 0.15f + (float)rng.NextDouble() * 0.6f;
                    var g = Placeholder.Box("Escurrido", parent, Vector3.zero, new Vector3(0.025f, len, 0.004f), drip, collider: false);
                    g.transform.SetPositionAndRotation(at + rot * new Vector3(x, -0.35f - len / 2f, 0.005f), rot);
                }
            }
        }

        /// <summary>El hoyo en el muro de ladrillo del cuarto del túnel roto (~1 × 0.6 m).</summary>
        static void BrokenHole(HouseArea area, HouseRoom room, FloorLayout l, Transform parent, HashSet<(Vector2Int, Dir)> taken, System.Random rng)
        {
            foreach (var c in area.CellsOf(room.Key))
                foreach (var d in DirUtil.Cardinals)
                {
                    if (l.IsOpen(c, d) || taken.Contains((c, d))) continue;
                    AgainstWall(c, d, 0f, out var pos, out var rot);
                    var brick = SurfaceMaterials.Textured("brick_grid", new Vector2(1.8f, 1.2f), new Color(0.5f, 0.25f, 0.2f), 0.1f);
                    var patch = Placeholder.Box("Ladrillo", parent, Vector3.zero, new Vector3(1.8f, 1.2f, 0.03f), brick, collider: false);
                    patch.transform.SetPositionAndRotation(pos + rot * new Vector3(1f, 0.7f, 0.02f), rot);
                    var hole = Placeholder.Box("Hoyo", parent, Vector3.zero, new Vector3(1f, 0.6f, 0.02f), Placeholder.Mat("black", Color.black), collider: false);
                    hole.transform.SetPositionAndRotation(pos + rot * new Vector3(1f, 0.6f, 0.04f), rot);
                    var rubble = Plain("rubble", new Color(0.45f, 0.24f, 0.18f), 0.1f);
                    for (int i = 0; i < 7; i++)
                    {
                        var r = Placeholder.Box("Cascajo", parent, Vector3.zero, new Vector3(0.22f, 0.07f, 0.11f), rubble, collider: false);
                        r.transform.SetPositionAndRotation(pos + rot * new Vector3(0.6f + (float)rng.NextDouble() * 0.9f, 0.04f, 0.15f + (float)rng.NextDouble() * 0.5f),
                            rot * Quaternion.Euler(0f, rng.Next(180), 0f));
                    }
                    return;
                }
        }

        /// <summary>Retícula de trabes de concreto colgando del techo (la cámara entre los cimientos).</summary>
        static void Beams(Transform parent, List<Vector2Int> cells)
        {
            var conc = SurfaceMaterials.Textured("concrete_wall", new Vector2(Cell, 0.4f), new Color(0.5f, 0.5f, 0.48f), 0.1f);
            foreach (var c in cells)
            {
                var p = FloorBuilder.CellCenter(c) + Vector3.up * (WallH - 0.25f);
                Placeholder.Box("Trabe", parent, p, new Vector3(Cell, 0.5f, 0.35f), conc, collider: false);
                Placeholder.Box("Trabe", parent, p, new Vector3(0.35f, 0.5f, Cell), conc, collider: false);
            }
        }

        static void StakeLights(Transform parent, List<Vector2Int> cells, System.Random rng)
        {
            var post = Plain("black", new Color(0.04f, 0.04f, 0.045f), 0.4f);
            var head = Glow("stake", new Color(0.85f, 0.92f, 1f), 3f);
            for (int i = 0; i < cells.Count; i += 2)
            {
                var p = FloorBuilder.CellCenter(cells[i]) + new Vector3((float)rng.NextDouble() * 2f - 1f, 0f, (float)rng.NextDouble() * 2f - 1f);
                Placeholder.Box("Estaca", parent, p + Vector3.up * 0.25f, new Vector3(0.05f, 0.5f, 0.05f), post, collider: false);
                Placeholder.Box("Luz", parent, p + Vector3.up * 0.52f, new Vector3(0.09f, 0.06f, 0.09f), head, collider: false);
                AddLight(parent, parent.InverseTransformPoint(p + Vector3.up * 0.6f), new Color(0.75f, 0.85f, 1f), 0.9f, 4f);
            }
        }

        /// <summary>Montículo de tierra con polvo blanco y piedras volcánicas (las "tumbas" del jardín).</summary>
        static void Grave(Transform parent, List<Vector2Int> cells, System.Random rng, List<Vector3> items)
        {
            var c = cells[rng.Next(cells.Count)];
            var p = FloorBuilder.CellCenter(c);
            foreach (var it in items) if (Vector3.Distance(Flat(it), p) < 1.5f) return;
            var dirt = Plain("dirt", new Color(0.22f, 0.15f, 0.1f), 0.05f);
            var powder = Plain("powder", new Color(0.85f, 0.84f, 0.8f), 0.05f);
            var stone = Plain("volcanic", new Color(0.09f, 0.085f, 0.08f), 0.1f);
            Placeholder.Shape(PrimitiveType.Sphere, "Montículo", parent, p, new Vector3(1.0f, 0.35f, 1.9f), dirt);
            Placeholder.Shape(PrimitiveType.Sphere, "Polvo", parent, p + new Vector3(0.1f, 0.13f, 0.2f), new Vector3(0.5f, 0.08f, 0.6f), powder);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Placeholder.Shape(PrimitiveType.Sphere, "Piedra", parent, p + new Vector3(Mathf.Cos(a) * 0.65f, 0.06f, Mathf.Sin(a) * 1.1f), new Vector3(0.25f, 0.16f, 0.22f), stone);
            }
        }

        static void WaterTanks(Transform parent, List<Vector2Int> cells)
        {
            var tank = Plain("tinaco", new Color(0.05f, 0.05f, 0.055f), 0.3f);
            for (int i = 0; i < Mathf.Min(3, cells.Count); i++)
            {
                var p = FloorBuilder.CellCenter(cells[i]);
                Placeholder.Shape(PrimitiveType.Cylinder, "Tinaco", parent, p + Vector3.up * 0.7f, new Vector3(1.1f, 0.7f, 1.1f), tank, collider: true);
                Placeholder.Shape(PrimitiveType.Cylinder, "Tapa", parent, p + Vector3.up * 1.45f, new Vector3(0.5f, 0.05f, 0.5f), tank);
            }
        }

        /// <summary>Alberca de agua verde turbia con orilla de mosaico, una columna rosa y el tobogán azul.</summary>
        static void Pool(Transform parent, List<Vector2Int> cells, Vector3 mid)
        {
            var tile = SurfaceMaterials.Textured("pool_tile", new Vector2(4f, 0.3f), new Color(0.88f, 0.9f, 0.9f), 0.6f);
            var water = SurfaceMaterials.Glass("pool_water", new Color(0.25f, 0.5f, 0.35f, 0.55f), 0.97f);
            var size = new Vector2(Cell * 2.5f, Cell * 1.6f);
            Placeholder.Box("Fondo", parent, mid + Vector3.up * 0.005f, new Vector3(size.x, 0.01f, size.y), Placeholder.Mat("pool_bottom", new Color(0.12f, 0.25f, 0.2f)), collider: false);
            Placeholder.Box("Agua", parent, mid + Vector3.up * 0.14f, new Vector3(size.x, 0.02f, size.y), water, collider: false);
            Placeholder.Box("Orilla", parent, mid + new Vector3(0f, 0.08f, size.y / 2f), new Vector3(size.x + 0.3f, 0.16f, 0.3f), tile, collider: false);
            Placeholder.Box("Orilla", parent, mid + new Vector3(0f, 0.08f, -size.y / 2f), new Vector3(size.x + 0.3f, 0.16f, 0.3f), tile, collider: false);
            Placeholder.Box("Orilla", parent, mid + new Vector3(size.x / 2f, 0.08f, 0f), new Vector3(0.3f, 0.16f, size.y), tile, collider: false);
            Placeholder.Box("Orilla", parent, mid + new Vector3(-size.x / 2f, 0.08f, 0f), new Vector3(0.3f, 0.16f, size.y), tile, collider: false);
            Placeholder.Shape(PrimitiveType.Cylinder, "Columna rosa", parent, mid + new Vector3(size.x / 2f + 1.2f, WallH / 2f, 0f), new Vector3(0.6f, WallH / 2f, 0.6f),
                Plain("pink_column", new Color(0.95f, 0.55f, 0.7f), 0.5f), collider: true);
            var blue = Plain("slide_blue", new Color(0.2f, 0.4f, 0.95f), 0.6f);
            var c = mid + new Vector3(-size.x / 2f - 1.4f, 0f, 0f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 0.55f;
                var seg = Placeholder.Box("Tobogán", parent, c + new Vector3(Mathf.Cos(a) * 0.8f, 2.6f - i * 0.17f, Mathf.Sin(a) * 0.8f), new Vector3(0.7f, 0.06f, 0.45f), blue, collider: false);
                seg.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 8f);
            }
            Placeholder.Shape(PrimitiveType.Cylinder, "Poste", parent, c + Vector3.up * 1.5f, new Vector3(0.15f, 1.5f, 0.15f), Plain("white_steel", new Color(0.85f, 0.85f, 0.83f), 0.5f), collider: true);
        }

        /// <summary>Pasillo de hotel de los backrooms: puertas de caoba que no llevan a ningún lado.</summary>
        static void FakeDoors(HouseArea area, HouseRoom room, FloorLayout l, Transform parent, HashSet<(Vector2Int, Dir)> taken, System.Random rng)
        {
            var wood = Plain("mahogany", new Color(0.35f, 0.12f, 0.07f), 0.4f);
            var brass = Plain("brass", new Color(0.75f, 0.6f, 0.3f), 0.8f);
            foreach (var c in area.CellsOf(room.Key))
                foreach (var d in DirUtil.Cardinals)
                {
                    if (l.IsOpen(c, d) || taken.Contains((c, d)) || rng.NextDouble() < 0.4) continue;
                    AgainstWall(c, d, 0f, out var pos, out var rot);
                    var door = Placeholder.Box("Puerta falsa", parent, Vector3.zero, new Vector3(1f, 2.1f, 0.05f), wood, collider: false);
                    door.transform.SetPositionAndRotation(pos + rot * new Vector3(0f, 1.05f, 0.025f), rot);
                    var knob = Placeholder.Shape(PrimitiveType.Sphere, "Perilla", parent, Vector3.zero, Vector3.one * 0.07f, brass);
                    knob.transform.position = pos + rot * new Vector3(0.38f, 1f, 0.07f);
                }
        }

        // ---------- Luces y muros ----------

        /// <summary>Casa moderna: plafones empotrados chicos en vez de lámparas colgantes con cono de luz.</summary>
        static void FinishLights(HouseArea area, BuiltFloor built)
        {
            if (area.OpenSky)
            {
                // Al aire libre no hay techo del que colgar lámparas: queda sólo la luz (luna y faroles).
                foreach (var f in built.Lights)
                {
                    if (f == null) continue;
                    var panel = f.transform.Find("Panel");
                    if (panel != null) panel.gameObject.SetActive(false);
                    var cone = f.transform.Find("Cono de luz");
                    if (cone != null) cone.gameObject.SetActive(false);
                }
                return;
            }
            if (!area.Recessed) return;
            foreach (var f in built.Lights)
            {
                if (f == null) continue;
                var t = f.transform;
                var panel = t.Find("Panel");
                if (panel != null) panel.localScale = new Vector3(0.28f, 0.02f, 0.28f);
                var cone = t.Find("Cono de luz");
                if (cone != null) cone.gameObject.SetActive(false);
                var l = f.GetComponent<Light>();
                if (l != null) { l.intensity *= 1.1f; l.range = 11f; }
            }
        }

        /// <summary>Pretil de la azotea: muros a la altura de la cintura y sin dinteles.</summary>
        static void LowerWalls(Transform root, float height)
        {
            var list = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if ((t.name == "Pared" || t.name == "Dintel") && Mathf.Abs(t.localScale.y - WallH) < 0.01f || t.name == "Dintel") list.Add(t);
            foreach (var t in list)
            {
                if (t.name == "Dintel") { t.gameObject.SetActive(false); continue; }
                var s = t.localScale;
                t.localScale = new Vector3(s.x, height, s.z);
                var p = t.localPosition;
                t.localPosition = new Vector3(p.x, height / 2f, p.z);
            }
        }
    }

    /// <summary>Parpadeo de vela para la luz del ritual del sótano.</summary>
    public class CandleFlicker : MonoBehaviour
    {
        Light _l;
        float _base, _seed;

        void Awake()
        {
            _l = GetComponent<Light>();
            _base = _l != null ? _l.intensity : 1f;
            _seed = Random.value * 100f;
        }

        void Update()
        {
            if (_l == null) return;
            _l.intensity = _base * (0.75f + 0.35f * Mathf.PerlinNoise(_seed, Time.time * 6f));
        }
    }
}
