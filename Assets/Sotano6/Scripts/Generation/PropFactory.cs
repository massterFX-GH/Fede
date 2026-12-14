using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>
    /// Crea los objetos de decoración. Si hay un prefab con el nombre del objeto en Resources/Sotano6/Props
    /// (por ejemplo Resources/Sotano6/Props/Gurney.prefab), se usa ese; si no, una figura provisional.
    /// Todas miran hacia +Z (hacia el centro de la celda) con la espalda contra la pared.
    /// </summary>
    public static class PropFactory
    {
        public static GameObject Create(PropKind kind, Transform parent, Vector3 pos, Quaternion rot)
        {
            var prefab = Resources.Load<GameObject>("Sotano6/Props/" + kind);
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab, pos, rot, parent);
                go.name = kind.ToString();
                if (go.GetComponentInChildren<Collider>() == null) FitBoxCollider(go.transform);
                return go;
            }

            var root = new GameObject(kind.ToString()).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(pos, rot);
            Build(kind, root);
            return root.gameObject;
        }

        /// <summary>Los modelos importados (FBX) no traen colliders: se les pone una caja que los envuelve.</summary>
        public static void FitBoxCollider(Transform root)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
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
            if (!any) return;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = b.center;
            col.size = b.size;
        }

        static Material M(string key, Color c, Color? glow = null) => Placeholder.Mat("prop_" + key, c, glow);

        static void B(Transform r, Vector3 p, Vector3 s, Material m, bool col = true) => Placeholder.Box("p", r, p, s, m, col);

        static void S(Transform r, PrimitiveType t, Vector3 p, Vector3 s, Material m, bool col = false) => Placeholder.Shape(t, "p", r, p, s, m, col);

        static void Build(PropKind kind, Transform r)
        {
            var wood = M("wood", new Color(0.32f, 0.22f, 0.14f));
            var metal = M("metal", new Color(0.4f, 0.42f, 0.44f));
            var cloth = M("cloth", new Color(0.55f, 0.5f, 0.45f));
            var dark = M("dark", new Color(0.06f, 0.06f, 0.06f));
            var white = M("white", new Color(0.85f, 0.85f, 0.82f));
            var red = M("red", new Color(0.6f, 0.05f, 0.06f));
            var flame = M("flame", new Color(1f, 0.6f, 0.2f), new Color(3f, 1.4f, 0.3f));

            switch (kind)
            {
                case PropKind.Candle:
                    for (int i = 0; i < 3; i++)
                    {
                        var p = new Vector3(-0.25f + i * 0.25f, 0f, 0.1f * (i % 2));
                        float h = 0.15f + 0.1f * i;
                        S(r, PrimitiveType.Cylinder, p + Vector3.up * h / 2f, new Vector3(0.07f, h / 2f, 0.07f), white);
                        S(r, PrimitiveType.Sphere, p + Vector3.up * (h + 0.04f), new Vector3(0.04f, 0.07f, 0.04f), flame);
                    }
                    break;
                case PropKind.SaltCircle:
                    S(r, PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 1f), new Vector3(1.6f, 0.005f, 1.6f), white);
                    S(r, PrimitiveType.Cylinder, new Vector3(0f, 0.008f, 1f), new Vector3(1.45f, 0.005f, 1.45f), M("floorish", new Color(0.2f, 0.18f, 0.16f)));
                    break;
                case PropKind.Plush:
                    var fur = M("fur", new Color(0.55f, 0.35f, 0.25f));
                    for (int i = 0; i < 3; i++)
                    {
                        var p = new Vector3(-0.3f + i * 0.3f, 0f, 0.15f);
                        S(r, PrimitiveType.Sphere, p + Vector3.up * 0.15f, Vector3.one * 0.28f, fur);
                        S(r, PrimitiveType.Sphere, p + Vector3.up * 0.35f, Vector3.one * 0.2f, fur);
                    }
                    break;
                case PropKind.Monitors:
                    B(r, new Vector3(0f, 0.4f, 0.3f), new Vector3(1.6f, 0.8f, 0.6f), wood);
                    var screen = M("screen", new Color(0.2f, 0.3f, 0.35f), new Color(0.25f, 0.6f, 0.7f));
                    for (int i = 0; i < 3; i++)
                    {
                        B(r, new Vector3(-0.5f + i * 0.5f, 1.05f, 0.25f), new Vector3(0.45f, 0.35f, 0.3f), dark, false);
                        B(r, new Vector3(-0.5f + i * 0.5f, 1.05f, 0.41f), new Vector3(0.38f, 0.28f, 0.01f), screen, false);
                    }
                    break;
                case PropKind.Shelf:
                    B(r, new Vector3(0f, 1f, 0.2f), new Vector3(1.4f, 2f, 0.4f), wood);
                    for (int i = 0; i < 4; i++) B(r, new Vector3(0.3f - i * 0.2f, 0.5f + i * 0.4f, 0.25f), Vector3.one * 0.25f, cloth, false);
                    break;
                case PropKind.Boxes:
                    var card = M("card", new Color(0.5f, 0.38f, 0.22f));
                    B(r, new Vector3(-0.3f, 0.3f, 0.35f), Vector3.one * 0.6f, card);
                    B(r, new Vector3(0.35f, 0.25f, 0.3f), Vector3.one * 0.5f, card);
                    B(r, new Vector3(-0.2f, 0.8f, 0.35f), Vector3.one * 0.4f, card);
                    break;
                case PropKind.Gravestone:
                    var stone = M("stone", new Color(0.45f, 0.45f, 0.47f));
                    for (int i = 0; i < 2; i++)
                    {
                        B(r, new Vector3(-0.5f + i, 0.45f, 0.4f), new Vector3(0.6f, 0.9f, 0.15f), stone);
                        S(r, PrimitiveType.Cylinder, new Vector3(-0.5f + i, 0.9f, 0.4f), new Vector3(0.6f, 0.075f, 0.6f), stone);
                    }
                    break;
                case PropKind.Wardrobe:
                    B(r, new Vector3(0f, 1.05f, 0.35f), new Vector3(1.2f, 2.1f, 0.7f), wood);
                    B(r, new Vector3(0f, 1.05f, 0.705f), new Vector3(0.02f, 2f, 0.01f), dark, false);
                    break;
                case PropKind.SleepingBag:
                    var bag = M("bag", new Color(0.15f, 0.3f, 0.45f));
                    B(r, new Vector3(0f, 0.08f, 0.9f), new Vector3(0.8f, 0.16f, 1.9f), bag, false);
                    break;
                case PropKind.Toolbox:
                    B(r, new Vector3(0f, 0.15f, 0.3f), new Vector3(0.6f, 0.3f, 0.3f), red);
                    S(r, PrimitiveType.Cylinder, new Vector3(0.5f, 0.02f, 0.5f), new Vector3(0.05f, 0.4f, 0.05f), metal);
                    break;
                case PropKind.Bricks:
                    var brick = M("brick", new Color(0.5f, 0.2f, 0.12f));
                    for (int i = 0; i < 6; i++) B(r, new Vector3(-0.5f + (i % 3) * 0.45f, 0.1f + (i / 3) * 0.2f, 0.3f), new Vector3(0.4f, 0.18f, 0.2f), brick);
                    break;
                case PropKind.Beam:
                    B(r, new Vector3(-1.6f, 1.5f, 0.15f), new Vector3(0.25f, 3f, 0.25f), wood, false);
                    B(r, new Vector3(1.6f, 1.5f, 0.15f), new Vector3(0.25f, 3f, 0.25f), wood, false);
                    B(r, new Vector3(0f, 2.85f, 0.15f), new Vector3(3.6f, 0.25f, 0.25f), wood, false);
                    break;
                case PropKind.Gurney:
                    B(r, new Vector3(0f, 0.8f, 0.6f), new Vector3(0.8f, 0.1f, 1.9f), white);
                    for (int i = 0; i < 4; i++)
                        S(r, PrimitiveType.Cylinder, new Vector3(i < 2 ? -0.35f : 0.35f, 0.4f, i % 2 == 0 ? -0.25f : 1.45f), new Vector3(0.05f, 0.4f, 0.05f), metal);
                    break;
                case PropKind.Curtain:
                    var green = M("curtain", new Color(0.4f, 0.55f, 0.5f));
                    B(r, new Vector3(0f, 1.2f, 1.2f), new Vector3(2.2f, 2.2f, 0.04f), green, false);
                    break;
                case PropKind.CellBars:
                    for (int i = 0; i < 9; i++)
                        S(r, PrimitiveType.Cylinder, new Vector3(-1.6f + i * 0.4f, 1.5f, 0.9f), new Vector3(0.05f, 1.5f, 0.05f), metal);
                    break;
                case PropKind.FileCabinet:
                    B(r, new Vector3(0f, 0.7f, 0.3f), new Vector3(0.5f, 1.4f, 0.6f), metal);
                    B(r, new Vector3(0.7f, 0.7f, 0.3f), new Vector3(0.5f, 1.4f, 0.6f), metal);
                    break;
                case PropKind.MedCart:
                    B(r, new Vector3(0f, 0.5f, 0.35f), new Vector3(0.7f, 0.9f, 0.5f), white);
                    break;
                case PropKind.Balloons:
                    var colors = new[] { new Color(0.9f, 0.1f, 0.1f), new Color(0.1f, 0.3f, 0.9f), new Color(0.95f, 0.85f, 0.1f) };
                    for (int i = 0; i < 5; i++)
                    {
                        var p = new Vector3(-0.4f + (i % 3) * 0.35f, 1.5f + (i / 3) * 0.4f, 0.4f + 0.1f * i);
                        S(r, PrimitiveType.Sphere, p, new Vector3(0.35f, 0.42f, 0.35f), M("bal" + (i % 3), colors[i % 3]));
                        S(r, PrimitiveType.Cylinder, new Vector3(p.x, 0.7f, p.z), new Vector3(0.005f, 0.6f, 0.005f), white);
                    }
                    break;
                case PropKind.Mattress:
                    B(r, new Vector3(0f, 0.1f, 1f), new Vector3(1f, 0.2f, 1.9f), M("mattress", new Color(0.5f, 0.45f, 0.35f)), false);
                    break;
                case PropKind.BoardedWindow:
                    for (int i = 0; i < 3; i++) B(r, new Vector3(0f, 1.3f + i * 0.3f, 0.05f), new Vector3(1.4f, 0.18f, 0.05f), wood, false);
                    break;
                case PropKind.ReceptionDesk:
                    B(r, new Vector3(0f, 0.55f, 0.8f), new Vector3(2.4f, 1.1f, 0.5f), wood);
                    B(r, new Vector3(0.8f, 1.15f, 0.8f), new Vector3(0.12f, 0.06f, 0.12f), M("bell", new Color(0.8f, 0.7f, 0.3f)), false);
                    break;
                case PropKind.Bed:
                    B(r, new Vector3(0f, 0.3f, 1f), new Vector3(1.4f, 0.4f, 2f), white);
                    B(r, new Vector3(0f, 0.6f, 0.1f), new Vector3(1.4f, 0.8f, 0.1f), wood);
                    break;
                case PropKind.Suitcase:
                    B(r, new Vector3(0f, 0.12f, 0.4f), new Vector3(0.6f, 0.24f, 0.45f), M("case", new Color(0.25f, 0.15f, 0.08f)));
                    break;
                case PropKind.CleaningCart:
                    B(r, new Vector3(0f, 0.5f, 0.4f), new Vector3(1f, 1f, 0.5f), M("cart", new Color(0.2f, 0.3f, 0.5f)));
                    break;
                case PropKind.Painting:
                    B(r, new Vector3(0f, 1.7f, 0.04f), new Vector3(1f, 0.8f, 0.05f), wood, false);
                    B(r, new Vector3(0f, 1.7f, 0.07f), new Vector3(0.85f, 0.65f, 0.01f), M("canvas", new Color(0.35f, 0.3f, 0.3f)), false);
                    S(r, PrimitiveType.Sphere, new Vector3(0.15f, 1.75f, 0.08f), new Vector3(0.18f, 0.2f, 0.02f), white);
                    S(r, PrimitiveType.Sphere, new Vector3(0.15f, 1.73f, 0.09f), Vector3.one * 0.04f, M("nose", Color.red, new Color(1f, 0f, 0f)));
                    break;
                case PropKind.Altar:
                    B(r, new Vector3(0f, 0.5f, 0.5f), new Vector3(1.6f, 1f, 0.8f), M("altar", new Color(0.15f, 0.05f, 0.05f)));
                    for (int i = 0; i < 5; i++)
                    {
                        var p = new Vector3(-0.6f + i * 0.3f, 1f, 0.5f);
                        S(r, PrimitiveType.Cylinder, p + Vector3.up * 0.12f, new Vector3(0.06f, 0.12f, 0.06f), white);
                        S(r, PrimitiveType.Sphere, p + Vector3.up * 0.28f, new Vector3(0.04f, 0.07f, 0.04f), flame);
                    }
                    break;
                case PropKind.HornSymbol:
                    var blood = M("blood", new Color(0.35f, 0f, 0f));
                    B(r, new Vector3(0f, 1.5f, 0.03f), new Vector3(0.2f, 1.2f, 0.01f), blood, false);
                    var h1 = Placeholder.Box("cuerno", r, new Vector3(-0.35f, 2.1f, 0.03f), new Vector3(0.12f, 0.6f, 0.01f), blood, false);
                    h1.transform.localRotation = Quaternion.Euler(0, 0, 30f);
                    var h2 = Placeholder.Box("cuerno", r, new Vector3(0.35f, 2.1f, 0.03f), new Vector3(0.12f, 0.6f, 0.01f), blood, false);
                    h2.transform.localRotation = Quaternion.Euler(0, 0, -30f);
                    break;
                case PropKind.CircusBanner:
                    for (int i = 0; i < 4; i++)
                        B(r, new Vector3(-1.5f + i, 2.5f, 0.05f), new Vector3(0.9f, 0.9f, 0.02f), i % 2 == 0 ? red : white, false);
                    break;
                case PropKind.Crown:
                    B(r, new Vector3(0f, 0.6f, 0.6f), new Vector3(0.6f, 1.2f, 0.6f), M("pedestal", new Color(0.2f, 0.15f, 0.25f)));
                    S(r, PrimitiveType.Cylinder, new Vector3(0f, 1.35f, 0.6f), new Vector3(0.35f, 0.12f, 0.35f), M("gold", new Color(0.9f, 0.7f, 0.2f), new Color(0.6f, 0.4f, 0.05f)));
                    break;
                case PropKind.Bleachers:
                    for (int i = 0; i < 4; i++) B(r, new Vector3(0f, 0.25f + i * 0.5f, 0.3f + i * 0.0f + (3 - i) * 0.35f), new Vector3(3.4f, 0.5f, 0.35f), M("seat", new Color(0.2f, 0.22f, 0.3f)));
                    break;
                case PropKind.Screen:
                    B(r, new Vector3(0f, 1.9f, 0.08f), new Vector3(3f, 1.7f, 0.12f), dark, false);
                    B(r, new Vector3(0f, 1.9f, 0.15f), new Vector3(2.8f, 1.5f, 0.01f), M("bigscreen", new Color(0.1f, 0.1f, 0.2f), new Color(0.15f, 0.15f, 0.6f)), false);
                    break;
                case PropKind.LightTower:
                    S(r, PrimitiveType.Cylinder, new Vector3(0f, 1.4f, 0.3f), new Vector3(0.15f, 1.4f, 0.15f), metal);
                    B(r, new Vector3(0f, 2.75f, 0.35f), new Vector3(0.8f, 0.3f, 0.3f), dark, false);
                    break;
                case PropKind.Ball:
                    S(r, PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0.6f), Vector3.one * 0.3f, M("ballred", new Color(0.8f, 0.1f, 0.1f)));
                    S(r, PrimitiveType.Sphere, new Vector3(0.4f, 0.15f, 0.8f), Vector3.one * 0.3f, M("ballblue", new Color(0.1f, 0.25f, 0.85f)));
                    break;
            }
        }
    }
}
