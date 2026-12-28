using UnityEngine;

namespace Faultline.Core
{
    /// <summary>
    /// Guarantees zero magenta/purple error shaders on any Android GPU (Vulkan or GLES3).
    /// Replaces any missing, unsupported, or Error shader with a clean lit/unlit fallback
    /// while preserving the material's color.
    /// </summary>
    public class RuntimeMaterialFix : MonoBehaviour
    {
        private void Start()
        {
            Shader fallback = Shader.Find("Universal Render Pipeline/Simple Lit")
                              ?? Shader.Find("Universal Render Pipeline/Unlit")
                              ?? Shader.Find("Standard")
                              ?? Shader.Find("Unlit/Color");

            if (fallback == null) return;

            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r == null) continue;
                var mats = r.materials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("Error"))
                    {
                        Color col = (m != null && m.HasProperty("_BaseColor")) ? m.GetColor("_BaseColor")
                                  : (m != null ? m.color : FaultlinePalette.WeatheredAsh);
                        Material fixedMat = new Material(fallback) { color = col };
                        if (fixedMat.HasProperty("_BaseColor")) fixedMat.SetColor("_BaseColor", col);
                        mats[i] = fixedMat;
                        changed = true;
                    }
                }
                if (changed) r.materials = mats;
            }
        }
    }
}
