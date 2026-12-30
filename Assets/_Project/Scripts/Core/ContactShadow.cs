using UnityEngine;

namespace Faultline.Core
{
    /// <summary>
    /// Grounded contact-shadow AO disc projected beneath characters and enemies.
    /// Zero-cost mobile ambient occlusion that plants every entity cleanly into the world.
    /// </summary>
    public class ContactShadow : MonoBehaviour
    {
        [SerializeField] private float baseSize = 1.6f;
        [SerializeField] private float maxRayDistance = 12f;
        [SerializeField] private LayerMask groundMask = ~0;

        private Transform _shadowTr;
        private Renderer _shadowRenderer;
        private static Texture2D _cachedTex;

        private void Awake()
        {
            BuildShadow();
        }

        private void LateUpdate()
        {
            if (_shadowTr == null) return;

            Vector3 origin = transform.position + Vector3.up * 0.5f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxRayDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                _shadowTr.gameObject.SetActive(true);
                _shadowTr.position = hit.point + hit.normal * 0.04f;
                // Unity Quad faces -Z by default, so map Vector3.back -> hit.normal to lie flat
                _shadowTr.rotation = Quaternion.FromToRotation(Vector3.back, hit.normal);
                float distNorm = Mathf.Clamp01(hit.distance / maxRayDistance);
                float scale = baseSize * Mathf.Lerp(1.0f, 0.45f, distNorm);
                _shadowTr.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                _shadowTr.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_shadowTr != null) Destroy(_shadowTr.gameObject);
        }

        public void SetBaseSize(float size) => baseSize = size;

        private void BuildShadow()
        {
            if (_cachedTex == null)
            {
                _cachedTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                {
                    for (int x = 0; x < 64; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 30f;
                        float a = Mathf.Clamp01(1f - d);
                        float smooth = a * a * (3f - 2f * a) * 0.65f;
                        _cachedTex.SetPixel(x, y, new Color(0.03f, 0.04f, 0.06f, smooth));
                    }
                }
                _cachedTex.Apply();
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = $"AO_Shadow_{name}";
            Destroy(go.GetComponent<Collider>());
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            _shadowRenderer = go.GetComponent<MeshRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            Material m = new Material(shader) { mainTexture = _cachedTex };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", _cachedTex);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // Transparent
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.renderQueue = 3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _shadowRenderer.material = m;
            _shadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _shadowRenderer.receiveShadows = false;

            _shadowTr = go.transform;
        }
    }
}
