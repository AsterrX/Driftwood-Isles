using Raylib_cs;

namespace Driftwood;

/// <summary>Color helpers and the shared cozy palette.</summary>
public static class Pal
{
    public static Color Hex(string h, int a = 255)
    {
        h = h.TrimStart('#');
        return new Color(Convert.ToInt32(h.Substring(0, 2), 16), Convert.ToInt32(h.Substring(2, 2), 16),
            Convert.ToInt32(h.Substring(4, 2), 16), a);
    }

    public static Color Rgb(int r, int g, int b, int a = 255) =>
        new Color(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255), Math.Clamp(a, 0, 255));

    public static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t), (int)(a.A + (b.A - a.A) * t));
    }

    public static Color Shade(Color c, float f) => Rgb((int)(c.R * f), (int)(c.G * f), (int)(c.B * f), c.A);
    public static Color A(Color c, int a) => new Color(c.R, c.G, c.B, Math.Clamp(a, 0, 255));
    public static Color A(Color c, float a) => new Color(c.R, c.G, c.B, (int)Math.Clamp(a * 255, 0, 255));
    public static float Lum(Color c) => (0.3f * c.R + 0.59f * c.G + 0.11f * c.B) / 255f;

    public static Color HSV(float h, float s, float v)
    {
        h = ((h % 1f) + 1f) % 1f * 6f;
        int i = (int)h; float f = h - i;
        float p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        float r, g, b;
        switch (i)
        {
            case 0: r = v; g = t; b = p; break;
            case 1: r = q; g = v; b = p; break;
            case 2: r = p; g = v; b = t; break;
            case 3: r = p; g = q; b = v; break;
            case 4: r = t; g = p; b = v; break;
            default: r = v; g = p; b = q; break;
        }
        return new Color((int)(r * 255), (int)(g * 255), (int)(b * 255), 255);
    }

    public static readonly Color Outline = Hex("2b2135");
    public static readonly Color Ink = Hex("4a3026");
    public static readonly Color InkLight = Hex("80604a");
    public static readonly Color Paper = Hex("f6ecd4");
    public static readonly Color PaperLight = Hex("fffaec");
    public static readonly Color PaperDark = Hex("e6d5b0");
    public static readonly Color Wood = Hex("a3704a");
    public static readonly Color WoodDark = Hex("623e28");
    public static readonly Color Hull = Hex("2f6570");        // weathered teal boat paint: frames, ribbons, picked tabs
    public static readonly Color HullDark = Hex("1f4550");
    public static readonly Color HullLight = Hex("5b9a9c");
    public static readonly Color Rope = Hex("e2c48e");
    public static readonly Color RopeDark = Hex("a67c4c");
    public static readonly Color Deep = Hex("1d3442");        // dark see-through panels over the world
    public static readonly Color White = Hex("fffaf0");
    public static readonly Color Gold = Hex("ffcd50");
    public static readonly Color Accent = Hex("f2c063");    // honey: primary actions
    public static readonly Color Select = Hex("b4dccb");    // sea foam: selected / active
    public static readonly Color Warn = Hex("ee9c88");      // coral: delete / close
    public static readonly Color Green = Hex("78c86e");
    public static readonly Color Red = Hex("e06050");
    public static readonly Color Blue = Hex("6eb4e6");
    public static readonly Color Night = Hex("1c1a2e");
    public static readonly Color Clear = new Color(0, 0, 0, 0);

    /// <summary>A darker, readable version of a colour for text on parchment.</summary>
    public static Color OnPaper(Color c) => Shade(c, 0.72f);

    public static Color Rarity(string r) => r switch
    {
        "Common" => Hex("9a9a8e"),
        "Uncommon" => Hex("5eb85a"),
        "Rare" => Hex("4696e6"),
        "Epic" => Hex("b064e2"),
        "Legendary" => Hex("f0a820"),
        "Mythic" => Hex("ff5082"),
        "Exotic" => Hex("3ad8c8"),
        "Secret" => HSV((float)(Raylib.GetTime() * 0.25 % 1.0), 0.55f, 1f),
        _ => Hex("8c785f"),
    };
}
