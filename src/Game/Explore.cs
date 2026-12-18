using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>What this character has seen of the world. Everywhere else lies under fog on the map.</summary>
public sealed partial class Session
{
    public const int FogCell = 4;                                 // tiles per square of fog
    public const int FogW = World.W / FogCell, FogH = World.SeaH / FogCell;
    bool[] seen;
    float lookT;
    Texture2D fogTex;
    bool fogDirty = true;

    void LoadExplored()
    {
        seen = new bool[FogW * FogH];
        try
        {
            if (!string.IsNullOrEmpty(P.Explored))
            {
                var b = Convert.FromBase64String(P.Explored);
                for (int i = 0; i < seen.Length && i / 8 < b.Length; i++) seen[i] = (b[i / 8] >> (i % 8) & 1) != 0;
            }
        }
        catch { }
        Uncover(World.Spot("willow", 0, 2), 34);
    }

    void SaveExplored()
    {
        var b = new byte[(seen.Length + 7) / 8];
        for (int i = 0; i < seen.Length; i++) if (seen[i]) b[i / 8] |= (byte)(1 << (i % 8));
        P.Explored = Convert.ToBase64String(b);
    }

    public bool Explored(float px, float py)
    {
        int x = (int)(px / 16 / FogCell), y = (int)(py / 16 / FogCell);
        return x >= 0 && y >= 0 && x < FogW && y < FogH && seen[y * FogW + x];
    }

    public float ExploredShare { get { int n = 0; foreach (var s in seen) if (s) n++; return n / (float)seen.Length; } }

    /// <summary>Lifts the fog around a spot. The radius is in tiles.</summary>
    public void Uncover(Vector2 at, float tiles)
    {
        float cx = at.X / 16 / FogCell, cy = at.Y / 16 / FogCell, r = tiles / FogCell;
        for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(FogH - 1, cy + r); y++)
            for (int x = Math.Max(0, (int)(cx - r)); x <= Math.Min(FogW - 1, cx + r); x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy > r * r || seen[y * FogW + x]) continue;
                seen[y * FogW + x] = true; fogDirty = true;
            }
    }

    public void ForgetChart() { Array.Clear(seen); fogDirty = true; Uncover(World.Spot("willow", 0, 2), 34); }

    public void UncoverIsland(string id) { if (World.IslandById.TryGetValue(id, out var i)) Uncover(new(i.Cx * 16, i.Cy * 16), Math.Max(i.Rx, i.Ry) + 6); }

    void UpdateExplore(float dt)
    {
        lookT -= dt;
        if (lookT > 0 || InCave) return;
        lookT = 0.4f;
        // from the top of the mountain you can see half the world
        Uncover(new(Pl.X, Pl.Y), W.Peak.SortFor(Pl.X, Pl.Y) != null ? 18 + (W.Peak.By - Pl.Y) * 0.2f : InBoat ? 19 : 16);
    }

    /// <summary>One pixel per square of fog: clear where you've been.</summary>
    public unsafe Texture2D FogTex()
    {
        if (!fogDirty && fogTex.Id != 0) return fogTex;
        fogDirty = false;
        var c = new Canvas(FogW, FogH);
        for (int i = 0; i < seen.Length; i++) c.P[i] = new Color(255, 255, 255, seen[i] ? 0 : 255);
        if (fogTex.Id != 0) { fixed (Color* p = c.P) Raylib.UpdateTexture(fogTex, p); return fogTex; }
        fogTex = c.ToTexture();
        Raylib.SetTextureFilter(fogTex, TextureFilter.Bilinear);
        return fogTex;
    }
}

// =====================================================================================
/// <summary>The sea chart. It starts out almost empty and fills in as you sail.</summary>
public class MapMenu : Menu
{
    static float zoom = 1;
    Vector2 mid;                  // the middle of the view, in map pixels (8 world pixels each)
    bool init, dragging;
    Vector2 dragStart, midStart;

    public MapMenu(Session s) : base(s) { }
    static string SealColor(string kind) => kind switch { "current" => "8ae0f0", "mist" => "f0d0dc", "ice" => "d8f0ff", "ghost" => "80c8a8", "ash" => "a05038", "star" => "b090f0", "maelstrom" => "5a50a0", _ => "50c0d0" };

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "SEA CHART");
        if (Ui.CloseButton(r) || Esc() || Input.MapKey) { Close(); return; }
        var view = new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, r.Height - 38);
        var tex = S.W.MapTex;
        if (!init) { init = true; var at = S.W.Surface(S.Pl.X, S.Pl.Y); mid = new(at.X / 8, at.Y / 8); }
        float least = Math.Max(0.25f, Math.Min(1, view.Width / tex.Width));
        zoom = Math.Clamp(zoom, least, MaxZoom);
        var bar = ZoomBarRect(view);
        bool over = Input.Hover(view) && !Input.Hover(bar);
        if (over && Input.Click) { dragging = true; dragStart = Input.Mouse; midStart = mid; Input.ClickConsumed = true; }
        if (!Input.MouseDown) dragging = false;
        if (dragging) mid = midStart - (Input.Mouse - dragStart) / zoom;
        if (over && Input.Wheel != 0)
        {
            // zoom towards the mouse, so what's under it stays under it
            float z = Math.Clamp(zoom * (Input.Wheel > 0 ? 1.25f : 0.8f), least, MaxZoom);
            var m = (Input.Mouse - new Vector2(view.CX(), view.CY())); mid += m / zoom - m / z; zoom = z;
        }
        if (Raylib.IsKeyPressed(KeyboardKey.Equal) || Raylib.IsKeyPressed(KeyboardKey.KpAdd)) zoom = Math.Clamp(zoom * 1.25f, least, MaxZoom);
        if (Raylib.IsKeyPressed(KeyboardKey.Minus) || Raylib.IsKeyPressed(KeyboardKey.KpSubtract)) zoom = Math.Clamp(zoom * 0.8f, least, MaxZoom);
        float pan = 200 * dt / zoom;
        if (Input.Down(KeyboardKey.W, KeyboardKey.Up)) mid.Y -= pan;
        if (Input.Down(KeyboardKey.S, KeyboardKey.Down)) mid.Y += pan;
        if (Input.Down(KeyboardKey.A, KeyboardKey.Left)) mid.X -= pan;
        if (Input.Down(KeyboardKey.D, KeyboardKey.Right)) mid.X += pan;
        float hw = view.Width / 2 / zoom, hh = view.Height / 2 / zoom;
        mid.X = hw * 2 > tex.Width ? tex.Width / 2f : Math.Clamp(mid.X, hw, tex.Width - hw); mid.Y = hh * 2 > tex.Height ? tex.Height / 2f : Math.Clamp(mid.Y, hh, tex.Height - hh);
        Raylib.BeginScissorMode((int)view.X, (int)view.Y, (int)view.Width, (int)view.Height);
        Raylib.DrawRectangleRec(view, Pal.Hex("d9bd8a"));
        Vector2 M(float wx, float wy) => new(view.CX() + (wx / 8 - mid.X) * zoom, view.CY() + (wy / 8 - mid.Y) * zoom);
        var all = new Rectangle(M(0, 0), new Vector2(tex.Width, tex.Height) * zoom);
        Raylib.DrawTexturePro(tex, new Rectangle(0, 0, tex.Width, tex.Height), all, Vector2.Zero, 0, new Color(255, 248, 232, 255));
        // unexplored: bare parchment, with a few of the things people draw where they've never been
        var fog = S.FogTex();
        Raylib.DrawTexturePro(fog, new Rectangle(0, 0, fog.Width, fog.Height), all, Vector2.Zero, 0, Pal.Hex("e6cd9c"));
        Parchment(view, M);
        bool Seen(float wx, float wy) => S.Explored(wx, wy);

        // where the story leads next: a sketch of the weather, a lock, and who might know more
        var next = World.Seals.FirstOrDefault(z => !S.IsOpen(z));
        foreach (var q in World.Seals)
        {
            var c = M(q.Cx, q.Cy);
            if (S.IsOpen(q))
            {
                if (q.Id == "trench" ? Seen(q.Cx, q.Cy) : S.P.Visited.Contains(q.Id)) continue;
                float k = 1 + MathF.Sin(T * 3) * 0.08f;
                Raylib.DrawCircleLines((int)c.X, (int)c.Y, 11 * k, Pal.Hex("b4503a"));
                Text.Draw("?", c.X + 1, c.Y - 8, Pal.Hex("b4503a"), 2, Align.Center);
                if (over && Input.Hover(new Rectangle(c.X - 12, c.Y - 12, 24, 24))) Ui.Tooltip("Something new out there. Go and look!");
                continue;
            }
            // closed seas only show once you've bumped into them, or when they're next
            if (q != next && !Seen(q.Cx - q.Rx, q.Cy) && !Seen(q.Cx + q.Rx, q.Cy) && !Seen(q.Cx, q.Cy - q.Ry) && !Seen(q.Cx, q.Cy + q.Ry)) continue;
            float rx = q.Rx / 8 * zoom * 0.75f, ry = q.Ry / 8 * zoom * 0.75f; var col = Pal.Hex(SealColor(q.Kind));
            for (int i = 0; i < 30; i++)
            {
                float a = i * MathF.PI * 2 / 30 + T * 0.12f, wob = 1 + 0.06f * MathF.Sin(i * 2.3f + T * 1.3f);
                Raylib.DrawCircle((int)(c.X + MathF.Cos(a) * rx * wob), (int)(c.Y + MathF.Sin(a) * ry * wob), (4 + i % 3) * Math.Max(0.7f, zoom * 0.8f), Pal.A(Pal.Mix(col, Pal.Hex("8a6a44"), 0.25f), i % 2 == 0 ? 170 : 110));
            }
            Pics.Icon("lock", c.X, c.Y - 4, q == next ? 2 : 1);
            if (q == next) { Pics.Head(q.Helper, c.X + 20, c.Y - 2); Pics.Icon("excl", c.X + 30, c.Y - 12 + (int)(MathF.Sin(T * 4) * 1.5f)); }
            if (over && Input.Hover(new Rectangle(c.X - rx, c.Y - ry, rx * 2, ry * 2))) Ui.Tooltip(q == next ? $"Closed by wild weather. Help {Npcs.Name(q.Helper)}!" : "Closed by wild weather");
        }
        foreach (var l in Session.Legends)
        {
            if (!S.P.Flag("seen_" + l.Id) && !S.LegendBeaten(l.Id)) continue;
            var c = M(l.X, l.Y); bool up = S.LegendAwake(l);
            Raylib.DrawCircle((int)c.X, (int)c.Y, 9, Pal.Outline); Raylib.DrawCircle((int)c.X, (int)c.Y, 8, Pal.Hex(up ? "e8b83a" : "5a6478"));
            FishArt.Draw(l.Id, null, new Rectangle((int)c.X - 12, (int)c.Y - 8, 24, 16), !up);
            if (over && Input.Hover(new Rectangle(c.X - 9, c.Y - 9, 18, 18))) Ui.Tooltip(l.Fish.Name + (up ? "" : $"   back on day {S.P.Stat("rest_" + l.Id)}"));
        }
        if (S.MapTarget() is var (xx, xy)) { var c = M(xx * 16 + 8, xy * 16 + 8); Pics.Icon("treasure", c.X, c.Y + (int)(MathF.Sin(T * 4) * 1.5f)); }
        if (S.IsOpen("trench") && Seen(World.Trench.cx * 16, World.Trench.cy * 16)) { var tr = M(World.Trench.cx * 16, World.Trench.cy * 16); Text.DrawOutlined("Abyss Trench", tr.X, tr.Y - 4, Pal.Hex("c0b0ff"), Pal.Outline, 1, Align.Center); }
        foreach (var isl in World.Islands)
        {
            if (!S.P.Visited.Contains(isl.Id) && isl.Id != "willow") continue;
            var c = M(isl.Cx * 16, S.W.LandBox(isl.Id).Y);
            Text.DrawOutlined(isl.Name, c.X, c.Y - 12, Pal.White, Pal.Hex("4a3020"), 1, Align.Center);
        }
        foreach (var d in S.W.Docks)
        {
            if (!S.P.Visited.Contains(d.Region) && d.Region != "willow") continue;
            var c = M(d.PostPos.X, d.PostPos.Y); Ui.Icon(Art.Icons["anchor"], c.X - 6, c.Y - 6);
        }
        foreach (var h in S.Hotspots) if (Seen(h.X, h.Y)) { var c = M(h.X, h.Y); Raylib.DrawCircle((int)c.X, (int)c.Y, 3, Pal.Outline); Raylib.DrawCircle((int)c.X, (int)c.Y, 2, Pal.Gold); }
        foreach (var n in S.W.Npcs)
        {
            if (!n.Visible || n.Villager || !Seen(n.X, n.Y)) continue;
            bool quest = Quests.All.Any(q => q.Giver == n.Key && (S.QuestAvailable(q) || (S.P.Quests.ContainsKey(q.Id) && S.QuestComplete(q))));
            if (zoom < 0.9f && !quest) continue;
            var c = M(n.X, n.Y);
            Pics.Head(n.Key, c.X, c.Y - 2);
            if (quest) Pics.Icon("excl", c.X + 7, c.Y - 11 + (int)(MathF.Sin(T * 4) * 1.5f));
            if (over && Input.Hover(new Rectangle(c.X - 8, c.Y - 9, 16, 14))) Ui.Tooltip(n.Name);
        }
        if (S.P.Flag("lighthouse_lit")) { var c = M(S.W.LighthouseTop.X, S.W.LighthouseTop.Y); Raylib.DrawCircle((int)c.X, (int)c.Y + 8, 4 + MathF.Sin(T * 4), Pal.A(Pal.Gold, 160)); }
        // the boat races: only those you've sailed past
        foreach (var co in S.Courses)
            if (Seen(co.Gates[0].X, co.Gates[0].Y))
            {
                var c = M(co.Gates[0].X, co.Gates[0].Y);
                Pics.Icon("flag", c.X, c.Y);
                if (over && Input.Hover(new Rectangle(c.X - 6, c.Y - 6, 12, 12))) { float best = S.Record("race_" + co.Id); Ui.Tooltip(best > 0 ? $"Boat race. Your best: {best:0.0}s" : "Boat race"); }
            }
        if (!S.InBoat) { var bc = M(S.Boat.X, S.Boat.Y); Ui.Icon(Art.Icons["boat"], bc.X - 6, bc.Y - 6); }
        foreach (var f in S.Here)
        {
            var at = S.W.Surface(f.Puppet.Pl.X, f.Puppet.Pl.Y); var c = M(at.X, at.Y);
            Raylib.DrawCircle((int)c.X, (int)c.Y, 9, Pal.Outline); Raylib.DrawCircle((int)c.X, (int)c.Y, 8, Hud.FriendColor(f));
            Pics.Head(f.Hello.Look, c.X, c.Y);
            if (over && Input.Hover(new Rectangle(c.X - 9, c.Y - 9, 18, 18))) Ui.Tooltip(f.Name);
        }
        if (S.GoalSpot() is Vector2 goal)
        {
            var g = S.W.Surface(goal.X, goal.Y); var c = M(g.X, g.Y);
            float k = T % 1; Raylib.DrawCircleLines((int)c.X, (int)c.Y, 5 + k * 8, Pal.A(Pal.Hex("d0402a"), 1 - k)); Raylib.DrawCircleLines((int)c.X, (int)c.Y, 6 + k * 8, Pal.A(Pal.Hex("d0402a"), 1 - k));
        }
        var here = S.W.Surface(S.Pl.X, S.Pl.Y); var pc = M(here.X, here.Y);
        Raylib.DrawCircle((int)pc.X, (int)pc.Y, 9, Pal.Outline); Raylib.DrawCircle((int)pc.X, (int)pc.Y, 8, (int)(T * 3) % 2 == 0 ? Color.White : Pal.Gold);
        Pics.Head(S.Pl.Look, pc.X, pc.Y);
        Raylib.EndScissorMode();
        Ui.Frame(view.Inflate(1), Pal.Outline);
        Text.DrawOutlined($"{S.ExploredShare * 100:0}% charted", view.Right() - 6, view.Bottom() - 14, Pal.Paper, Pal.Hex("4a3020"), 1, Align.Right);
        ZoomBar(bar, least);
    }

    public const float MaxZoom = 4;
    public static float Zoom => zoom;
    public static Rectangle ZoomBarRect(Rectangle view) => new(view.X + 5, view.Bottom() - 19, 168, 15);
    static bool slide;

    /// <summary>-, a track you can drag, +, and how close you are, in percent.</summary>
    void ZoomBar(Rectangle bar, float least)
    {
        Ui.Soft(bar.Inflate(1), Pal.Outline); Ui.Soft(bar, Pal.PaperLight);
        var minus = new Rectangle(bar.X + 3, bar.Y + 2, 13, 11);
        var plus = new Rectangle(bar.Right() - 52, bar.Y + 2, 13, 11);
        if (Ui.Button(minus, "-")) zoom = Math.Clamp(zoom * 0.8f, least, MaxZoom);
        if (Ui.Button(plus, "+")) zoom = Math.Clamp(zoom * 1.25f, least, MaxZoom);
        var track = new Rectangle(minus.Right() + 7, bar.CY() - 2, plus.X - minus.Right() - 14, 4);
        // a log scale, so every step of the wheel moves the knob the same distance
        float span = MathF.Log(MaxZoom / least), k = span <= 0 ? 1 : MathF.Log(zoom / least) / span;
        var hit = new Rectangle(track.X - 4, bar.Y, track.Width + 8, bar.Height);
        if (Input.Hover(hit) && Input.Click) { slide = true; Input.ClickConsumed = true; }
        if (!Input.MouseDown) slide = false;
        if (slide) { k = Math.Clamp((Input.Mouse.X - track.X) / track.Width, 0, 1); zoom = least * MathF.Exp(k * span); }
        if (Input.Hover(bar) && Input.Wheel != 0) zoom = Math.Clamp(zoom * (Input.Wheel > 0 ? 1.25f : 0.8f), least, MaxZoom);
        Ui.RRect(track.Inflate(1), Pal.Outline); Raylib.DrawRectangleRec(track, Pal.PaperDark);
        Raylib.DrawRectangle((int)track.X, (int)track.Y, (int)(track.Width * k), (int)track.Height, Pal.HullLight);
        // a tick where the chart is drawn at its real size
        float one = span <= 0 ? -1 : MathF.Log(1 / least) / span;
        if (one is > 0 and < 1) Raylib.DrawRectangle((int)(track.X + track.Width * one), (int)track.Y - 2, 1, (int)track.Height + 4, Pal.InkLight);
        var knob = new Rectangle(track.X + track.Width * k - 3, bar.Y + 2, 7, 11);
        Ui.RRect(knob.Inflate(1), Pal.Outline); Ui.RRect(knob, slide || Input.Hover(hit) ? Pal.Select : Pal.Paper);
        Text.Draw($"{zoom * 100:0}%", bar.Right() - 5, bar.Y + 3, Pal.Ink, 1, Align.Right);
        if (Input.Hover(bar)) Ui.Tooltip("Zoom: scroll the wheel, drag the slider, or press + and -");
    }

    /// <summary>Little ink drawings on the empty parts of the chart.</summary>
    void Parchment(Rectangle view, Func<float, float, Vector2> M)
    {
        var ink = Pal.Hex("c09a64");
        for (int gy = 0; gy < World.SeaH; gy += 26)
            for (int gx = 0; gx < World.W; gx += 34)
            {
                float wx = (gx + 8 + Util.Hash01(gx, gy, 41) * 18) * 16, wy = (gy + 6 + Util.Hash01(gx, gy, 42) * 12) * 16;
                var p = M(wx, wy);
                if (p.X < view.X - 20 || p.Y < view.Y - 20 || p.X > view.Right() + 20 || p.Y > view.Bottom() + 20) continue;
                if (S.Explored(wx - 100, wy) || S.Explored(wx + 100, wy) || S.Explored(wx, wy - 60) || S.Explored(wx, wy + 60)) continue;
                int x = (int)p.X, y = (int)p.Y, kind = (int)(Util.Hash01(gx, gy, 43) * 9);
                if (kind < 6) { for (int i = -5; i <= 5; i++) Raylib.DrawPixel(x + i, y + (int)MathF.Round(MathF.Sin(i * 0.9f) * 1.6f), ink); if (kind < 3) for (int i = -4; i <= 4; i++) Raylib.DrawPixel(x + 3 + i, y + 5 + (int)MathF.Round(MathF.Sin(i * 0.9f) * 1.4f), ink); }
                else if (kind == 6) { for (int h = 0; h < 3; h++) for (int a = 0; a < 14; a++) { float an = MathF.PI * a / 13; Raylib.DrawPixel(x - 10 + h * 8 + (int)(MathF.Cos(an) * 4), y - (int)(MathF.Sin(an) * (6 - h)), ink); } Raylib.DrawRectangle(x - 16, y - 8, 4, 3, ink); }      // a sea serpent
                else if (kind == 7) { Raylib.DrawLine(x, y - 8, x, y + 8, ink); Raylib.DrawLine(x - 8, y, x + 8, y, ink); Raylib.DrawLine(x - 4, y - 4, x + 4, y + 4, ink); Raylib.DrawLine(x + 4, y - 4, x - 4, y + 4, ink); Raylib.DrawCircleLines(x, y, 5, ink); }
                else { Raylib.DrawLine(x - 6, y + 3, x + 6, y + 3, ink); Raylib.DrawLine(x - 4, y + 6, x + 4, y + 6, ink); Raylib.DrawLine(x - 6, y + 3, x - 4, y + 6, ink); Raylib.DrawLine(x + 6, y + 3, x + 4, y + 6, ink); Raylib.DrawLine(x, y + 2, x, y - 7, ink); Raylib.DrawLine(x, y - 7, x + 6, y + 1, ink); Raylib.DrawLine(x, y + 1, x + 6, y + 1, ink); }
            }
    }
}
