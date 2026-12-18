using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// What's behind every screen before you play: a real evening at Willowmere's pier, with the angler you
/// played last sitting in their boat and fishing.
/// </summary>
public static class Harbour
{
    static Session view;
    static int shown = -2;
    static float t, biteIn = 9, pan;
    public static float Dusk = 17.8f;

    /// <summary>Builds the scene again, for another angler or after playing.</summary>
    public static void Reset() => shown = -2;

    static void Build()
    {
        int slot = Game.Settings.LastSlot;
        var last = slot >= 0 ? Profile.Load(slot) : null;
        shown = slot;
        var p = new Profile { Clock = Dusk, Weather = "clear", InBoat = true, BoatVertical = true };
        p.Flags.Add("intro");
        if (last != null)
        {
            p.Look = last.Look; p.Boat = last.Boat; p.Rod = last.Rod; p.Rods = last.Rods; p.Boats = last.Boats;
        }
        else p.Look = new Look { Hat = "straw", HatColor = "f2cf6b", Hair = "short", HairColor = "8a4a2c", Shirt = "c95f4f" };
        p.Hotbar[0] = "rod:" + p.Rod; p.HotbarSel = 0;
        var dock = Game.W.Docks[0];
        p.X = p.BoatX = dock.Moor.X + 40; p.Y = p.BoatY = dock.Moor.Y + 8;
        view = new Session(p, -1, Game.W, demo: true);
        view.Boat.Heading = 0;
    }

    /// <summary>Draws the evening. side is how far the camera has drifted out to sea, 0 to 1.</summary>
    public static void Draw(float dt, float side = 0, int dim = 0)
    {
        if (shown != Game.Settings.LastSlot || view == null) Build();
        t += dt;
        pan += (side - pan) * Math.Min(1, dt * 3);
        var s = view;
        s.P.Clock = Dusk; s.P.Weather = "clear";
        biteIn -= dt;
        if (biteIn < 0) biteIn = Util.Rand(9, 16);
        var boat = new Vector2(s.Boat.X, s.Boat.Y);
        s.Boat.Occupied = true;
        s.Pl.Face = Dir.Right;
        s.Pl.X = boat.X; s.Pl.Y = boat.Y;
        s.Idle(dt, new Moment { Fishing = biteIn < 0.8f ? "bite" : "wait", AimX = 1, AimY = 0.35f, BobX = boat.X + 62, BobY = boat.Y + 22 });
        s.CamX = boat.X - Game.VW * 0.34f + pan * 130 + MathF.Sin(t * 0.07f) * 5;
        s.CamY = boat.Y - Game.VH * 0.79f + pan * 14 + MathF.Sin(t * 0.11f) * 3;
        Snd.Ambient("waves", 0.6f);
        Snd.Ambient("birds", 0.2f);
        Render.DrawScene(s, Game.Settings.Fancy);
        Render.Composite(s, Game.Settings.Fancy);
        // a soft shade on top, so the writing reads
        for (int i = 0; i < 100; i += 4) Raylib.DrawRectangle(0, i, Game.VW, 4, new Color(34, 26, 58, (int)(120 * (1 - i / 100f))));
        if (dim > 0) Ui.Dim(dim);
    }

    // ------------------------------------------------------------------ holiday snaps
    public const int SnapW = 116, SnapH = 64;
    static readonly Dictionary<int, (RenderTexture2D tex, DateTime of)> snaps = new();

    /// <summary>A photo of where this angler is right now. Takes one picture at most per frame; null until it's there.</summary>
    public static Texture2D? Snap(int slot, Profile p, ref bool busy)
    {
        if (snaps.TryGetValue(slot, out var got) && got.of == p.LastPlayed) return got.tex.Texture;
        if (busy) return null;
        busy = true;
        var copy = p.Copy();
        copy.SetFlag("intro");
        var s = new Session(copy, -1, Game.W, demo: true) { Time = 12 };
        s.CamX = s.Body.X - Game.VW / 2f; s.CamY = s.Body.Y - 12 - Game.VH / 2f;
        Raylib.EndTextureMode();
        Render.DrawScene(s, Game.Settings.Fancy);
        Render.Composite(s, Game.Settings.Fancy);
        Raylib.EndTextureMode();
        var rt = got.tex.Id != 0 ? got.tex : Raylib.LoadRenderTexture(SnapW, SnapH);
        Raylib.BeginTextureMode(rt);
        Raylib.DrawTexturePro(Render.Final.Texture, new Rectangle((Game.VW - SnapW) / 2, Game.VH - (Game.VH + SnapH) / 2, SnapW, -SnapH), new Rectangle(0, 0, SnapW, SnapH), Vector2.Zero, 0, Color.White);
        Raylib.EndTextureMode();
        snaps[slot] = (rt, p.LastPlayed);
        // the world's own props go back to how the pier's angler knows them
        view?.ApplyWorldFlags();
        return rt.Texture;
    }
}

public sealed partial class Session
{
    /// <summary>Keeps a scene alive that nobody is playing: people stroll, gulls fly, the float bobs.</summary>
    public void Idle(float dt, Moment m)
    {
        Time += dt;
        foreach (var n in W.Npcs) { if (n.NightOnly) n.Visible = false; n.Update(this, dt); }
        foreach (var c in W.Critters) c.Update(this, dt);
        UpdateSea(dt);
        UpdateFoliage(dt);
        UpdateParticles(dt);
        Fish.Act(m, dt);
        Pl.Holding = m.Fishing != "idle";
    }
}
