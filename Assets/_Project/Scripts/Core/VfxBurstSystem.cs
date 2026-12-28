using System.Collections;
using UnityEngine;
using Faultline.Core;

namespace Faultline.Core
{
    /// <summary>
    /// Zero-dependency procedural VFX burst helper for supernatural abilities and impacts.
    /// Spawns lightweight expanding URP-lit energy rings and fades them out cleanly.
    /// </summary>
    public class VfxBurstSystem : MonoBehaviour
    {
        public static VfxBurstSystem Instance { get; private set; }

        private Shader _shader;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                      ?? Shader.Find("Universal Render Pipeline/Unlit")
                      ?? Shader.Find("Standard");
        }

        public void SpawnShockwave(Vector3 position, Color color, float maxScale = 7.5f, float duration = 0.36f)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "VFX_Shockwave";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = position + Vector3.up * 0.15f;
            ring.transform.localScale = new Vector3(0.4f, 0.08f, 0.4f);

            var r = ring.GetComponent<MeshRenderer>();
            if (r != null && _shader != null)
            {
                r.material = new Material(_shader) { color = color };
            }

            StartCoroutine(AnimateRing(ring, maxScale, duration));
        }

        public void SpawnImpactFlash(Vector3 position, Color color, float size = 0.9f, float duration = 0.18f)
        {
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "VFX_Impact";
            Destroy(flash.GetComponent<Collider>());
            flash.transform.position = position;
            flash.transform.localScale = Vector3.one * (size * 0.35f);

            var r = flash.GetComponent<MeshRenderer>();
            if (r != null && _shader != null)
            {
                r.material = new Material(_shader) { color = color };
            }

            StartCoroutine(AnimateFlash(flash, size, duration));
        }

        private static IEnumerator AnimateRing(GameObject go, float maxScale, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && go != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);
                float s = Mathf.Lerp(0.4f, maxScale * 2f, ease);
                float h = Mathf.Lerp(0.14f, 0.01f, t);
                go.transform.localScale = new Vector3(s, h, s);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private static IEnumerator AnimateFlash(GameObject go, float maxScale, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && go != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = Mathf.Lerp(maxScale * 0.35f, maxScale * 1.4f, t);
                go.transform.localScale = Vector3.one * s;
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
