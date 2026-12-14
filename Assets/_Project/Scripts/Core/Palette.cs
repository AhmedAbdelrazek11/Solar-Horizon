using UnityEngine;

/// <summary>
/// Single source of truth for the Solar System Explorer color palette.
/// Style: Cinematic NASA-realistic — deep blacks, cool steel glass panels, warm solar gold, crisp cyan telemetry.
/// </summary>
public static class Palette
{
    public static readonly Color VoidBlack = Hex("#05070D");
    public static readonly Color PanelBg = Hex("#0B111E", 0.84f);
    public static readonly Color PanelBgSolid = Hex("#0B111E", 0.96f);
    public static readonly Color PanelBorder = Hex("#2A4365", 0.90f);
    public static readonly Color TextPrimary = Hex("#EDF2F7");
    public static readonly Color TextMuted = Hex("#8FA3BF");
    public static readonly Color AccentCyan = Hex("#38BDF8");
    public static readonly Color AccentAmber = Hex("#F5A623");
    public static readonly Color SunGold = Hex("#FFE2A8");
    public static readonly Color SuccessGreen = Hex("#34D399");
    public static readonly Color WarningRed = Hex("#F87171");

    // Ambient space bounce colors (Trilight)
    public static readonly Color AmbientSky = Hex("#182338");
    public static readonly Color AmbientEquator = Hex("#0E1524");
    public static readonly Color AmbientGround = Hex("#070A12");
    public static readonly Color SunLightTint = Hex("#FFF1D6");

    static Color Hex(string hex, float alpha = 1f)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
        {
            c.a = alpha;
            return c;
        }
        return new Color(1f, 1f, 1f, alpha);
    }
}
