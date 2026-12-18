using System.Collections.Generic;
using Sotano6.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>
    /// Materiales con textura de cada escenario (paredes, suelo y techo) y materiales de efectos.
    /// Las texturas se cargan de Resources/Sotano6/Textures/&lt;nombre&gt; y &lt;nombre&gt;_n (normal).
    /// Si una textura no está, se usa el color liso del escenario.
    /// Cada textura cubre 2 × 2 m del mundo.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class SurfaceMaterials
    {
        public const float TextureMeters = 2f;

        public enum Surface { Wall, Floor, Ceiling }

        struct Set
        {
            public string wall, floor, ceiling;
            public float wallSmooth, floorSmooth, gain;
            /// <param name="g">Multiplica el color de la textura: los escenarios de colores oscuros (rojo del hotel) lo necesitan para leerse.</param>
            public Set(string w, string f, string c, float ws = 0.15f, float fs = 0.25f, float g = 1f)
            {
                wall = w; floor = f; ceiling = c; wallSmooth = ws; floorSmooth = fs; gain = g;
            }
        }

        static readonly Dictionary<string, Set> Sets = new Dictionary<string, Set>
        {
            // La casa de Fede como es de verdad: muros blancos, porcelanato gris abajo y duela de encino arriba.
            { "casa", new Set("fede_wall", "fede_porcelain", "fede_ceiling", 0.15f, 0.55f) },
            { "fede_baja", new Set("fede_wall", "fede_porcelain", "fede_ceiling", 0.15f, 0.55f) },
            { "fede_alta", new Set("fede_wall", "fede_oak", "fede_ceiling", 0.15f, 0.4f) },
            { "fede_azotea", new Set("fede_wall", "red_roof", "fede_ceiling", 0.1f, 0.3f) },
            { "fede_patio", new Set("brick_grid", "lawn", "fede_ceiling", 0.1f, 0.05f) },
            { "fede_sotano", new Set("concrete_wall", "mud_floor", "concrete_wall", 0.1f, 0.3f) },
            { "backrooms", new Set("backrooms_wallpaper", "backrooms_carpet", "ceiling_tiles", 0.1f, 0.05f, 1.15f) },
            { "piscinas", new Set("pool_tile", "pool_tile", "pool_tile", 0.6f, 0.7f, 1.1f) },
            { "sotano", new Set("concrete_wall", "concrete_floor", "ceiling_tiles", 0.1f, 0.3f) },
            { "tuneles", new Set("brick", "mud_floor", "concrete_wall", 0.2f, 0.45f) },
            // Sótano 6 del hospital DMD: muros azul petróleo gastados con franja clara (videos "Bajamos al Sótano 6").
            { "hospital", new Set("hospital_teal", "checker_floor", "ceiling_tiles", 0.3f, 0.5f) },
            { "edificio", new Set("plaster_cracked", "concrete_floor", "ceiling_tiles", 0.08f, 0.25f) },
            { "hotel", new Set("hotel_wallpaper", "hotel_carpet", "plaster_ceiling", 0.12f, 0.05f, 1.9f) },
            { "alfa", new Set("metal_panels", "concrete_floor", "metal_panels", 0.45f, 0.35f) },
            { "templo", new Set("tent_stripes", "wood_floor", "tent_stripes", 0.05f, 0.35f, 1.4f) },
            { "show", new Set("acoustic_panels", "stage_floor", "acoustic_panels", 0.05f, 0.8f, 1.3f) },
        };

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> TexCache = new Dictionary<string, Texture2D>();
        static Shader _lit, _fx;
        static Material _fxRef;
        static Texture2D _soft;
        const string FxRefPath = "Sotano6/ShaderRefs/fx_additive";

        static Shader Lit
        {
            get
            {
                if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Standard");
                return _lit;
            }
        }

        static Shader Fx
        {
            get
            {
                if (_fx == null) _fx = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (_fx == null) _fx = Shader.Find("Sprites/Default");
                return _fx;
            }
        }

        static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (TexCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Sotano6/Textures/" + name);
            TexCache[name] = t;
            return t;
        }

        /// <summary>Material de una superficie. <paramref name="meters"/> es el tamaño (ancho, alto) de la cara visible.</summary>
        public static Material Get(ScenarioDefinition s, Surface surface, Vector2 meters, Color fallback)
        {
            Sets.TryGetValue(s.id, out var set);
            string texName = surface == Surface.Wall ? set.wall : surface == Surface.Floor ? set.floor : set.ceiling;
            var albedo = Tex(texName);
            float smooth = surface == Surface.Floor ? set.floorSmooth : surface == Surface.Wall ? set.wallSmooth : 0.05f;
            string key = $"{s.id}_{surface}_{meters.x:0.0}x{meters.y:0.0}_{(albedo != null ? texName : "liso")}";
            if (Cache.TryGetValue(key, out var m) && m != null) return m;

            if (albedo == null)
            {
                m = Placeholder.Mat(key, fallback, smoothness: smooth);
            }
            else
            {
                float gain = set.gain <= 0f ? 1f : set.gain;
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
                    if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1f);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
                // Suelos mojados y brillantes reflejan las lámparas; el resto no necesita reflejos.
                if (smooth < 0.3f && m.HasProperty("_EnvironmentReflections"))
                {
                    m.SetFloat("_EnvironmentReflections", 0f);
                    m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                }
            }
            Cache[key] = m;
            return m;
        }

        static void SetTex(Material m, string prop, Texture tex, Vector2 scale)
        {
            if (!m.HasProperty(prop)) return;
            m.SetTexture(prop, tex);
            m.SetTextureScale(prop, scale);
        }

        /// <summary>Material aditivo y transparente para conos de luz y polvo (no recibe luz, sombra ni niebla extra).</summary>
        public static Material Additive(string key, Color color, Texture tex = null)
        {
            key = "fx_" + key;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            // Se copia de un material guardado (Resources/Sotano6/ShaderRefs/fx_additive) para que la variante
            // transparente/aditiva del shader entre en la compilación: en web, sin un material que la use, se
            // despojaba y los conos y el polvo salían opacos y sin textura.
            if (_fxRef == null) _fxRef = Resources.Load<Material>(FxRefPath);
            m = _fxRef != null ? new Material(_fxRef) { name = "S6_" + key } : new Material(Fx) { name = "S6_" + key };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                m.mainTexture = tex;
            }
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_BLENDMODE_ADD");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Cache[key] = m;
            return m;
        }

        /// <summary>Círculo difuminado (para motas de polvo).</summary>
        public static Texture2D SoftDot
        {
            get
            {
                if (_soft != null) return _soft;
                const int n = 32;
                _soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "S6_SoftDot", wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                        float a = Mathf.Clamp01(1f - d);
                        _soft.SetPixel(x, y, new Color(1, 1, 1, a * a));
                    }
                _soft.Apply();
                return _soft;
            }
        }

        /// <summary>Cono abierto con transparencia que se desvanece hacia abajo (luz "volumétrica" barata).</summary>
        public static Mesh LightCone(float topRadius, float bottomRadius, float height, int sides = 16)
        {
            var mesh = new Mesh { name = "S6_LightCone" };
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(dir * topRadius);
                colors.Add(new Color(1, 1, 1, 1));
                verts.Add(dir * bottomRadius + Vector3.down * height);
                colors.Add(new Color(1, 1, 1, 0));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                // Las dos caras, para verse desde dentro y desde fuera.
                tris.AddRange(new[] { a, c, b, b, c, d, a, b, c, b, d, c });
            }
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
