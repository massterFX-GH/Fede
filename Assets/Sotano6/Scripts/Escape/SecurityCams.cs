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
            if (Feeds.Count == 0) return;

            // Todas las pantallas de la casa muestran una cámara (van rotando). A los modelos (tele, monitores) se les
            // pone enfrente un panel con la imagen: sus caras de pantalla no siempre tienen UV y se verían negras.
            int k = 0;
            foreach (var kv in house)
            {
                if (!HouseArea.IsHouse(kv.Key) || kv.Value == null || kv.Value.Root == null) continue;
                var done = new HashSet<Transform>();
                var found = new List<(Transform t, int kind)>();
                foreach (var t in kv.Value.Root.GetComponentsInChildren<Transform>(true))
                {
                    var kind = ScreenKind(t.name);
                    if (kind == 0 || UnderAny(t, done)) continue;
                    done.Add(t);
                    found.Add((t, kind));
                }
                // Una sola pantalla de cámaras por cuarto (pedido del usuario: no dos en el mismo cuarto). Primero los
                // monitores; a la tele de un cuarto que ya tiene pantalla no se le pone.
                found.Sort((a, b) => b.kind.CompareTo(a.kind));
                var area = HouseArea.Get(kv.Key);
                var rooms = new HashSet<char>();
                foreach (var (t, kind) in found)
                {
                    var room = area != null ? area.RoomAt(FloorBuilder.WorldToCell(t.position - area.Origin)) : null;
                    if (room != null && !rooms.Add(room.Key)) continue;
                    if (AddPanel(t, kind, k))
                    {
                        k++;
                        if (room != null) _screenRooms.Add(kv.Key + ":" + room.Key);
                    }
                }
                // Pantallas sueltas (figuras provisionales): cubos con material de pantalla.
                foreach (var rend in kv.Value.Root.GetComponentsInChildren<Renderer>(true))
                {
                    if (UnderAny(rend.transform, done)) continue;
                    var mf = rend.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Cube") continue;
                    var mats = rend.sharedMaterials;
                    for (int s = 0; s < mats.Length; s++)
                    {
                        if (mats[s] == null || !IsScreenMaterial(mats[s].name)) continue;
                        int feed = k++ % Feeds.Count;
                        _screens.Add((rend, s, rend.bounds.center, feed));
                        mats[s] = Feeds[feed].ScreenMat;
                        rend.sharedMaterials = mats;
                        MakeUsable(rend.gameObject);
                    }
                }
            }
            Debug.Log($"[Sotano6] Cámaras de seguridad: {Feeds.Count} cámaras, {_screens.Count} pantallas.");
        }

        /// <summary>0 = no es pantalla; 1 = tele (al centro); 2 = monitores (arriba).</summary>
        static int ScreenKind(string name)
        {
            var n = name.ToLowerInvariant();
            if (n.StartsWith("monitor") || n.Contains("pantalla") || n.Contains("screen")) return 2;
            if (n == "tvwall" || n == "tvstand" || n == "tv" || n.StartsWith("tele") || n.StartsWith("tv_") || n.StartsWith("tv ")) return 1;
            return 0;
        }

        static bool IsScreenMaterial(string name)
        {
            var n = name.ToLowerInvariant();
            return n.Contains("screen") || n.Contains("tv_static") || n.Contains("pantalla") || n.Contains("monitor");
        }

        static bool UnderAny(Transform t, HashSet<Transform> set)
        {
            for (var p = t; p != null; p = p.parent) if (set.Contains(p)) return true;
            return false;
        }

        static void MakeUsable(GameObject go)
        {
            if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>().isTrigger = true;
            if (go.GetComponent<SecurityScreen>() == null) go.AddComponent<SecurityScreen>();
        }

        /// <summary>
        /// Panel con la imagen de la cámara pegado al frente (+Z, hacia el cuarto) del mueble, con un marco negro.
        /// </summary>
        bool AddPanel(Transform prop, int kind, int index)
        {
            // Caja del mueble en su propio espacio.
            bool any = false;
            var b = new Bounds();
            var toLocal = prop.worldToLocalMatrix;
            foreach (var rend in prop.GetComponentsInChildren<Renderer>(true))
            {
                if (rend is ParticleSystemRenderer) continue;
                var wb = rend.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lp = toLocal.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(lp, Vector3.zero); any = true; }
                    else b.Encapsulate(lp);
                }
            }
            if (!any || b.size.x < 0.3f || b.size.y < 0.3f) return false;

            float w = Mathf.Min(b.size.x * (kind == 2 ? 0.8f : 0.6f), kind == 2 ? 1.4f : 1.6f);
            float h = Mathf.Min(w * 9f / 16f, b.size.y * 0.45f);
            w = Mathf.Min(w, h * 16f / 9f);
            float y = kind == 2 ? b.max.y - h / 2f - 0.06f : Mathf.Clamp(b.min.y + b.size.y * 0.55f, b.min.y + h / 2f + 0.1f, b.max.y - h / 2f - 0.05f);
            var front = new Vector3(b.center.x, y, b.max.z + 0.02f);
            if (kind == 2)
            {
                // Pedido del usuario: o los monitores viejos o la pantalla de cámaras, no las dos encimadas.
                // Se esconden los monitores (su collider se queda) y la pantalla va sola sobre un pie.
                foreach (var rend in prop.GetComponentsInChildren<Renderer>(true)) rend.enabled = false;
                w = 1.2f;
                h = w * 9f / 16f;
                y = b.min.y + 1.3f;
                front = new Vector3(b.center.x, y, b.center.z);
                var stand = Placeholder.Mat("cctv_stand", new Color(0.12f, 0.12f, 0.13f), smoothness: 0.5f);
                var foot = new GameObject("Pie de la pantalla").transform;
                foot.SetParent(prop, false);
                foot.localPosition = new Vector3(b.center.x, b.min.y, b.center.z - 0.05f);
                var ls0 = prop.lossyScale;
                foot.localScale = new Vector3(1f / Mathf.Max(0.0001f, ls0.x), 1f / Mathf.Max(0.0001f, ls0.y), 1f / Mathf.Max(0.0001f, ls0.z));
                Placeholder.Box("Base", foot, new Vector3(0f, 0.02f, 0f), new Vector3(0.6f, 0.04f, 0.4f), stand, collider: false);
                Placeholder.Box("Poste", foot, new Vector3(0f, 0.5f, 0f), new Vector3(0.07f, 1f, 0.07f), stand, collider: false);
            }

            var panel = new GameObject("Pantalla de cámaras").transform;
            panel.SetParent(prop, false);
            panel.localPosition = front;
            panel.localRotation = Quaternion.identity;
            // Compensa la escala del modelo para que el panel mida lo que debe.
            var ls = prop.lossyScale;
            panel.localScale = new Vector3(1f / Mathf.Max(0.0001f, ls.x), 1f / Mathf.Max(0.0001f, ls.y), 1f / Mathf.Max(0.0001f, ls.z));
            Placeholder.Box("Marco", panel, new Vector3(0f, 0f, -0.012f), new Vector3(w + 0.08f, h + 0.08f, 0.02f),
                Placeholder.Mat("cctv_frame", new Color(0.04f, 0.04f, 0.045f), smoothness: 0.7f), collider: false);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Imagen";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(panel, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 0.001f);
            // El Quad de Unity se ve desde -Z; se voltea para que se vea desde el cuarto (+Z).
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            quad.transform.localScale = new Vector3(w, h, 1f);
            var rend2 = quad.GetComponent<MeshRenderer>();
            rend2.shadowCastingMode = ShadowCastingMode.Off;
            int feed = index % Feeds.Count;
            rend2.sharedMaterial = Feeds[feed].ScreenMat;
            _screens.Add((rend2, 0, quad.transform.position, feed));
            var box = panel.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(w + 0.1f, h + 0.1f, 0.15f);
            panel.gameObject.AddComponent<SecurityScreen>();
            return true;
        }

        readonly HashSet<string> _screenRooms = new HashSet<string>();

        /// <summary>Ese cuarto ya tiene una pantalla de cámaras de la casa.</summary>
        public bool RoomHasScreen(string area, char room) => _screenRooms.Contains(area + ":" + room);

        public void HideWakeScreen()
        {
            if (_wakeScreen != null) _wakeScreen.gameObject.SetActive(false);
        }

        Transform _wakeScreen;
        int _wakeIndex = -1;

        /// <summary>
        /// En el cuarto donde despiertas siempre hay una pantalla con las cámaras (pedido del usuario): un carrito
        /// con tele junto a ti, mirando hacia donde estás. Se mueve a cada cuarto donde despiertas.
        /// </summary>
        public void PlaceWakeScreen(Vector3 worldPos, Vector3 lookAt)
        {
            if (Feeds.Count == 0) return;
            if (_wakeScreen == null)
            {
                _wakeScreen = new GameObject("Pantalla del cuarto donde despiertas").transform;
                _wakeScreen.SetParent(transform, false);
                var cartMat = Placeholder.Mat("cctv_cart", new Color(0.2f, 0.2f, 0.22f), smoothness: 0.5f);
                Placeholder.Box("Carrito", _wakeScreen, new Vector3(0f, 0.45f, 0f), new Vector3(0.8f, 0.9f, 0.5f), cartMat);
                Placeholder.Box("Repisa", _wakeScreen, new Vector3(0f, 0.25f, 0.05f), new Vector3(0.74f, 0.03f, 0.42f), Placeholder.Mat("cctv_frame", new Color(0.04f, 0.04f, 0.045f), smoothness: 0.7f), collider: false);
                var tv = new GameObject("Tele").transform;
                tv.SetParent(_wakeScreen, false);
                tv.localPosition = new Vector3(0f, 0.9f, 0f);
                Placeholder.Box("Caja", tv, new Vector3(0f, 0.3f, -0.05f), new Vector3(0.78f, 0.56f, 0.3f), Placeholder.Mat("cctv_frame", new Color(0.04f, 0.04f, 0.045f), smoothness: 0.7f), collider: false);
                if (AddPanel(tv, 1, Random.Range(0, Feeds.Count))) _wakeIndex = _screens.Count - 1;
            }
            _wakeScreen.gameObject.SetActive(true);
            var dir = lookAt - worldPos;
            dir.y = 0f;
            _wakeScreen.SetPositionAndRotation(worldPos, dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir) : Quaternion.identity);
            // Que no quede metido en un mueble o una pared: prueba otros lugares alrededor de ti.
            if (Blocked(_wakeScreen))
            {
                var original = worldPos;
                bool placed = false;
                for (int ring = 0; ring < 2 && !placed; ring++)
                    for (int i = 0; i < 8 && !placed; i++)
                    {
                        float r = 1.3f + ring * 0.5f;
                        var p = lookAt + Quaternion.Euler(0f, i * 45f + 22f, 0f) * Vector3.forward * r;
                        p.y = original.y;
                        var d = lookAt - p;
                        d.y = 0f;
                        _wakeScreen.SetPositionAndRotation(p, Quaternion.LookRotation(d));
                        placed = !Blocked(_wakeScreen);
                    }
                if (!placed) _wakeScreen.SetPositionAndRotation(original, dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir) : Quaternion.identity);
            }
            if (_wakeIndex >= 0 && _wakeIndex < _screens.Count)
            {
                var sc = _screens[_wakeIndex];
                sc.pos = sc.r != null ? sc.r.transform.position : worldPos;
                _screens[_wakeIndex] = sc;
            }
        }

        /// <summary>¿El carrito choca con algo sólido (muro, mueble)? Ignora disparadores y lo suyo propio.</summary>
        static bool Blocked(Transform cart)
        {
            var center = cart.position + Vector3.up * 0.8f;
            var hits = Physics.OverlapBox(center, new Vector3(0.45f, 0.7f, 0.35f), cart.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h == null || h.transform.IsChildOf(cart)) continue;
                if (h.GetComponentInParent<Sotano6.Player.PlayerController>() != null) continue;
                // El piso no cuenta.
                if (h.bounds.max.y < cart.position.y + 0.1f) continue;
                return true;
            }
            return false;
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
            GameQuality.UseLightRenderer(cam); // la imagen chiquita no necesita SSAO: se ahorra una pasada de la escena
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

            return new Feed { Area = a.Id, Room = r.Key, Label = a.Name == r.Name ? $"CAM {number} · {Loc.T(r.Name)}" : $"CAM {number} · {Loc.T(a.Name)} · {Loc.T(r.Name)}", Cam = cam, Texture = tex, ScreenMat = mat, Infrared = ir };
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
