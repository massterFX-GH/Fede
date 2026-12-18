using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Escalera de bomberos de la azotea al jardín (pedido del usuario). Empieza recogida y trabada: hay que
    /// encontrar la palanca y ponerla en el mecanismo de la azotea. Entonces una cámara desde el jardín muestra
    /// cómo cae la parte de abajo hasta la terraza, y ya se puede bajar (o subir) por ella. Si el payaso te
    /// atrapa, la recoge otra vez y esconde la palanca en otro lugar.
    ///
    /// Va por fuera de la fachada norte: un pasillo de rejilla sale de la esquina de la azotea (zona de tinacos)
    /// hasta la orilla de la casa, y la escalera baja por la pared hasta la terraza del jardín.
    /// </summary>
    public class FireLadder : MonoBehaviour
    {
        public const string LeverId = "palanca_escalera";
        public const string LeverName = "Palanca";
        public static Color LeverColor => new Color(1f, 0.45f, 0.1f);

        // Puntos en el mundo (la azotea está en y 6.8; el jardín empieza en z 20.2 y x 20).
        public static Vector3 RoofStand => new Vector3(19.2f, 6.85f, 15.3f);
        public static Vector3 YardStand => new Vector3(20.6f, 0.05f, 21.35f);
        // Por fuera del muro del jardín (que va en z 20.2), pegada al muro de ladrillo del vecino, lejos de la pérgola.
        const float LadderX = 20.6f, LadderZ = 20.55f, Top = 7.0f, Mid = 3.5f;

        Transform _drop;
        Transform _lock;
        float _anim = -1f;
        bool _down;
        static Vector3 Stowed => new Vector3(0f, Top - Mid, 0.1f);

        public bool Down => _down;

        public static FireLadder Build(Transform parent, EscapeRun run)
        {
            var go = new GameObject("Escalera de bomberos");
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var fl = go.AddComponent<FireLadder>();
            fl.Make(run);
            return fl;
        }

        void Make(EscapeRun run)
        {
            var t = transform;
            var steel = Placeholder.Mat("ladder_steel", new Color(0.18f, 0.19f, 0.2f), smoothness: 0.55f);
            var rust = Placeholder.Mat("ladder_rust", new Color(0.35f, 0.16f, 0.08f), smoothness: 0.25f);

            // Pasillo de rejilla: de la azotea hacia el norte, luego hacia el este hasta la escalera.
            Placeholder.Box("Pasillo 1", t, new Vector3(19.2f, 6.92f, 18.1f), new Vector3(0.9f, 0.05f, 4.6f), steel, collider: false);
            Placeholder.Box("Pasillo 2", t, new Vector3(19.9f, 6.92f, 20.1f), new Vector3(1.6f, 0.05f, 0.9f), steel, collider: false);
            for (int s = -1; s <= 1; s += 2)
            {
                Placeholder.Box("Barandal", t, new Vector3(19.2f + 0.45f * s, 7.85f, 18f), new Vector3(0.04f, 0.04f, 4.4f), rust, collider: false);
                for (int i = 0; i < 5; i++)
                    Placeholder.Box("Poste", t, new Vector3(19.2f + 0.45f * s, 7.4f, 16f + i * 1.0f), new Vector3(0.04f, 0.95f, 0.04f), rust, collider: false);
            }
            Placeholder.Box("Barandal", t, new Vector3(19.65f, 7.85f, 20.55f), new Vector3(1.1f, 0.04f, 0.04f), rust, collider: false);

            // Tramo fijo de arriba (de la orilla de la azotea a media fachada).
            BuildSection(t, "Tramo de arriba", new Vector3(LadderX, Mid, LadderZ), Top - Mid + 0.9f, steel);
            // Soportes que la anclan a la fachada.
            for (int i = 0; i < 3; i++)
                for (int sd = -1; sd <= 1; sd += 2)
                    Placeholder.Box("Soporte", t, new Vector3(LadderX + 0.25f * sd, Mid + 0.6f + i * 1.5f, (20f + LadderZ) / 2f), new Vector3(0.04f, 0.04f, LadderZ - 20f), rust, collider: false);
            // Tramo que cae: recogido, queda detrás del de arriba.
            _drop = new GameObject("Tramo que cae").transform;
            _drop.SetParent(t, false);
            _drop.localPosition = new Vector3(LadderX, 0f, LadderZ);
            BuildSection(_drop, "Tramo de abajo", Vector3.zero, Mid + 0.1f, steel);
            _drop.localPosition += Stowed;

            // Foquito rojo arriba (se ve desde el jardín en la oscuridad).
            Placeholder.Shape(PrimitiveType.Sphere, "Foco", t, new Vector3(LadderX, Top + 1.0f, LadderZ + 0.05f), Vector3.one * 0.08f,
                Placeholder.Mat("ladder_lamp", new Color(1f, 0.2f, 0.1f), new Color(2f, 0.3f, 0.1f)));
            var lamp = new GameObject("Luz de la escalera").AddComponent<Light>();
            lamp.transform.SetParent(t, false);
            lamp.transform.localPosition = new Vector3(LadderX, Top + 0.9f, LadderZ + 0.5f);
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.intensity = 0.8f;
            lamp.color = new Color(1f, 0.45f, 0.3f);
            lamp.shadows = LightShadows.None;

            // Cadena con candado y letrero en la entrada del pasillo (mientras está trabada).
            _lock = new GameObject("Trabada").transform;
            _lock.SetParent(t, false);
            var chain = Placeholder.Box("Cadena", _lock, new Vector3(19.2f, 7.5f, 16.15f), new Vector3(0.95f, 0.05f, 0.05f),
                Placeholder.Mat("exit_chain", new Color(0.55f, 0.5f, 0.4f), smoothness: 0.7f), collider: false);
            chain.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            Placeholder.Box("Letrero", _lock, new Vector3(19.2f, 7.2f, 16.1f), new Vector3(0.6f, 0.3f, 0.02f),
                Placeholder.Mat("ladder_sign", new Color(0.85f, 0.1f, 0.08f), new Color(0.4f, 0.03f, 0.02f)), collider: false);

            // Mecanismo con hueco para la palanca, sobre el pretil a un lado del pasillo.
            var mech = new GameObject("Mecanismo de la escalera").transform;
            mech.SetParent(t, false);
            mech.localPosition = new Vector3(17.4f, 7.0f, 15.55f);
            Placeholder.Box("Caja", mech, new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.5f, 0.3f), rust, collider: false);
            Placeholder.Box("Ranura", mech, new Vector3(0f, 0.52f, 0f), new Vector3(0.08f, 0.04f, 0.16f), Placeholder.Mat("part_dark", new Color(0.07f, 0.07f, 0.08f), smoothness: 0.4f), collider: false);
            var lever = new GameObject("Palanca puesta").transform;
            lever.SetParent(mech, false);
            lever.localPosition = new Vector3(0f, 0.52f, 0f);
            Placeholder.Box("Barra", lever, new Vector3(0f, 0.25f, 0f), new Vector3(0.05f, 0.5f, 0.05f), Placeholder.Mat("part_steel", new Color(0.55f, 0.56f, 0.58f), smoothness: 0.75f), collider: false);
            Placeholder.Shape(PrimitiveType.Sphere, "Perilla", lever, new Vector3(0f, 0.52f, 0f), Vector3.one * 0.09f, Placeholder.Mat("ladder_knob", LeverColor));
            lever.gameObject.SetActive(false);
            // Foquito para que se vea el mecanismo en la oscuridad.
            var ml = new GameObject("Luz del mecanismo").AddComponent<Light>();
            ml.transform.SetParent(mech, false);
            ml.transform.localPosition = new Vector3(0f, 1.1f, -0.4f);
            ml.type = LightType.Point;
            ml.range = 2.5f;
            ml.intensity = 1.2f;
            ml.color = new Color(1f, 0.7f, 0.4f);
            ml.shadows = LightShadows.None;
            Placeholder.Box("Letrero", mech, new Vector3(0f, 0.25f, -0.16f), new Vector3(0.3f, 0.12f, 0.01f),
                Placeholder.Mat("ladder_sign", new Color(0.85f, 0.1f, 0.08f), new Color(0.4f, 0.03f, 0.02f)), collider: false);
            var mechUse = mech.gameObject.AddComponent<BoxCollider>();
            mechUse.isTrigger = true;
            mechUse.center = new Vector3(0f, 0.4f, 0f);
            mechUse.size = new Vector3(0.7f, 1.0f, 0.7f);
            mech.gameObject.AddComponent<LadderMechanism>().Ladder = this;

            // Para bajar (desde la azotea) y para subir (desde la terraza).
            Use(t, "Bajar", new Vector3(19.2f, 7.6f, 15.7f), new Vector3(0.9f, 1.6f, 0.8f), down: true);
            Use(t, "Subir", new Vector3(LadderX, 1.0f, LadderZ + 0.55f), new Vector3(0.9f, 2.0f, 0.8f), down: false);

            SetDown(run != null && run.LadderDown, instant: true);
        }

        void Use(Transform t, string name, Vector3 pos, Vector3 size, bool down)
        {
            var go = new GameObject(name + " por la escalera");
            go.transform.SetParent(t, false);
            go.transform.localPosition = pos;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            go.AddComponent<LadderClimb>().Init(this, down);
            if (down) _topUse = box;
        }

        BoxCollider _topUse;

        static void BuildSection(Transform parent, string name, Vector3 bottom, float height, Material mat)
        {
            var s = new GameObject(name).transform;
            s.SetParent(parent, false);
            s.localPosition = bottom;
            for (int side = -1; side <= 1; side += 2)
                Placeholder.Box("Riel", s, new Vector3(0.25f * side, height / 2f, 0f), new Vector3(0.05f, height, 0.05f), mat, collider: false);
            int rungs = Mathf.FloorToInt(height / 0.3f);
            for (int i = 0; i < rungs; i++)
            {
                var r = Placeholder.Shape(PrimitiveType.Cylinder, "Peldaño", s, new Vector3(0f, 0.15f + i * 0.3f, 0f), new Vector3(0.03f, 0.25f, 0.03f), mat);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        public void SetMechanismLever(bool shown)
        {
            var l = transform.Find("Mecanismo de la escalera/Palanca puesta");
            if (l != null) l.gameObject.SetActive(shown);
        }

        /// <summary>Baja o recoge la escalera. Con animación: cae con gravedad y rebota un poco.</summary>
        public void SetDown(bool down, bool instant = false)
        {
            _down = down;
            if (_lock != null) _lock.gameObject.SetActive(!down);
            // Arriba solo se puede usar ya bajada; mientras, el aviso lo da el mecanismo.
            if (_topUse != null) _topUse.enabled = down;
            SetMechanismLever(down);
            if (instant || !down)
            {
                _anim = -1f;
                if (_drop != null) _drop.localPosition = new Vector3(LadderX, 0f, LadderZ) + (down ? Vector3.zero : Stowed);
                return;
            }
            _anim = 0f;
            HorrorAudio.PlayAt("sfx_porton_cochera", _drop.position + Vector3.up * 3f, 1f, 40f);
        }

        void Update()
        {
            if (_anim < 0f || _drop == null) return;
            _anim += Time.unscaledDeltaTime;
            const float delay = 0.5f, fall = 0.85f;
            float t = Mathf.Clamp01((_anim - delay) / fall);
            // Cae acelerando (t²) y rebota dos veces al pegar en el piso.
            float y = 1f - t * t;
            if (_anim > delay + fall)
            {
                float b = _anim - delay - fall;
                y = Mathf.Abs(Mathf.Sin(b * 9f)) * Mathf.Exp(-b * 6f) * 0.12f;
                if (b > 1f) { y = 0f; _anim = -1f; }
            }
            if (_anim > delay + fall && !_landed) { _landed = true; HorrorAudio.PlayAt("sfx_objeto_cae", YardStand, 1f, 40f); }
            if (_anim < delay + fall) _landed = false;
            _drop.localPosition = new Vector3(LadderX, 0f, LadderZ) + Stowed * y;
        }

        bool _landed;
    }

    /// <summary>Mecanismo de la azotea: ahí se pone la palanca para bajar la escalera.</summary>
    public class LadderMechanism : Interactable
    {
        public FireLadder Ladder;

        public override string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                var run = gm != null ? gm.Escape : null;
                if (run == null) return "";
                if (run.LadderDown) return "La escalera de bomberos ya está abajo";
                return run.Has(FireLadder.LeverId) ? "Poner la palanca y bajar la escalera de bomberos" : "Escalera de bomberos trabada: falta una palanca";
            }
        }

        public override void Interact(PlayerController player)
        {
            var gm = GameManager.Instance;
            var run = gm != null ? gm.Escape : null;
            if (run == null || run.LadderDown) return;
            if (!run.Has(FireLadder.LeverId))
            {
                HorrorAudio.PlayAt("sfx_puerta_bloqueada", transform.position, 0.8f);
                GameUI.Toast("Está trabada. Hace falta una palanca para soltarla");
                return;
            }
            gm.EscapeDropLadder();
        }
    }

    /// <summary>Bajar desde la azotea o subir desde la terraza.</summary>
    public class LadderClimb : Interactable
    {
        FireLadder _ladder;
        bool _down;

        public void Init(FireLadder ladder, bool down)
        {
            _ladder = ladder;
            _down = down;
        }

        public override string Prompt
        {
            get
            {
                if (_ladder == null) return "";
                if (!_ladder.Down) return _down ? "Escalera de bomberos trabada: busca una palanca" : "La escalera de bomberos está recogida allá arriba";
                return _down ? "Bajar al jardín por la escalera de bomberos" : "Subir a la azotea por la escalera de bomberos";
            }
        }

        public override void Interact(PlayerController player)
        {
            var gm = GameManager.Instance;
            if (gm == null || _ladder == null) return;
            if (!_ladder.Down)
            {
                GameUI.Toast(_down ? "Está trabada. Hace falta una palanca para soltarla" : "Está recogida arriba. Alguien tiene que bajarla desde la azotea");
                return;
            }
            gm.EscapeClimbLadder(_down);
        }
    }
}
