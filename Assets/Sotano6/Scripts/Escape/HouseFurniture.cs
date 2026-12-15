using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>Muebles de la casa. Los que ya existen en el juego reusan su figura o el modelo de los artistas.</summary>
    public enum HouseProp
    {
        // Ya existen como PropKind:
        Bed, Painting, Plush, Shelf, Monitors, Boxes, Toolbox, Suitcase, Mattress,
        // Nuevos de la casa:
        Sofa, TvStand, Fridge, Stove, Counter, DiningTable, Toilet, Sink, Washer, Car, Workbench, Nightstand, Bush, Bench,
        // Lo característico de la casa de Fede y su búnker (ver el documento de referencias):
        Fireplace, BearFigure, ClownDinner, GamerDesk, PingPong, ClownShelf, WorldMap, Vanity, CoveredCar, Plant,
        Hoop, EggChair, StudioLight, KidsDesk, Chalkboard, PastelHouse, StreetLamp, HotelDoor, PlushPile, Ouija, Chandelier
    }

    /// <summary>
    /// Crea un mueble pegado a la pared (pivote en el suelo junto a la pared, +Z hacia el cuarto).
    /// Para los muebles nuevos busca primero un modelo en Resources/Sotano6/House/&lt;Nombre&gt;.
    /// </summary>
    public static class HouseFurniture
    {
        public static GameObject Create(HouseProp p, Transform parent, Vector3 pos, Quaternion rot)
        {
            switch (p)
            {
                case HouseProp.Bed: return PropFactory.Create(PropKind.Bed, parent, pos, rot);
                case HouseProp.Painting: return PropFactory.Create(PropKind.Painting, parent, pos, rot);
                case HouseProp.Plush: return PropFactory.Create(PropKind.Plush, parent, pos, rot);
                case HouseProp.Shelf: return PropFactory.Create(PropKind.Shelf, parent, pos, rot);
                case HouseProp.Monitors: return PropFactory.Create(PropKind.Monitors, parent, pos, rot);
                case HouseProp.Boxes: return PropFactory.Create(PropKind.Boxes, parent, pos, rot);
                case HouseProp.Toolbox: return PropFactory.Create(PropKind.Toolbox, parent, pos, rot);
                case HouseProp.Suitcase: return PropFactory.Create(PropKind.Suitcase, parent, pos, rot);
                case HouseProp.Mattress: return PropFactory.Create(PropKind.Mattress, parent, pos, rot);
            }

            var prefab = Resources.Load<GameObject>("Sotano6/House/" + p);
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, pos, rot, parent);
                inst.name = p.ToString();
                if (inst.GetComponentInChildren<Collider>() == null) PropFactory.FitBoxCollider(inst.transform);
                return inst;
            }

            var r = new GameObject(p.ToString()).transform;
            r.SetParent(parent, false);
            r.SetPositionAndRotation(pos, rot);
            Build(p, r);
            return r.gameObject;
        }

        static Material M(string key, Color c, Color? glow = null, float smooth = 0.25f) => Placeholder.Mat("house_" + key, c, glow, smooth);

        static void B(Transform r, Vector3 p, Vector3 s, Material m, bool col = true) => Placeholder.Box("p", r, p, s, m, col);

        /// <summary>Número estable según la posición, para variar colores sin azar.</summary>
        static int Hash(Transform r) => r.position.GetHashCode() & 0x7fffffff;

        static Light Lamp(Transform r, Vector3 p, Color c, float range, float intensity)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(r, false);
            l.transform.localPosition = p;
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        static void Build(HouseProp p, Transform r)
        {
            var wood = M("wood", new Color(0.38f, 0.26f, 0.16f));
            var white = M("white", new Color(0.82f, 0.82f, 0.8f), smooth: 0.6f);
            var metal = M("metal", new Color(0.45f, 0.46f, 0.48f), smooth: 0.6f);
            var dark = M("dark", new Color(0.07f, 0.07f, 0.08f));
            switch (p)
            {
                case HouseProp.Sofa:
                    var fabric = M("sofa_white", new Color(0.78f, 0.77f, 0.74f)); // sala de Fede: sillón blanco
                    B(r, new Vector3(0f, 0.22f, 0.5f), new Vector3(2.2f, 0.44f, 0.9f), fabric);
                    B(r, new Vector3(0f, 0.65f, 0.12f), new Vector3(2.2f, 0.6f, 0.22f), fabric, false);
                    B(r, new Vector3(-1.02f, 0.5f, 0.5f), new Vector3(0.18f, 0.3f, 0.9f), fabric, false);
                    B(r, new Vector3(1.02f, 0.5f, 0.5f), new Vector3(0.18f, 0.3f, 0.9f), fabric, false);
                    break;
                case HouseProp.TvStand:
                    // Mueble bajo de madera, tele delgada en la pared y tira LED rosa/azul detrás.
                    B(r, new Vector3(0f, 0.22f, 0.25f), new Vector3(2.2f, 0.4f, 0.45f), M("console_wood", new Color(0.55f, 0.38f, 0.22f), smooth: 0.35f));
                    B(r, new Vector3(0f, 1.45f, 0.035f), new Vector3(1.75f, 1.0f, 0.03f), M("led_pink", new Color(1f, 0.3f, 0.8f), new Color(1.4f, 0.25f, 1.1f)), false);
                    B(r, new Vector3(0f, 1.45f, 0.06f), new Vector3(1.6f, 0.92f, 0.04f), dark, false);
                    B(r, new Vector3(0f, 1.45f, 0.081f), new Vector3(1.52f, 0.85f, 0.005f), M("tv_static", new Color(0.12f, 0.14f, 0.2f), new Color(0.1f, 0.14f, 0.25f)), false);
                    Lamp(r, new Vector3(0f, 1.45f, 0.4f), new Color(0.9f, 0.35f, 1f), 2.5f, 0.8f);
                    break;
                case HouseProp.Fridge:
                    B(r, new Vector3(0f, 0.95f, 0.38f), new Vector3(0.85f, 1.9f, 0.75f), white);
                    B(r, new Vector3(0.32f, 1.2f, 0.77f), new Vector3(0.04f, 0.5f, 0.04f), metal, false);
                    break;
                case HouseProp.Stove:
                    B(r, new Vector3(0f, 0.45f, 0.32f), new Vector3(0.8f, 0.9f, 0.62f), white);
                    for (int i = 0; i < 4; i++)
                        Placeholder.Shape(PrimitiveType.Cylinder, "Hornilla", r, new Vector3(-0.18f + (i % 2) * 0.36f, 0.91f, 0.2f + (i / 2) * 0.24f), new Vector3(0.18f, 0.01f, 0.18f), dark);
                    break;
                case HouseProp.Counter:
                    B(r, new Vector3(0f, 0.43f, 0.32f), new Vector3(1.6f, 0.86f, 0.62f), wood);
                    B(r, new Vector3(0f, 0.88f, 0.33f), new Vector3(1.64f, 0.04f, 0.66f), M("counter_top", new Color(0.6f, 0.58f, 0.55f), smooth: 0.7f), false);
                    break;
                case HouseProp.DiningTable:
                    B(r, new Vector3(0f, 0.76f, 0.75f), new Vector3(1.8f, 0.06f, 1.1f), wood);
                    for (int i = 0; i < 4; i++)
                        B(r, new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 0.37f, i < 2 ? 0.3f : 1.2f), new Vector3(0.07f, 0.74f, 0.07f), wood, false);
                    break;
                case HouseProp.Toilet:
                    B(r, new Vector3(0f, 0.2f, 0.45f), new Vector3(0.4f, 0.4f, 0.55f), white);
                    B(r, new Vector3(0f, 0.55f, 0.12f), new Vector3(0.45f, 0.5f, 0.2f), white, false);
                    break;
                case HouseProp.Sink:
                    B(r, new Vector3(0f, 0.8f, 0.25f), new Vector3(0.6f, 0.15f, 0.45f), white);
                    B(r, new Vector3(0f, 0.4f, 0.2f), new Vector3(0.18f, 0.7f, 0.18f), white, false);
                    B(r, new Vector3(0f, 1.55f, 0.03f), new Vector3(0.55f, 0.7f, 0.02f), M("mirror", new Color(0.3f, 0.34f, 0.36f), smooth: 0.95f), false);
                    break;
                case HouseProp.Washer:
                    B(r, new Vector3(0f, 0.43f, 0.32f), new Vector3(0.65f, 0.86f, 0.62f), white);
                    Placeholder.Shape(PrimitiveType.Cylinder, "Puerta", r, new Vector3(0f, 0.45f, 0.64f), new Vector3(0.42f, 0.01f, 0.42f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case HouseProp.Car:
                    var paint = M("car", new Color(0.12f, 0.16f, 0.3f), smooth: 0.75f);
                    B(r, new Vector3(0f, 0.5f, 0.95f), new Vector3(3.7f, 0.65f, 1.7f), paint);
                    B(r, new Vector3(-0.2f, 1.05f, 0.95f), new Vector3(2f, 0.5f, 1.5f), M("car_glass", new Color(0.05f, 0.06f, 0.08f), smooth: 0.9f), false);
                    for (int i = 0; i < 4; i++)
                        Placeholder.Shape(PrimitiveType.Cylinder, "Rueda", r, new Vector3(i % 2 == 0 ? -1.2f : 1.2f, 0.3f, i < 2 ? 0.12f : 1.78f), new Vector3(0.6f, 0.1f, 0.6f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case HouseProp.Workbench:
                    B(r, new Vector3(0f, 0.85f, 0.35f), new Vector3(1.8f, 0.08f, 0.7f), wood);
                    B(r, new Vector3(-0.8f, 0.42f, 0.35f), new Vector3(0.08f, 0.84f, 0.6f), wood, false);
                    B(r, new Vector3(0.8f, 0.42f, 0.35f), new Vector3(0.08f, 0.84f, 0.6f), wood, false);
                    B(r, new Vector3(0f, 1.5f, 0.03f), new Vector3(1.6f, 0.9f, 0.03f), M("pegboard", new Color(0.45f, 0.36f, 0.25f)), false);
                    break;
                case HouseProp.Nightstand:
                    B(r, new Vector3(0f, 0.3f, 0.22f), new Vector3(0.45f, 0.6f, 0.4f), wood);
                    Placeholder.Shape(PrimitiveType.Cylinder, "Lampara", r, new Vector3(0f, 0.72f, 0.22f), new Vector3(0.18f, 0.12f, 0.18f), M("lampshade", new Color(0.8f, 0.7f, 0.5f), new Color(0.25f, 0.18f, 0.08f)));
                    break;
                case HouseProp.Bush:
                    var leaves = M("bush", new Color(0.08f, 0.16f, 0.07f));
                    Placeholder.Shape(PrimitiveType.Sphere, "Arbusto", r, new Vector3(0f, 0.55f, 0.6f), new Vector3(1.3f, 1.1f, 1.1f), leaves, collider: true);
                    break;
                case HouseProp.Fireplace:
                    // Chimenea negra al centro de la sala, con fuego que se ve de los dos lados.
                    var black = M("fireplace", new Color(0.05f, 0.05f, 0.055f), smooth: 0.5f);
                    B(r, new Vector3(0f, 0.25f, 0.9f), new Vector3(1.8f, 0.5f, 0.9f), black);
                    B(r, new Vector3(0f, 1.95f, 0.9f), new Vector3(1.8f, 2.1f, 0.9f), black);
                    B(r, new Vector3(-0.86f, 0.78f, 0.9f), new Vector3(0.08f, 0.56f, 0.9f), black, false);
                    B(r, new Vector3(0.86f, 0.78f, 0.9f), new Vector3(0.08f, 0.56f, 0.9f), black, false);
                    B(r, new Vector3(0f, 0.6f, 0.9f), new Vector3(1.4f, 0.18f, 0.2f), M("fire", new Color(1f, 0.45f, 0.1f), new Color(3f, 1.1f, 0.2f)), false);
                    B(r, new Vector3(0f, 0.53f, 0.9f), new Vector3(1.5f, 0.05f, 0.5f), M("embers", new Color(0.3f, 0.08f, 0.02f), new Color(0.9f, 0.2f, 0.03f)), false);
                    Lamp(r, new Vector3(0f, 0.8f, 1.6f), new Color(1f, 0.55f, 0.2f), 4f, 1.4f).gameObject.AddComponent<FireFlicker>();
                    break;
                case HouseProp.BearFigure:
                    // Figura gigante de oso (genérica) de la sala.
                    var vinyl = M("bear_figure", new Color(0.85f, 0.15f, 0.25f), smooth: 0.7f);
                    B(r, new Vector3(0f, 0.75f, 0.5f), new Vector3(0.75f, 0.9f, 0.55f), vinyl);
                    Placeholder.Shape(PrimitiveType.Sphere, "Cabeza", r, new Vector3(0f, 1.5f, 0.5f), new Vector3(0.7f, 0.62f, 0.6f), vinyl);
                    Placeholder.Shape(PrimitiveType.Sphere, "Oreja", r, new Vector3(-0.27f, 1.8f, 0.5f), new Vector3(0.22f, 0.22f, 0.12f), vinyl);
                    Placeholder.Shape(PrimitiveType.Sphere, "Oreja", r, new Vector3(0.27f, 1.8f, 0.5f), new Vector3(0.22f, 0.22f, 0.12f), vinyl);
                    B(r, new Vector3(-0.2f, 0.15f, 0.55f), new Vector3(0.28f, 0.3f, 0.4f), vinyl, false);
                    B(r, new Vector3(0.2f, 0.15f, 0.55f), new Vector3(0.28f, 0.3f, 0.4f), vinyl, false);
                    B(r, new Vector3(-0.47f, 0.85f, 0.5f), new Vector3(0.2f, 0.55f, 0.24f), vinyl, false);
                    B(r, new Vector3(0.47f, 0.85f, 0.5f), new Vector3(0.2f, 0.55f, 0.24f), vinyl, false);
                    break;
                case HouseProp.ClownDinner:
                    // Cuadro grande: la cena de los payasos (original).
                    B(r, new Vector3(0f, 1.6f, 0.03f), new Vector3(2.2f, 1.1f, 0.05f), M("frame_gold", new Color(0.55f, 0.42f, 0.15f), smooth: 0.6f), false);
                    B(r, new Vector3(0f, 1.6f, 0.06f), new Vector3(2.05f, 0.95f, 0.01f), M("dinner_bg", new Color(0.25f, 0.18f, 0.12f)), false);
                    B(r, new Vector3(0f, 1.3f, 0.07f), new Vector3(1.8f, 0.12f, 0.01f), M("dinner_table", new Color(0.85f, 0.82f, 0.75f)), false);
                    for (int i = 0; i < 7; i++)
                    {
                        float x = -0.78f + i * 0.26f;
                        var face = M("dinner_face" + (i % 3), i % 3 == 0 ? new Color(0.95f, 0.92f, 0.88f) : i % 3 == 1 ? new Color(0.9f, 0.85f, 0.8f) : new Color(0.98f, 0.95f, 0.9f));
                        Placeholder.Shape(PrimitiveType.Sphere, "Payaso", r, new Vector3(x, 1.55f, 0.075f), new Vector3(0.15f, 0.17f, 0.02f), face);
                        Placeholder.Shape(PrimitiveType.Sphere, "Nariz", r, new Vector3(x, 1.53f, 0.088f), new Vector3(0.035f, 0.035f, 0.01f), M("clown_nose", new Color(0.85f, 0.05f, 0.05f)));
                    }
                    break;
                case HouseProp.GamerDesk:
                    // Escritorio blanco con dos monitores, teclado RGB y silla gamer.
                    var deskWhite = M("desk_white", new Color(0.88f, 0.88f, 0.87f), smooth: 0.4f);
                    B(r, new Vector3(0f, 0.74f, 0.4f), new Vector3(1.6f, 0.04f, 0.7f), deskWhite);
                    B(r, new Vector3(-0.75f, 0.36f, 0.4f), new Vector3(0.05f, 0.72f, 0.65f), deskWhite, false);
                    B(r, new Vector3(0.75f, 0.36f, 0.4f), new Vector3(0.05f, 0.72f, 0.65f), deskWhite, false);
                    var screen = M("gamer_screen", new Color(0.1f, 0.12f, 0.2f), new Color(0.25f, 0.35f, 0.7f));
                    for (int i = -1; i <= 1; i += 2)
                    {
                        B(r, new Vector3(i * 0.34f, 1.08f, 0.2f), new Vector3(0.62f, 0.38f, 0.03f), dark, false);
                        B(r, new Vector3(i * 0.34f, 1.08f, 0.218f), new Vector3(0.58f, 0.34f, 0.005f), screen, false);
                    }
                    B(r, new Vector3(0f, 0.765f, 0.5f), new Vector3(0.5f, 0.02f, 0.16f), M("rgb", new Color(0.4f, 0.1f, 0.8f), new Color(0.6f, 0.2f, 1.4f)), false);
                    B(r, new Vector3(0.62f, 0.95f, 0.35f), new Vector3(0.22f, 0.4f, 0.45f), M("pc_case", new Color(0.1f, 0.1f, 0.12f), new Color(0.15f, 0.05f, 0.3f)), false);
                    var chair = M("gamer_chair", new Color(0.08f, 0.08f, 0.09f));
                    B(r, new Vector3(0f, 0.48f, 1.05f), new Vector3(0.55f, 0.1f, 0.55f), chair);
                    B(r, new Vector3(0f, 0.95f, 1.3f), new Vector3(0.55f, 0.85f, 0.1f), chair, false);
                    B(r, new Vector3(0f, 0.95f, 1.36f), new Vector3(0.12f, 0.8f, 0.01f), M("chair_stripe", new Color(0.7f, 0.1f, 0.6f)), false);
                    break;
                case HouseProp.PingPong:
                    var table = M("pingpong", new Color(0.08f, 0.22f, 0.45f), smooth: 0.4f);
                    B(r, new Vector3(0f, 0.76f, 1.3f), new Vector3(1.52f, 0.04f, 2.74f), table);
                    B(r, new Vector3(0f, 0.78f, 1.3f), new Vector3(0.02f, 0.002f, 2.74f), M("white_line", Color.white), false);
                    B(r, new Vector3(0f, 0.85f, 1.3f), new Vector3(1.6f, 0.15f, 0.01f), M("net", new Color(0.85f, 0.85f, 0.85f)), false);
                    for (int i = 0; i < 4; i++)
                        B(r, new Vector3(i % 2 == 0 ? -0.6f : 0.6f, 0.37f, i < 2 ? 0.2f : 2.4f), new Vector3(0.05f, 0.74f, 0.05f), dark, false);
                    break;
                case HouseProp.ClownShelf:
                    // Repisa alta con cabezas de payaso.
                    B(r, new Vector3(0f, 2.15f, 0.18f), new Vector3(2.4f, 0.05f, 0.35f), white, false);
                    var skin = M("clown_head", new Color(0.92f, 0.9f, 0.86f));
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -0.96f + i * 0.48f;
                        Placeholder.Shape(PrimitiveType.Sphere, "Cabeza", r, new Vector3(x, 2.35f, 0.18f), new Vector3(0.26f, 0.32f, 0.26f), skin);
                        Placeholder.Shape(PrimitiveType.Sphere, "Nariz", r, new Vector3(x, 2.33f, 0.31f), new Vector3(0.06f, 0.06f, 0.06f), M("clown_nose", new Color(0.85f, 0.05f, 0.05f)));
                        Placeholder.Shape(PrimitiveType.Sphere, "Pelo", r, new Vector3(x, 2.47f, 0.16f), new Vector3(0.34f, 0.14f, 0.24f), M("clown_hair" + (i % 3), i % 3 == 0 ? new Color(0.9f, 0.3f, 0.05f) : i % 3 == 1 ? new Color(0.2f, 0.5f, 0.9f) : new Color(0.1f, 0.6f, 0.2f)));
                    }
                    break;
                case HouseProp.WorldMap:
                    // Mapa del mundo de madera en la pared de la recámara (manchas de continentes).
                    var mapWood = M("map_wood", new Color(0.6f, 0.42f, 0.25f), smooth: 0.3f);
                    var conts = new[] { (-0.9f, 0.3f, 0.6f, 0.45f), (-0.6f, -0.3f, 0.3f, 0.55f), (0.05f, 0.25f, 0.4f, 0.35f), (0.1f, -0.25f, 0.4f, 0.55f), (0.65f, 0.25f, 0.9f, 0.45f), (0.95f, -0.4f, 0.35f, 0.22f) };
                    foreach (var (cx, cy, sx, sy) in conts)
                        B(r, new Vector3(cx, 1.65f + cy, 0.02f), new Vector3(sx, sy, 0.03f), mapWood, false);
                    break;
                case HouseProp.Vanity:
                    // Mueble flotante de madera con dos lavabos sobrepuestos y espejo largo.
                    B(r, new Vector3(0f, 0.7f, 0.25f), new Vector3(1.6f, 0.3f, 0.5f), M("vanity_wood", new Color(0.55f, 0.38f, 0.22f), smooth: 0.35f));
                    for (int i = -1; i <= 1; i += 2)
                        Placeholder.Shape(PrimitiveType.Cylinder, "Lavabo", r, new Vector3(i * 0.4f, 0.92f, 0.27f), new Vector3(0.4f, 0.07f, 0.34f), white);
                    B(r, new Vector3(0f, 1.6f, 0.02f), new Vector3(1.5f, 0.9f, 0.02f), M("mirror", new Color(0.3f, 0.34f, 0.36f), smooth: 0.95f), false);
                    break;
                case HouseProp.CoveredCar:
                    // Coche tapado con funda gris (sin marca).
                    var cover = M("car_cover", new Color(0.45f, 0.46f, 0.48f), smooth: 0.15f);
                    B(r, new Vector3(0f, 0.5f, 1.0f), new Vector3(3.9f, 0.75f, 1.8f), cover);
                    Placeholder.Shape(PrimitiveType.Sphere, "Cabina", r, new Vector3(-0.2f, 0.95f, 1.0f), new Vector3(2.4f, 0.7f, 1.6f), cover);
                    for (int i = 0; i < 4; i++)
                        Placeholder.Shape(PrimitiveType.Cylinder, "Rueda", r, new Vector3(i % 2 == 0 ? -1.3f : 1.3f, 0.3f, i < 2 ? 0.12f : 1.88f), new Vector3(0.6f, 0.08f, 0.6f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case HouseProp.Plant:
                    B(r, new Vector3(0f, 0.25f, 0.35f), new Vector3(0.45f, 0.5f, 0.45f), M("pot", new Color(0.15f, 0.15f, 0.16f), smooth: 0.4f));
                    Placeholder.Shape(PrimitiveType.Sphere, "Hojas", r, new Vector3(0f, 1.0f, 0.35f), new Vector3(0.75f, 1.1f, 0.75f), M("leaves", new Color(0.1f, 0.25f, 0.1f)));
                    break;
                case HouseProp.Hoop:
                    // Aro de básquet en el jardín.
                    B(r, new Vector3(0f, 1.6f, 0.25f), new Vector3(0.12f, 3.2f, 0.12f), M("hoop_pole", new Color(0.12f, 0.12f, 0.13f), smooth: 0.5f), true);
                    B(r, new Vector3(0f, 3.1f, 0.45f), new Vector3(1.4f, 0.9f, 0.04f), M("backboard", new Color(0.85f, 0.88f, 0.9f), smooth: 0.7f), false);
                    Placeholder.Shape(PrimitiveType.Cylinder, "Aro", r, new Vector3(0f, 2.85f, 0.72f), new Vector3(0.46f, 0.01f, 0.46f), M("rim", new Color(0.9f, 0.3f, 0.05f)));
                    break;
                case HouseProp.EggChair:
                    // Silla colgante de ratán con base.
                    var rattan = M("rattan", new Color(0.55f, 0.42f, 0.25f));
                    B(r, new Vector3(0f, 1.0f, 0.75f), new Vector3(0.06f, 2.0f, 0.06f), dark, false);
                    B(r, new Vector3(0f, 2.0f, 0.95f), new Vector3(0.06f, 0.06f, 0.45f), dark, false);
                    Placeholder.Shape(PrimitiveType.Sphere, "Huevo", r, new Vector3(0f, 1.0f, 1.15f), new Vector3(0.85f, 1.15f, 0.8f), rattan, collider: true);
                    Placeholder.Shape(PrimitiveType.Sphere, "Cojin", r, new Vector3(0f, 0.85f, 1.32f), new Vector3(0.6f, 0.3f, 0.45f), M("cushion", new Color(0.85f, 0.83f, 0.78f)));
                    break;
                case HouseProp.StudioLight:
                    // Luz de estudio (softbox) en tripié.
                    B(r, new Vector3(0f, 0.85f, 0.5f), new Vector3(0.04f, 1.7f, 0.04f), dark, false);
                    B(r, new Vector3(0f, 1.8f, 0.5f), new Vector3(0.65f, 0.65f, 0.25f), dark);
                    B(r, new Vector3(0f, 1.8f, 0.64f), new Vector3(0.58f, 0.58f, 0.01f), M("softbox", new Color(1f, 1f, 0.95f), new Color(1.2f, 1.2f, 1.1f)), false);
                    Lamp(r, new Vector3(0f, 1.8f, 1.0f), new Color(1f, 0.97f, 0.9f), 4f, 0.7f);
                    break;
                case HouseProp.KidsDesk:
                    // Pupitre pequeño de colores (salón de clases del búnker).
                    var colors = new[] { new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.9f), new Color(0.95f, 0.8f, 0.15f), new Color(0.2f, 0.7f, 0.3f) };
                    var kc = M("kids_desk" + (Hash(r) % 4), colors[Hash(r) % 4], smooth: 0.4f);
                    B(r, new Vector3(0f, 0.55f, 0.9f), new Vector3(0.65f, 0.04f, 0.45f), kc);
                    B(r, new Vector3(0f, 0.27f, 0.9f), new Vector3(0.05f, 0.54f, 0.05f), metal, false);
                    B(r, new Vector3(0f, 0.32f, 1.3f), new Vector3(0.35f, 0.04f, 0.35f), kc, false);
                    B(r, new Vector3(0f, 0.16f, 1.3f), new Vector3(0.04f, 0.32f, 0.04f), metal, false);
                    break;
                case HouseProp.Chalkboard:
                    B(r, new Vector3(0f, 1.5f, 0.02f), new Vector3(2.4f, 1.1f, 0.03f), M("chalkboard", new Color(0.08f, 0.17f, 0.12f)), false);
                    B(r, new Vector3(0f, 2.08f, 0.03f), new Vector3(2.5f, 0.06f, 0.05f), wood, false);
                    B(r, new Vector3(0f, 0.92f, 0.05f), new Vector3(2.5f, 0.04f, 0.08f), wood, false);
                    for (int i = 0; i < 3; i++)
                        B(r, new Vector3(-0.6f + i * 0.5f, 1.55f + (i % 2) * 0.15f, 0.036f), new Vector3(0.35f, 0.025f, 0.002f), M("chalk", new Color(0.85f, 0.85f, 0.8f)), false);
                    break;
                case HouseProp.PastelHouse:
                    // Fachada de casita pastel del pueblito del búnker.
                    var pastels = new[] { new Color(0.45f, 0.8f, 0.75f), new Color(0.98f, 0.85f, 0.4f), new Color(0.95f, 0.6f, 0.7f) };
                    int pi = Hash(r) % 3;
                    var wallP = M("pastel" + pi, pastels[pi]);
                    B(r, new Vector3(0f, 1.1f, 0.6f), new Vector3(2.2f, 2.2f, 1.2f), wallP);
                    var roof = Placeholder.Box("Techo", r, new Vector3(0f, 2.45f, 0.6f), new Vector3(1.75f, 1.75f, 1.3f), M("pastel_roof", new Color(0.55f, 0.2f, 0.18f)), false);
                    roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    roof.transform.localScale = new Vector3(1.6f, 1.6f, 1.3f);
                    B(r, new Vector3(0f, 0.75f, 1.21f), new Vector3(0.6f, 1.5f, 0.03f), M("pastel_door", new Color(0.95f, 0.95f, 0.93f)), false);
                    B(r, new Vector3(0.65f, 1.4f, 1.21f), new Vector3(0.45f, 0.45f, 0.03f), M("pastel_window", new Color(0.1f, 0.12f, 0.15f), new Color(0.35f, 0.25f, 0.1f)), false);
                    break;
                case HouseProp.StreetLamp:
                    B(r, new Vector3(0f, 1.3f, 0.4f), new Vector3(0.08f, 2.6f, 0.08f), dark, true);
                    Placeholder.Shape(PrimitiveType.Sphere, "Farol", r, new Vector3(0f, 2.65f, 0.4f), new Vector3(0.3f, 0.3f, 0.3f), M("streetlamp", new Color(1f, 0.85f, 0.5f), new Color(1.6f, 1.2f, 0.5f)));
                    Lamp(r, new Vector3(0f, 2.4f, 0.6f), new Color(1f, 0.8f, 0.45f), 5f, 1f);
                    break;
                case HouseProp.HotelDoor:
                    // Puerta guinda del pasillo del hotel, con número.
                    B(r, new Vector3(0f, 1.08f, 0.03f), new Vector3(1.0f, 2.16f, 0.05f), M("hotel_door", new Color(0.35f, 0.06f, 0.08f), smooth: 0.4f), false);
                    B(r, new Vector3(0f, 1.08f, 0.02f), new Vector3(1.16f, 2.26f, 0.03f), M("hotel_trim", new Color(0.92f, 0.9f, 0.85f)), false);
                    B(r, new Vector3(0f, 1.75f, 0.06f), new Vector3(0.22f, 0.1f, 0.01f), M("brass", new Color(0.75f, 0.6f, 0.25f), smooth: 0.8f), false);
                    Placeholder.Shape(PrimitiveType.Sphere, "Perilla", r, new Vector3(0.38f, 1.0f, 0.08f), new Vector3(0.06f, 0.06f, 0.06f), M("brass", new Color(0.75f, 0.6f, 0.25f), smooth: 0.8f));
                    break;
                case HouseProp.PlushPile:
                    // Montón de peluches y ropa (backrooms amarillos).
                    var plushColors = new[] { new Color(0.85f, 0.3f, 0.35f), new Color(0.35f, 0.55f, 0.85f), new Color(0.9f, 0.85f, 0.3f), new Color(0.5f, 0.8f, 0.45f), new Color(0.75f, 0.55f, 0.85f) };
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 2.4f;
                        var pos = new Vector3(Mathf.Cos(a) * (0.2f + i * 0.06f), 0.15f + (i < 4 ? 0.25f : 0f), 0.7f + Mathf.Sin(a) * (0.2f + i * 0.05f));
                        Placeholder.Shape(PrimitiveType.Sphere, "Peluche", r, pos, Vector3.one * (0.3f + (i % 3) * 0.1f), M("plushpile" + (i % 5), plushColors[i % 5]), collider: i == 0);
                    }
                    break;
                case HouseProp.Ouija:
                    // Tabla ouija en el suelo con velas negras.
                    B(r, new Vector3(0f, 0.015f, 1.0f), new Vector3(0.6f, 0.03f, 0.42f), M("ouija", new Color(0.55f, 0.42f, 0.25f)), false);
                    B(r, new Vector3(0.05f, 0.035f, 1.02f), new Vector3(0.12f, 0.01f, 0.1f), M("planchette", new Color(0.9f, 0.88f, 0.8f)), false);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * 2f / 5f;
                        var cp = new Vector3(Mathf.Cos(a) * 0.55f, 0f, 1.0f + Mathf.Sin(a) * 0.45f);
                        Placeholder.Shape(PrimitiveType.Cylinder, "Vela", r, cp + Vector3.up * 0.1f, new Vector3(0.05f, 0.1f, 0.05f), M("black_candle", new Color(0.04f, 0.04f, 0.04f)));
                        Placeholder.Shape(PrimitiveType.Sphere, "Llama", r, cp + Vector3.up * 0.23f, new Vector3(0.025f, 0.05f, 0.025f), M("flame", new Color(1f, 0.7f, 0.3f), new Color(3f, 1.6f, 0.4f)));
                    }
                    Lamp(r, new Vector3(0f, 0.5f, 1.0f), new Color(1f, 0.6f, 0.25f), 3f, 0.9f).gameObject.AddComponent<FireFlicker>();
                    break;
                case HouseProp.Chandelier:
                    // Candil dorado colgado al centro de la celda.
                    var gold = M("gold", new Color(0.75f, 0.58f, 0.2f), smooth: 0.8f);
                    B(r, new Vector3(0f, 2.75f, 1.8f), new Vector3(0.02f, 0.5f, 0.02f), gold, false);
                    Placeholder.Shape(PrimitiveType.Cylinder, "Aro", r, new Vector3(0f, 2.45f, 1.8f), new Vector3(0.8f, 0.02f, 0.8f), gold);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        Placeholder.Shape(PrimitiveType.Sphere, "Foco", r, new Vector3(Mathf.Cos(a) * 0.4f, 2.52f, 1.8f + Mathf.Sin(a) * 0.4f), Vector3.one * 0.08f, M("bulb", new Color(1f, 0.85f, 0.5f), new Color(2f, 1.5f, 0.6f)));
                    }
                    Lamp(r, new Vector3(0f, 2.3f, 1.8f), new Color(1f, 0.78f, 0.4f), 5f, 1.1f);
                    break;
                case HouseProp.Bench:
                    B(r, new Vector3(0f, 0.45f, 0.35f), new Vector3(1.6f, 0.06f, 0.45f), wood);
                    B(r, new Vector3(-0.7f, 0.22f, 0.35f), new Vector3(0.08f, 0.44f, 0.4f), metal, false);
                    B(r, new Vector3(0.7f, 0.22f, 0.35f), new Vector3(0.08f, 0.44f, 0.4f), metal, false);
                    break;
            }
        }
    }
}
