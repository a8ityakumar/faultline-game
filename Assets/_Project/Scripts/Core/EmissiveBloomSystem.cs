using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Faultline.Core
{
    /// <summary>
    /// Mobile-guaranteed Emissive Bloom halo layer.
    /// Pairs with URP's Post-Processing Bloom Volume so that even in LDR (m_SupportsHDR: 0)
    /// on Android ARM64 GPUs, every anomaly core, conduit gate, crystal, beacon, and emissive
    /// surface radiates a crisp, pulsing additive Gaussian glow halo without heavy full-screen passes.
    /// </summary>
    public class EmissiveBloomSystem : MonoBehaviour
    {
        [SerializeField] private float innerIntensity = 0.55f;
        [SerializeField] private float outerIntensity = 0.24f;
        [SerializeField] private float pulseSpeed = 2.1f;
        [SerializeField] private float pulseAmount = 0.14f;
        [SerializeField] private float scanInterval = 1.0f;

        private struct HaloEntry
        {
            public Transform source;
            public Transform innerHalo;
            public Transform outerHalo;
            public Renderer sourceRenderer;
            public float baseRadius;
            public float phase;
        }

        private readonly List<HaloEntry> _halos = new List<HaloEntry>();
        private readonly HashSet<MeshRenderer> _trackedRenderers = new HashSet<MeshRenderer>();
        private static Texture2D _glowTex;
        private Shader _unlitShader;
        private Camera _cam;
        private float _nextScanTime;

        private static readonly string[] EmissiveNameKeywords =
        {
            "Anchor", "Core", "Crystal", "Conduit", "Gate", "Portal",
            "Beacon", "Orb", "Node", "Lamp", "Glow", "Laser", "Energy",
            "Weakpoint", "Eye", "Visor", "Thruster", "Skybreak"
        };

        private void Start()
        {
            EnsureGlowTexture();
            _unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            _cam = Camera.main;
            ScanAndAttachHalos();
            _nextScanTime = Time.time + scanInterval;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;

            if (Time.time >= _nextScanTime)
            {
                ScanAndAttachHalos();
                _nextScanTime = Time.time + scanInterval;
            }

            if (_cam == null) return;
            Quaternion camRot = _cam.transform.rotation;
            float t = Time.time;

            for (int i = _halos.Count - 1; i >= 0; i--)
            {
                var h = _halos[i];
                if (h.source == null || h.sourceRenderer == null || h.innerHalo == null)
                {
                    if (h.innerHalo != null) Destroy(h.innerHalo.gameObject);
                    if (h.outerHalo != null) Destroy(h.outerHalo.gameObject);
                    _halos.RemoveAt(i);
                    continue;
                }

                bool visible = h.source.gameObject.activeInHierarchy && h.sourceRenderer.enabled;
                if (h.innerHalo.gameObject.activeSelf != visible)
                    h.innerHalo.gameObject.SetActive(visible);
                if (h.outerHalo != null && h.outerHalo.gameObject.activeSelf != visible)
                    h.outerHalo.gameObject.SetActive(visible);

                if (!visible) continue;

                Vector3 center = h.sourceRenderer.bounds.center;
                float pulse = 1f + Mathf.Sin(t * pulseSpeed + h.phase) * pulseAmount;

                h.innerHalo.position = center;
                h.innerHalo.rotation = camRot;
                float innerSize = h.baseRadius * 2.1f * pulse;
                h.innerHalo.localScale = new Vector3(innerSize, innerSize, 1f);

                if (h.outerHalo != null)
                {
                    h.outerHalo.position = center;
                    h.outerHalo.rotation = camRot;
                    float outerSize = h.baseRadius * 4.4f * (0.94f + 0.06f * pulse);
                    h.outerHalo.localScale = new Vector3(outerSize, outerSize, 1f);
                }
            }
        }

        private void ScanAndAttachHalos()
        {
            if (_unlitShader == null) return;

            var renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            foreach (var r in renderers)
            {
                if (r == null || _trackedRenderers.Contains(r)) continue;

                string n = r.gameObject.name;
                // Skip volumetric fog, existing halos, water, and large floor/wall slabs
                if (n.StartsWith("Volumetric_") || n.StartsWith("BloomHalo_") || n.Contains("Water") || n.Contains("Floor") || n.Contains("Wall") || n.Contains("ContactShadow"))
                    continue;

                var b = r.bounds;
                float radius = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z));
                if (radius < 0.08f || radius > 8.5f) continue;

                if (!TryGetEmissiveColor(r, out Color glowCol)) continue;

                _trackedRenderers.Add(r);
                CreateHaloPair(r, radius, glowCol);
            }
        }

        private bool TryGetEmissiveColor(MeshRenderer r, out Color glowCol)
        {
            glowCol = Color.clear;
            var mat = r.sharedMaterial;
            if (mat == null) return false;

            string shaderName = mat.shader != null ? mat.shader.name : string.Empty;
            string goName = r.gameObject.name;

            // 1. Subsurface Scattering anomaly/energy materials always bloom
            if (shaderName.Contains("SubsurfaceScattering") || shaderName.Contains("FaultlineSSS"))
            {
                Color c = mat.HasProperty("_SSSColor") ? mat.GetColor("_SSSColor")
                        : (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.cyan);
                glowCol = EnsureVivid(c);
                return true;
            }

            // 2. Materials with explicit _EmissionColor above threshold
            if (mat.HasProperty("_EmissionColor"))
            {
                Color e = mat.GetColor("_EmissionColor");
                float maxC = Mathf.Max(e.r, Mathf.Max(e.g, e.b));
                if (maxC > 0.25f && e.a > 0.05f)
                {
                    glowCol = EnsureVivid(e / Mathf.Max(1f, maxC));
                    return true;
                }
            }

            // 3. Semantic name match for anomaly / beacon / gate / core objects
            for (int i = 0; i < EmissiveNameKeywords.Length; i++)
            {
                if (goName.IndexOf(EmissiveNameKeywords[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
                    float lum = baseCol.r * 0.3f + baseCol.g * 0.59f + baseCol.b * 0.11f;
                    if (lum > 0.18f)
                    {
                        glowCol = EnsureVivid(baseCol);
                        return true;
                    }
                }
            }

            return false;
        }

        private static Color EnsureVivid(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            s = Mathf.Clamp(s * 1.15f, 0.35f, 1f);
            v = Mathf.Clamp(v, 0.85f, 1f);
            Color vivid = Color.HSVToRGB(h, s, v);
            vivid.a = 1f;
            return vivid;
        }

        private void CreateHaloPair(MeshRenderer sourceRenderer, float radius, Color glowCol)
        {
            float clampedR = Mathf.Clamp(radius, 0.35f, 2.4f);

            Transform inner = CreateQuad($"BloomHalo_Inner_{sourceRenderer.gameObject.name}", glowCol, innerIntensity);
            Transform outer = CreateQuad($"BloomHalo_Outer_{sourceRenderer.gameObject.name}", glowCol, outerIntensity);

            _halos.Add(new HaloEntry
            {
                source = sourceRenderer.transform,
                sourceRenderer = sourceRenderer,
                innerHalo = inner,
                outerHalo = outer,
                baseRadius = clampedR,
                phase = _halos.Count * 0.63f
            });
        }

        private Transform CreateQuad(string objName, Color col, float alpha)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = objName;
            go.transform.SetParent(transform, false);
            var colComp = go.GetComponent<Collider>();
            if (colComp != null) Destroy(colComp);

            var r = go.GetComponent<MeshRenderer>();
            var m = new Material(_unlitShader);
            Color c = new Color(col.r, col.g, col.b, alpha);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", _glowTex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", _glowTex);

            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f); // Additive
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent + 35;

            r.material = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        private static void EnsureGlowTexture()
        {
            if (_glowTex != null) return;
            const int size = 128;
            _glowTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d2 = dx * dx + dy * dy;
                    // Soft Gaussian core + wide atmospheric tail
                    float core = Mathf.Exp(-d2 * 10.5f);
                    float tail = Mathf.Exp(-d2 * 3.2f) * 0.45f;
                    float edge = Mathf.Clamp01(1f - Mathf.Sqrt(d2));
                    float a = Mathf.Clamp01((core + tail) * edge);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            _glowTex.SetPixels(pixels);
            _glowTex.Apply(false, true);
        }
    }
}
