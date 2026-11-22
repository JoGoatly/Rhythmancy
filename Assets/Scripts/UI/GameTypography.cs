using System;
using TMPro;
using UnityEngine;

namespace RhythmWitchClone.UI
{
    /// <summary>Shared typography for authored and dynamically created game text.</summary>
    public static class GameTypography
    {
        private static TMP_FontAsset heading;
        private static TMP_FontAsset body;
        public static TMP_FontAsset Heading => heading != null ? heading : (heading = Resources.Load<TMP_FontAsset>("Typography/Fredoka SDF"));
        public static TMP_FontAsset Body => body != null ? body : (body = Resources.Load<TMP_FontAsset>("Typography/Baloo2 SDF"));

        public static bool IsHeading(string name)
        {
            return name.IndexOf("heading", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("header", StringComparison.OrdinalIgnoreCase) >= 0
                || name.EndsWith("Title", StringComparison.OrdinalIgnoreCase)
                || name == "PlaceholderText" || name == "WinText"
                || name == "SPIELZIEL" || name == "STEUERUNG" || name == "KAMPF"
                || name == "FÄHIGKEITEN" || name == "WELLEN";
        }

        public static TMP_FontAsset ForName(string name) => IsHeading(name) ? Heading : Body;
    }
}
