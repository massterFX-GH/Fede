using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// La casa armada de verdad: cada zona en su lugar (la planta alta encima de la baja, el sótano debajo,
    /// el jardín al lado) y los pasos entre zonas son escaleras, escotillas y un túnel que se caminan.
    /// Los backrooms y la alberca siguen aparte: se llega por la puerta de gis (otro nivel).
    ///
    /// Medidas: celdas de 4 m; cada piso mide 3.4 m (3 m de muro + losa). La planta baja va de x 0 a 28 y de z 0 a 20.
    /// </summary>
    public partial class HouseArea
    {
        public const float StoryHeight = 3.4f;

        /// <summary>Dónde queda la esquina (0,0) de la zona en el mundo.</summary>
        public Vector3 Origin => OriginOf(Id);

        public static Vector3 OriginOf(string id)
        {
            switch (id)
            {
                case Upper: return new Vector3(0f, StoryHeight, 0f);
                case Roof: return new Vector3(0f, StoryHeight * 2f, 0f);
                case Basement: return new Vector3(8f, -StoryHeight, 0f);
                // El jardín está detrás de la sala (sale por el cancel de la terraza); 20 cm para que no se encimen los muros.
                case Yard: return new Vector3(20f, 0f, 20.2f);
                case Backrooms: return new Vector3(0f, -120f, 0f);
                case Pools: return new Vector3(0f, -180f, 0f);
                default: return Vector3.zero;
            }
        }

        /// <summary>Las zonas de la casa de verdad (sin backrooms ni alberca).</summary>
        public static bool IsHouse(string id) => id != Backrooms && id != Pools;

        /// <summary>Zona de la casa en la que está un punto del mundo (o null si está en una escalera o afuera).</summary>
        public static HouseArea HouseAreaAt(Vector3 world)
        {
            foreach (var a in All)
            {
                if (!IsHouse(a.Id)) continue;
                var l = world - a.Origin;
                if (l.y < -0.6f || l.y > 2.6f) continue;
                if (l.x < 0f || l.z < 0f || l.x > a.Width * 4f || l.z > a.Height * 4f) continue;
                return a;
            }
            return null;
        }
    }

    /// <summary>Un paso de verdad entre dos zonas: escalera, escotilla o túnel.</summary>
    [AutoStaticsCleanup]
    public partial class LinkModule
    {
        public string LinkA, LinkB;
        /// <summary>Escotilla (escalera empinada con marco y tapa) en vez de escalera normal.</summary>
        public bool Hatch;
        /// <summary>Zona de la que toma las texturas.</summary>
        public string Look;
        /// <summary>Camino del payaso, de la zona de A a la zona de B (el primero y el último quedan dentro de cada zona).</summary>
        public Vector3[] Path;
        public readonly List<Zone> Zones = new List<Zone>();
        public readonly List<Ramp> Ramps = new List<Ramp>();
        public readonly List<Door> Doors = new List<Door>();
        public readonly List<(Vector3 a, Vector3 b)> Rails = new List<(Vector3, Vector3)>();
        public readonly List<Vector3> Lights = new List<Vector3>();
        /// <summary>Pisos sueltos sin muros (el umbral entre la sala y el jardín).</summary>
        public readonly List<Bounds> Solids = new List<Bounds>();

        /// <summary>Rectángulo del piso del paso (en el mundo). Ramp: sin piso plano, lo cubre una rampa.</summary>
        public struct Zone
        {
            public float X0, Z0, X1, Z1, Floor, WallBottom, WallTop;
            public bool Ramp;
        }

        public struct Ramp
        {
            public Vector3 A, B;
            public float Width;
        }

        /// <summary>Hueco en el muro del paso que da a una zona.</summary>
        public struct Door
        {
            public Vector3 Center;
            public float Gap;
        }

        LinkModule Z(float x0, float z0, float x1, float z1, float floor, float bottom, float top, bool ramp = false)
        {
            Zones.Add(new Zone { X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Floor = floor, WallBottom = bottom, WallTop = top, Ramp = ramp });
            return this;
        }

        LinkModule R(Vector3 a, Vector3 b, float width)
        {
            Ramps.Add(new Ramp { A = a, B = b, Width = width });
            return this;
        }

        LinkModule D(Vector3 center, float gap)
        {
            Doors.Add(new Door { Center = center, Gap = gap });
            return this;
        }

        // ---------- Los pasos de la casa ----------

        static List<LinkModule> _all;

        public static List<LinkModule> All
        {
            get
            {
                if (_all == null) _all = Build();
                return _all;
            }
        }

        /// <summary>El paso de verdad de un enlace (o null: se cruza con un fundido, como la puerta de gis).</summary>
        public static LinkModule For(AreaLink link)
        {
            if (link == null) return null;
            foreach (var m in All)
                if (m.LinkA == link.Id || m.LinkB == link.Id) return m;
            return null;
        }

        /// <summary>Camino del payaso saliendo por <paramref name="from"/>.</summary>
        public Vector3[] PathFrom(AreaLink from)
        {
            if (from.Id == LinkA) return Path;
            var r = (Vector3[])Path.Clone();
            System.Array.Reverse(r);
            return r;
        }

        static List<LinkModule> Build()
        {
            const float H = HouseArea.StoryHeight;
            var list = new List<LinkModule>();

            // 1) Escalera de la sala (planta baja, muro este, z 18) a la planta alta (muro este, z 10).
            //    Un cubo de escalera pegado a la casa: descanso abajo, un tramo recto y descanso arriba.
            var stairs = new LinkModule { LinkA = "escalera_sala", LinkB = "escalera_alta", Look = HouseArea.Ground };
            stairs.Z(28.1f, 16.8f, 30.5f, 19.2f, 0f, -0.2f, 2f * H)
                  .Z(28.1f, 11.2f, 30.5f, 16.8f, 0f, -0.2f, 2f * H, ramp: true)
                  .Z(28.1f, 8.8f, 30.5f, 11.2f, H, -0.2f, 2f * H)
                  .R(new Vector3(29.3f, 0f, 16.8f), new Vector3(29.3f, H, 11.2f), 2.4f)
                  .D(new Vector3(28.1f, 0f, 18f), 2.2f)
                  .D(new Vector3(28.1f, H, 10f), 2.2f);
            stairs.Rails.Add((new Vector3(30.45f, 0f, 16.8f), new Vector3(30.45f, H, 11.2f)));
            stairs.Lights.Add(new Vector3(29.3f, 2f * H - 0.3f, 14f));
            stairs.Lights.Add(new Vector3(29.3f, 2.6f, 18f));
            stairs.Path = new[]
            {
                new Vector3(27.2f, 0f, 18f), new Vector3(29.3f, 0f, 18f), new Vector3(29.3f, 0f, 16.8f),
                new Vector3(29.3f, H, 11.2f), new Vector3(29.3f, H, 10f), new Vector3(27.2f, H, 10f),
            };
            list.Add(stairs);

            // 2) Escotilla del cuarto de servicio (planta baja, muro este, z 2) al sótano (muro este, z 6).
            //    Arriba un pasillito angosto con el hueco de la escotilla; se baja por una escalera empinada.
            list.Add(HatchModule("escotilla_servicio", "escotilla_cimientos", HouseArea.Basement, top: 0f, mirror: false));

            // 3) Escotilla del techo (planta alta, muro oeste, z 6) a la azotea (muro oeste, z 2).
            list.Add(HatchModule("escotilla_azotea", "escotilla_techo", HouseArea.Upper, top: 2f * H, mirror: true));

            // 4) Cancel de la terraza: la sala da directo al jardín (mismo nivel, solo el umbral).
            var glass = new LinkModule { LinkA = "cancel_terraza", LinkB = "cancel_jardin", Look = HouseArea.Ground };
            glass.Solids.Add(new Bounds(new Vector3(26f, -0.1f, 20.1f), new Vector3(2.2f, 0.2f, 0.6f)));
            glass.Path = new[] { new Vector3(26f, 0f, 18.8f), new Vector3(26f, 0f, 21.4f) };
            list.Add(glass);

            // 5) Túnel del búnker (sótano, muro sur) a la caseta azul del jardín (muro sur del jardín, x 42).
            var tunnel = new LinkModule { LinkA = "bunker_escalera", LinkB = "caseta", Look = HouseArea.Basement };
            float f = -H, wb = -H - 0.2f, wt = -H + 2.7f;
            tunnel.Z(25.2f, -3.0f, 26.8f, -0.1f, f, wb, wt)
                  .Z(25.2f, -4.6f, 33.6f, -3.0f, f, wb, wt)
                  .Z(32.0f, -3.0f, 33.6f, 12.4f, f, wb, wt)
                  .Z(32.0f, 12.4f, 42.8f, 14.0f, f, wb, wt)
                  .Z(41.2f, 14.0f, 42.8f, 19.2f, f, wb, 2.7f, ramp: true)
                  .Z(41.2f, 19.2f, 42.8f, 20.1f, 0f, wb, 2.7f)
                  .R(new Vector3(42f, f, 14.0f), new Vector3(42f, 0f, 19.2f), 1.6f)
                  .D(new Vector3(26f, f, -0.1f), 1.2f)
                  .D(new Vector3(42f, 0f, 20.1f), 1.2f);
            tunnel.Lights.Add(new Vector3(26f, wt - 0.3f, -3.4f));
            tunnel.Lights.Add(new Vector3(32.8f, wt - 0.3f, 4.5f));
            tunnel.Lights.Add(new Vector3(37.5f, wt - 0.3f, 13.2f));
            tunnel.Lights.Add(new Vector3(42f, 2.3f, 18.5f));
            tunnel.Path = new[]
            {
                new Vector3(26f, f, 1.2f), new Vector3(26f, f, -3.8f), new Vector3(32.8f, f, -3.8f), new Vector3(32.8f, f, 13.2f),
                new Vector3(42f, f, 13.2f), new Vector3(42f, f, 14.0f), new Vector3(42f, 0f, 19.2f), new Vector3(42f, 0f, 21.4f),
            };
            list.Add(tunnel);
            return list;
        }

        /// <summary>
        /// Escotilla: pasillito arriba (carril de adentro), hueco con marco al lado (carril de afuera),
        /// escalera empinada hacia abajo y descanso abajo que regresa a la puerta del piso de abajo.
        /// Medidas del lado este (x 28 a 30.9); <paramref name="mirror"/> la voltea al lado oeste (x 0 a -2.9).
        /// La puerta de arriba queda en z 2 y la de abajo en z 6.
        /// </summary>
        static LinkModule HatchModule(string topLink, string bottomLink, string look, float top, bool mirror)
        {
            const float H = HouseArea.StoryHeight;
            float bottom = top - H, wb = bottom - 0.2f, wt = top + 2.8f;
            float X(float x) => mirror ? 28f - x : x;
            var m = new LinkModule { LinkA = topLink, LinkB = bottomLink, Hatch = true, Look = look };
            void Zone(float x0, float z0, float x1, float z1, float floor, bool ramp = false) =>
                m.Z(Mathf.Min(X(x0), X(x1)), z0, Mathf.Max(X(x0), X(x1)), z1, floor, wb, wt, ramp);

            Zone(28.1f, -1.6f, 29.5f, 2.8f, top);          // pasillito de arriba
            Zone(29.5f, -1.6f, 30.9f, -0.2f, top);         // junto al hueco
            Zone(29.5f, -0.2f, 30.9f, 4.8f, top, ramp: true); // la escalera empinada
            Zone(28.1f, 2.8f, 29.5f, 4.8f, bottom);        // fondo junto a la escalera
            Zone(28.1f, 4.8f, 30.9f, 7.0f, bottom);        // descanso de abajo
            m.R(new Vector3(X(30.2f), top, -0.2f), new Vector3(X(30.2f), bottom, 4.8f), 1.4f);
            m.D(new Vector3(X(28.1f), top, 2f), 1.2f);
            m.D(new Vector3(X(28.1f), bottom, 6f), 1.2f);
            // Barandal entre el pasillito y el hueco, y al borde del pasillito.
            m.Rails.Add((new Vector3(X(29.5f), top, -0.2f), new Vector3(X(29.5f), top, 2.8f)));
            m.Rails.Add((new Vector3(X(28.1f), top, 2.8f), new Vector3(X(29.5f), top, 2.8f)));
            m.Lights.Add(new Vector3(X(29.0f), top + 2.4f, 0.5f));
            m.Lights.Add(new Vector3(X(29.5f), bottom + 2.4f, 5.9f));
            m.Path = new[]
            {
                new Vector3(X(27.2f), top, 2f), new Vector3(X(28.8f), top, 2f), new Vector3(X(28.8f), top, -0.9f),
                new Vector3(X(30.2f), top, -0.9f), new Vector3(X(30.2f), top, -0.2f), new Vector3(X(30.2f), bottom, 4.8f),
                new Vector3(X(30.2f), bottom, 6f), new Vector3(X(27.2f), bottom, 6f),
            };
            return m;
        }
    }
}
