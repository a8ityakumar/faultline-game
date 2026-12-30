using UnityEngine;

namespace Faultline.World
{
    /// <summary>
    /// Mobile-friendly real-time planar reflection camera rendering a 512x512 RenderTexture
    /// mirrored across this horizontal surface plane (Level 3 water & damp Atrium/Vault floors).
    /// </summary>
    public class PlanarReflection : MonoBehaviour
    {
        [SerializeField] private int textureSize = 512;
        [SerializeField] private float clipPlaneOffset = 0.05f;
        [SerializeField] private LayerMask reflectLayers = ~0;

        private Camera _reflCam;
        private RenderTexture _reflTex;
        private Renderer _renderer;
        private Material _runtimeMat;
        private static bool _isRendering;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null) _runtimeMat = _renderer.material;

            _reflTex = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32)
            {
                name = $"PlanarRefl_{name}",
                filterMode = FilterMode.Bilinear,
                useMipMap = false
            };

            GameObject camGo = new GameObject($"ReflectionCam_{name}")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            _reflCam = camGo.AddComponent<Camera>();
            _reflCam.enabled = false;
            _reflCam.cullingMask = reflectLayers;
            _reflCam.targetTexture = _reflTex;
            _reflCam.clearFlags = CameraClearFlags.SolidColor;

            if (_runtimeMat != null && _runtimeMat.HasProperty("_ReflectionTex"))
            {
                _runtimeMat.SetTexture("_ReflectionTex", _reflTex);
            }
        }

        private void LateUpdate()
        {
            if (_isRendering || _reflCam == null || _renderer == null || !_renderer.isVisible)
                return;

            Camera src = Camera.main;
            if (src == null) return;

            _isRendering = true;
            try
            {
                _reflCam.fieldOfView = src.fieldOfView;
                _reflCam.aspect = src.aspect;
                _reflCam.nearClipPlane = src.nearClipPlane;
                _reflCam.farClipPlane = src.farClipPlane;
                _reflCam.backgroundColor = src.backgroundColor;

                // Mirror camera position & orientation across horizontal plane y = planeY
                float planeY = transform.position.y + clipPlaneOffset;
                Vector3 srcPos = src.transform.position;
                Vector3 mirPos = new Vector3(srcPos.x, 2f * planeY - srcPos.y, srcPos.z);

                Vector3 srcFwd = src.transform.forward;
                Vector3 mirFwd = new Vector3(srcFwd.x, -srcFwd.y, srcFwd.z);
                Vector3 srcUp = src.transform.up;
                Vector3 mirUp = new Vector3(srcUp.x, -srcUp.y, srcUp.z);

                _reflCam.transform.position = mirPos;
                _reflCam.transform.rotation = Quaternion.LookRotation(mirFwd, mirUp);

                // Hide self during capture to avoid recursion
                _renderer.enabled = false;
                _reflCam.Render();
                _renderer.enabled = true;
            }
            finally
            {
                _isRendering = false;
            }
        }

        private void OnDestroy()
        {
            if (_reflCam != null) Destroy(_reflCam.gameObject);
            if (_reflTex != null)
            {
                _reflTex.Release();
                Destroy(_reflTex);
            }
        }
    }
}
