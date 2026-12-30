using System.Globalization;

namespace DrSounds.WFC
{
    public abstract partial class WFCApp
    {
        // Like an aspect, but not one, so that an application without preferences gets no Tools menu.
        private const string SkinId = "WFC.Skin";

        private bool skinRestored;

        /// <summary>Uses the colors that the user has saved, which replace those that the application has set.</summary>
        private void RestoreSkin()
        {
            if (skinRestored)
                return;
            skinRestored = true;
            string? tint = PreferenceStore.GetValue(SkinId, nameof(WFCSkin.Tint));
            string? accent = PreferenceStore.GetValue(SkinId, nameof(WFCSkin.Accent));
            if (tint is not null || accent is not null)
                WFCVisualManager.SetSkin(new WFCSkin(Parse(tint), Parse(accent)));
        }

        /// <summary>Saves the colors, also that the user wants none.</summary>
        internal void SaveSkin(WFCSkin? skin)
        {
            PreferenceStore.SetValue(SkinId, nameof(WFCSkin.Tint), Format(skin?.Tint ?? Color.Empty));
            PreferenceStore.SetValue(SkinId, nameof(WFCSkin.Accent), Format(skin?.Accent ?? Color.Empty));
        }

        /// <summary>Writes a color as in HTML, or an empty string.</summary>
        internal static string Format(Color color) => color.IsEmpty ? "" : $"#{color.R:X2}{color.G:X2}{color.B:X2}";

        private static Color Parse(string? text) => text is ['#', .. { Length: 6 } digits]
            && int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb)
            ? WFCGradient.Rgb(rgb)
            : Color.Empty;
    }
}
