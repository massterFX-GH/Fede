using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>Salidas de la casa en la escena: portón de la cochera, puerta del búnker y radio de la azotea.</summary>
    public static partial class HouseBuilder
    {
        /// <summary>Arma las salidas de esta zona y aparta sus paredes para que no les pongan muebles.</summary>
        static void BuildExits(HouseArea area, EscapeRun run, Transform root, HashSet<(Vector2Int, Dir)> taken)
        {
            foreach (var e in run.Exits)
            {
                if (e.Area != area.Id) continue;
                if (e.Front)
                {
                    // La puerta principal ya existe; si esta noche está cerrada, se tapia con tablas.
                    if (!e.Open) BuildBoards(e.Cell, e.Side, root, 1.6f);
                    continue;
                }
                taken.Add((e.Cell, e.Side));
                AgainstWall(e.Cell, e.Side, 0f, out var pos, out var rot);
                var go = new GameObject("Salida: " + e.Name).transform;
                go.SetParent(root, false);
                go.SetPositionAndRotation(pos, rot);

                var metal = Placeholder.Mat("exit_metal", new Color(0.32f, 0.33f, 0.35f), smoothness: 0.55f);
                var dark = Placeholder.Mat("exit_dark", new Color(0.06f, 0.06f, 0.06f));
                GameObject body;
                float width;
                switch (e.Id)
                {
                    case "cochera":
                        // Portón de lámina con cadena y candado.
                        width = 3.4f;
                        body = Placeholder.Box("Portón", go, new Vector3(0f, 1.3f, 0.06f), new Vector3(width, 2.6f, 0.1f), metal);
                        for (int i = 0; i < 6; i++)
                            Placeholder.Box("Lámina " + i, go, new Vector3(0f, 0.25f + i * 0.42f, 0.12f), new Vector3(width - 0.1f, 0.04f, 0.03f), dark, collider: false);
                        Placeholder.Box("Cadena", go, new Vector3(0f, 0.9f, 0.16f), new Vector3(0.9f, 0.06f, 0.05f), Placeholder.Mat("exit_chain", new Color(0.55f, 0.5f, 0.4f), smoothness: 0.7f), collider: false);
                        Placeholder.Box("Motor", go, new Vector3(1.2f, 2.75f, 0.5f), new Vector3(0.5f, 0.25f, 0.5f), dark, collider: false);
                        break;
                    case "bunker":
                        // Puerta blindada con volante al centro.
                        width = 1.4f;
                        body = Placeholder.Box("Puerta blindada", go, new Vector3(0f, 1.1f, 0.1f), new Vector3(width, 2.2f, 0.18f), metal);
                        Placeholder.Shape(PrimitiveType.Cylinder, "Eje del volante", go, new Vector3(0f, 1.15f, 0.25f), new Vector3(0.12f, 0.06f, 0.12f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        Placeholder.Box("Ranura de tarjeta", go, new Vector3(0.55f, 1.25f, 0.2f), new Vector3(0.12f, 0.2f, 0.03f), Placeholder.Mat("exit_card", new Color(0.1f, 0.4f, 0.1f), new Color(0.1f, 0.8f, 0.2f)), collider: false);
                        break;
                    default:
                        // Mesa con la radio de emergencia y un tubo de bengalas.
                        width = 1.4f;
                        body = Placeholder.Box("Mesa", go, new Vector3(0f, 0.45f, 0.5f), new Vector3(width, 0.9f, 0.7f), Placeholder.Mat("exit_table", new Color(0.35f, 0.25f, 0.15f)));
                        Placeholder.Box("Base de la radio", go, new Vector3(-0.25f, 1.05f, 0.5f), new Vector3(0.5f, 0.3f, 0.35f), dark, collider: false);
                        Placeholder.Box("Tubo de bengalas", go, new Vector3(0.4f, 1.1f, 0.5f), new Vector3(0.12f, 0.4f, 0.12f), Placeholder.Mat("exit_flare", new Color(0.8f, 0.1f, 0.05f)), collider: false);
                        break;
                }

                // Luz: verde si se puede usar esta noche, roja si está bloqueada.
                var l = new GameObject("Luz de la salida").AddComponent<Light>();
                l.transform.SetParent(go, false);
                l.transform.localPosition = new Vector3(0f, 2.3f, 0.8f);
                l.type = LightType.Point;
                l.range = 4f;
                l.intensity = 1.1f;
                l.color = e.Open ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.25f, 0.2f);

                var use = new GameObject("Usar").AddComponent<BoxCollider>();
                use.transform.SetParent(go, false);
                use.center = new Vector3(0f, 1.1f, 0.5f);
                use.size = new Vector3(width + 0.4f, 2.2f, 1f);
                use.isTrigger = true;
                use.gameObject.AddComponent<ExitDoor>().State = e;
                ExitParts.ShowAll(go, e);

                if (!e.Open) BuildBoards(e.Cell, e.Side, root, width);
            }
        }

        /// <summary>Tablas clavadas en cruz: esta salida no se puede usar esta noche.</summary>
        static void BuildBoards(Vector2Int cell, Dir side, Transform root, float width)
        {
            AgainstWall(cell, side, 0f, out var pos, out var rot);
            var go = new GameObject("Tablas").transform;
            go.SetParent(root, false);
            go.SetPositionAndRotation(pos, rot);
            var wood = Placeholder.Mat("boards", new Color(0.35f, 0.24f, 0.14f));
            float len = Mathf.Sqrt(width * width + 2.2f * 2.2f) * 0.9f;
            float ang = Mathf.Atan2(2.2f, width) * Mathf.Rad2Deg;
            var a = Placeholder.Box("Tabla 1", go, new Vector3(0f, 1.2f, 0.3f), new Vector3(len, 0.22f, 0.05f), wood, collider: false);
            a.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            var b = Placeholder.Box("Tabla 2", go, new Vector3(0f, 1.2f, 0.33f), new Vector3(len, 0.22f, 0.05f), wood, collider: false);
            b.transform.localRotation = Quaternion.Euler(0f, 0f, -ang);
            Placeholder.Box("Tabla 3", go, new Vector3(0f, 0.9f, 0.36f), new Vector3(width, 0.22f, 0.05f), wood, collider: false);
        }
    }
}
