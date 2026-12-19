using System;
using System.Globalization;

namespace Census.Core.Data
{
    /// <summary>Turns "#RRGGBB" from the data files into a 0xRRGGBB number.</summary>
    public static class ColorParser
    {
        /// <summary>Accepts "#BBF26D" or "BBF26D", upper or lower case. Throws FormatException otherwise.</summary>
        public static int Parse(string text)
        {
            if (TryParse(text, out var color))
                return color;
            throw new FormatException($"'{text}' is not a colour in the form #RRGGBB.");
        }

        public static bool TryParse(string text, out int color)
        {
            color = 0;
            if (string.IsNullOrEmpty(text))
                return false;

            var hex = text.StartsWith("#", StringComparison.Ordinal) ? text.Substring(1) : text;
            if (hex.Length != 6)
                return false;

            return int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out color);
        }
    }
}
