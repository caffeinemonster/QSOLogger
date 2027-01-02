namespace QsoLogger.App;

/// <summary>
/// Each theme's colours for the world view. The sky is always dark, so these stay bright.
/// To restyle a theme, edit its line: hex RRGGBB values.
/// </summary>
internal sealed record WorldColours(Color Sweep, Color Scope, Color Grid, Color Zones, Color Borders, Color Rings, Color Satellite, Color Hud, Color Home)
{
    private static WorldColours Of(int sweep, int scope, int grid, int zones, int borders, int rings, int satellite,
        int hud = 0xC8DCEB, int home = 0xFF3B30)
    {
        static Color C(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));
        return new(C(sweep), C(scope), C(grid), C(zones), C(borders), C(rings), C(satellite), C(hud), C(home));
    }

    //                                  sweep     scope     lat/long  zones     borders   rings     satellites (readouts, your station)
    public static WorldColours For(Theme theme) => theme.Name switch
    {
        "Daylight" => Of(                0x6FB8FF, 0x9CCBFF, 0xC8DCF0, 0xFFC857, 0xFFFFFF, 0x6FB8FF, 0x7FE0FF),
        "Phosphor" => Of(                0x33FF66, 0x1FB84A, 0x2E8B57, 0xB6FF5C, 0xB8FFC8, 0x33FF66, 0x9DFFB0),
        "Amber CRT" => Of(               0xFFB000, 0xC98A00, 0x9C7420, 0xFFD966, 0xFFE2A8, 0xFF9500, 0xFFD27F),
        "Night red" => Of(               0xFF2A2A, 0xB01818, 0x7A1C1C, 0xD94A4A, 0xE06666, 0xFF2A2A, 0xFF7070),
        // As on real equipment: P1 phosphor radar, oscilloscope graticule, chart-ivory coastlines,
        // amber dial for time, red for transmit, fluorescent cyan for satellites and your station.
        "Technical colours" => Of(       0x39FF6A, 0x2FA457, 0x86A394, 0xFFB000, 0xD8D3C0, 0xFF5347, 0x4FE3C1, 0xE8E4D8, 0x4FE3C1),
        "Cyberpunk" => Of(               0x00F0FF, 0xB45CFF, 0x8A6BD1, 0xFCEE0A, 0x00F0FF, 0xFF4D9D, 0x39FFB6, 0xF4ECFF, 0xFCEE0A),
        "Field camouflage" => Of(        0xA8D65A, 0x7E9A4A, 0x9AA27A, 0xD2B96A, 0xE8E2C6, 0xE08A3C, 0xC9D99A, 0xE8E2C6, 0xD2B96A),
        "Cyberpunk neon" => Of(          0x00F0FF, 0x00B7C7, 0x3FA9B8, 0xFCEE0A, 0x00F0FF, 0xFF2A55, 0xFCEE0A, 0x6DFCF4, 0xFF2A55),
        "High contrast dark" or "High contrast light" =>
                                         Of(0xFFFF00, 0xFFFFFF, 0xC0C0C0, 0xFFB000, 0xFFFFFF, 0xFFFF00, 0x00FFFF, 0xFFFFFF, 0xFFFF00),
        _ => Of(                         0x4DA3FF, 0x6D9FD6, 0xC8DCFF, 0xFFC446, 0xEBF0FA, 0x4DA3FF, 0x7FD4FF)
    };
}
