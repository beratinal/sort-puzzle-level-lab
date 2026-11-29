using UnityEngine;

namespace SortPuzzle.Runtime
{
    /// <summary>
    /// Colorblind-friendly car colors (Okabe-Ito based). Every color is paired with a symbol,
    /// so identity never depends on color alone.
    /// </summary>
    public static class Palette
    {
        private static readonly Color32[] Cars =
        {
            new Color32(0x00, 0x72, 0xB2, 0xFF), // 0 blue      - circle
            new Color32(0xE6, 0x9F, 0x00, 0xFF), // 1 orange    - square
            new Color32(0x00, 0x9E, 0x73, 0xFF), // 2 green     - triangle
            new Color32(0xD5, 0x5E, 0x00, 0xFF), // 3 vermilion - diamond
            new Color32(0x56, 0xB4, 0xE9, 0xFF), // 4 sky blue  - plus
            new Color32(0xF0, 0xE4, 0x42, 0xFF), // 5 yellow    - cross
            new Color32(0xCC, 0x79, 0xA7, 0xFF), // 6 pink      - ring
            new Color32(0xE8, 0xE8, 0xE8, 0xFF), // 7 white     - hexagon
        };

        public static int CarColorCount => Cars.Length;

        public static Color Car(int index) => Cars[index % Cars.Length];

        /// <summary>Dark symbol on light cars, white symbol on dark cars.</summary>
        public static Color SymbolTint(int index)
        {
            Color c = Car(index);
            float luminance = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            return luminance > 0.5f ? new Color(0.09f, 0.1f, 0.13f, 0.85f) : new Color(1f, 1f, 1f, 0.9f);
        }

        public static readonly Color Background = Hex(0x171A21);
        public static readonly Color Lane = Hex(0x2A2F3A);
        public static readonly Color LaneSelected = Hex(0x3D4555);
        public static readonly Color Panel = Hex(0x222733);
        public static readonly Color Card = Hex(0x2C3240);
        public static readonly Color Button = Hex(0x3A4254);
        public static readonly Color Accent = Hex(0x2F80ED);
        public static readonly Color Text = Hex(0xF2F3F5);
        public static readonly Color TextMuted = Hex(0xA3A9B6);
        public static readonly Color StarOn = Hex(0xFFC845);
        public static readonly Color StarOff = Hex(0x3A3F4B);
        public static readonly Color Spike = Hex(0xFF8A3D);

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);
    }
}
