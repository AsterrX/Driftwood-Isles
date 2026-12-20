using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The big moments: a legend rising when it takes the hook, and everything that flies out of the water when it's caught.</summary>
public sealed partial class Fishing
{
    // ------------------------------------------------------------------ the entrance
    public const float RiseLen = 3.5f, Burst0 = 1.25f, Burst1 = 2.75f;
    public float RiseT = -1;                // seconds into the entrance, -1 when there is none
    public bool Rising => RiseT >= 0;

    // ------------------------------------------------------------------ out of the water
    public float HaulT;
    CatchResult haul;
    bool haulBoss;
    const float BossPull = 0.75f, BossFly = 1.75f, BossShow = 3.4f;
    float HaulLen => haulBoss ? BossPull + BossFly + BossShow : Grand ? 0.85f : 0.55f;
    /// <summary>Seconds into the beaten legend's big moment, its name and all (negative before it).</summary>
    public float ShowT => HaulT - BossPull - BossFly;
    bool Grand => haul != null && FishData.ById[haul.Item.Fid].Rarity is "Legendary" or "Mythic" or "Exotic" or "Secret";
    /// <summary>The player only watches for a moment.</summary>
    public bool Playing => Rising || State == "haul";
    /// <summary>Black bars and no buttons: only for the giants.</summary>
    public bool Cinematic => Rising || State == "haul" && haulBoss;

    public static (string line, string colour) Legendary(string id) => id switch
    {
        "old_mossback" => ("It wears the marsh on its back", "a8d070"),
        "coral_empress" => ("Queen of the quiet reef", "ff9ab8"),
        "ryu_of_the_river" => ("The river that learned to fly", "ffb868"),
        "tusk_the_ice_king" => ("Breaker of winters", "c8f2ff"),
        "the_drowned_captain" => ("Still at his post", "80ffd8"),
        "magmaw" => ("Hunger of the deep fire", "ff8a38"),
        "nocturne" => ("The night, with teeth", "b898ff"),
        _ => ("Every wave is hers", "8ae8ff"),
    };

    public static float Size(Legend l) => l.Id == "mother_of_tides" ? 3 : l.Id is "old_mossback" or "coral_empress" ? 2 : 2.4f;

    /// <summary>Height over the water and tilt during a leap; it hangs at the top for a moment.</summary>
    static (float z, float k) Arc(float u, float high)
    {
        float v = 2 * Math.Clamp(u, 0, 1) - 1, k = 0.5f + 0.5f * MathF.Sign(v) * MathF.Pow(MathF.Abs(v), 1.7f);
        return (MathF.Sin(k * MathF.PI) * high, k);
    }

    void UpdateRise(float dt)
    {
        float before = RiseT; RiseT += dt;
        bool At(float s) => before < s && RiseT >= s;
        var glow = Pal.Hex(Legendary(Boss.Id).colour);
        if (before <= 0) { Snd.Play("swell"); S.Banner = null; S.BannerT = 0; }
        if (RiseT < Burst0)
        {
            S.Shake = Math.Max(S.Shake, 0.03f + RiseT * 0.09f);
            if (Util.Chance(dt * (14 + RiseT * 40))) S.Parts.Add(new Particle { X = Bob.X + Util.Rand(-40, 40), Y = Bob.Y + Util.Rand(-12, 16), Vy = -10, Life = 0.6f, Max = 0.6f, C = new Color(230, 248, 255, 220), Kind = "bubble", Size = Util.RandI(0, 2) });
            if (Util.Chance(dt * 9)) ripples.Add(new Vector3(Bob + new Vector2(Util.Rand(-30, 30), Util.Rand(-8, 10)), 0));
        }
        if (At(Burst0)) { Snd.Play("roar"); Snd.Play("splash", 0.5f); S.Shake = 0.9f; Spray(70, glow); }
        if (RiseT > Burst0 && RiseT < Burst1 && Util.Chance(dt * 60))
        {
            var (z, k) = Arc((RiseT - Burst0) / (Burst1 - Burst0), 78);
            S.Parts.Add(new Particle { X = LeapX(k) + Util.Rand(-34, 34), Y = Bob.Y - z + Util.Rand(-8, 18), Vx = Util.Rand(-12, 12), Vy = 20, G = 150, Life = 0.7f, Max = 0.7f, C = Util.Chance(0.3) ? glow : new Color(225, 246, 255, 255), Kind = "drop" });
        }
        if (At(Burst1)) { Snd.Play("splash", 0.45f); Snd.Play("thunder", 1.3f, 0.6f); S.Shake = 0.8f; Spray(50, glow); }
        if (RiseT >= RiseLen) { RiseT = -1; S.P.SetFlag("rise_" + Boss.Id); }
    }

    float LeapX(float k) => Bob.X + (k - 0.5f) * 84 * (Bob.X < S.Body.X ? 1 : -1);

    void Spray(int n, Color glow)
    {
        for (int i = 0; i < n; i++)
        {
            float a = -MathF.PI / 2 + Util.Rand(-0.75f, 0.75f), v = Util.Rand(60, 210);
            S.Parts.Add(new Particle { X = Bob.X + Util.Rand(-26, 26), Y = Bob.Y + Util.Rand(-4, 6), Vx = MathF.Cos(a) * v, Vy = MathF.Sin(a) * v, G = 260, Life = Util.Rand(0.7f, 1.3f), Max = 1.3f, C = i % 5 == 0 ? glow : new Color(228, 246, 255, 255), Kind = "drop", Size = 2 });
        }
        for (int i = 0; i < 5; i++) ripples.Add(new Vector3(Bob + new Vector2(Util.Rand(-34, 34), Util.Rand(-10, 10)), i * 0.06f));
    }

    /// <summary>A puppet's show goes on without deciding anything.</summary>
    public void Advance(float dt) { if (RiseT >= 0 && (RiseT += dt) >= RiseLen) RiseT = -1; LeapT = Math.Max(0, LeapT - dt); }

    /// <summary>Anyone who has seen it before may cut it short.</summary>
    public void Skip()
    {
        if (Rising && RiseT > 0.35f && RiseT < Burst1 - 0.05f && S.P.Flag("rise_" + Boss?.Id)) RiseT = Burst1 - 0.05f;
        else if (State == "haul" && HaulT > 0.3f)
        {
            if (haulBoss && ShowT < 0) HaulT = BossPull + BossFly - 0.02f;     // to the good part
            else if (!haulBoss || ShowT > 1.4f) HaulT = Math.Max(HaulT, HaulLen - 0.05f);
        }
    }

    // ------------------------------------------------------------------ the catch
    void StartHaul(CatchResult c)
    {
        haul = c; haulBoss = Boss != null; HaulT = 0; State = "haul";
        if (haulBoss) { Snd.Play("swell", 1.25f, 0.8f); return; }
        Snd.PlayVar("splash", 0.1f, 0.8f); Snd.Play("whoosh", 1.2f, 0.6f);
        Splash(Bob, new Color(235, 250, 255, 255)); if (c.Item.W > 20) { Splash(Bob, new Color(235, 250, 255, 255)); S.Shake = Math.Max(S.Shake, 0.15f); }
    }

    void UpdateHaul(float dt)
    {
        float before = HaulT; HaulT += dt;
        if (haulBoss)
        {
            var glow = Pal.Hex(Legendary(Boss.Id).colour);
            if (HaulT < BossPull) { S.Shake = Math.Max(S.Shake, 0.06f + HaulT * 0.25f); if (Util.Chance(dt * 40)) Splash(Bob + new Vector2(Util.Rand(-30, 30), Util.Rand(-8, 8)), new Color(235, 250, 255, 255)); }
            if (before < BossPull && HaulT >= BossPull) { Snd.Play("roar", 1.15f); Snd.Play("splash", 0.45f); S.Shake = 1; Spray(110, glow); }
            float show0 = BossPull + BossFly;
            if (before < show0 && HaulT >= show0) { Snd.Hush(BossShow + 1.5f); Snd.Play("legend_sting"); }
        }
        else
        {
            var p = HaulAt(out _); var fd = FishData.ById[haul.Item.Fid]; int tier = fd.Junk ? 0 : Array.IndexOf(FishData.Rarities, fd.Rarity);
            if (Util.Chance(dt * 50)) S.Parts.Add(new Particle { X = p.X + Util.Rand(-5, 5), Y = p.Y + 4, Vy = 10, G = 140, Life = 0.45f, Max = 0.45f, C = tier >= 2 && Util.Chance(0.5) ? Pal.Rarity(fd.Rarity) : new Color(225, 246, 255, 255), Kind = "drop" });
            // the good ones leave a trail of glints in their colour
            if (tier >= 2 && Util.Chance(dt * (10 + tier * 8))) S.Parts.Add(new Particle { X = p.X + Util.Rand(-8, 8), Y = p.Y + Util.Rand(-6, 6), Life = 0.5f, Max = 0.5f, C = Pal.Mix(Pal.Rarity(fd.Rarity), Color.White, 0.35f), Kind = "glint" });
        }
        if (HaulT < HaulLen) return;
        var c = haul; haul = null; State = "idle"; Catch = null; Boss = null; HaulT = 0;
        S.OnCatch(c);
    }

    /// <summary>Where an ordinary catch is on its way from the water into your arms.</summary>
    Vector2 HaulAt(out float k)
    {
        k = Math.Clamp(HaulT / HaulLen, 0, 1);
        var to = S.Body + new Vector2(0, -S.Head + 6);
        var p = Vector2.Lerp(Bob, to, k * k * (3 - 2 * k));
        return p - new Vector2(0, MathF.Sin(k * MathF.PI) * (Grand ? 64 : 40));
    }

    // ------------------------------------------------------------------ in the world
    /// <summary>The water darkens and turns before it comes up.</summary>
    void DrawGather(float cx, float cy, float t)
    {
        if (Boss == null) return;
        float bx = Bob.X - cx, by = Bob.Y - cy, g = Rising ? Math.Clamp(RiseT / Burst0, 0, 1) * Math.Clamp((Burst0 + 0.5f - RiseT) / 0.5f, 0, 1) : State == "haul" ? Math.Clamp(HaulT / BossPull, 0, 1) * (HaulT < BossPull ? 1 : 0) : 0;
        if (g <= 0) return;
        var glow = Pal.Hex(Legendary(Boss.Id).colour);
        for (int i = 4; i > 0; i--) Raylib.DrawEllipse((int)bx, (int)by, (26 + 13 * i) * g, (11 + 5.5f * i) * g, Pal.A(Pal.Hex("06101e"), 50));
        for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * 4.4f + t * (3.4f - ring * 0.6f) + ring * 2.1f, r = (74 - ring * 19) * (1.25f - 0.25f * g);
                Raylib.DrawRectangle((int)(bx + MathF.Cos(a) * r), (int)(by + MathF.Sin(a) * r * 0.42f), 2, 1, Pal.A(i % 3 == 0 ? glow : new Color(225, 246, 255, 255), g * i / 26f));
            }
        float s = Size(Boss) * (0.45f + 0.55f * g);
        FishArt.Draw(Boss.Id, null, new Rectangle(bx - 24 * s, by - 13 * s + (1 - g) * 14, 48 * s, 27 * s), true, Bob.X < S.Body.X, Pal.A(Pal.Mix(glow, Pal.Hex("0a1428"), 0.7f), 0.85f * g));
        // two eyes, looking up
        if (g > 0.5f) for (int e = -1; e <= 1; e += 2) { int ex = (int)(bx + e * 7), ey = (int)by - 2; Raylib.DrawRectangle(ex - 1, ey, 3, 2, Pal.A(glow, (g - 0.5f) * 2)); Raylib.DrawRectangle(ex, ey, 1, 2, Pal.A(Color.White, (g - 0.5f) * 2)); }
    }

    /// <summary>The whole animal, out of the water: when it appears, and after every round you win.</summary>
    void DrawLeap(float cx, float cy)
    {
        if (Boss == null) return;
        float u = Rising ? (RiseT - Burst0) / (Burst1 - Burst0) : 1 - LeapT / 1.1f;
        if (u <= 0 || u >= 1 || !Rising && LeapT <= 0) return;
        var (z, k) = Arc(u, Rising ? 78 : 52);
        float s = Size(Boss) * (Rising ? 1.25f : 1);
        bool right = Bob.X < S.Body.X;
        float x = LeapX(k) - cx, y = Bob.Y - cy - z, sea = Bob.Y - cy + 6;
        Raylib.DrawEllipse((int)x, (int)(Bob.Y - cy + 4), 15 * s * (1.2f - z / 200), 8, new Color(10, 24, 48, 100));
        // a wall of water goes up with it
        if (u < 0.45f || u > 0.82f)
        {
            float w = u < 0.45f ? MathF.Sin(u / 0.45f * MathF.PI) : MathF.Sin((u - 0.82f) / 0.18f * MathF.PI) * 0.6f, wx = LeapX(u < 0.45f ? 0.08f : 0.95f) - cx;
            for (int i = -13; i <= 13; i++)
            {
                float h = w * (58 - i * i * 0.3f) * (0.65f + 0.35f * Util.Hash01(i, (int)(u * 24), 8));
                Raylib.DrawRectangle((int)(wx + i * 3), (int)(sea - h), 3, (int)h, Pal.A(i % 3 == 0 ? Color.White : Pal.Hex("d4f2fa"), 205));
            }
        }
        Raylib.BeginScissorMode(0, 0, Game.VW, (int)Math.Max(1, sea));
        var glow = Pal.Hex(Legendary(Boss.Id).colour);
        float angle = (k - 0.5f) * 96 * (right ? 1 : -1);
        foreach (var (dx, dy) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2) }) FishArt.Draw(Boss.Id, null, new Rectangle(x + dx, y + dy, 48 * s, 32 * s), true, !right, Pal.A(glow, 90), new Vector2(24 * s, 16 * s), angle);
        FishArt.Draw(Boss.Id, null, new Rectangle(x, y, 48 * s, 32 * s), false, !right, null, new Vector2(24 * s, 16 * s), angle);
        Raylib.EndScissorMode();
    }

    /// <summary>A light of its own, so it can be seen at night too.</summary>
    public (float x, float y, float r, Color c)? BossLight()
    {
        if (Boss == null) return null;
        float u = Rising ? (RiseT - Burst0) / (Burst1 - Burst0) : LeapT > 0 ? 1 - LeapT / 1.1f : -1;
        var glow = Pal.Hex(Legendary(Boss.Id).colour);
        if (u is > 0 and < 1) { var (z, k) = Arc(u, Rising ? 78 : 52); return (LeapX(k), Bob.Y - z, 120, Pal.Mix(glow, Color.White, 0.5f)); }
        return Rising || State == "haul" ? (Bob.X, Bob.Y, 80, glow) : null;
    }

    void DrawHaul(float cx, float cy)
    {
        if (State != "haul" || haul == null || haulBoss) return;
        var p = HaulAt(out float k); var it = haul.Item;
        float s = (it.W >= 100 ? 3 : it.W >= 5 ? 2 : 1) * (0.7f + 0.3f * Math.Min(1, k * 3)), w = 24 * s, h = 16 * s;
        bool left = Bob.X > S.Body.X;
        var at = new Rectangle(p.X - cx, p.Y - cy, w, h); float ang = (1 - k) * 360 * (left ? -1 : 1);
        if (Grand) { Hud.Aura(at.X, at.Y, 26 + 22 * k, FishData.ById[it.Fid].Rarity is "Legendary" ? "Mythic" : FishData.ById[it.Fid].Rarity, S.Time * 3); }
        FishArt.Draw(it.Fid, it.Mut, at, false, left, null, new Vector2(w / 2, h / 2), ang);
    }

    // ------------------------------------------------------------------ over everything
    /// <summary>Black bars, the name in big letters, and the last flight of a beaten legend.</summary>
    public void DrawCinema(float t)
    {
        if (!Cinematic || Boss == null) return;
        var (line, colour) = Legendary(Boss.Id); var glow = Pal.Hex(colour);
        float bars, dark, W = Game.VW, H = Game.VH;
        if (Rising) { bars = Math.Clamp(Math.Min(RiseT / 0.4f, (RiseLen - RiseT) / 0.4f), 0, 1); dark = bars * (RiseT < Burst0 ? 0.34f * RiseT / Burst0 : 0.18f); }
        else { bars = Math.Clamp(HaulT / 0.3f, 0, 1); dark = 0.3f * bars; }
        Raylib.DrawRectangle(0, 0, (int)W, (int)H, Pal.A(Pal.Hex("0a0820"), dark));
        if (!Rising && ShowT >= 0) { DrawShowcase(t, glow, line); return; }
        if (!Rising) DrawFinale(t, glow);
        int bh = (int)(26 * bars * bars * (3 - 2 * bars));
        Raylib.DrawRectangle(0, 0, (int)W, bh, Pal.Hex("0c0a16")); Raylib.DrawRectangle(0, (int)H - bh, (int)W, bh + 1, Pal.Hex("0c0a16"));
        Raylib.DrawRectangle(0, bh, (int)W, 1, Pal.A(glow, bars * 0.6f)); Raylib.DrawRectangle(0, (int)H - bh - 1, (int)W, 1, Pal.A(glow, bars * 0.6f));
        if (!Rising) return;
        // white for a blink as it breaks the surface
        float flash = Math.Clamp(1 - MathF.Abs(RiseT - Burst0 - 0.04f) / 0.12f, 0, 1);
        if (flash > 0) Raylib.DrawRectangle(0, 0, (int)W, (int)H, Pal.A(Color.White, flash * 0.55f));
        float a = Math.Clamp(Math.Min((RiseT - Burst0 - 0.25f) / 0.25f, (RiseLen - 0.1f - RiseT) / 0.35f), 0, 1);
        if (a <= 0) return;
        string name = Boss.Fish.Name.ToUpper();
        int scale = Text.Width(name, 3) < W - 40 ? 3 : 2, tw = Text.Width(name, scale);
        float ease = 1 - MathF.Pow(1 - a, 3), y = H - 78;
        for (int i = 0; i < 24; i++) Raylib.DrawRectangle((int)(W / 2) - (tw / 2 + 30) + i * (tw + 60) / 24, (int)y - 7, (i + 1) * (tw + 60) / 24 - i * (tw + 60) / 24, 24 + scale * 6, Pal.A(Pal.Hex("0c0a16"), 0.62f * a * MathF.Sin((i + 0.5f) / 24f * MathF.PI)));
        Text.DrawOutlined(name, W / 2 + (1 - ease) * 40, y - 2, Pal.A(Pal.Mix(glow, Color.White, 0.55f), a), Pal.A(Pal.Outline, a), scale, Align.Center);
        int ln = (int)((tw / 2 + 12) * ease);
        Raylib.DrawRectangle((int)W / 2 - ln, (int)y + scale * 8 - 1, ln * 2, 1, Pal.A(glow, a));
        Text.DrawOutlined(line, W / 2 - (1 - ease) * 40, y + scale * 8 + 4, Pal.A(Pal.Hex("f4e6c8"), a), Pal.A(Pal.Outline, a), 1, Align.Center);
    }

    // ------------------------------------------------------------------ its name in lights
    static void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
    {
        Raylib.DrawTriangle(a, c, b, col); Raylib.DrawTriangle(a, d, c, col);
        Raylib.DrawTriangle(a, b, c, col); Raylib.DrawTriangle(a, c, d, col);   // either way round
    }

    static float Back(float k) { k = Math.Clamp(k, 0, 1); float c = 1.9f; return 1 + (c + 1) * MathF.Pow(k - 1, 3) + c * MathF.Pow(k - 1, 2); }

    /// <summary>One menacing "go", in purple, leaning into the wind.</summary>
    static void Go(float x, float y, float s, float a, float lean)
    {
        var ink = Pal.A(Pal.Hex("1c0c2c"), a); var fill = Pal.A(Pal.Hex("b060f0"), a); var hi = Pal.A(Pal.Hex("e8b8ff"), a);
        Vector2 P(float u, float v) => new(x + (u + (1 - v) * lean) * s, y + v * s);
        // a square hook, open on the left, and the two little strokes at its shoulder
        (Vector2, Vector2)[] strokes = { (P(0.05f, 0.18f), P(0.86f, 0.18f)), (P(0.86f, 0.18f), P(0.86f, 0.95f)), (P(0.05f, 0.95f), P(0.86f, 0.95f)), (P(0.84f, -0.12f), P(0.96f, 0.06f)), (P(1.04f, -0.16f), P(1.16f, 0.02f)) };
        foreach (var (u, v) in strokes) Raylib.DrawLineEx(u, v, s * 0.3f, ink);
        foreach (var (u, v) in strokes) Raylib.DrawLineEx(u, v, s * 0.17f, fill);
        Raylib.DrawLineEx(strokes[0].Item1 + new Vector2(0, -s * 0.04f), strokes[0].Item2 + new Vector2(0, -s * 0.04f), Math.Max(1, s * 0.05f), hi);
    }

    /// <summary>
    /// The legend, beaten: it slams in from the left, its name from the right, and the air fills with menace,
    /// all on the beats of its own fanfare. Then its card.
    /// </summary>
    void DrawShowcase(float t, Color glow, string line) => Showcase(Boss.Fish, ShowT, BossShow, t, glow, Boss.Fish.Rarity.ToUpper() + " CATCH", line, false);

    /// <summary>
    /// The JoJo moment, for a catch or, shorter and in shadow, for the first time a legend shows itself (an omen):
    /// the fish from the left, a tag and its name from the right, and on the hit, menace.
    /// </summary>
    public static void Showcase(FishDef fish, float s, float length, float t, Color glow, string tagText, string line, bool omen)
    {
        float W = Game.VW, H = Game.VH;
        float fade = Math.Clamp((length - s) / 0.35f, 0, 1);
        float Stab = omen ? 0.36f : 0.52f, Hit = omen ? 0.92f : 1.28f;
        float boom = Math.Clamp(1 - (s - Hit) / 0.45f, 0, 1) * (s >= Hit ? 1 : 0);
        var shake = new Vector2(MathF.Sin(s * 91) * 3, MathF.Cos(s * 77) * 2) * boom;
        // a dark room, lit from behind the fish
        Raylib.DrawRectangle(0, 0, (int)W, (int)H, Pal.A(Pal.Hex("120a24"), 0.86f * fade));
        var deep = Pal.Mix(glow, Pal.Hex("120a24"), 0.5f);
        // comic-book dots, growing towards the top and bottom edges
        for (int gy = 3; gy < H; gy += 6)
            for (int gx = 3 + (gy / 6 % 2) * 3; gx < W; gx += 6)
            {
                float e = MathF.Abs(gy - H / 2) / (H / 2), r = (e - 0.35f) * 3.2f;
                if (r <= 0.3f) continue;
                Raylib.DrawCircle(gx, gy, Math.Min(2.2f, r), Pal.A(Pal.Mix(glow, Pal.Hex("120a24"), 0.7f), 0.55f * fade));
            }
        // the band it all happens on, at a slant
        float tilt = Math.Min(H * 0.16f, W * 0.09f), mid = H * 0.5f, half = Math.Min(H * 0.25f, W * 0.3f);
        float open = Math.Clamp(s / 0.18f, 0, 1);
        Quad(new(0, mid - half * open + tilt), new(W, mid - half * open - tilt), new(W, mid + half * open - tilt), new(0, mid + half * open + tilt), Pal.A(deep, 0.92f * fade));
        Raylib.DrawLineEx(new Vector2(0, mid - half * open + tilt) + shake, new Vector2(W, mid - half * open - tilt) + shake, 2, Pal.A(glow, fade));
        Raylib.DrawLineEx(new Vector2(0, mid + half * open + tilt) + shake, new Vector2(W, mid + half * open - tilt) + shake, 2, Pal.A(glow, fade));
        // speed lines racing past
        for (int i = 0; i < 46; i++)
        {
            float v = Util.Hash01(i, 5, 77), len = 16 + Util.Hash01(i, 6, 77) * 60, sp = 500 + Util.Hash01(i, 7, 77) * 700;
            float lx = W + 60 - ((s * sp + v * (W + 200)) % (W + 200)), ly = mid + (Util.Hash01(i, 8, 77) * 2 - 1) * half * open;
            ly -= (lx / W - 0.5f) * tilt * 2;
            Raylib.DrawRectangle((int)lx, (int)ly, (int)len, 1, Pal.A(Pal.Mix(glow, Color.White, 0.6f), (0.15f + 0.3f * v) * fade));
        }
        // rays behind it
        float scale = Math.Min(W * (W > H ? 0.46f : 0.62f) / 48, H * 0.4f / 32);
        float slide = Back(s / 0.3f), bx = -W * 0.45f + (W * 0.33f + W * 0.45f) * slide + s * 6, by = mid + H * 0.02f;
        var at = new Vector2(bx, by) + shake;
        float rays = Math.Clamp((s - 0.15f) / 0.3f, 0, 1) * fade;
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * MathF.Tau + t * 0.5f, l = (W * 0.55f) * (0.7f + 0.3f * (i % 2));
            Raylib.DrawTriangle(at, at + new Vector2(MathF.Cos(a + 0.1f), MathF.Sin(a + 0.1f)) * l, at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * l, Pal.A(glow, 0.16f * rays));
        }
        // the beast: smeared on its way in, then still, then a jolt on the big chord
        float pop = 1 + 0.1f * boom * boom;
        float sz = scale * pop;
        if (s < 0.3f)
            for (int g = 3; g >= 1; g--)
                FishArt.Draw(fish.Id, null, new Rectangle(at.X - g * 26 * (1 - s / 0.3f), at.Y, 48 * sz, 32 * sz), true, false, Pal.A(glow, 0.25f * fade / g), new Vector2(24 * sz, 16 * sz), -8);
        // an omen is only a shadow with a rim of light; a catch is the real thing, inked in
        int rim = omen ? (int)(sz * 0.8f) + 1 : 3;
        foreach (var (dx, dy) in new[] { (-rim, 0), (rim, 0), (0, -rim), (0, rim) })
            FishArt.Draw(fish.Id, null, new Rectangle(at.X + dx, at.Y + dy, 48 * sz, 32 * sz), !omen, false, Pal.A(omen ? Pal.Mix(glow, Color.White, 0.45f + 0.4f * boom) : Pal.Hex("0c0614"), fade), new Vector2(24 * sz, 16 * sz), -8);
        FishArt.Draw(fish.Id, null, new Rectangle(at.X, at.Y, 48 * sz, 32 * sz), omen, false, omen ? Pal.A(Pal.Hex("0c0614"), fade) : Pal.A(Color.White, fade), new Vector2(24 * sz, 16 * sz), -8);
        // its name, from the right, on the stabs
        string name = fish.Name.ToUpper();
        int ts = 4; while (ts > 1 && Text.Width(name, ts) > W * 0.62f) ts--;
        int tw = Text.Width(name, ts);
        float nx = W - 14 - tw, ny = mid + half * 0.5f - ts * 4;
        float inN = Back((s - Stab) / 0.22f), inL = Back((s - Stab - 0.18f) / 0.22f), inR = Back((s - 0.1f) / 0.25f);
        if (s >= 0.1f)
        {
            string tag = tagText;
            float rx = W + 10 - (W + 10 - (W - 14 - Text.Width(tag))) * inR;
            float ty = mid - half * open - tilt * 0.55f + 4;
            Raylib.DrawRectangle((int)rx - 5, (int)ty - 3, Text.Width(tag) + 10, 13, Pal.A(Pal.Hex("0c0614"), fade));
            Text.Draw(tag, rx, ty, Pal.A(Pal.Rarity(fish.Rarity), fade));
        }
        if (s >= Stab)
        {
            float x = W + 20 + (nx - W - 20) * inN;
            Quad(new(x - 14, ny - 6), new(W + 4, ny - 10), new(W + 4, ny + ts * 8 + 6), new(x - 22, ny + ts * 8 + 10), Pal.A(Pal.Hex("0c0614"), 0.85f * fade));
            var nc = Pal.Mix(glow, Color.White, 0.55f + 0.45f * boom);
            Text.DrawOutlined(name, x + shake.X, ny + shake.Y, Pal.A(nc, fade), Pal.A(Pal.Outline, fade), ts);
            Raylib.DrawRectangle((int)x, (int)(ny + ts * 8 + 2), (int)(tw * Math.Clamp(inN, 0, 1)), 2, Pal.A(glow, fade));
        }
        if (s >= Stab + 0.18f)
        {
            float lx = W + 20 + (W - 14 - Text.Width(line) - W - 20) * inL;
            Text.DrawOutlined(line, lx, ny + ts * 8 + 8, Pal.A(Pal.Hex("f4e6c8"), fade), Pal.A(Pal.Outline, fade));
        }
        // menace: from the big chord, the purple "go"s rise up both sides
        if (s >= Hit)
        {
            float k = s - Hit;
            for (int i = 0; i < 7; i++)
            {
                // the top left, over the fish's tail, and the bottom right, under its name: never over the words
                bool right = i % 2 == 1; float d = i * 0.07f; if (k < d) continue;
                float unit = Math.Min(W, H) * 0.085f, gs = unit * (1 + (i % 3) * 0.22f);
                int row = i / 2;
                float gx = right ? W - unit * 1.9f - (row % 2) * unit * 1.2f : unit * 0.5f + (row % 2) * unit * 1.3f;
                float gy = right ? H - unit * 1.9f - row * unit * 1.3f - (k - d) * 8 : mid - half - unit * 0.4f - row * unit * 1.35f + H * 0.06f - (k - d) * 8;
                if (right && gy < ny + ts * 8 + 22 || !right && gy < 2) continue;
                float a = Math.Clamp((k - d) / 0.12f, 0, 1) * fade, jx = MathF.Sin(t * 40 + i) * 1.2f;
                float sc = gs * (1 + 0.3f * Math.Clamp(1 - (k - d) / 0.15f, 0, 1));
                Go(gx + jx, gy, sc, a, 0.25f);
            }
        }
        // white on the first hit (out of the flight) and on the big chord
        float flash = Math.Clamp(1 - s / 0.2f, 0, 1) + boom * boom * 0.55f;
        if (flash > 0) Raylib.DrawRectangle(0, 0, (int)W, (int)H, Pal.A(Color.White, Math.Min(1, flash) * fade));
    }

    void DrawFinale(float t, Color glow)
    {
        if (HaulT < BossPull) return;
        float k = Math.Clamp((HaulT - BossPull) / BossFly, 0, 1), e = k < 1 ? 1 - MathF.Pow(1 - k, 2.4f) : 1;
        // from the water, over your head, towards you, until it fills the place where its card will be
        var from = new Vector2(Bob.X - S.CamX, Bob.Y - S.CamY); var to = new Vector2(Game.VW / 2, Game.VH / 2 - 39);
        var p = Vector2.Lerp(from, to, e) - new Vector2(0, MathF.Sin(e * MathF.PI) * 26);
        float s = k < 0.72f ? 1.4f + k / 0.72f * 3.4f : 4.8f - (k - 0.72f) / 0.28f * 2.8f;
        float rays = Math.Clamp((k - 0.35f) * 2.5f, 0, 1);
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * MathF.Tau + t * 0.7f; float l = rays * (150 + i % 2 * 60);
            Raylib.DrawTriangle(p, p + new Vector2(MathF.Cos(a + 0.12f), MathF.Sin(a + 0.12f)) * l, p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * l, Pal.A(glow, 0.2f * rays));
        }
        bool right = Bob.X < S.Body.X;
        float ang = (1 - e) * 420 * (right ? 1 : -1);
        foreach (var (dx, dy) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2) }) FishArt.Draw(Boss.Id, null, new Rectangle(p.X + dx, p.Y + dy, 48 * s, 32 * s), true, false, Pal.A(glow, 0.5f), new Vector2(24 * s, 16 * s), ang);
        FishArt.Draw(Boss.Id, null, new Rectangle(p.X, p.Y, 48 * s, 32 * s), false, false, null, new Vector2(24 * s, 16 * s), ang);
        // water streaming off it, some of it onto the lens
        for (int i = 0; i < 46; i++)
        {
            float b = Util.Hash01(i, 1, 41) * 0.75f, life = (k - b) / 0.3f; if (life is < 0 or > 1) continue;
            float be = 1 - MathF.Pow(1 - b, 2.4f); var q = Vector2.Lerp(from, to, be) - new Vector2(0, MathF.Sin(be * MathF.PI) * 26);
            float a = Util.Hash01(i, 2, 41) * MathF.Tau, v = 30 + Util.Hash01(i, 3, 41) * 120;
            q += new Vector2(MathF.Cos(a) * v * life, MathF.Sin(a) * v * 0.6f * life + 130 * life * life);
            int z = 1 + (int)(Util.Hash01(i, 4, 41) * 3 * (0.5f + b));
            Raylib.DrawRectangle((int)q.X, (int)q.Y, z, z + 1, Pal.A(i % 4 == 0 ? glow : new Color(225, 246, 255, 255), 1 - life * 0.6f));
        }
        float flash = Math.Clamp((k - 0.93f) / 0.07f, 0, 1) + Math.Clamp(1 - (HaulT - BossPull) / 0.14f, 0, 1) * 0.6f;
        if (flash > 0) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, Pal.A(Color.White, Math.Min(1, flash)));
    }
}
