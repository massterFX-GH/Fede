using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Sotano6.AI
{
    /// <summary>
    /// Anima un payaso con rig (FBX con animaciones en Resources/Sotano6/Clowns/Rig/&lt;id&gt;.fbx).
    /// Elige sola la animación según lo rápido que se mueve el payaso: quieto, caminar o correr,
    /// y el susto cuando atrapa al jugador. No necesita Animator Controller: usa Playables.
    /// Las animaciones se reconocen por el nombre de la toma (idle, walk, run, catch, jumpscare, screamer...).
    /// Los payasos finales traen además Stalk_crouch (acechar agachado) y Erratic_move (arranque errático).
    /// </summary>
    public class ClownAnimator : MonoBehaviour
    {
        enum Role { Idle, Walk, Run, Catch, Stalk, Erratic }
        const int RoleCount = 6;

        static readonly string[][] Keywords =
        {
            new[] { "idle", "standing", "looking", "breath" },
            new[] { "walk" },
            new[] { "run", "crawl", "sprint" },
            new[] { "catch", "jumpscare", "screamer", "scare", "attack" },
            new[] { "stalk", "crouch", "sneak" },
            new[] { "erratic", "twitch", "spasm" },
        };

        [Tooltip("Velocidad (m/s) a la que la animación de caminar se ve natural.")]
        public float walkReference = 1.8f;
        [Tooltip("Velocidad (m/s) a la que la animación de correr se ve natural.")]
        public float runReference = 4.5f;

        PlayableGraph _graph;
        AnimationMixerPlayable _mixer;
        readonly AnimationClipPlayable[] _playables = new AnimationClipPlayable[RoleCount];
        readonly AnimationClip[] _clips = new AnimationClip[RoleCount];
        float _stalkBlend;
        float _erraticBlend;

        /// <summary>Acechando: va agachado (toma Stalk_crouch), quieto o caminando despacio.</summary>
        public bool Stalking { get; set; }
        /// <summary>0–1: se agacha para pasar bajo una puerta (payasos muy altos). Usa la misma toma de acecho.</summary>
        public float Stoop { get; set; }
        /// <summary>Arranque errático (toma Erratic_move).</summary>
        public bool Erratic { get; set; }
        /// <summary>Usa la toma de correr aunque vaya despacio (Roxy flota con Run_float al verte).</summary>
        public bool ForceRun { get; set; }
        Vector3 _lastPos;
        float _speed;
        float _catchWeight;
        bool _catching;
        float _walkRunBlend;
        float _moveBlend;
        Transform _head;
        /// <summary>Hueso de la cabeza (o del cuello), si el modelo lo tiene.</summary>
        public Transform Head => _head;
        Transform _lookCam;
        float _catchStart;
        GameObject _model;
        Animator _animator;
        int _groundFrames = -1;
        float _groundHeight;

        public bool HasCatch => _clips[(int)Role.Catch] != null;

        /// <summary>Monta el grafo de animación. Devuelve false si el modelo no trae animaciones utilizables.</summary>
        public bool Setup(GameObject model, IList<AnimationClip> clips, float scale)
        {
            foreach (var clip in clips)
            {
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                string n = clip.name.ToLowerInvariant();
                for (int r = 0; r < Keywords.Length; r++)
                {
                    if (_clips[r] != null) continue;
                    // "Stalk_crouch" o "Erratic_move" no deben tomarse como otra cosa.
                    if (r < (int)Role.Stalk && (n.Contains("stalk") || n.Contains("crouch") || n.Contains("erratic"))) continue;
                    foreach (var k in Keywords[r])
                        if (n.Contains(k)) { _clips[r] = clip; break; }
                }
            }
            // Sin quieto usa caminar; sin correr, caminar más rápido; sin caminar, correr más lento.
            if (_clips[(int)Role.Walk] == null) _clips[(int)Role.Walk] = _clips[(int)Role.Run];
            if (_clips[(int)Role.Run] == null) _clips[(int)Role.Run] = _clips[(int)Role.Walk];
            if (_clips[(int)Role.Idle] == null) _clips[(int)Role.Idle] = _clips[(int)Role.Walk];
            if (_clips[(int)Role.Idle] == null) return false;

            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            _head = FindHead(model, animator);
            _model = model;
            _animator = animator;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // Las referencias de velocidad se escalan con el tamaño del payaso.
            walkReference *= Mathf.Max(0.3f, scale);
            runReference *= Mathf.Max(0.3f, scale);
            // Mejor aún: la velocidad a la que de verdad avanzan los pies en la animación de caminar, para que
            // los pasos vayan acordes a lo que se desplaza (pedido del usuario: no "patinar").
            float natural = NaturalSpeed(_clips[(int)Role.Walk], animator);
            if (natural > 0.35f && natural < 3.5f)
            {
                runReference *= natural / walkReference;
                walkReference = natural;
            }
            Debug.Log($"[Sotano6] {name}: velocidad natural al caminar {walkReference:0.00} m/s (medida {natural:0.00}).");

            _graph = PlayableGraph.Create("Payaso " + name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, RoleCount);
            for (int r = 0; r < RoleCount; r++)
            {
                var clip = _clips[r] != null ? _clips[r] : _clips[(int)Role.Idle];
                _playables[r] = AnimationClipPlayable.Create(_graph, clip);
                _playables[r].SetApplyFootIK(false);
                _graph.Connect(_playables[r], 0, _mixer, r);
            }
            // Cada uno empieza en un punto distinto para que no vayan sincronizados.
            _playables[(int)Role.Idle].SetTime(Random.value * _clips[(int)Role.Idle].length);
            _playables[(int)Role.Catch].Pause();
            var output = AnimationPlayableOutput.Create(_graph, "Payaso", animator);
            output.SetSourcePlayable(_mixer);
            _graph.Play();
            _lastPos = transform.position;
            Weights();
            return true;
        }

        /// <summary>
        /// Metros por segundo que avanza el cuerpo con la animación de caminar a velocidad 1. Usa el movimiento de
        /// la raíz del clip; si el clip camina "en su lugar", lo estima por cuánto se mueven los pies.
        /// Devuelve 0 si no se pudo medir.
        /// </summary>
        static float NaturalSpeed(AnimationClip clip, Animator animator)
        {
            if (clip == null || animator == null || clip.length <= 0.05f) return 0f;
            float world = Mathf.Abs(animator.transform.lossyScale.y);
            var avg = clip.averageSpeed;
            float flat = new Vector2(avg.x, avg.z).magnitude;
            if (flat > 0.05f)
                return flat * (animator.isHuman ? animator.humanScale : 1f) * world;

            // En su lugar: cada pie va de adelante hacia atrás lo que avanza el cuerpo mientras pisa (~60 % del ciclo).
            if (!animator.isHuman) return 0f;
            var l = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (l == null || hips == null) return 0f;
            float min = float.MaxValue, max = float.MinValue;
            try
            {
                const int samples = 24;
                for (int i = 0; i < samples; i++)
                {
                    clip.SampleAnimation(animator.gameObject, clip.length * i / samples);
                    float z = Vector3.Dot(l.position - hips.position, animator.transform.forward);
                    min = Mathf.Min(min, z);
                    max = Mathf.Max(max, z);
                }
            }
            catch (System.Exception) { return 0f; }
            float range = max - min;
            if (range <= 0.05f) return 0f;
            return range / 0.6f / clip.length;
        }

        /// <summary>Lo más rápido que puede caminar sin que los pies patinen (la animación a 3.2×).</summary>
        public float MaxNaturalSpeed => walkReference * 3.2f;

        /// <summary>Hacia dónde gira la cabeza (el jugador cuando te ve); null = la deja como va la animación.</summary>
        public Vector3? LookTarget { get; set; }
        float _lookWeight;
        Vector3 _lookPoint;

        void ApplyHeadLook(float dt)
        {
            if (_head == null) return;
            if (LookTarget.HasValue) _lookPoint = LookTarget.Value;
            _lookWeight = Mathf.MoveTowards(_lookWeight, LookTarget.HasValue && !_catching ? 1f : 0f, dt * 3f);
            if (_lookWeight <= 0.001f) return;
            var fwd = transform.forward;
            var to = _lookPoint - _head.position;
            if (to.sqrMagnitude < 0.01f) return;
            // Máximo 75° para no romperle el cuello.
            var clamped = Vector3.RotateTowards(fwd, to.normalized, 75f * Mathf.Deg2Rad, 0f);
            var delta = Quaternion.FromToRotation(fwd, clamped);
            _head.rotation = Quaternion.Slerp(_head.rotation, delta * _head.rotation, _lookWeight);
        }

        /// <summary>
        /// Apoya los pies en el piso con la pose ya animada (se hace en los primeros cuadros): con animaciones
        /// de otro modelo (Beta usa las de Duffy) el cuerpo no queda a la altura de la pose del archivo.
        /// </summary>
        public void GroundFeet(float height)
        {
            _groundHeight = height;
            _groundFrames = 2;
            if (_animator != null) _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        void TickGround()
        {
            if (_groundFrames < 0 || --_groundFrames > 0) return;
            _groundFrames = -1;
            if (_animator != null) _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            if (_animator != null && _animator.isHuman)
            {
                // Humanoide: el tobillo queda a ~4.5 % de la altura del payaso sobre el piso.
                var l = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var r = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (l != null && r != null)
                {
                    float ankle = Mathf.Min(l.position.y, r.position.y);
                    _model.transform.position += Vector3.up * (transform.position.y + _groundHeight * 0.045f - ankle);
                    return;
                }
            }
            float min = float.PositiveInfinity;
            var baked = new Mesh();
            foreach (var smr in _model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || smr.sharedMesh == null) continue;
                smr.BakeMesh(baked, true);
                var tr = smr.transform;
                var verts = baked.vertices;
                for (int i = 0; i < verts.Length; i += 3)
                    min = Mathf.Min(min, (tr.position + tr.rotation * verts[i]).y);
            }
            Destroy(baked);
            if (!float.IsInfinity(min)) _model.transform.position += Vector3.up * (transform.position.y - min);
        }

        static Transform FindHead(GameObject model, Animator animator)
        {
            if (animator != null && animator.isHuman)
            {
                var h = animator.GetBoneTransform(HumanBodyBones.Head);
                if (h != null) return h;
            }
            Transform neck = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("end") || n.Contains("top")) continue;
                if (n.Contains("head")) return t;
                if (neck == null && n.Contains("neck")) neck = t;
            }
            return neck;
        }

        /// <summary>
        /// Animación del susto, cuando atrapa al jugador. Si se pasa la cámara del jugador,
        /// la cámara sigue la cara del payaso mientras dura el susto.
        /// </summary>
        public void PlayCatch(Transform lookCam = null)
        {
            if (!_graph.IsValid() || _catching) return;
            _catching = true;
            _lookCam = lookCam;
            _catchStart = Time.unscaledTime;
            if (!HasCatch) return;
            var p = _playables[(int)Role.Catch];
            p.SetTime(0);
            p.SetDuration(_clips[(int)Role.Catch].length);
            p.Play();
            _catchWeight = 1f;
            Weights();
        }

        void LateUpdate()
        {
            if (!_graph.IsValid()) return;
            TickGround();
            if (_catching && Time.unscaledTime - _catchStart > 3f)
            {
                // Si el payaso sigue en escena después del susto, vuelve a moverse normal.
                _catching = false;
                _catchWeight = 0f;
                _lookCam = null;
            }
            if (_catching && _lookCam != null && _head != null && Time.unscaledTime - _catchStart < 1.5f)
            {
                // La cámara del jugador se queda clavada en la cara del payaso durante el susto.
                var to = _head.position + Vector3.up * 0.03f - _lookCam.position;
                if (to.sqrMagnitude > 0.0001f)
                    _lookCam.rotation = Quaternion.Slerp(_lookCam.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 20f));
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var delta = transform.position - _lastPos;
            delta.y = 0f;
            _lastPos = transform.position;
            float instant = delta.magnitude / dt;
            if (instant > 20f) instant = 0f; // teletransporte (Dindon) o reaparición
            _speed = Mathf.Lerp(_speed, instant, 1f - Mathf.Exp(-dt * 8f));

            float targetMove = Mathf.InverseLerp(0.15f, walkReference * 0.6f, _speed);
            // Pedido del usuario: siempre caminando (nada de correr ni gatear); rápido = caminar más rápido.
            // Excepción: Roxy flota (Run_float) cuando te ve, aunque esté quieta mirándote.
            bool forceRun = ForceRun && _clips[(int)Role.Run] != null && _clips[(int)Role.Run] != _clips[(int)Role.Walk];
            float targetRun = forceRun ? 1f : 0f;
            if (forceRun) targetMove = 1f;
            _moveBlend = Mathf.MoveTowards(_moveBlend, targetMove, dt * 4f);
            _walkRunBlend = Mathf.MoveTowards(_walkRunBlend, targetRun, dt * 3f);

            // Velocidad de reproducción acorde a la velocidad real, para que no "patine".
            float walkRate = Mathf.Clamp(_speed / walkReference, 0.6f, 3.2f);
            float runRate = Mathf.Clamp(_speed / runReference, 0.7f, 1.6f);
            _playables[(int)Role.Walk].SetSpeed(walkRate);
            _playables[(int)Role.Run].SetSpeed(runRate);

            // Agachado (acecho o puerta baja) y arranque errático, solo si el modelo trae esas tomas.
            bool hasStalk = _clips[(int)Role.Stalk] != null, hasErratic = _clips[(int)Role.Erratic] != null;
            float stalkTarget = hasStalk ? Mathf.Max(Stalking ? 1f : 0f, Mathf.Clamp01(Stoop)) : 0f;
            _stalkBlend = Mathf.MoveTowards(_stalkBlend, stalkTarget, dt * 4f);
            _erraticBlend = Mathf.MoveTowards(_erraticBlend, hasErratic && Erratic ? 1f : 0f, dt * 5f);
            // Quieto y agachado casi no se mueve (solo respira); caminando, la toma avanza con el paso.
            _playables[(int)Role.Stalk].SetSpeed(Mathf.Lerp(0.12f, Mathf.Clamp(_speed / Mathf.Max(0.3f, walkReference * 0.6f), 0.5f, 2f), _moveBlend));
            _playables[(int)Role.Erratic].SetSpeed(Mathf.Clamp(0.85f + _speed / walkReference * 0.25f, 0.85f, 1.6f));

            for (int r = 0; r < RoleCount; r++) if (r != (int)Role.Catch) Loop(r);
            Weights();
            ApplyHeadLook(dt);
        }

        void Loop(int r)
        {
            var clip = _clips[r];
            if (clip == null || clip.length <= 0f) return;
            var p = _playables[r];
            double t = p.GetTime();
            if (t > clip.length) p.SetTime(t % clip.length);
        }

        void Weights()
        {
            float c = _catchWeight;
            float e = _erraticBlend * (1f - c);
            float s = _stalkBlend * (1f - c) * (1f - _erraticBlend);
            float rest = (1f - c) * (1f - _erraticBlend) * (1f - _stalkBlend);
            _mixer.SetInputWeight((int)Role.Idle, (1f - _moveBlend) * rest);
            _mixer.SetInputWeight((int)Role.Walk, _moveBlend * rest * (1f - _walkRunBlend));
            _mixer.SetInputWeight((int)Role.Run, _moveBlend * rest * _walkRunBlend);
            _mixer.SetInputWeight((int)Role.Catch, c);
            _mixer.SetInputWeight((int)Role.Stalk, s);
            _mixer.SetInputWeight((int)Role.Erratic, e);
        }

        void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
