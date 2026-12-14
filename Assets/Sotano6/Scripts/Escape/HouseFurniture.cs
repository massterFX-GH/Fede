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
        Sofa, TvStand, Fridge, Stove, Counter, DiningTable, Toilet, Sink, Washer, Car, Workbench, Nightstand, Bush, Bench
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

        static void Build(HouseProp p, Transform r)
        {
            var wood = M("wood", new Color(0.38f, 0.26f, 0.16f));
            var white = M("white", new Color(0.82f, 0.82f, 0.8f), smooth: 0.6f);
            var metal = M("metal", new Color(0.45f, 0.46f, 0.48f), smooth: 0.6f);
            var dark = M("dark", new Color(0.07f, 0.07f, 0.08f));
            switch (p)
            {
                case HouseProp.Sofa:
                    var fabric = M("sofa", new Color(0.33f, 0.12f, 0.12f));
                    B(r, new Vector3(0f, 0.22f, 0.5f), new Vector3(2.2f, 0.44f, 0.9f), fabric);
                    B(r, new Vector3(0f, 0.65f, 0.12f), new Vector3(2.2f, 0.6f, 0.22f), fabric, false);
                    B(r, new Vector3(-1.02f, 0.5f, 0.5f), new Vector3(0.18f, 0.3f, 0.9f), fabric, false);
                    B(r, new Vector3(1.02f, 0.5f, 0.5f), new Vector3(0.18f, 0.3f, 0.9f), fabric, false);
                    break;
                case HouseProp.TvStand:
                    B(r, new Vector3(0f, 0.25f, 0.25f), new Vector3(1.6f, 0.5f, 0.45f), wood);
                    B(r, new Vector3(0f, 0.95f, 0.2f), new Vector3(1.3f, 0.75f, 0.06f), dark, false);
                    B(r, new Vector3(0f, 0.95f, 0.235f), new Vector3(1.2f, 0.66f, 0.01f), M("tv_static", new Color(0.15f, 0.17f, 0.2f), new Color(0.12f, 0.16f, 0.22f)), false);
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
                case HouseProp.Bench:
                    B(r, new Vector3(0f, 0.45f, 0.35f), new Vector3(1.6f, 0.06f, 0.45f), wood);
                    B(r, new Vector3(-0.7f, 0.22f, 0.35f), new Vector3(0.08f, 0.44f, 0.4f), metal, false);
                    B(r, new Vector3(0.7f, 0.22f, 0.35f), new Vector3(0.08f, 0.44f, 0.4f), metal, false);
                    break;
            }
        }
    }
}
