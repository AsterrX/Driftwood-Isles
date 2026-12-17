using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Small life that asks for nothing: fish shadows in the shallows, petals, wisps, bubbles and stardust.</summary>
public sealed partial class Session
{
    sealed class Shade { public float X, Y, H, Speed, Size, Turn, Phase, Life; }
    readonly List<Shade> shoal = new();

    static float Busyness => Game.Settings.Particles switch { 0 => 0.3f, 1 => 1f, _ => 1.8f };

    bool FishWater(float x, float y) => W.WaterTypePx(x, y) is not (255 or Tl.Void or Tl.Lava or Tl.Ice);

    void UpdateAmbience(float dt)
    {
        UpdateShoal(dt);
        float busy = Busyness;
        string reg = W.RegionAt((int)((CamX + Game.VW / 2) / 16), (int)((CamY + Game.VH / 2) / 16));
        if (string.IsNullOrEmpty(reg))
        {
            // just offshore counts too
            foreach (var q in World.Seals) if (q.Reach(CamX + Game.VW / 2f, CamY + Game.VH / 2f) < 0.8f) { reg = q.Id; break; }
        }
        float area = Game.VW * Game.VH / (480f * 270f);
        int Count(string kind) => Parts.Count(p => p.Kind == kind);
        Vector2 Any() => new(CamX + Util.Rand(-10, Game.VW + 10), CamY + Util.Rand(-10, Game.VH + 10));
        if (InCave)
        {
            if (Count("mote") < 26 * busy * area && Util.Chance(dt * 9)) { var p = Any(); Parts.Add(new Particle { X = p.X, Y = p.Y, Vx = Util.Rand(-3, 3), Vy = Util.Rand(-5, -1), Life = 5, Max = 5, C = reg == "cave_ember" ? new Color(255, 180, 100, 160) : reg == "cave_frost" ? new Color(190, 220, 255, 170) : new Color(150, 240, 210, 150), Kind = "mote" }); }
            return;
        }
        switch (reg)
        {
            case "lantern":
                if (Count("petal") < 46 * busy * area && Util.Chance(dt * 15 * busy)) Parts.Add(new Particle { X = CamX + Util.Rand(-30, Game.VW + 80), Y = CamY - 5 + Util.Rand(0, Game.VH * 0.4f), Vx = Util.Rand(-22, -8), Vy = Util.Rand(9, 18), Life = 12, Max = 12, G = 0, C = Util.Pick(new[] { new Color(255, 200, 220, 255), new Color(255, 170, 205, 255), new Color(255, 235, 242, 255) }), Kind = "petal" });
                if (IsNight && Count("wisp") < 7 * busy && Util.Chance(dt * 1.2)) { var p = Any(); Parts.Add(new Particle { X = p.X, Y = p.Y, Vx = Util.Rand(-3, 3), Vy = -7, Life = 11, Max = 11, C = new Color(255, 180, 100, 255), Kind = "wisp" }); }
                break;
            case "hollow":
                if (Count("wisp") < (IsNight ? 18 : 8) * busy * area && Util.Chance(dt * 4)) { var p = Any(); Parts.Add(new Particle { X = p.X, Y = p.Y, Vx = Util.Rand(-9, 9), Vy = Util.Rand(-6, -1), Life = 8, Max = 8, C = Util.Chance(0.7) ? new Color(130, 255, 210, 255) : new Color(190, 160, 255, 255), Kind = "wisp" }); }
                break;
            case "thalassa":
                if (Count("bubble") < 22 * busy * area && Util.Chance(dt * 7)) { var p = Any(); if (FishWater(p.X, p.Y) || Util.Chance(0.15)) Parts.Add(new Particle { X = p.X, Y = p.Y, Vy = Util.Rand(-16, -8), Life = 3, Max = 3, Size = Util.RandI(0, 2), C = new Color(190, 250, 255, 255), Kind = "bubble" }); }
                if (Count("mote") < 18 * busy && Util.Chance(dt * 5)) { var p = Any(); Parts.Add(new Particle { X = p.X, Y = p.Y, Vx = 2, Vy = -4, Life = 5, Max = 5, C = new Color(255, 235, 170, 190), Kind = "mote" }); }
                break;
            case "starfall":
                if (Count("mote") < 40 * busy * area && Util.Chance(dt * 11)) { var p = Any(); Parts.Add(new Particle { X = p.X, Y = p.Y, Vx = Util.Rand(-2, 2), Vy = Util.Rand(-9, -3), Life = 6, Max = 6, C = Util.Pick(new[] { new Color(255, 244, 190, 220), new Color(205, 180, 255, 220), new Color(170, 210, 255, 220) }), Kind = "mote" }); }
                break;
            case "marsh":
                if (Count("mote") < 18 * busy * area && Util.Chance(dt * 5)) { var p = Any(); Parts.Add(new Particle { X = p.X, Y = p.Y, Vx = Util.Rand(-6, 6), Vy = Util.Rand(-4, 2), Life = 6, Max = 6, C = new Color(215, 235, 150, 170), Kind = "mote" }); }
                break;
            case "willow":
                if (!IsNight && P.Weather != "rain" && Count("petal") < 7 * busy * area && Util.Chance(dt * 1.6)) Parts.Add(new Particle { X = CamX + Util.Rand(0, Game.VW + 60), Y = CamY - 4 + Util.Rand(0, Game.VH * 0.6f), Vx = Util.Rand(-20, -8), Vy = Util.Rand(7, 14), Life = 10, Max = 10, C = Util.Pick(new[] { new Color(170, 205, 100, 255), new Color(225, 195, 95, 255), new Color(255, 205, 220, 255) }), Kind = "petal" });
                break;
            case "coral":
                if (!IsNight && Count("mote") < 12 * busy && Util.Chance(dt * 4)) { var p = Any(); if (FishWater(p.X, p.Y)) Parts.Add(new Particle { X = p.X, Y = p.Y, Life = 0.8f, Max = 0.8f, C = Color.White, Kind = "glint" }); }
                break;
        }
        foreach (var p in Parts) if (p.Kind == "petal") { p.Vx += MathF.Sin(Time * 1.7f + p.Y * 0.06f) * 26 * dt; p.Vx = Math.Clamp(p.Vx, -30, 12); }
    }

    void UpdateShoal(float dt)
    {
        int want = InCave ? 8 : (int)(16 * Busyness * Math.Min(2.5f, Game.VW * Game.VH / (480f * 270f)));
        if (shoal.Count < want && Util.Chance(dt * 12))
        {
            float x = CamX + Util.Rand(-20, Game.VW + 20), y = CamY + Util.Rand(-20, Game.VH + 20);
            if (FishWater(x, y) && FishWater(x + 10, y) && FishWater(x - 10, y) && FishWater(x, y - 9) && FishWater(x, y + 9))
            {
                int n = Util.Chance(0.4) ? Util.RandI(2, 5) : 1; float h = Util.Rand(0, 6.28f), size = n > 1 ? Util.Rand(2.4f, 3.4f) : Util.Rand(3, 6.4f);
                for (int i = 0; i < n; i++) shoal.Add(new Shade { X = x + Util.Rand(-9, 9), Y = y + Util.Rand(-6, 6), H = h, Size = size, Speed = Util.Rand(9, 15), Phase = Util.Rand(0, 6), Life = Util.Rand(14, 30) });
            }
        }
        bool luring = Fish.State is "wait" or "bite";
        foreach (var f in shoal)
        {
            f.Life -= dt; f.Phase += dt * (3 + f.Speed * 0.25f);
            float dx = f.X - Pl.X, dy = f.Y - Pl.Y, d = MathF.Sqrt(dx * dx + dy * dy), goal = f.Speed;
            float scare = InBoat ? 34 + BoatSpeed() * 0.2f : Pl.Swimming ? 40 : 18;
            float want2 = f.H + MathF.Sin(Time * 0.6f + f.Phase * 0.1f) * 0.6f;
            if (d < scare) { want2 = MathF.Atan2(dy, dx); goal = 62; }
            else if (luring && Vector2.Distance(Fish.Bob, new(f.X, f.Y)) is var b && b < 74) { want2 = MathF.Atan2(Fish.Bob.Y - f.Y, Fish.Bob.X - f.X) + (b < 12 ? 1.6f : 0.25f * MathF.Sin(f.Phase)); goal = b < 16 ? 7 : 13; }
            float turn = MathF.IEEERemainder(want2 - f.H, MathF.PI * 2); f.H += Math.Clamp(turn, -dt * 3.4f, dt * 3.4f);
            f.Turn += (goal - f.Turn) * Math.Min(1, dt * 4);
            float nx = f.X + MathF.Cos(f.H) * f.Turn * dt, ny = f.Y + MathF.Sin(f.H) * f.Turn * 0.75f * dt;
            float ax = f.X + MathF.Cos(f.H) * 9, ay = f.Y + MathF.Sin(f.H) * 8;
            if (!FishWater(ax, ay)) { f.H += dt * 6; if (FishWater(nx, ny)) { f.X += (nx - f.X) * 0.3f; f.Y += (ny - f.Y) * 0.3f; } }
            else { f.X = nx; f.Y = ny; }
        }
        shoal.RemoveAll(f => f.Life <= 0 || f.X < CamX - 60 || f.Y < CamY - 60 || f.X > CamX + Game.VW + 60 || f.Y > CamY + Game.VH + 60);
    }

    /// <summary>Little dark shapes under the surface.</summary>
    public void DrawShoal(float cx, float cy)
    {
        foreach (var f in shoal)
        {
            float a = Math.Clamp(Math.Min(f.Life, 1.2f), 0, 1) * 0.36f;
            var d = new Vector2(MathF.Cos(f.H), MathF.Sin(f.H) * 0.75f);
            int n = (int)(f.Size * 2.4f);
            for (int i = 0; i < n; i++)
            {
                // a body that tapers off into a wagging tail
                float k = i / (float)n, w = k < 0.65f ? f.Size * 0.5f * MathF.Sin(MathF.PI * (k + 0.12f)) : k < 0.85f ? 0.6f : f.Size * 0.34f;
                var p = new Vector2(f.X - cx, f.Y - cy) - d * (i - n / 2f) + new Vector2(-d.Y, d.X) * MathF.Sin(f.Phase - k * 2.6f) * k * 1.9f;
                int r = Math.Max(1, (int)MathF.Round(w));
                Raylib.DrawRectangle((int)p.X - r / 2, (int)p.Y - r / 2, r, r, Pal.A(Pal.Hex("0c2038"), a));
            }
        }
    }
}
