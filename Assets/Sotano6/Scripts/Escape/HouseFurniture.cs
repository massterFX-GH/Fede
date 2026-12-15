using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Generation;
using Unity.Scripting.LifecycleManagement;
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
        // Modelos de la casa real de Fede (Sotano6_art/s6_house_props.py):
        FloatingStairs, Fireplace, KitchenWall, KitchenIsland, SofaL, Plushies, CoffeeTable, FloorLamp, TvWall,
        PinkFridge, FedeBed, Dresser, GamerDesk, SlattedGate, VolcanicRocks, GlassRailing, BlueShed, Tent, MiniSplit,
        Ritual, PoufFuton, CctvDome, ClosetWall
    }

    /// <summary>
    /// Crea un mueble pegado a la pared (pivote en el suelo junto a la pared, +Z hacia el cuarto).
    /// Para los muebles nuevos busca primero un modelo en Resources/Sotano6/House/&lt;Nombre&gt;.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class HouseFurniture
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
            if (prefab != null) return FromModel(p, prefab, parent, pos, rot, centered: false);

            var r = new GameObject(p.ToString()).transform;
            r.SetParent(parent, false);
            r.SetPositionAndRotation(pos, rot);
            Build(p, r);
            return r.gameObject;
        }

        /// <summary>
        /// Mueble que va al centro del cuarto (isla, mesa, coche, rocas): el modelo queda centrado en <paramref name="pos"/>.
        /// </summary>
        public static GameObject CreateCentered(HouseProp p, Transform parent, Vector3 pos, Quaternion rot)
        {
            var prefab = Resources.Load<GameObject>("Sotano6/House/" + p);
            if (prefab != null) return FromModel(p, prefab, parent, pos, rot, centered: true);
            return Create(p, parent, pos, rot);
        }

        static bool NoCollider(HouseProp p) => p == HouseProp.Plushies || p == HouseProp.CctvDome || p == HouseProp.MiniSplit
            || p == HouseProp.Ritual || p == HouseProp.FloatingStairs || p == HouseProp.FloorLamp;

        /// <summary>
        /// Pone un modelo de Blender: lo envuelve en un objeto raíz y lo recorre para que quede pegado a la pared
        /// (o centrado), sin importar dónde quedó su pivote. Arregla los materiales que el FBX no trae (LED, vidrio).
        /// </summary>
        static GameObject FromModel(HouseProp p, GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, bool centered)
        {
            var root = new GameObject(p.ToString()).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(pos, rot);
            var inst = Object.Instantiate(prefab, root, false);
            inst.name = "Modelo";
            inst.transform.localRotation = ModelFix;
            var b = LocalBounds(root, inst.transform);
            var shift = centered ? new Vector3(-b.center.x, -b.min.y, -b.center.z) : new Vector3(0f, -b.min.y, 0.02f - b.min.z);
            inst.transform.localPosition += shift;
            FixMaterials(inst);
            if (!NoCollider(p)) PropFactory.FitBoxCollider(root);
            return root.gameObject;
        }

        /// <summary>Corrección de giro del FBX de Blender (se comprobó en Unity con la cama: el cuarto queda en +Z).</summary>
        public static Quaternion ModelFix = Quaternion.identity;

        static Bounds LocalBounds(Transform root, Transform model)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = root.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(local, Vector3.zero); any = true; }
                    else b.Encapsulate(local);
                }
            }
            return b;
        }

        static readonly Dictionary<Material, Material> Fixed = new Dictionary<Material, Material>();

        static void FixMaterials(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (!Fixed.TryGetValue(m, out var f))
                    {
                        f = Fix(m);
                        Fixed[m] = f;
                    }
                    if (f != m) { mats[i] = f; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static Material Fix(Material m)
        {
            string n = m.name.ToLowerInvariant();
            var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            if (n.Contains("glass")) return SurfaceMaterials.Glass(n, new Color(0.6f, 0.75f, 0.78f, 0.22f));
            float glow = n.Contains("flame") ? 3f : n.Contains("fire") ? 2.5f : n.Contains("led") ? 2.2f : n.Contains("screen") ? 0.8f : 0f;
            if (glow <= 0f) return m;
            var e = new Material(m) { name = m.name + "_glow" };
            e.EnableKeyword("_EMISSION");
            e.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (e.HasProperty("_EmissionColor")) e.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * glow);
            return e;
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
