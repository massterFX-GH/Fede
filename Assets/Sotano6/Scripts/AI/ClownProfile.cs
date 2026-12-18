using System.Collections.Generic;
using Sotano6.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>Habilidad propia de cada payaso, sacada de la saga.</summary>
    public enum ClownRule
    {
        None,      // Duffy: perseguidor básico, rápido en recta y lento en las esquinas
        Mimic,     // Mini Mini: imita la voz de un amigo para atraerte a una emboscada
        Teleport,  // Dindon: aparece en otro lugar cuando no lo miras
        Balloons,  // Colorín: va dejando globos que explotan y avisan a los demás
        Summon,    // Beta: cuando te ve, llama a todos los payasos del piso
        Telekinesis // Roxy: mueve cosas sin tocarlas (portazos, objetos que caen cerca de ti)
    }

    /// <summary>Valores de un payaso. Se crea uno por payaso (Create → Sótano 6 → Perfil de payaso).</summary>
    [CreateAssetMenu(menuName = "Sótano 6/Perfil de payaso", fileName = "Payaso_")]
    [AutoStaticsCleanup]
    public partial class ClownProfile : ScriptableObject
    {
        public string id = "Duffy";
        public string displayName = "Duffy";
        public ClownRule rule = ClownRule.None;
        [Tooltip("Modelo del payaso. Si está vacío se busca Resources/Sotano6/Clowns/Rig/<id> (con rig y animaciones), luego Resources/Sotano6/Clowns/<id> y, si no existe, se usa uno provisional.")]
        public GameObject model;
        public Color placeholderColor = new Color(0.85f, 0.1f, 0.12f);
        public float scale = 1f;
        [Tooltip("Altura de los ojos: Mini Mini va en cuatro patas.")]
        public float eyeHeight = 1.8f;
        [Tooltip("Modelos con rig: altura en metros a la que se ajusta el modelo (antes de 'scale').")]
        public float modelHeight = 1.9f;
        [Tooltip("Modelos con rig: giro en grados si el modelo no mira hacia adelante (+Z).")]
        public float modelYaw = 0f;
        [Tooltip("Modelos con rig humanoide: id de otro payaso del que toma las animaciones que le falten (ej. Beta usa las de Duffy).")]
        public string animFrom = "";

        [Header("Personalidad")]
        [Tooltip("Cada cuántos segundos (en promedio) le da un arranque errático: se sacude, se frena y se lanza (toma Erratic_move). 0 = nunca.")]
        public float erraticEvery = 0f;
        [Tooltip("También tiene arranques erráticos mientras te persigue (solo frenones: nunca pasa su tope de velocidad).")]
        public bool erraticInChase = false;
        [Tooltip("Se esconde a acechar en rincones oscuros. Mini Mini no: ataca de frente.")]
        public bool canStalk = true;
        [Tooltip("Al verte o perseguirte usa la toma de correr (Roxy: Run_float, flota con las piernas colgando).")]
        public bool floatWhenSeen = false;

        [Header("Velocidades (m/s)")]
        public float patrolSpeed = 1.8f;
        public float investigateSpeed = 2.8f;
        public float chaseSpeed = 5.2f;
        [Tooltip("Grados por segundo.")]
        public float turnSpeed = 150f;
        [Tooltip("Modo escape: segundos que se queda quieto viéndote (girando la cabeza) antes de caminar rápido hacia ti. 0 = sin pausa.")]
        public float stareTime = 0f;
        [Tooltip("Fracción de la velocidad cuando tiene que girar mucho. Bajo = muy lento en las esquinas.")]
        [Range(0.05f, 1f)] public float cornerSpeedFactor = 0.3f;

        [Header("Sentidos")]
        public float sightRange = 13f;
        public float flashlightBonus = 8f;
        public float sightHalfAngle = 65f;
        public float loseSightTime = 3f;
        public int searchHops = 4;
        public float alertRadius = 16f;
        public float catchDistance = 1.1f;
        [Tooltip("Multiplica la distancia a la que oye ruidos (1 = normal).")]
        public float hearingMul = 1f;
        [Tooltip("Multiplica su vista cuando tienes la linterna apagada (1 = te ve igual en la oscuridad).")]
        public float darkSightMul = 1f;

        [Header("Inteligencia")]
        [Tooltip("Probabilidad base de abrir un escondite cercano mientras busca.")]
        [Range(0f, 1f)] public float lockerCheckChance = 0.3f;
        [Tooltip("Segundos hacia adelante con los que predice dónde vas a estar.")]
        public float predictionSeconds = 1.2f;

        // ---------- Biblioteca de payasos por defecto ----------

        static Dictionary<string, ClownProfile> _library;

        public static ClownProfile Get(string id)
        {
            if (_library == null) BuildLibrary();
            id = Final(id);
            if (string.IsNullOrEmpty(id) || !_library.TryGetValue(id, out var p)) p = _library["Bufo"];
            return p;
        }

        /// <summary>
        /// 18 dic, el usuario: ya no se usa ninguno de los payasos anteriores (Duffy, Beta, Dindon, Colorín; sus modelos
        /// se quitaron del proyecto). Los lugares que aún los nombran (sótano infinito, aparición del prólogo) usan
        /// uno de los finales: Bufo, Mini Mini o Roxy.
        /// </summary>
        public static string Final(string id)
        {
            switch (id)
            {
                case "Duffy": return "Bufo";
                case "Beta": return "MiniMini";
                case "Dindon":
                case "Colorin": return "Roxy";
                default: return id;
            }
        }

        static ClownProfile Make(string id, string name, ClownRule rule, Color color)
        {
            var p = CreateInstance<ClownProfile>();
            p.name = id;
            p.id = id;
            p.displayName = name;
            p.rule = rule;
            p.placeholderColor = color;
            return p;
        }

        static void BuildLibrary()
        {
            _library = new Dictionary<string, ClownProfile>();

            var duffy = Make("Duffy", "Duffy", ClownRule.None, new Color(0.85f, 0.1f, 0.12f));
            _library[duffy.id] = duffy;

            // Payasos finales (18 dic): Bufo, Mini Mini y Roxy, con rig propio y tomas Idle, Walk, Run,
            // Stalk_crouch, Scare y Erratic_move. Los tres tienen arranques erráticos (pedido del usuario).
            var bufo = Make("Bufo", "Bufo", ClownRule.None, new Color(0.8f, 0.15f, 0.1f));
            // modelHeight se ajusta con los límites del renderer en la pose de reposo, que salen ~14 % más altos que
            // la malla real: con 1.85 Bufo medía 1.62 m en Play. 2.11 => ~1.85 m reales (prueba del 18 dic).
            bufo.modelHeight = 2.11f;
            bufo.eyeHeight = 1.72f;
            bufo.erraticEvery = 9f;      // espasmódico: le dan muy seguido
            bufo.erraticInChase = true;
            bufo.turnSpeed = 190f;
            bufo.cornerSpeedFactor = 0.45f;
            _library[bufo.id] = bufo;

            // Mini Mini: gigante (2.45 m) que ataca de frente. Se agacha al pasar por las puertas.
            var mini = Make("MiniMini", "Mini Mini", ClownRule.Mimic, new Color(0.12f, 0.2f, 0.7f));
            mini.modelHeight = 2.69f;    // => ~2.45 m reales (con 2.45 medía 2.23 m)
            mini.eyeHeight = 2.28f;
            mini.erraticEvery = 22f;
            mini.canStalk = false;
            mini.chaseSpeed = 5.6f;
            mini.turnSpeed = 120f;
            mini.cornerSpeedFactor = 0.35f;
            mini.sightRange = 15f;
            mini.sightHalfAngle = 70f;
            mini.lockerCheckChance = 0.2f;
            _library[mini.id] = mini;

            // Roxy: muñeca bajita con telequinesis (en el susto levita).
            var roxy = Make("Roxy", "Roxy", ClownRule.Telekinesis, new Color(0.85f, 0.35f, 0.6f));
            roxy.modelHeight = 1.54f;    // => ~1.3 m reales (con 1.3 medía 1.10 m)
            roxy.eyeHeight = 1.18f;
            roxy.erraticEvery = 16f;
            roxy.floatWhenSeen = true;   // pedido del usuario: al verte flota y se le encienden los ojos
            roxy.turnSpeed = 200f;
            roxy.cornerSpeedFactor = 0.6f;
            roxy.lockerCheckChance = 0.4f;
            _library[roxy.id] = roxy;

            var dindon = Make("Dindon", "Dindon", ClownRule.Teleport, new Color(0.15f, 0.6f, 0.2f));
            dindon.chaseSpeed = 4.6f;
            dindon.cornerSpeedFactor = 0.5f;
            dindon.lockerCheckChance = 0.45f;
            _library[dindon.id] = dindon;

            var colorin = Make("Colorin", "Colorín", ClownRule.Balloons, new Color(0.95f, 0.6f, 0.1f));
            colorin.chaseSpeed = 4.8f;
            colorin.investigateSpeed = 3.2f;
            _library[colorin.id] = colorin;

            var beta = Make("Beta", "Beta", ClownRule.Summon, new Color(0.25f, 0.05f, 0.35f));
            beta.scale = 1.3f;
            beta.eyeHeight = 1.7f;
            beta.modelHeight = 1.8f;
            beta.animFrom = "Duffy";
            beta.chaseSpeed = 5f;
            beta.sightRange = 18f;
            beta.sightHalfAngle = 75f;
            beta.loseSightTime = 5f;
            beta.cornerSpeedFactor = 0.5f;
            beta.lockerCheckChance = 0.5f;
            beta.predictionSeconds = 2f;
            _library[beta.id] = beta;
        }

        /// <summary>Crea el payaso en la escena (modelo del perfil, de Resources o figura provisional).</summary>
        public GameObject Spawn(Vector3 position, Transform parent)
        {
            // Primero el modelo con rig y animaciones (Clowns/Rig/<id>), luego el modelo fijo (Clowns/<id>).
            var prefab = model != null ? model : Resources.Load<GameObject>(RigPath);
            if (prefab != null && prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                return SpawnRigged(prefab, position, parent);
            if (model == null) prefab = Resources.Load<GameObject>("Sotano6/Clowns/" + id);
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, position, Quaternion.identity, parent);
                // La vista del payaso sale de su cabeza: sus propios colliders la taparían.
                foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            }
            else
            {
                go = new GameObject(displayName);
                go.transform.SetParent(parent, false);
                go.transform.position = position;
                var visual = new GameObject("Figura").transform;
                visual.SetParent(go.transform, false);
                BuildPlaceholder(visual);
            }
            go.transform.localScale = Vector3.one * scale;
            go.name = displayName;
            return go;
        }

        string RigPath => "Sotano6/Clowns/Rig/" + id;

        /// <summary>
        /// Payaso con rig y animaciones: el modelo va dentro de un objeto vacío (el que se mueve y gira),
        /// ajustado a <see cref="modelHeight"/>, con los pies en el suelo y mirando hacia adelante.
        /// </summary>
        GameObject SpawnRigged(GameObject prefab, Vector3 position, Transform parent)
        {
            var go = new GameObject(displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var body = Instantiate(prefab, go.transform, false);
            body.name = "Modelo";
            foreach (var col in body.GetComponentsInChildren<Collider>()) col.enabled = false;
            body.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
            ClownLook.Apply(body);
            // Rig humanoide: lo que cuelga de los controles del rig y no de un hueso (los ojos de Duffy)
            // ya no recibe animación y se quedaría flotando. Se pega al hueso de la cabeza.
            var bodyAnim = body.GetComponentInChildren<Animator>();
            if (bodyAnim != null && bodyAnim.isHuman)
            {
                var head = bodyAnim.GetBoneTransform(HumanBodyBones.Head);
                if (head != null)
                    foreach (var mr in body.GetComponentsInChildren<MeshRenderer>(true))
                        mr.transform.SetParent(head, true);
            }

            var b = RendererBounds(body);
            if (b.size.y > 0.01f && modelHeight > 0f)
                body.transform.localScale *= modelHeight / b.size.y;
            b = RendererBounds(body);
            var off = go.transform.position - b.center;
            body.transform.position += new Vector3(off.x, go.transform.position.y - b.min.y, off.z);
            go.transform.localScale = Vector3.one * scale;

            var clips = new List<AnimationClip>(Resources.LoadAll<AnimationClip>(RigPath));
            if (!string.IsNullOrEmpty(animFrom))
                clips.AddRange(Resources.LoadAll<AnimationClip>("Sotano6/Clowns/Rig/" + animFrom));
            var anim = go.AddComponent<ClownAnimator>();
            if (!anim.Setup(body, clips, scale)) Destroy(anim);
            else anim.GroundFeet(modelHeight * scale);
            return go;
        }

        static Bounds RendererBounds(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        void BuildPlaceholder(Transform t)
        {
            var body = Placeholder.Mat("clown_" + id, placeholderColor);
            var white = Placeholder.Mat("clown_face", new Color(0.95f, 0.93f, 0.9f));
            var red = Placeholder.Mat("clown_nose", Color.red, new Color(1.2f, 0f, 0f));
            var eye = Placeholder.Mat("clown_eye", Color.black, new Color(0.6f, 0.6f, 0.4f));

            if (rule == ClownRule.Mimic)
            {
                // Mini Mini: en cuatro patas, largo y bajo.
                Placeholder.Shape(PrimitiveType.Capsule, "Cuerpo", t, new Vector3(0f, 0.55f, 0f), new Vector3(0.5f, 0.8f, 0.5f), body)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int i = 0; i < 4; i++)
                    Placeholder.Shape(PrimitiveType.Capsule, "Pata", t, new Vector3(i < 2 ? -0.3f : 0.3f, 0.3f, i % 2 == 0 ? -0.55f : 0.55f), new Vector3(0.12f, 0.35f, 0.12f), body);
                Placeholder.Shape(PrimitiveType.Sphere, "Cabeza", t, new Vector3(0f, 0.85f, 0.85f), new Vector3(0.45f, 0.5f, 0.45f), white);
                Placeholder.Shape(PrimitiveType.Sphere, "Nariz", t, new Vector3(0f, 0.82f, 1.08f), Vector3.one * 0.11f, red);
                Placeholder.Shape(PrimitiveType.Sphere, "OjoI", t, new Vector3(-0.09f, 0.95f, 1.03f), Vector3.one * 0.07f, eye);
                Placeholder.Shape(PrimitiveType.Sphere, "OjoD", t, new Vector3(0.09f, 0.95f, 1.03f), Vector3.one * 0.07f, eye);
                return;
            }

            Placeholder.Shape(PrimitiveType.Capsule, "Cuerpo", t, new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 0.95f, 0.5f), body);
            Placeholder.Shape(PrimitiveType.Sphere, "Cabeza", t, new Vector3(0f, 1.95f, 0f), new Vector3(0.5f, 0.55f, 0.5f), white);
            Placeholder.Shape(PrimitiveType.Sphere, "Nariz", t, new Vector3(0f, 1.92f, 0.26f), Vector3.one * 0.13f, red);
            Placeholder.Shape(PrimitiveType.Sphere, "OjoI", t, new Vector3(-0.1f, 2.05f, 0.22f), Vector3.one * 0.07f, eye);
            Placeholder.Shape(PrimitiveType.Sphere, "OjoD", t, new Vector3(0.1f, 2.05f, 0.22f), Vector3.one * 0.07f, eye);
            // Sonrisa
            Placeholder.Shape(PrimitiveType.Cube, "Boca", t, new Vector3(0f, 1.8f, 0.24f), new Vector3(0.28f, 0.04f, 0.02f), red);
            // Pelos a los lados
            var hair = Placeholder.Mat("clown_hair_" + id, Color.Lerp(placeholderColor, Color.white, 0.2f));
            Placeholder.Shape(PrimitiveType.Sphere, "PeloI", t, new Vector3(-0.3f, 2f, -0.05f), Vector3.one * 0.3f, hair);
            Placeholder.Shape(PrimitiveType.Sphere, "PeloD", t, new Vector3(0.3f, 2f, -0.05f), Vector3.one * 0.3f, hair);
            if (rule == ClownRule.Summon)
            {
                // Beta: cuernos
                var horn = Placeholder.Mat("horn", new Color(0.1f, 0.02f, 0.02f));
                Placeholder.Shape(PrimitiveType.Capsule, "CuernoI", t, new Vector3(-0.15f, 2.3f, 0f), new Vector3(0.08f, 0.2f, 0.08f), horn)
                    .transform.localRotation = Quaternion.Euler(0, 0, 25f);
                Placeholder.Shape(PrimitiveType.Capsule, "CuernoD", t, new Vector3(0.15f, 2.3f, 0f), new Vector3(0.08f, 0.2f, 0.08f), horn)
                    .transform.localRotation = Quaternion.Euler(0, 0, -25f);
            }
        }
    }
}
