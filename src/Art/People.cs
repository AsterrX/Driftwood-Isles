using Raylib_cs;

namespace Driftwood;

public sealed class Look
{
    public string Hat { get; set; } = "straw";
    public string Hair { get; set; } = "short";
    public string HatColor { get; set; } = "f2cf6b";
    public string HairColor { get; set; } = "7a4a2a";
    public string Skin { get; set; } = "f6cfa8";
    public string Shirt { get; set; } = "4fae9b";
    public string Pants { get; set; } = "4a5a8c";

    public Look Clone() => (Look)MemberwiseClone();
    public string Key => $"{Hat}|{Hair}|{HatColor}|{HairColor}|{Skin}|{Shirt}|{Pants}";
}

/// <summary>Builds 16x16 character sprite sheets (4 directions x 3 frames) from a Look.</summary>
public static class People
{
    // rows 7-10: face
    static readonly string[] FaceD = { "...kwsssssswk...", "...ksesssseSk...", "...kscsssscSk...", "....kkSSSSkk...." };
    static readonly string[] FaceU = { "...kwwwwwwwwk...", "...kwwwwwwwWk...", "...kWwwwwwwWk...", "....kkSSSSkk...." };
    static readonly string[] FaceS = { "....kwwwsssk....", "....kwwssesk....", "....kwSsscsk....", ".....kkSSSk....." };
    static readonly string[] BodyD = { "...krrrrrrrRk...", "..ksrrrrrrrRsk..", "...kkppppppPkk.." };
    static readonly string[] BodyS = { "....krrrrrRk....", "....krrsrrRk....", "....kkpppPkk...." };
    static readonly string[][] LegsF =
    {
        new[] { "....kpPk.kpPk...", "....kbbk.kbbk..." },
        new[] { "....kpPk.kpPk...", "....kbbk..kk...." },
        new[] { "....kpPk.kpPk...", ".....kk..kbbk..." },
    };
    static readonly string[][] LegsS =
    {
        new[] { ".....kpPpPk.....", ".....kbbkbbk...." },
        new[] { "....kpPk.kpPk...", "...kbbk...kbbk.." },
        new[] { ".....kpPpPk.....", "......kbbbk....." },
    };

    // head tops (rows 0-6) for bare hair styles: [down, up, side]
    static readonly Dictionary<string, string[][]> HairTop = new()
    {
        ["short"] = new[]
        {
            new[] { "................", "................", "......kkkk......", "....kkwwwwkk....", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk..." },
            new[] { "................", "................", "......kkkk......", "....kkwwwwkk....", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk..." },
            new[] { "................", "................", ".....kkkkkk.....", "....kwwwwwwk....", "...kwwwwwwwk....", "...kwwwwwwwk....", "....kwwwwwwk...." },
        },
        ["long"] = new[]
        {
            new[] { "................", "................", "......kkkk......", "....kkwwwwkk....", "...kwwwwwwwwk...", "..kwwwwwwwwwwk..", "..kwwwwwwwwwwk.." },
            new[] { "................", "................", "......kkkk......", "....kkwwwwkk....", "...kwwwwwwwwk...", "..kwwwwwwwwwwk..", "..kwwwwwwwwwwk.." },
            new[] { "................", "................", ".....kkkkkk.....", "....kwwwwwwk....", "...kwwwwwwwk....", "..kwwwwwwwwk....", "..kwwkwwwwwk...." },
        },
        ["bun"] = new[]
        {
            new[] { "......kkkk......", ".....kwwwwk.....", "......kkkk......", "....kkwwwwkk....", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk..." },
            new[] { "......kkkk......", ".....kwwwwk.....", "......kkkk......", "....kkwwwwkk....", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk..." },
            new[] { "...kkk..........", "..kwwwk.........", "...kkkkkkk......", "....kwwwwwwk....", "...kwwwwwwwk....", "...kwwwwwwwk....", "....kwwwwwwk...." },
        },
        ["spiky"] = new[]
        {
            new[] { "................", "....k..k..k.....", "...kwkkwkkwk....", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk..." },
            new[] { "................", "....k..k..k.....", "...kwkkwkkwk....", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk...", "...kwwwwwwwwk..." },
            new[] { "................", "...k..k..k......", "...kwkkwkkwk....", "...kwwwwwwwk....", "...kwwwwwwwk....", "...kwwwwwwwk....", "....kwwwwwwk...." },
        },
    };

    // hats (rows 0-6): [down, up, side]
    static readonly Dictionary<string, string[][]> HatTop = new()
    {
        ["straw"] = new[]
        {
            new[] { "................", ".....kkkkkk.....", "....khhhhhhk....", "...khhhhhhhhk...", "..kHHHHHHHHHHk..", ".khhhhhhhhhhhhk.", "..kkwwwwwwwwkk.." },
            null,
            new[] { "................", "......kkkkk.....", ".....khhhhhk....", "....khhhhhhhk...", "...kHHHHHHHHk...", "..khhhhhhhhhhhk.", "...kkwwwwwwkk..." },
        },
        ["beanie"] = new[]
        {
            new[] { ".......kk.......", "......kHHk......", "....kkhhhhkk....", "...khhhhhhhhk...", "...khhhhhhhhk...", "...kHHHHHHHHk...", "...kwwwwwwwwk..." },
            null,
            new[] { "......kk........", ".....kHHkk......", "....khhhhhk.....", "....khhhhhhk....", "....khhhhhhk....", "....kHHHHHHk....", "....kwwwwwwk...." },
        },
        ["cap"] = new[]
        {
            new[] { "................", "................", ".....kkkkkk.....", "....khhhhhhk....", "...khhhhhhhhk...", "...kHHHHHHHHk...", "..kHHHHHHHHHHk.." },
            new[] { "................", "................", ".....kkkkkk.....", "....khhhhhhk....", "...khhhhhhhhk...", "...khhhhhhhhk...", "...kwwwwwwwwk..." },
            new[] { "................", "................", ".....kkkkk......", "....khhhhhk.....", "....khhhhhhk....", "....khhhhhhHHHk.", "....kwwwwwwkkk.." },
        },
        ["bucket"] = new[]
        {
            new[] { "................", "................", "......kkkk......", "....kkhhhhkk....", "....khhhhhhk....", "..kkHHHHHHHHkk..", "..kHHHHHHHHHHk.." },
            null,
            new[] { "................", "................", "......kkkk......", ".....khhhhk.....", "....khhhhhhk....", "..kkHHHHHHHHkk..", "..kHHHHHHHHHHk.." },
        },
        ["bandana"] = new[]
        {
            new[] { "................", "................", "......kkkk......", "....kkhhhhkk....", "...khhhhhhhhk...", "...khhHhhhhhk...", "...kwwwwwwwwk..." },
            new[] { "................", "................", "......kkkk......", "....kkhhhhkk....", "...khhhhhhhhk...", "...khhhHHhhhk...", "...kwwwHHwwwk..." },
            new[] { "................", "................", ".....kkkkk......", "....khhhhhk.....", "....khhhhhhk....", "..Hkhhhhhhhk....", "..HHkwwwwwwk...." },
        },
        ["captain"] = new[]
        {
            new[] { "................", "....kkkkkkkk....", "...khhhhhhhhk...", "...khhhHhhhhk...", "..kkHHHHHHHHkk..", "..kkkkkkkkkkkk..", "...kwwwwwwwwk..." },
            new[] { "................", "....kkkkkkkk....", "...khhhhhhhhk...", "...khhhhhhhhk...", "..kkHHHHHHHHkk..", "...kkkkkkkkkk...", "...kwwwwwwwwk..." },
            new[] { "................", ".....kkkkkk.....", "....khhhhhhk....", "....khhhhhhk....", "....kHHHHHHkk...", "....kkkkkkkkkk..", "....kwwwwwwk...." },
        },
        ["frog"] = new[]
        {
            new[] { "...kk......kk...", "..khek....kehk..", "..khhkkkkkkhhk..", "...khhhhhhhhk...", "...khhhhhhhhk...", "...kHHHHHHHHk...", "...kwwwwwwwwk..." },
            null,
            new[] { "......kk........", ".....khek.......", ".....khhkkkk....", "....khhhhhhk....", "....khhhhhhk....", "....kHHHHHHk....", "....kwwwwwwk...." },
        },
        ["gnome"] = new[]
        {
            new[] { ".......kk.......", "......khhk......", ".....khhhhk.....", "....khhhhhhk....", "...khhhhhhhhk...", "..kHHHHHHHHHHk..", "...kwwwwwwwwk..." },
            null,
            new[] { "....kk..........", ".....khk........", ".....khhhk......", "....khhhhhk.....", "....khhhhhhk....", "...kHHHHHHHHk...", "....kwwwwwwk...." },
        },
        ["crown"] = new[]
        {
            new[] { "................", "....k..kk..k....", "...khkkhhkkhk...", "...khhhhhhhhk...", "...kHhhHHhhHk...", "...kkkkkkkkkk...", "...kwwwwwwwwk..." },
            null,
            new[] { "................", ".....k.k..k.....", "....khkhkkhk....", "....khhhhhhk....", "....kHhhHhhk....", "....kkkkkkkk....", "....kwwwwwwk...." },
        },
    };

    static readonly string[] LongD = { "..kwsssssswk....", };

    public static Color HatColor2(string hat, Color main) => hat switch
    {
        "straw" => Pal.Hex("c4673d"),
        "captain" => Pal.Hex("f0e0a0"),
        "frog" => Pal.Hex("3a8a3a"),
        "crown" => Pal.Hex("e04a5a"),
        "bandana" => Pal.Shade(main, 0.75f),
        _ => Pal.Shade(main, 0.78f),
    };

    public static Color FixedHatColor(string hat, Color chosen) => hat switch
    {
        "captain" => Pal.Hex("2f3e66"),
        "frog" => Pal.Hex("6ac05a"),
        "gnome" => Pal.Hex("e04a4a"),
        "crown" => Pal.Hex("ffcd50"),
        _ => chosen,
    };

    public static Canvas BuildSheet(Look look)
    {
        var hatMain = FixedHatColor(look.Hat, Pal.Hex(look.HatColor));
        var hair = Pal.Hex(look.HairColor);
        var skin = Pal.Hex(look.Skin);
        var shirt = Pal.Hex(look.Shirt);
        var pants = Pal.Hex(look.Pants);
        var pal = new Dictionary<char, Color>
        {
            ['k'] = Pal.Outline, ['e'] = Pal.Hex("281e32"), ['h'] = hatMain, ['H'] = HatColor2(look.Hat, hatMain),
            ['w'] = hair, ['W'] = Pal.Shade(hair, 0.78f), ['s'] = skin, ['S'] = Pal.Shade(skin, 0.86f),
            ['c'] = Pal.Mix(skin, Pal.Hex("f07a7a"), 0.45f), ['r'] = shirt, ['R'] = Pal.Shade(shirt, 0.78f),
            ['p'] = pants, ['P'] = Pal.Shade(pants, 0.78f), ['b'] = Pal.Hex("5b3b2a"),
        };
        var sheet = new Canvas(48, 64);
        for (int dir = 0; dir < 4; dir++)
        {
            int di = dir == 0 ? 0 : dir == 1 ? 1 : 2;
            string[] top;
            if (look.Hat != "none" && HatTop.TryGetValue(look.Hat, out var ht))
                top = ht[di] ?? ht[0];
            else
                top = HairTop[HairTop.ContainsKey(look.Hair) ? look.Hair : "short"][di];
            var face = di == 0 ? FaceD : di == 1 ? FaceU : FaceS;
            var body = di == 2 ? BodyS : BodyD;
            for (int f = 0; f < 3; f++)
            {
                var legs = di == 2 ? LegsS[f] : LegsF[f];
                var rows = top.Concat(face).Concat(body).Concat(legs).ToArray();
                var c = Canvas.FromRows(rows, pal);
                if (look.Hair == "long") AddLongHair(c, di, pal['w'], pal['W']);
                if (dir == 3) c = c.FlipH();
                sheet.Blit(c, f * 16, dir * 16, false);
            }
        }
        return sheet;
    }

    static void AddLongHair(Canvas c, int di, Color w, Color W)
    {
        if (di == 0)
        {
            for (int y = 7; y <= 11; y++) { c.Set(2, y, Pal.Outline); c.Set(3, y, w); c.Set(13, y, Pal.Outline); c.Set(12, y, W); }
            c.Set(3, 12, Pal.Outline); c.Set(12, 12, Pal.Outline);
        }
        else if (di == 1)
        {
            for (int y = 7; y <= 12; y++) for (int x = 3; x <= 12; x++) if (c.Get(x, y).A > 0 && y >= 10) c.Set(x, y, x == 3 || x == 12 ? Pal.Outline : (x > 9 ? W : w));
            for (int y = 7; y <= 12; y++) { c.Set(2, y, Pal.Outline); }
        }
        else
        {
            for (int y = 7; y <= 11; y++) { c.Set(3, y, Pal.Outline); c.Set(4, y, w); c.Set(5, y, W); }
            c.Set(4, 12, Pal.Outline);
        }
    }

    public static readonly Dictionary<string, Look> NpcLooks = new()
    {
        ["tobias"] = new Look { Hat = "captain", Hair = "short", HairColor = "e8e8e8", Skin = "e8b890", Shirt = "3a4a78", Pants = "5a4a3a" },
        ["pip"] = new Look { Hat = "cap", HatColor = "6fb35a", Hair = "short", HairColor = "c98a3a", Skin = "f6cfa8", Shirt = "f0c05a", Pants = "6b4a3a" },
        ["marla"] = new Look { Hat = "bandana", HatColor = "e0604a", Hair = "long", HairColor = "3a2a2a", Skin = "e8b890", Shirt = "f4f0e8", Pants = "3a6aa8" },
        ["fen"] = new Look { Hat = "bucket", HatColor = "7a8a4a", Hair = "long", HairColor = "9a9a8a", Skin = "e8c098", Shirt = "8a7a4a", Pants = "4a5a3a" },
        ["nalu"] = new Look { Hat = "none", Hair = "bun", HairColor = "2a1e1a", Skin = "9a6444", Shirt = "ff9ab0", Pants = "e8803a" },
        ["yuki"] = new Look { Hat = "beanie", HatColor = "9cc8e8", Hair = "long", HairColor = "4a3a5a", Skin = "f4dcc8", Shirt = "8ab4d8", Pants = "4a4a6a" },
        ["cinder"] = new Look { Hat = "bandana", HatColor = "5a4a52", Hair = "spiky", HairColor = "2a2020", Skin = "c98a62", Shirt = "a04a2a", Pants = "3a3030" },
        ["orla"] = new Look { Hat = "none", Hair = "bun", HairColor = "e8e8e8", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a" },
        ["moon"] = new Look { Hat = "bucket", HatColor = "3a3a6a", Hair = "long", HairColor = "c8c8f0", Skin = "c8c0e0", Shirt = "2a2a4a", Pants = "1a1a2a" },
        ["nib"] = new Look { Hat = "none", Hair = "spiky", HairColor = "c86a30", Skin = "f6cfa8", Shirt = "e8503a", Pants = "4a6ac0" },
        ["wren"] = new Look { Hat = "bandana", HatColor = "8a5ab0", Hair = "long", HairColor = "5a3a2a", Skin = "c98a62", Shirt = "f4f0e8", Pants = "6a5a8a" },
        ["bram"] = new Look { Hat = "straw", HatColor = "e0c070", Hair = "short", HairColor = "8a5a3a", Skin = "eab48a", Shirt = "6a9a5a", Pants = "4a6090" },
        ["moss"] = new Look { Hat = "beanie", HatColor = "6a8a4a", Hair = "short", HairColor = "4a3a2a", Skin = "9a6444", Shirt = "c8a060", Pants = "4a4a3a" },
        ["kiki"] = new Look { Hat = "cap", HatColor = "ffd050", Hair = "long", HairColor = "2a1e1a", Skin = "9a6444", Shirt = "5ac8c0", Pants = "f08a5a" },
        ["sven"] = new Look { Hat = "beanie", HatColor = "e05a4a", Hair = "short", HairColor = "e8c878", Skin = "f4dcc8", Shirt = "4a6a9a", Pants = "3a3a4a" },
        ["ash"] = new Look { Hat = "bucket", HatColor = "e8a030", Hair = "short", HairColor = "2a2a2a", Skin = "6e4630", Shirt = "8a8a94", Pants = "5a4a3a" },
        ["lumi"] = new Look { Hat = "none", Hair = "bun", HairColor = "b0a0e8", Skin = "eab48a", Shirt = "6a5ab0", Pants = "3a3a5a" },
        ["gnomeking"] = new Look { Hat = "crown", Hair = "short", HairColor = "f0f0f0", Skin = "f6cfa8", Shirt = "3a7a3a", Pants = "5a3a2a" },
    };

    static readonly Dictionary<string, Texture2D> cache = new();

    public static Texture2D Sheet(Look look)
    {
        if (!cache.TryGetValue(look.Key, out var t))
        {
            t = BuildSheet(look).ToTexture();
            cache[look.Key] = t;
        }
        return t;
    }
}
