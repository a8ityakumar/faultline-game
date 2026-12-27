using UnityEngine;

namespace Faultline.Core
{
    /// <summary>
    /// Single source of truth for FAULTLINE's brutalist sci-fi art bible color palette.
    /// Matches docs/GDD.md and the Blender procedural material definitions.
    /// </summary>
    public static class FaultlinePalette
    {
        public static readonly Color ConcreteVoid = Hex("#14181F");
        public static readonly Color BrutalistSlate = Hex("#2A303B");
        public static readonly Color WeatheredAsh = Hex("#4A5260");
        public static readonly Color ResonanceAmber = Hex("#F2A65A");
        public static readonly Color FaultCrimson = Hex("#E63946");
        public static readonly Color ConduitCyan = Hex("#38BDF8");
        public static readonly Color PureOffWhite = Hex("#F1F5F9");

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }
    }
}
