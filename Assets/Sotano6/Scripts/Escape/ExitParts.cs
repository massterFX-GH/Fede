using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Lo que pones en una salida se ve ahí puesto (pedido del usuario): el volante en la puerta blindada, las pilas
    /// en su compartimiento, la antena en la radio, la cadena cortada, etc. Todo va en el espacio de la salida
    /// (pegada a la pared, +Z hacia el cuarto), con los mismos lugares que arma HouseBuilder.BuildExits.
    /// </summary>
    public static class ExitParts
    {
        /// <summary>Pone todo lo que ya se colocó en esta salida (al armar la casa).</summary>
        public static void ShowAll(Transform exitRoot, ExitState e)
        {
            if (exitRoot == null || e == null) return;
            foreach (var id in e.Placed) Show(exitRoot, e.Id, id);
        }

        public static void Show(Transform exitRoot, string exitId, string itemId)
        {
            if (exitRoot == null || exitRoot.Find("Puesto: " + itemId) != null) return;
            var t = new GameObject("Puesto: " + itemId).transform;
            t.SetParent(exitRoot, false);
            var dark = Placeholder.Mat("part_dark", new Color(0.07f, 0.07f, 0.08f), smoothness: 0.4f);
            var steel = Placeholder.Mat("part_steel", new Color(0.55f, 0.56f, 0.58f), smoothness: 0.75f);
            switch (itemId)
            {
                // ---- Portón de la cochera ----
                case "cochera_control":
                    Placeholder.Box("Control", t, new Vector3(1.95f, 1.3f, 0.12f), new Vector3(0.07f, 0.14f, 0.03f), dark, collider: false);
                    Placeholder.Box("Botón", t, new Vector3(1.95f, 1.33f, 0.14f), new Vector3(0.03f, 0.03f, 0.01f), Placeholder.Mat("part_btn", new Color(0.8f, 0.1f, 0.1f)), collider: false);
                    Glow(t, new Vector3(1.95f, 1.39f, 0.14f), new Color(0.2f, 1f, 0.3f));
                    break;
                case "cochera_pilas":
                    Placeholder.Box("Compartimiento", t, new Vector3(1.2f, 2.5f, 0.5f), new Vector3(0.32f, 0.1f, 0.22f), Placeholder.Mat("part_box", new Color(0.3f, 0.3f, 0.32f)), collider: false);
                    for (int i = 0; i < 2; i++)
                    {
                        var p = Placeholder.Shape(PrimitiveType.Cylinder, "Pila", t, new Vector3(1.14f + i * 0.12f, 2.565f, 0.5f), new Vector3(0.05f, 0.07f, 0.05f),
                            Placeholder.Mat("part_battery", new Color(0.95f, 0.7f, 0.1f), smoothness: 0.6f));
                        p.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    }
                    Glow(t, new Vector3(1.38f, 2.52f, 0.62f), new Color(0.2f, 1f, 0.3f));
                    break;
                case "cochera_pinzas":
                    // La cadena queda cortada colgando y las pinzas en el piso.
                    var chain = exitRoot.Find("Cadena");
                    if (chain != null) chain.gameObject.SetActive(false);
                    var chainMat = Placeholder.Mat("exit_chain", new Color(0.55f, 0.5f, 0.4f), smoothness: 0.7f);
                    var a = Placeholder.Box("Cadena cortada", t, new Vector3(-0.35f, 0.72f, 0.16f), new Vector3(0.05f, 0.4f, 0.05f), chainMat, collider: false);
                    a.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                    var b = Placeholder.Box("Cadena cortada", t, new Vector3(0.35f, 0.72f, 0.16f), new Vector3(0.05f, 0.4f, 0.05f), chainMat, collider: false);
                    b.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                    var red = Placeholder.Mat("part_grip", new Color(0.75f, 0.08f, 0.06f));
                    var h1 = Placeholder.Box("Pinzas", t, new Vector3(0.6f, 0.02f, 0.55f), new Vector3(0.04f, 0.025f, 0.32f), red, collider: false);
                    h1.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
                    var h2 = Placeholder.Box("Pinzas", t, new Vector3(0.66f, 0.02f, 0.55f), new Vector3(0.04f, 0.025f, 0.32f), red, collider: false);
                    h2.transform.localRotation = Quaternion.Euler(0f, -12f, 0f);
                    Placeholder.Box("Pinzas", t, new Vector3(0.63f, 0.025f, 0.36f), new Vector3(0.06f, 0.03f, 0.12f), steel, collider: false);
                    break;
                case "cochera_fusible":
                    Placeholder.Box("Caja del motor", t, new Vector3(-1.95f, 1.4f, 0.08f), new Vector3(0.32f, 0.42f, 0.12f), Placeholder.Mat("part_box", new Color(0.3f, 0.3f, 0.32f)), collider: false);
                    var f = Placeholder.Shape(PrimitiveType.Cylinder, "Fusible", t, new Vector3(-1.95f, 1.4f, 0.16f), new Vector3(0.05f, 0.08f, 0.05f),
                        Placeholder.Mat("part_fuse", new Color(1f, 0.55f, 0.1f), new Color(1.4f, 0.6f, 0.1f)));
                    f.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Glow(t, new Vector3(-1.95f, 1.55f, 0.2f), new Color(0.2f, 1f, 0.3f));
                    break;

                // ---- Puerta blindada del búnker ----
                case "bunker_volante":
                    var wheelMat = Placeholder.Mat("part_wheel", new Color(0.7f, 0.08f, 0.06f), smoothness: 0.5f);
                    var wheel = new GameObject("Volante").transform;
                    wheel.SetParent(t, false);
                    wheel.localPosition = new Vector3(0f, 1.15f, 0.32f);
                    wheel.gameObject.AddComponent<SlowSpin>();
                    const int segs = 14;
                    for (int i = 0; i < segs; i++)
                    {
                        float ang = i * 360f / segs;
                        var seg = Placeholder.Shape(PrimitiveType.Cylinder, "Aro", wheel, Quaternion.Euler(0f, 0f, ang) * new Vector3(0.36f, 0f, 0f), new Vector3(0.045f, 0.085f, 0.045f), wheelMat);
                        seg.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        var sp = Placeholder.Box("Rayo", wheel, Vector3.zero, new Vector3(0.72f, 0.035f, 0.035f), wheelMat, collider: false);
                        sp.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
                    }
                    break;
                case "bunker_aceite":
                    var can = Placeholder.Box("Lata de aceite", t, new Vector3(0.45f, 0.14f, 0.45f), new Vector3(0.16f, 0.26f, 0.1f), Placeholder.Mat("part_oil", new Color(0.85f, 0.7f, 0.1f), smoothness: 0.6f), collider: false);
                    can.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                    Placeholder.Shape(PrimitiveType.Cylinder, "Aceite derramado", t, new Vector3(0.1f, 0.006f, 0.38f), new Vector3(0.5f, 0.002f, 0.35f),
                        Placeholder.Mat("part_oil_puddle", new Color(0.05f, 0.04f, 0.02f), smoothness: 0.95f));
                    Placeholder.Shape(PrimitiveType.Cylinder, "Eje aceitado", t, new Vector3(0f, 1.15f, 0.27f), new Vector3(0.13f, 0.02f, 0.13f),
                        Placeholder.Mat("part_oil_shine", new Color(0.08f, 0.07f, 0.04f), smoothness: 0.95f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case "bunker_tarjeta":
                    Placeholder.Box("Tarjeta", t, new Vector3(0.55f, 1.33f, 0.23f), new Vector3(0.085f, 0.06f, 0.005f), Placeholder.Mat("part_card", new Color(0.92f, 0.92f, 0.95f)), collider: false);
                    Glow(t, new Vector3(0.55f, 1.42f, 0.24f), new Color(0.2f, 1f, 0.3f));
                    break;
                case "bunker_palanca":
                    Placeholder.Box("Base de la manivela", t, new Vector3(-0.6f, 1.0f, 0.24f), new Vector3(0.16f, 0.22f, 0.1f), dark, collider: false);
                    var bar = Placeholder.Box("Manivela", t, new Vector3(-0.6f, 1.14f, 0.32f), new Vector3(0.04f, 0.34f, 0.04f), steel, collider: false);
                    bar.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                    Placeholder.Shape(PrimitiveType.Sphere, "Perilla", t, new Vector3(-0.6f, 1.28f, 0.42f), Vector3.one * 0.07f, Placeholder.Mat("part_knob", new Color(0.8f, 0.1f, 0.08f)));
                    break;

                // ---- Radio de la azotea ----
                case "azotea_radio":
                    Placeholder.Box("Radio", t, new Vector3(-0.25f, 1.33f, 0.5f), new Vector3(0.46f, 0.26f, 0.26f), Placeholder.Mat("part_radio", new Color(0.16f, 0.22f, 0.14f), smoothness: 0.35f), collider: false);
                    Placeholder.Box("Pantallita", t, new Vector3(-0.32f, 1.36f, 0.635f), new Vector3(0.16f, 0.07f, 0.01f), Placeholder.Mat("part_radio_lcd", new Color(0.3f, 0.6f, 0.2f), new Color(0.4f, 1f, 0.3f)), collider: false);
                    var dial = Placeholder.Shape(PrimitiveType.Cylinder, "Perilla", t, new Vector3(-0.1f, 1.33f, 0.64f), new Vector3(0.06f, 0.01f, 0.06f), dark);
                    dial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case "azotea_antena":
                    Placeholder.Shape(PrimitiveType.Cylinder, "Antena", t, new Vector3(-0.42f, 2.0f, 0.45f), new Vector3(0.018f, 0.55f, 0.018f), steel);
                    Placeholder.Shape(PrimitiveType.Sphere, "Punta", t, new Vector3(-0.42f, 2.56f, 0.45f), Vector3.one * 0.035f, Placeholder.Mat("part_tip", new Color(0.9f, 0.1f, 0.1f), new Color(1.2f, 0.1f, 0.1f)));
                    break;
                case "azotea_bengala":
                    Placeholder.Shape(PrimitiveType.Cylinder, "Bengala", t, new Vector3(0.4f, 1.4f, 0.5f), new Vector3(0.05f, 0.1f, 0.05f), Placeholder.Mat("part_flare", new Color(0.9f, 0.15f, 0.05f), new Color(1.5f, 0.2f, 0.05f)));
                    var fl = new GameObject("Luz de la bengala").AddComponent<Light>();
                    fl.transform.SetParent(t, false);
                    fl.transform.localPosition = new Vector3(0.4f, 1.6f, 0.55f);
                    fl.type = LightType.Point;
                    fl.range = 3.5f;
                    fl.intensity = 1.2f;
                    fl.color = new Color(1f, 0.25f, 0.1f);
                    fl.shadows = LightShadows.None;
                    break;
                case "azotea_encendedor":
                    Placeholder.Box("Encendedor", t, new Vector3(0.12f, 0.935f, 0.72f), new Vector3(0.025f, 0.07f, 0.012f), Placeholder.Mat("part_lighter", new Color(0.1f, 0.35f, 0.85f), smoothness: 0.7f), collider: false);
                    break;
            }
        }

        /// <summary>Foquito verde: esta pieza ya quedó puesta.</summary>
        static void Glow(Transform parent, Vector3 pos, Color c)
        {
            Placeholder.Shape(PrimitiveType.Sphere, "Foquito", parent, pos, Vector3.one * 0.025f, Placeholder.Mat("part_led_" + ColorUtility.ToHtmlStringRGB(c), c, c * 2f));
        }
    }

    /// <summary>El volante gira despacio un momento al ponerlo.</summary>
    public class SlowSpin : MonoBehaviour
    {
        float _t;

        void Update()
        {
            if (_t > 2.5f) { enabled = false; return; }
            _t += Time.deltaTime;
            transform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.SmoothStep(0f, 180f, _t / 2.5f));
        }
    }
}
