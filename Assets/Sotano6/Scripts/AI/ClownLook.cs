using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Materiales de los payasos con rig. Por cada material del modelo busca en
    /// Resources/Sotano6/Clowns/Tex las texturas &lt;material&gt;_a (color), _n (normales),
    /// _e (brillo propio) y _ms (metal y suavidad), y arma un material URP Lit con ellas.
    /// Un material sin texturas cuyo nombre diga "emissive" brilla en su propio color (ojos).
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class ClownLook
    {
        static Dictionary<string, Material> _cache;
        static Shader _lit;

        public static void Apply(GameObject model)
        {
            if (_cache == null) _cache = new Dictionary<string, Material>();
            if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit");
            if (_lit == null) return;

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var m = Get(mats[i]);
                    if (m == null || m == mats[i]) continue;
                    mats[i] = m;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        static Material Get(Material source)
        {
            string key = source.name.Replace(" (Instance)", "");
            if (_cache.TryGetValue(key, out var cached)) return cached;

            var albedo = Tex(key + "_a");
            Material m = null;
            if (albedo != null)
            {
                m = new Material(_lit) { name = "S6_payaso_" + key };
                m.SetTexture("_BaseMap", albedo);
                m.SetColor("_BaseColor", Color.white);
                if (key.ToLowerInvariant().Contains("hair"))
                {
                    // Pelo en tarjetas: la transparencia viene en el alfa del color. Sin esto sale como un bloque sólido.
                    m.SetFloat("_AlphaClip", 1f);
                    m.SetFloat("_Cutoff", 0.4f);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.SetFloat("_Cull", 0f);
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
                var normal = Tex(key + "_n");
                if (normal != null)
                {
                    m.SetTexture("_BumpMap", normal);
                    m.SetFloat("_BumpScale", 1f);
                    m.EnableKeyword("_NORMALMAP");
                }
                var ms = Tex(key + "_ms");
                if (ms != null)
                {
                    m.SetTexture("_MetallicGlossMap", ms);
                    m.SetFloat("_Smoothness", 1f);
                    m.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                else
                {
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", 0.25f);
                }
                var emission = Tex(key + "_e");
                if (emission != null)
                {
                    m.SetTexture("_EmissionMap", emission);
                    m.SetColor("_EmissionColor", Color.white * 1.5f);
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                }
            }
            else if (key.ToLowerInvariant().Contains("emissive"))
            {
                // Ojos que brillan en la oscuridad.
                var c = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
                if (c.maxColorComponent < 0.05f) c = Color.red;
                m = new Material(_lit) { name = "S6_payaso_" + key };
                m.SetColor("_BaseColor", c);
                m.SetColor("_EmissionColor", c * 3f);
                m.EnableKeyword("_EMISSION");
            }
            _cache[key] = m;
            return m;
        }

        static Texture2D Tex(string name) => Resources.Load<Texture2D>("Sotano6/Clowns/Tex/" + name);
    }
}
