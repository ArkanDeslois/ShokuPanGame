using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>Colores de la marca y de los anillos (planos y nítidos, fuera del estilo pixel).</summary>
    public static class Palette
    {
        public static readonly Color RingFilling = Color.white;
        public static readonly Color RingReady = new Color32(0x4C, 0xD9, 0x64, 0xFF);
        public static readonly Color RingSpoiling = new Color32(0xFF, 0x4D, 0x4D, 0xFF);
        public static readonly Color RingBack = new Color(0.12f, 0.08f, 0.05f, 0.6f);

        public static readonly Color Ink = new Color32(0x3B, 0x24, 0x16, 0xFF);
        public static readonly Color Cream = new Color32(0xFF, 0xF4, 0xDC, 0xFF);
        public static readonly Color Paper = new Color32(0xFD, 0xF6, 0xE3, 0xFF);
        public static readonly Color Orange = new Color32(0xF2, 0x8C, 0x28, 0xFF);
        public static readonly Color OrangeDark = new Color32(0xC9, 0x6A, 0x12, 0xFF);
        public static readonly Color Gold = new Color32(0xF2, 0xB5, 0x44, 0xFF);
        public static readonly Color Wood = new Color32(0xC9, 0x8F, 0x4E, 0xFF);
        public static readonly Color Green = new Color32(0x4C, 0xB0, 0x5C, 0xFF);
        public static readonly Color Red = new Color32(0xD9, 0x53, 0x4F, 0xFF);
        public static readonly Color Gray = new Color32(0x9A, 0x90, 0x80, 0xFF);
        public static readonly Color Disabled = new Color32(0xCF, 0xC6, 0xB4, 0xFF);
        public static readonly Color Dim = new Color(0.1f, 0.06f, 0.03f, 0.7f);
        public static readonly Color Burnt = new Color32(0x3A, 0x2A, 0x22, 0xFF);
        public static readonly Color Calm = new Color32(0x6F, 0xB7, 0xE8, 0xFF);

        static readonly Color[] CustomerTints =
        {
            new Color32(0xBF, 0xE3, 0xFF, 0xFF), new Color32(0xFF, 0xD0, 0xD0, 0xFF),
            new Color32(0xD8, 0xF5, 0xC8, 0xFF), new Color32(0xF5, 0xE1, 0xFF, 0xFF),
            new Color32(0xFF, 0xE9, 0xB8, 0xFF), new Color32(0xC8, 0xF0, 0xEA, 0xFF)
        };

        public static Color CustomerTint(int id)
        {
            return CustomerTints[Mathf.Abs(id) % CustomerTints.Length];
        }

        public static Color FromHex(string hex, Color fallback)
        {
            Color color;
            return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out color) ? color : fallback;
        }

        /// <summary>Color del pan crudo: el de la receta, muy aclarado.</summary>
        public static Color Raw(Color recipe)
        {
            return Color.Lerp(recipe, new Color(1f, 0.97f, 0.88f), 0.7f);
        }

        /// <summary>De verde a rojo según cuánta paciencia queda.</summary>
        public static Color Patience(float fraction)
        {
            if (fraction > 0.5f) return Color.Lerp(Gold, Green, (fraction - 0.5f) * 2f);
            return Color.Lerp(Red, Gold, fraction * 2f);
        }
    }
}
