using UnityEngine;

namespace Sotano6.Generation
{
    public static partial class SurfaceMaterials
    {
        /// <summary>
        /// Material con cualquier textura de Resources/Sotano6/Textures (recubrimientos, losas, mármol...).
        /// <paramref name="meters"/> es el tamaño de la cara; cada textura cubre 2 × 2 m.
        /// </summary>
        public static Material Textured(string texName, Vector2 meters, Color fallback, float smooth = 0.2f, float gain = 1f)
        {
            var albedo = Tex(texName);
            string key = $"tex_{texName}_{meters.x:0.0}x{meters.y:0.0}_{smooth:0.00}_{gain:0.00}";
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            if (albedo == null)
            {
                m = Core.Placeholder.Mat(key, fallback, smoothness: smooth);
                Cache[key] = m;
                return m;
            }
            m = new Material(Lit) { name = "S6_" + key };
            var tint = new Color(gain, gain, gain, 1f);
            m.color = tint;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            var scale = meters / TextureMeters;
            SetTex(m, "_BaseMap", albedo, scale);
            SetTex(m, "_MainTex", albedo, scale);
            var normal = Tex(texName + "_n");
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", scale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            Cache[key] = m;
            return m;
        }

        /// <summary>Material transparente (vidrio de barandales y canceles, agua de la alberca).</summary>
        public static Material Glass(string key, Color color, float smooth = 0.95f)
        {
            key = "glass_" + key;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Lit) { name = "S6_" + key };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Cache[key] = m;
            return m;
        }
    }
}
