using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sotano6.Escape
{
    /// <summary>
    /// Cámaras de seguridad de la casa: cada noche hay 4 cámaras en cuartos distintos (de pisos distintos) y
    /// todas las pantallas de la casa (tele de la sala, monitores del cuarto de juegos, el escritorio del estudio)
    /// muestran lo que ven. Si te acercas a una pantalla y la usas, ves las 4 cámaras a la vez, con un aviso
    /// de MOVIMIENTO en la que tiene un payaso. Sirve para saber dónde anda y planear por dónde ir.
    ///
    /// Rendimiento: imágenes chicas (320 × 180) y una sola cámara se dibuja por cuadro, unas 4 veces por segundo
    /// cada una, y solo si estás cerca de una pantalla o viendo las cámaras.
    /// </summary>
    public class SecurityCams : MonoBehaviour
    {
        public class Feed
        {
            public string Area, Label;
            public char Room;
            public Camera Cam;
            public RenderTexture Texture;
            public Material ScreenMat;
            public bool Motion;
            /// <summary>Luz infrarroja: solo se prende mientras se dibuja esta cámara (en la casa no se ve).</summary>
            public Light Infrared;
        }

        public readonly List<Feed> Feeds = new List<Feed>();
        readonly List<(Renderer r, int slot, Vector3 pos, int feed)> _screens = new List<(Renderer, int, Vector3, int)>();
        int _next;
        float _timer, _cycle;
        bool _viewing;

        /// <summary>Viendo las cámaras en grande (con una pantalla).</summary>
        public bool Viewing { get => _viewing; set => _viewing = value; }

        public static SecurityCams Build(EscapeRun run, Dictionary<string, BuiltFloor> house, Transform parent)
        {
            var go = new GameObject("Cámaras de seguridad");
            go.transform.SetParent(parent, false);
            var sc = go.AddComponent<SecurityCams>();
            sc.Setup(run, house);
            return sc;
        }

        void Setup(EscapeRun run, Dictionary<string, BuiltFloor> house)
        {
            var rng = new System.Random(run.Seed ^ 0x5EC0);
            // Cuartos candidatos: de la casa, sin baños ni pasillos chicos; uno por piso hasta tener 4.
            var options = new List<(HouseArea a, HouseRoom r)>();
            foreach (var a in HouseArea.All)
            {
                if (!HouseArea.IsHouse(a.Id) || !house.ContainsKey(a.Id)) continue;
                foreach (var r in a.Rooms.Values)
                    if (r.Type != RoomType.Bath && r.Type != RoomType.WalkIn && a.CellsOf(r.Key).Count >= 2) options.Add((a, r));
            }
            for (int i = options.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (options[i], options[j]) = (options[j], options[i]);
            }
            var usedAreas = new HashSet<string>();
            var picked = new List<(HouseArea, HouseRoom)>();
            foreach (var o in options)
                if (picked.Count < 4 && usedAreas.Add(o.a.Id)) picked.Add(o);
            foreach (var o in options)
                if (picked.Count < 4 && !picked.Contains(o)) picked.Add(o);

            int n = 1;
            foreach (var (a, r) in picked) Feeds.Add(MakeFeed(a, r, n++));

            // Todas las pantallas de la casa muestran una cámara (van rotando).
            int k = 0;
            foreach (var kv in house)
            {
                if (!HouseArea.IsHouse(kv.Key) || kv.Value == null || kv.Value.Root == null) continue;
                foreach (var rend in kv.Value.Root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = rend.sharedMaterials;
                    for (int s = 0; s < mats.Length; s++)
                    {
                        if (mats[s] == null || !IsScreen(mats[s].name)) continue;
                        int feed = k++ % Mathf.Max(1, Feeds.Count);
                        _screens.Add((rend, s, rend.bounds.center, feed));
                        if (Feeds.Count > 0)
                        {
                            mats[s] = Feeds[feed].ScreenMat;
                            rend.sharedMaterials = mats;
                        }
                        // Se puede usar para ver las cámaras en grande.
                        if (rend.GetComponent<Collider>() == null)
                        {
                            var box = rend.gameObject.AddComponent<BoxCollider>();
                            box.isTrigger = true;
                        }
                        if (rend.GetComponent<SecurityScreen>() == null) rend.gameObject.AddComponent<SecurityScreen>();
                    }
                }
            }
            Debug.Log($"[Sotano6] Cámaras de seguridad: {Feeds.Count} cámaras, {_screens.Count} pantallas.");
        }

        static bool IsScreen(string name)
        {
            var n = name.ToLowerInvariant();
            return n.Contains("screen") || n.Contains("tv_static") || n.Contains("pantalla") || n.Contains("monitor");
        }

        Feed MakeFeed(HouseArea a, HouseRoom r, int number)
        {
            var cells = a.CellsOf(r.Key);
            Vector2Int min = cells[0], max = cells[0];
            foreach (var c in cells)
            {
                min = Vector2Int.Min(min, c);
                max = Vector2Int.Max(max, c);
            }
            // En una esquina del techo, mirando hacia el centro del cuarto.
            var center = Vector3.zero;
            foreach (var c in cells) center += FloorBuilder.CellCenter(c);
            center /= cells.Count;
            var corner = FloorBuilder.CellCenter(min) + new Vector3(-FloorBuilder.CellSize / 2f + 0.35f, 0f, -FloorBuilder.CellSize / 2f + 0.35f);
            if (!cells.Contains(min)) corner = FloorBuilder.CellCenter(cells[0]);
            var origin = a.Origin;
            var pos = origin + corner + Vector3.up * (FloorBuilder.WallHeight - 0.3f);
            var look = origin + center + Vector3.up * 0.7f;

            var go = new GameObject($"Cámara {number} · {r.Name}");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            // La camarita que se ve en el techo, con su foquito rojo.
            var body = Placeholder.Mat("cctv_body", new Color(0.85f, 0.85f, 0.82f), smoothness: 0.5f);
            Placeholder.Box("Cuerpo", go.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.12f, 0.1f, 0.22f), body, collider: false);
            Placeholder.Shape(PrimitiveType.Sphere, "Foco", go.transform, new Vector3(0.04f, 0.04f, 0.06f), Vector3.one * 0.025f,
                Placeholder.Mat("cctv_led", Color.red, new Color(2f, 0f, 0f)));

            var tex = new RenderTexture(320, 180, 16) { name = "Cámara " + number };
            tex.Create();
            var cam = go.AddComponent<Camera>();
            cam.targetTexture = tex;
            cam.fieldOfView = 80f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.enabled = false;
            var ir = new GameObject("Infrarrojo").AddComponent<Light>();
            ir.transform.SetParent(go.transform, false);
            ir.type = LightType.Point;
            ir.range = 9f;
            ir.intensity = 1.4f;
            ir.color = new Color(0.85f, 1f, 0.9f);
            ir.shadows = LightShadows.None;
            ir.enabled = false;

            // En la pantalla se ve verdosa, brillante, como cámara de visión nocturna.
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader != null ? shader : Shader.Find("Unlit/Texture")) { name = "S6_cctv_" + number };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            var tint = new Color(0.75f, 1f, 0.8f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;

            return new Feed { Area = a.Id, Room = r.Key, Label = $"CAM {number} · {a.Name} · {r.Name}", Cam = cam, Texture = tex, ScreenMat = mat, Infrared = ir };
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginCam;
            RenderPipelineManager.endCameraRendering += EndCam;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCam;
            RenderPipelineManager.endCameraRendering -= EndCam;
        }

        void BeginCam(ScriptableRenderContext ctx, Camera cam) => SetInfrared(cam, true);
        void EndCam(ScriptableRenderContext ctx, Camera cam) => SetInfrared(cam, false);

        void SetInfrared(Camera cam, bool on)
        {
            foreach (var f in Feeds)
                if (f.Cam == cam && f.Infrared != null) f.Infrared.enabled = on;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            foreach (var f in Feeds) if (f.Cam != null) f.Cam.enabled = false;
            if (gm == null || !gm.EscapeActive || gm.Player == null || Feeds.Count == 0) return;

            // Movimiento: un payaso en el cuarto de esa cámara.
            foreach (var f in Feeds)
            {
                f.Motion = false;
                var area = HouseArea.Get(f.Area);
                foreach (var c in gm.Clowns)
                {
                    if (c == null || c.AreaId != f.Area || c.Crossing) continue;
                    var room = area.RoomAt(FloorBuilder.WorldToCell(c.transform.position - area.Origin));
                    if (room != null && room.Key == f.Room) { f.Motion = true; break; }
                }
            }

            // Cada 6 s las pantallas cambian de cámara (así cada pantalla va mostrando toda la casa).
            _cycle += Time.deltaTime;
            if (_cycle > 6f)
            {
                _cycle = 0f;
                for (int i = 0; i < _screens.Count; i++)
                {
                    var s = _screens[i];
                    if (s.r == null) continue;
                    s.feed = (s.feed + 1) % Feeds.Count;
                    _screens[i] = s;
                    var mats = s.r.sharedMaterials;
                    if (s.slot < mats.Length) { mats[s.slot] = Feeds[s.feed].ScreenMat; s.r.sharedMaterials = mats; }
                }
            }

            // Solo se dibuja si estás viendo las cámaras o cerca de una pantalla.
            bool near = _viewing;
            var p = gm.Player.transform.position;
            if (!near)
                foreach (var s in _screens)
                    if ((s.pos - p).sqrMagnitude < 12f * 12f && Mathf.Abs(s.pos.y - p.y) < 2.5f) { near = true; break; }
            if (!near) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 1f / (Feeds.Count * 4f);
            _next = (_next + 1) % Feeds.Count;
            if (Feeds[_next].Cam != null) Feeds[_next].Cam.enabled = true;
        }

        void OnDestroy()
        {
            foreach (var f in Feeds)
            {
                if (f.Texture != null) f.Texture.Release();
                if (f.Texture != null) Destroy(f.Texture);
                if (f.ScreenMat != null) Destroy(f.ScreenMat);
            }
        }
    }

    /// <summary>Pantalla de la casa: al usarla ves todas las cámaras de seguridad.</summary>
    public class SecurityScreen : Interactable
    {
        public override string Prompt => "Ver las cámaras de seguridad";

        public override void Interact(PlayerController player) => EscapeUI.OpenCameras();
    }
}
