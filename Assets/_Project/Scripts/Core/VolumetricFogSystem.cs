using UnityEngine;
using UnityEngine.Rendering;

namespace Faultline.Core
{
    /// <summary>
    /// Mobile-friendly Control-inspired Volumetric Fog & God-Ray Light Shaft system.
    /// Spawns gently drifting additive volumetric light beams + low-lying ground mist
    /// layers tuned per level, and breathes exponential fog density subtly with time.
    /// </summary>
    public class VolumetricFogSystem : MonoBehaviour
    {
        [SerializeField] private Color beamColor = new Color(0.95f, 0.65f, 0.35f, 0.08f);
        [SerializeField] private Color mistColor = new Color(0.20f, 0.25f, 0.32f, 0.14f);
        [SerializeField] private float baseFogDensity = 0.0095f;
        [SerializeField] private int beamCount = 6;
        [SerializeField] private int mistLayerCount = 3;
        [SerializeField] private float beamBaseHeight = 0f;
        [SerializeField] private float centerZ = 6f;
        [SerializeField] private Vector3 beamTiltEuler = new Vector3(18f, -24f, 12f);

        private Transform[] _beams;
        private Vector3[] _beamOrigins;
        private Transform[] _mistLayers;
        private float[] _mistSpeeds;
        private Material _beamMat;
        private Material _mistMat;
        private static Texture2D _beamTex;
        private static Texture2D _mistTex;

        public void Configure(Color lightBeamCol, Color groundMistCol, float fogDensity, float baseY, float focusZ)
        {
            beamColor = lightBeamCol;
            mistColor = groundMistCol;
            baseFogDensity = fogDensity;
            beamBaseHeight = baseY;
            centerZ = focusZ;
        }

        private void Start()
        {
            EnsureTextures();
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            _beamMat = CreateAdditiveMat(unlit, _beamTex, beamColor);
            _mistMat = CreateAlphaMat(unlit, _mistTex, mistColor);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = baseFogDensity;

            BuildLightShafts();
            BuildGroundMist();
        }

        private void Update()
        {
            float t = Time.time;
            // Subtle breathing volumetric haze
            RenderSettings.fogDensity = baseFogDensity * (1f + Mathf.Sin(t * 0.35f) * 0.12f);

            if (_beams != null)
            {
                for (int i = 0; i < _beams.Length; i++)
                {
                    if (_beams[i] == null) continue;
                    float sway = Mathf.Sin(t * 0.3f + i * 1.4f) * 0.85f;
                    _beams[i].position = _beamOrigins[i] + new Vector3(sway, 0f, Mathf.Cos(t * 0.25f + i) * 0.55f);
                }
            }

            if (_mistLayers != null)
            {
                for (int i = 0; i < _mistLayers.Length; i++)
                {
                    if (_mistLayers[i] == null) continue;
                    _mistLayers[i].Rotate(0f, _mistSpeeds[i] * Time.deltaTime, 0f, Space.World);
                }
            }
        }

        private void BuildLightShafts()
        {
            _beams = new Transform[beamCount];
            _beamOrigins = new Vector3[beamCount];
            for (int i = 0; i < beamCount; i++)
            {
                float angle = (i / (float)beamCount) * Mathf.PI * 2f;
                float radius = 14f + (i % 2) * 10f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, beamBaseHeight + 16f, centerZ + Mathf.Sin(angle) * radius);

                GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.name = $"Volumetric_Beam_{i + 1}";
                shaft.transform.SetParent(transform, false);
                Destroy(shaft.GetComponent<Collider>());
                shaft.transform.position = pos;
                shaft.transform.rotation = Quaternion.Euler(beamTiltEuler);
                float width = 4.2f + (i % 3) * 1.6f;
                shaft.transform.localScale = new Vector3(width, 20f, width);

                var r = shaft.GetComponent<MeshRenderer>();
                r.material = _beamMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;

                _beams[i] = shaft.transform;
                _beamOrigins[i] = pos;
            }
        }

        private void BuildGroundMist()
        {
            _mistLayers = new Transform[mistLayerCount];
            _mistSpeeds = new float[mistLayerCount];
            for (int i = 0; i < mistLayerCount; i++)
            {
                GameObject mist = GameObject.CreatePrimitive(PrimitiveType.Quad);
                mist.name = $"Volumetric_Mist_{i + 1}";
                mist.transform.SetParent(transform, false);
                Destroy(mist.GetComponent<Collider>());
                mist.transform.position = new Vector3(0f, beamBaseHeight + 0.65f + i * 1.35f, centerZ);
                mist.transform.rotation = Quaternion.Euler(90f, i * 45f, 0f);
                float sz = 78f + i * 14f;
                mist.transform.localScale = new Vector3(sz, sz, 1f);

                var r = mist.GetComponent<MeshRenderer>();
                r.material = _mistMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;

                _mistLayers[i] = mist.transform;
                _mistSpeeds[i] = (i % 2 == 0 ? 1f : -1f) * (1.2f + i * 0.45f);
            }
        }

        private static void EnsureTextures()
        {
            if (_beamTex == null)
            {
                _beamTex = new Texture2D(32, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                {
                    float v = y / 63f;
                    float vertFade = Mathf.Sin(v * Mathf.PI); // soft fade top & bottom
                    for (int x = 0; x < 32; x++)
                    {
                        _beamTex.SetPixel(x, y, new Color(1f, 1f, 1f, vertFade * vertFade));
                    }
                }
                _beamTex.Apply();
            }

            if (_mistTex == null)
            {
                _mistTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                {
                    for (int x = 0; x < 64; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                        float radial = Mathf.Clamp01(1f - d);
                        float n = Mathf.PerlinNoise(x * 0.14f, y * 0.14f);
                        float a = radial * radial * (0.45f + 0.55f * n);
                        _mistTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                _mistTex.Apply();
            }
        }

        private static Material CreateAdditiveMat(Shader shader, Texture2D tex, Color col)
        {
            Material m = new Material(shader) { color = col, mainTexture = tex };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.renderQueue = 3100;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            return m;
        }

        private static Material CreateAlphaMat(Shader shader, Texture2D tex, Color col)
        {
            Material m = new Material(shader) { color = col, mainTexture = tex };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.renderQueue = 3050;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            return m;
        }
    }
}
