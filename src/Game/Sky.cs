using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>What the sky is doing: light, shadows, clouds and the mood of the place. Moods drift into each other.</summary>
public sealed class Sky
{
    public Color Ambient;
    public float Sun, Low;                    // 0 night..1 day; how close to sunrise or sunset
    public float Shear, Squash, ShadowPower;
    public Vector3 ShadowTint;
    public float Cover, Rays, Haze, Aurora, Mist;
    public Vector3 RayColor, FogColor;
    public Vector3 ShadowTone, HighTone;      // colour grading
    public float Sat, Contrast;

    static readonly (float h, Color c)[] Keys =
    {
        (0, Pal.Rgb(62, 72, 140)), (4.4f, Pal.Rgb(66, 76, 146)), (5.6f, Pal.Rgb(150, 124, 176)), (6.5f, Pal.Rgb(246, 188, 170)), (7.6f, Pal.Rgb(255, 232, 208)),
        (9.5f, Pal.Rgb(255, 255, 252)), (16.2f, Pal.Rgb(255, 252, 242)), (17.6f, Pal.Rgb(255, 224, 184)), (18.8f, Pal.Rgb(255, 192, 158)), (19.8f, Pal.Rgb(172, 122, 172)),
        (21.2f, Pal.Rgb(78, 84, 156)), (24, Pal.Rgb(62, 72, 140)),
    };

    sealed record Mood(Vector3 Shadow, Vector3 High, float Sat, float Contrast);
    static Vector3 V(float r, float g, float b) => new(r, g, b);
    static Mood MoodOf(string region) => region switch
    {
        "marsh" => new(V(0.00f, 0.030f, 0.020f), V(0.97f, 1.02f, 0.93f), 1.04f, 0.22f),
        "coral" => new(V(0.00f, 0.025f, 0.045f), V(1.05f, 1.02f, 0.95f), 1.20f, 0.24f),
        "lantern" => new(V(0.045f, 0.005f, 0.035f), V(1.06f, 0.98f, 0.98f), 1.14f, 0.20f),
        "frost" => new(V(0.00f, 0.025f, 0.070f), V(0.96f, 1.00f, 1.05f), 0.98f, 0.18f),
        "hollow" => new(V(0.020f, 0.015f, 0.060f), V(0.92f, 1.01f, 0.98f), 0.92f, 0.36f),
        "ember" => new(V(0.060f, 0.000f, 0.010f), V(1.10f, 0.97f, 0.86f), 1.12f, 0.36f),
        "starfall" => new(V(0.025f, 0.000f, 0.055f), V(1.00f, 0.98f, 1.05f), 1.0f, 0.26f),
        "thalassa" => new(V(0.000f, 0.035f, 0.050f), V(1.03f, 1.03f, 0.96f), 1.16f, 0.24f),
        "cave" => new(V(0.005f, 0.010f, 0.030f), V(1.04f, 1.00f, 0.94f), 1.08f, 0.20f),
        _ => new(V(0.005f, 0.015f, 0.035f), V(1.04f, 1.01f, 0.95f), 1.12f, 0.22f),
    };
    static Mood now = MoodOf("willow");
    static float haze, aurora, mist;
    static double lastT;
    static Sky cached; static (Session, float, float, string) key;

    static float L(float a, float b, float k) => a + (b - a) * k;
    static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    public static Sky At(Session s)
    {
        var k = (s, s.Time, s.P.Clock, s.P.Weather);
        if (cached != null && k.Equals(key)) return cached;
        key = k;
        float h = s.P.Clock;
        string w = s.P.Weather;
        var q = new Sky();
        // which place's mood: the island nearest the middle of the view
        string reg = s.InCave ? "cave" : s.W.RegionAt((int)((s.CamX + Game.VW / 2) / 16), (int)((s.CamY + Game.VH / 2) / 16));
        if (reg == "" && !s.InCave) reg = World.Islands.Where(i => MathF.Abs(i.Cx - (s.CamX + Game.VW / 2) / 16) < i.Rx + 6 && MathF.Abs(i.Cy - (s.CamY + Game.VH / 2) / 16) < i.Ry + 6).Select(i => i.Id).FirstOrDefault() ?? "";
        float dt = (float)Math.Clamp(s.Time - lastT, 0, 0.1); if (Math.Abs(s.Time - lastT) > 1) dt = 10; lastT = s.Time;
        float e = 1 - MathF.Exp(-dt * 1.3f);
        var m = MoodOf(reg);
        now = new(Vector3.Lerp(now.Shadow, m.Shadow, e), Vector3.Lerp(now.High, m.High, e), L(now.Sat, m.Sat, e), L(now.Contrast, m.Contrast, e));
        q.ShadowTone = now.Shadow; q.HighTone = now.High; q.Sat = now.Sat; q.Contrast = now.Contrast;

        q.Sun = s.InCave ? 0 : Step(5.2f, 7.4f, h) * (1 - Step(18.4f, 20.4f, h));
        q.Low = s.InCave ? 0 : Math.Max(Step(5.0f, 6.4f, h) * (1 - Step(6.8f, 9.0f, h)), Step(16.4f, 18.4f, h) * (1 - Step(19.2f, 20.6f, h)));
        bool clear = w is "clear" or "starfall";
        if (s.InCave) q.Ambient = s.W.CaveAt(s.Pl.X, s.Pl.Y)?.Id switch { "cave_frost" => Pal.Rgb(86, 104, 168), "cave_ember" => Pal.Rgb(112, 70, 78), _ => Pal.Rgb(70, 84, 112) };
        else
        {
            Color a = Keys[0].c;
            for (int i = 0; i < Keys.Length - 1; i++)
                if (h >= Keys[i].h && h <= Keys[i + 1].h) { a = Pal.Mix(Keys[i].c, Keys[i + 1].c, (h - Keys[i].h) / (Keys[i + 1].h - Keys[i].h)); break; }
            if (!clear) a = Pal.Mix(a, Pal.Rgb((int)(Pal.Lum(a) * 235), (int)(Pal.Lum(a) * 240), (int)(Pal.Lum(a) * 255)), 0.35f);
            float f = w switch { "rain" => s.Stormy ? 0.62f : 0.78f, "cloudy" => 0.92f, "fog" => 0.92f, _ => 1f };
            a = Pal.Rgb((int)(a.R * f), (int)(a.G * f), (int)(a.B * f));
            if (reg == "starfall" && q.Sun < 0.5f) a = Pal.Mix(a, Pal.Rgb(110, 100, 180), 0.25f);
            if (reg == "hollow") a = Pal.Mix(a, Pal.Rgb(120, 130, 170), 0.35f * q.Sun);
            q.Ambient = a;
        }
        // the sun goes from east to west; at night the moon does the same, faintly
        float day = Math.Clamp((h - 6) / 13.5f, 0, 1), nightT = ((h + 4.5f) % 24) / 10.5f;
        float side = q.Sun > 0.02f ? day * 2 - 1 : Math.Clamp(nightT, 0, 1) * 2 - 1;
        q.Shear = Math.Clamp(side * 1.15f, -1.1f, 1.1f);
        if (MathF.Abs(q.Shear) < 0.22f) q.Shear = q.Shear < 0 ? -0.22f : 0.22f;
        q.Squash = 0.34f + 0.16f * MathF.Abs(side);
        q.ShadowPower = s.InCave ? 0 : (0.30f * q.Sun + 0.16f * (1 - q.Sun)) * (clear ? 1 : w == "cloudy" ? 0.55f : 0.35f);
        q.ShadowTint = Vector3.Lerp(V(0.04f, 0.05f, 0.14f), V(0.16f, 0.06f, 0.22f), q.Low);
        q.Cover = w switch { "cloudy" => 0.95f, "rain" => 0.6f, "fog" => 0, _ => 0.42f } * (0.35f + 0.65f * q.Sun);
        q.Rays = clear ? 0.10f * q.Sun + 0.36f * q.Low : w == "cloudy" ? 0.20f * q.Sun : 0;
        q.RayColor = Vector3.Lerp(V(1, 0.97f, 0.84f), V(1, 0.72f, 0.46f), q.Low);
        aurora = L(aurora, (1 - q.Sun) * (reg == "frost" && clear ? 1 : w == "starfall" ? 0.5f : 0), e);
        haze = L(haze, reg is "ember" ? 1 : s.W.CaveAt(s.Pl.X, s.Pl.Y)?.Id == "cave_ember" ? 1 : 0, e);
        mist = L(mist, reg switch { "hollow" => 0.30f, "marsh" => 0.16f * Math.Max(1 - q.Sun, q.Low), "lantern" => 0.10f * Math.Max(1 - q.Sun, q.Low), _ => 0 }, e);
        q.Aurora = aurora; q.Haze = haze; q.Mist = mist;
        var am = V(q.Ambient.R / 255f, q.Ambient.G / 255f, q.Ambient.B / 255f);
        q.FogColor = (reg == "hollow" && w != "fog" ? V(0.50f, 0.66f, 0.68f) : V(0.86f, 0.89f, 0.94f)) * Vector3.Max(am, V(0.32f, 0.34f, 0.42f));
        return cached = q;
    }
}
