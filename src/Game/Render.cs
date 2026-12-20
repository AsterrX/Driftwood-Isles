using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Draws the world into render textures: scene, lighting and final composite.</summary>
public static unsafe class Render
{
    public static RenderTexture2D Scene, LightRT, Final;
    static RenderTexture2D ReflRT, ShadeRT, BloomA, BloomB, GroundRT, FieldRT;
    static Fx water, post, ghost, shade, shadePaint, brightPass, blur, seal;
    static Texture2D clouds, fogTex;
    static readonly List<Vector3> rain = new();
    static bool shadersOk;

    /// <summary>(Re)creates the render textures at the current view size.</summary>
    public static void Resize()
    {
        foreach (var rt in new[] { Scene, LightRT, Final, ReflRT, ShadeRT, BloomA, BloomB, GroundRT, FieldRT }) if (rt.Id != 0) Raylib.UnloadRenderTexture(rt);
        Scene = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        LightRT = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        Final = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        Raylib.SetTextureFilter(LightRT.Texture, TextureFilter.Bilinear);
        ReflRT = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        ShadeRT = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        BloomA = Raylib.LoadRenderTexture(Game.VW / 3, Game.VH / 3);
        BloomB = Raylib.LoadRenderTexture(Game.VW / 3, Game.VH / 3);
        Raylib.SetTextureFilter(BloomA.Texture, TextureFilter.Bilinear);
        Raylib.SetTextureFilter(BloomB.Texture, TextureFilter.Bilinear);
        GroundRT = Raylib.LoadRenderTexture(Game.VW, Game.VH); FieldRT = Raylib.LoadRenderTexture(Game.VW, Game.VH);
        Raylib.SetTextureFilter(FieldRT.Texture, TextureFilter.Bilinear);
        rain.Clear();
        int drops = Game.VW * Game.VH / 1000;
        for (int i = 0; i < drops; i++) rain.Add(new Vector3(Util.Rand(0, Game.VW), Util.Rand(0, Game.VH), Util.Rand(0.7f, 1.3f)));
    }

    public static void Init()
    {
        water = new Fx(Glsl.Water); post = new Fx(Glsl.Post); shade = new Fx(Glsl.Shade); shadePaint = new Fx(Glsl.ShadePaint);
        brightPass = new Fx(Glsl.Bright); blur = new Fx(Glsl.Blur); ghost = new Fx(Glsl.Ghost); seal = new Fx(Glsl.Seal);
        shadersOk = new[] { water, post, shade, shadePaint, brightPass, blur, seal }.All(f => f.Ok);
        // cloud shadows
        var c = new Canvas(256, 192);
        var r = new Random(3);
        for (int i = 0; i < 7; i++)
        {
            float cx = r.Next(20, 236), cy = r.Next(20, 172), rx = r.Next(24, 50), ry = r.Next(14, 26);
            for (int y = 0; y < 192; y++)
                for (int x = 0; x < 256; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d < 1) c.Blend(x, y, new Color(20, 30, 50, (int)((1 - d) * 40)));
                }
        }
        clouds = c.ToTexture();
        Raylib.SetTextureFilter(clouds, TextureFilter.Bilinear);
        Raylib.SetTextureWrap(clouds, TextureWrap.Repeat);
        var f = new Canvas(128, 72);
        for (int i = 0; i < 18; i++)
        {
            float cx = r.Next(0, 128), cy = r.Next(0, 72), rx = r.Next(12, 30), ry = r.Next(6, 12);
            for (int y = 0; y < 72; y++)
                for (int x = 0; x < 128; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d < 1) f.Blend(x, y, new Color(230, 234, 240, (int)((1 - d) * 50)));
                }
        }
        fogTex = f.ToTexture();
        Raylib.SetTextureFilter(fogTex, TextureFilter.Bilinear);
        Raylib.SetTextureWrap(fogTex, TextureWrap.Repeat);
    }

    public static Color Ambient(Session s) => Sky.At(s).Ambient;

    // ------------------------------------------------------------------ shadows and reflections
    static bool Upright(Entity e) => e switch
    {
        Prop p => !p.Hidden && p.Height >= 11 && (p.ShadowW > 0 || p.Solid != null || p.Kind is "building" or "tree" or "lighthouse") && !p.Flat,
        Player p => !p.Swimming || p.HopT > 0,
        Boat => false,
        Critter c => true,
        _ => true,
    };

    static float Foot(Entity e) => e is Prop p ? p.DrawY + p.Height - 2 : e.Y;

    static unsafe void Bend(float shear, float flat, float foot)
    {
        // x moves with height above the foot; y is squashed towards (or flipped past) the foot
        float* m = stackalloc float[16];
        for (int i = 0; i < 16; i++) m[i] = 0;
        m[0] = 1; m[4] = -shear; m[5] = flat; m[10] = 1; m[12] = foot * shear; m[13] = foot * (1 - flat); m[15] = 1;
        Rlgl.MultMatrixf(m);
    }

    readonly record struct Lamp(float X, float Y, float R, float K);

    /// <summary>Everything bright enough near the view to throw shadows: lanterns, fires, lava, whoever carries a light.</summary>
    static List<Lamp> Lamps(Session s, List<Entity> ents, int cx, int cy, float dark)
    {
        var l = new List<Lamp>();
        if (dark < 0.08f) return l;
        foreach (var e in ents)
            foreach (var (x, y, r, c) in e.Lights(s.Time))
                // a lantern hangs high: what counts is the ground right under it
                if (r >= 30) l.Add(new(x, MathF.Max(y, Foot(e) - 3), r * 1.25f, MathF.Min(1, dark * (c.R + c.G + c.B) / 430f)));
        foreach (var q in s.W.LavaLights) if (MathF.Abs(q.X - cx - Game.VW / 2) < Game.VW && MathF.Abs(q.Y - cy - Game.VH / 2) < Game.VH) l.Add(new(q.X, q.Y, 120, MathF.Max(dark, 0.3f)));
        if (s.InCave) foreach (var c in World.Caves) l.Add(new(c.DoorX * 16 + 8, c.DoorY * 16 + 20, 110, 1));
        foreach (var (x, y, _, left) in s.Flashes) l.Add(new(x, y + 60, 190, MathF.Min(1, left) * dark));
        return l;
    }

    static void DrawShades(Session s, List<Entity> ents, Sky sky, float dark, int cx, int cy, float t)
    {
        var lamps = Lamps(s, ents, cx, cy, dark);
        const float LampPower = 0.42f;
        ShadePower = MathF.Max(sky.ShadowPower, lamps.Count > 0 ? LampPower * dark : 0);
        if (ShadePower < 0.02f) { ShadePower = 0; return; }
        Raylib.BeginTextureMode(ShadeRT);
        Raylib.ClearBackground(Pal.Clear);
        Rlgl.DrawRenderBatchActive(); Rlgl.DisableBackfaceCulling();
        // the deepest shadow wins where several fall on the same spot
        Rlgl.SetBlendFactorsSeparate(1, 1, 1, 1, 0x8006, 0x8008); Raylib.BeginBlendMode(BlendMode.CustomSeparate);
        shade.Begin();
        float Lift(Entity e) => e is Player pl ? pl.Lift : e is Npc n ? n.Lift : 0;
        // the sun or the moon: the same way for everyone, but washed out where lamps burn
        if (sky.ShadowPower > 0.02f)
        {
            shade.Set("deep", sky.ShadowPower / ShadePower * (lamps.Count > 0 ? 0.8f : 1));
            foreach (var e in ents)
            {
                if (!Upright(e)) continue;
                Rlgl.PushMatrix(); Bend(sky.Shear, sky.Squash, MathF.Floor(Foot(e) - Lift(e) * 0.6f - cy)); e.Draw(cx, cy, t); Rlgl.PopMatrix();
            }
            Rlgl.DrawRenderBatchActive();
        }
        // lamps: every shadow points away from the light, longer the further off it is
        if (lamps.Count > 0)
            foreach (var e in ents)
            {
                if (!Upright(e) || e is Prop { Kind: "building" or "lighthouse" or "mill" }) continue;
                float ex = e is Prop p ? p.DrawX + p.Width / 2f : e.X, ey = Foot(e);
                if (ex < cx - 60 || ex > cx + Game.VW + 60 || ey < cy - 60 || ey > cy + Game.VH + 60) continue;
                (float k, Lamp l) a = default, b = default;
                foreach (var l in lamps)
                {
                    float dx = ex - l.X, dy = (ey - l.Y) * 1.3f, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < 7 || d > l.R) continue;
                    float k = l.K * MathF.Min(1, (l.R - d) / l.R * 1.5f) * MathF.Min(1, (d - 6) / 10);
                    if (k > a.k) { b = a; a = (k, l); } else if (k > b.k) b = (k, l);
                }
                foreach (var (k, l) in new[] { a, b })
                {
                    if (k < 0.07f) continue;
                    float dx = ex - l.X, dy = ey - l.Y, d = MathF.Max(1, MathF.Sqrt(dx * dx + dy * dy)), len = 0.32f + 0.75f * MathF.Min(1, d / l.R);
                    float flat = -dy / d * len * 0.8f; if (MathF.Abs(flat) < 0.14f) flat = flat < 0 ? -0.14f : 0.14f;
                    shade.Set("deep", MathF.Min(1, k * LampPower / ShadePower * (k == a.k ? 1 : 0.7f)));
                    Rlgl.PushMatrix(); Bend(dx / d * len, flat, MathF.Floor(ey - Lift(e) * 0.6f - cy)); e.Draw(cx, cy, t); Rlgl.PopMatrix();
                    Rlgl.DrawRenderBatchActive();
                }
            }
        shade.End();
        Raylib.EndBlendMode(); Rlgl.DrawRenderBatchActive(); Rlgl.EnableBackfaceCulling();
        Raylib.EndTextureMode();
    }

    static float ShadePower;

    static void DrawMirror(List<Entity> ents, int cx, int cy, float t)
    {
        Raylib.BeginTextureMode(ReflRT);
        Raylib.ClearBackground(Pal.Clear);
        Rlgl.DrawRenderBatchActive(); Rlgl.DisableBackfaceCulling();
        for (int i = 0; i < ents.Count; i++)
        {
            var e = ents[i];
            if (e is not Boat && !Upright(e)) continue;
            float foot = e is Boat ? e.Y + 5 : Foot(e);
            // nothing to see unless there is water below its feet
            if (!WetBelow(Game.W, e is Prop p ? p.X : e.X, foot, e is Prop q ? Math.Min(q.Height, 8) : 8)) continue;
            if (Tl.Plank(Game.W.At((int)(e.X / 16), (int)(e.Y / 16)))) foot += 7;
            foot = MathF.Floor(foot - cy);
            Rlgl.PushMatrix(); Bend(0, -1, foot);
            e.Draw(cx, cy, t);
            Rlgl.PopMatrix();
        }
        Rlgl.DrawRenderBatchActive(); Rlgl.EnableBackfaceCulling();
        Raylib.EndTextureMode();
    }

    static bool WetBelow(World w, float x, float y, float h)
    {
        for (float d = 2; d <= h + 8; d += 12) if (Tl.Water(w.At((int)(x / 16), (int)((y + d) / 16)))) return true;
        return Tl.Water(w.At((int)(x / 16) - 1, (int)((y + 10) / 16))) || Tl.Water(w.At((int)(x / 16) + 1, (int)((y + 10) / 16)));
    }

    // ------------------------------------------------------------------ walls of weather
    public static readonly Dictionary<string, (string a, string b, string c, string d, float swirl, float spark, float foam, string glow)> SealLooks = new()
    {
        ["current"] = ("2f7fae", "4aa3c8", "8fd0e4", "eefcff", 1.5f, 0, 1, ""), ["mist"] = ("b89ab8", "d8bcd0", "f0dce6", "fff6f2", 0.35f, 2, 0, "ffb0a0"),
        ["ice"] = ("7fa8d0", "aecbe6", "d8eaf6", "ffffff", 0.6f, 3, 0, ""), ["ghost"] = ("1f3a48", "2c5a60", "4a8a84", "8ee0c4", 0.5f, 2, 0, "50d0a8"),
        ["ash"] = ("2e2428", "4c3a3c", "6e5450", "9a7a6c", 0.9f, 1, 0, "ff7030"), ["star"] = ("2a2260", "43358e", "6a55c0", "a894f0", 0.8f, 2, 0, "8a78ff"),
        ["maelstrom"] = ("0c1c38", "163458", "2c5c86", "9cc8dc", 2.2f, 0, 1, ""), ["tide"] = ("1d6f8c", "2f9aae", "66c8cc", "d8fff4", 1.7f, 2, 1, "50d8e0"),
    };

    static Vector3 V3(string hex) { var c = Pal.Hex(hex); return new(c.R / 255f, c.G / 255f, c.B / 255f); }

    static void DrawSeal(Session s, Seal q, int cx, int cy, float t, bool fancy)
    {
        float open = s.SealOpen(q);
        if (open >= 1 || s.InCave) return;
        var box = new Rectangle(q.Cx - q.Rx * 1.42f - cx, q.Cy - q.Ry * 1.42f - cy, q.Rx * 2.84f, q.Ry * 2.84f);
        if (box.X > Game.VW || box.Y > Game.VH || box.X + box.Width < 0 || box.Y + box.Height < 0) return;
        var k = SealLooks[q.Kind];
        if (fancy)
        {
            seal.Begin();
            seal.Set("time", t % 3600).Set("res", new Vector2(Game.VW, Game.VH)).Set("cam", new Vector2(cx, cy)).Set("mid", new Vector2(q.Cx, q.Cy)).Set("rad", new Vector2(q.Rx, q.Ry))
                .Set("open", open).Set("me", new Vector2(s.Pl.X, s.Pl.Y - 6)).Set("cA", V3(k.a)).Set("cB", V3(k.b)).Set("cC", V3(k.c)).Set("cD", V3(k.d)).Set("swirl", k.swirl).Set("spark", k.spark).Set("foam", k.foam);
            Raylib.DrawRectangleRec(box, Color.White);
            seal.End();
            return;
        }
        // plain puffs of cloud
        int mx = (int)(q.Cx - cx), my = (int)(q.Cy - cy);
        float fade = 1 - open;
        Raylib.DrawEllipse(mx, my, q.Rx * 1.02f, q.Ry * 1.02f, Pal.A(Pal.Hex(k.b), fade));
        for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < 46; i++)
            {
                float a = i / 46f * MathF.Tau + t * 0.04f * (1 + k.swirl) * (ring % 2 == 0 ? 1 : 0.6f), e = 1.04f - ring * 0.16f + Util.Hash01(i, ring, 5) * 0.12f;
                float x = mx + MathF.Cos(a) * q.Rx * e, y = my + MathF.Sin(a) * q.Ry * e, r = 20 + Util.Hash01(i, ring, 6) * 16 + MathF.Sin(t + i) * 2;
                if (x < -50 || y < -50 || x > Game.VW + 50 || y > Game.VH + 50) continue;
                Raylib.DrawCircle((int)x, (int)y, r, Pal.A(Pal.Hex(ring == 0 ? k.c : i % 2 == 0 ? k.b : k.a), fade));
                Raylib.DrawCircle((int)(x - r * 0.25f), (int)(y - r * 0.3f), r * 0.55f, Pal.A(Pal.Hex(ring == 0 ? k.d : k.c), fade * 0.8f));
            }
    }

    // ------------------------------------------------------------------ world
    public static void DrawScene(Session s, bool fancy)
    {
        float shake = s.Shake > 0 && Game.Settings.ScreenShake ? s.Shake * 6 : 0;
        int cx = (int)MathF.Floor(s.CamX + Util.Rand(-shake, shake)), cy = (int)MathF.Floor(s.CamY + Util.Rand(-shake, shake));
        float t = s.Time;
        var W = s.W;
        fancy &= shadersOk;
        var g = Game.Settings;
        var sky = Sky.At(s);
        // who is in view, and what they cast on the ground and the water
        var ents = W.Visible(cx, cy, Game.VW, Game.VH, s.IsNight).ToList();
        if (!s.InBoat) ents.Add(s.Pl);
        if (s.DigSpot is Prop dig && Math.Abs(dig.X - cx - Game.VW / 2) < Game.VW && Math.Abs(dig.Y - cy - Game.VH / 2) < Game.VH) ents.Add(dig);
        foreach (var q in s.Finds) if (Math.Abs(q.X - cx - Game.VW / 2) < Game.VW && Math.Abs(q.Y - cy - Game.VH / 2) < Game.VH) ents.Add(q);
        var puppets = new Dictionary<Entity, Session> { [s.Pl] = s };
        bool Near(float x, float y) => Math.Abs(x - cx - Game.VW / 2) < Game.VW && Math.Abs(y - cy - Game.VH / 2) < Game.VH;
        foreach (var f in s.Here)
        {
            var p = f.Puppet;
            if (!p.InBoat && Near(p.Pl.X, p.Pl.Y)) { ents.Add(p.Pl); puppets[p.Pl] = p; }
            if (Near(p.Boat.X, p.Boat.Y)) { ents.Add(p.Boat); SeatSailor(p); }
        }
        foreach (var b in W.Balls) if (Near(b.X, b.Y)) ents.Add(b);
        if (Near(s.Boat.X, s.Boat.Y)) ents.Add(s.Boat);
        SeatSailor(s);
        ents.Sort((a, b) => a.SortY.CompareTo(b.SortY));
        float dark = DarkAt(sky);
        bool casts = fancy && g.Shadows, mirrors = fancy && g.Reflections;
        if (mirrors) DrawMirror(ents, cx, cy, t);
        if (casts) DrawShades(s, ents, sky, dark, cx, cy, t);

        W.LookAt(cx, cy, Game.VW, Game.VH, s.InBoat ? s.Boat.Vx : 0, s.InBoat ? s.Boat.Vy : 0);
        if (fancy)
        {
            // the water shader needs the ground and the coastline as pictures of this view
            Raylib.BeginTextureMode(GroundRT); W.DrawGround(cx, cy, Game.VW, Game.VH); Raylib.EndTextureMode();
            Raylib.BeginTextureMode(FieldRT); W.DrawGround(cx, cy, Game.VW, Game.VH, 0, 0, true); Raylib.EndTextureMode();
        }
        Raylib.BeginTextureMode(Scene);
        Raylib.ClearBackground(Pal.Hex("1f477c"));
        if (fancy) Raylib.DrawTextureRec(GroundRT.Texture, new Rectangle(0, 0, Game.VW, -Game.VH), Vector2.Zero, Color.White);
        else W.DrawGround(cx, cy, Game.VW, Game.VH);
        if (fancy)
        {
            water.Begin();
            water.Set("time", t % 3600).Set("mapPx", new Vector2(World.W * 16, World.H * 16)).Set("res", new Vector2(Game.VW, Game.VH)).Set("cam", new Vector2(cx, cy))
                .Set("detail", g.WaterFull ? 1 : 0).Set("refl", mirrors ? 1 : 0).Set("sun", sky.Sun).Set("low", sky.Low).Set("rain", s.P.Weather == "rain" && !s.InCave ? 0.8f : 0)
                .Set("stars", s.InCave ? 0 : (1 - sky.Sun) * (s.P.Weather is "clear" or "starfall" ? 1 : 0.25f)).Set("aurora", s.InCave ? 0 : sky.Aurora)
                .Tex("typeTex", W.TypeTex).Tex("fieldTex", FieldRT.Texture).Tex("groundTex", GroundRT.Texture).Tex("reflTex", ReflRT.Texture);
            Raylib.DrawTexturePro(W.DepthTex, new Rectangle(0, 0, World.W, World.H),
                new Rectangle(-cx, -cy, World.W * 16, World.H * 16), Vector2.Zero, 0, Color.White);
            water.End();
        }
        else SimpleWater(s, cx, cy, t);

        s.DrawShoal(cx, cy);
        s.DrawLegends(cx, cy);
        // hotspots
        foreach (var h in s.Hotspots)
        {
            float hx = h.X - cx, hy = h.Y - cy;
            if (hx < -30 || hy < -30 || hx > Game.VW + 30 || hy > Game.VH + 30) continue;
            float ph = (t * 0.8f + h.X * 0.01f) % 1f;
            float rad = 4 + ph * 11;
            Raylib.DrawEllipseLines((int)hx, (int)hy, rad, rad / 2, Pal.A(Pal.Hex("fffadc"), 1 - ph));
            for (int i = 0; i < 4; i++)
            {
                float a = t * 1.5f + i * 1.57f;
                float by = hy - (t * 12 + i * 5) % 12;
                Raylib.DrawRectangle((int)(hx + MathF.Cos(a) * 6), (int)by, 2, 2, new Color(240, 250, 255, 220));
            }
            if (((int)(t * 4 + h.X)) % 3 == 0) Raylib.DrawPixel((int)(hx + MathF.Sin(t * 3) * 8), (int)hy - 3, Pal.Gold);
        }
        s.Fish.DrawUnder(cx, cy);
        foreach (var f in s.Here) f.Puppet.Fish.DrawUnder(cx, cy);
        foreach (var f in s.Afloat)
        {
            var tex = Art.T["float_" + f.Kind];
            int fx = (int)(f.X - cx), fy = (int)(f.Y - cy + MathF.Sin(t * 2 + f.Phase) * 1.4f);
            float rr = (t * 0.7f + f.Phase) % 1f;
            Raylib.DrawEllipseLines(fx, (int)(f.Y - cy) + 3, 8 + rr * 7, 3 + rr * 3, new Color(240, 250, 255, (int)(170 * (1 - rr))));
            Raylib.DrawTexture(tex, fx - tex.Width / 2, fy - tex.Height + 5, Color.White);
            if ((int)(t * 2 + f.Phase) % 3 == 0) { Raylib.DrawRectangle(fx + 4, fy - 8, 1, 3, Color.White); Raylib.DrawRectangle(fx + 3, fy - 7, 3, 1, Color.White); }
        }
        DrawFalls(s, cx, cy, t);
        s.DrawRace(cx, cy);

        // entities
        if (casts && ShadePower > 0)
        {
            shadePaint.Begin();
            shadePaint.Set("power", ShadePower).Set("tint", sky.ShadowTint).Set("px", new Vector2(1f / Game.VW, 1f / Game.VH));
            Raylib.DrawTexturePro(ShadeRT.Texture, new Rectangle(0, 0, Game.VW, -Game.VH), new Rectangle(0, 0, Game.VW, Game.VH), Vector2.Zero, 0, Color.White);
            shadePaint.End();
        }
        foreach (var e in ents) e.DrawShadow(cx, cy);
        DrawSeaLife(s, cx, cy, t);
        foreach (var e in ents)
        {
            if (e is Player)
            {
                var who = puppets[e];
                bool behind = who.Fish.RodBehind;
                if (behind) who.Fish.DrawRod(cx, cy);
                e.Draw(cx, cy, t);
                if (!behind) who.Fish.DrawRod(cx, cy);
                DrawHeldFish(who, cx, cy);
            }
            else e.Draw(cx, cy, t);
        }
        // whoever is behind the mountain still shows as a soft shape
        if (W.Peak != null)
            foreach (var (e, who) in puppets)
                if (!who.InBoat && W.Peak.Side(e.X, e.Y) == 2)
                {
                    if (fancy) ghost.Begin();
                    e.Draw(cx, cy, t);
                    if (fancy) ghost.End();
                }
        if (s.InBoat) DrawHeldFish(s, cx, cy);
        foreach (var f in s.Here) { if (f.Puppet.InBoat) DrawHeldFish(f.Puppet, cx, cy); f.Puppet.Fish.DrawWorld(cx, cy, t); }
        s.DrawRopes(cx, cy);
        s.Fish.DrawWorld(cx, cy, t);

        foreach (var r in s.Rockets)
        {
            int rx = (int)(r.X - cx), ry = (int)(r.Y - r.Z - cy);
            Raylib.DrawRectangle(rx - 2, ry - 8, 4, 8, Pal.Outline); Raylib.DrawRectangle(rx - 1, ry - 7, 2, 6, r.C); Raylib.DrawRectangle(rx - 1, ry, 2, 3, (int)(t * 30) % 2 == 0 ? Pal.Gold : Color.White);
        }
        foreach (var q in World.Seals) DrawSeal(s, q, cx, cy, t, fancy);
        // world particles
        foreach (var p in s.Parts)
        {
            int x = (int)(p.X - cx), y = (int)(p.Y - cy);
            switch (p.Kind)
            {
                case "heart":
                    Raylib.DrawTexture(Art.Icons["heart"], x - 6, y - 6, Pal.A(Color.White, Math.Min(1, p.Life)));
                    break;
                case "butterfly":
                    int flap = ((int)(t * 10 + p.G * 5)) % 2;
                    Raylib.DrawRectangle(x - 2, y - flap, 2, 2, p.C);
                    Raylib.DrawRectangle(x + 1, y - flap, 2, 2, p.C);
                    Raylib.DrawRectangle(x, y, 1, 2, Pal.Outline);
                    break;
                case "firefly":
                {
                    float on = Math.Clamp(MathF.Sin(t * 2.4f + p.G * 4) * 1.6f, 0, 1) * Math.Min(1, p.Life);
                    if (on > 0.05f) { Raylib.DrawRectangle(x - 1, y - 1, 3, 3, Pal.A(p.C, on * 0.35f)); Raylib.DrawRectangle(x, y, 1, 1, Pal.A(p.C, on)); }
                    break;
                }
                case "mote":
                {
                    float on = Math.Clamp(Math.Min(p.Life, p.Max - p.Life) * 1.4f, 0, 1) * (0.6f + 0.4f * MathF.Sin(t * 2 + p.X * 0.3f));
                    Raylib.DrawPixel(x, y, Pal.A(p.C, on * p.C.A / 255f)); if (on > 0.8f) { Raylib.DrawPixel(x + 1, y, Pal.A(p.C, 0.25f)); Raylib.DrawPixel(x, y + 1, Pal.A(p.C, 0.25f)); }
                    break;
                }
                case "glint":
                {
                    int g0 = (int)(MathF.Sin(p.Life / p.Max * MathF.PI) * 3); var gc = new Color(255, 255, 255, 170);
                    Raylib.DrawRectangle(x - g0, y, g0 * 2 + 1, 1, gc); Raylib.DrawRectangle(x, y - g0, 1, g0 * 2 + 1, gc);
                    break;
                }
                case "petal":
                    Raylib.DrawRectangle(x, y, (int)(t * 5 + p.X * 0.1f) % 2 == 0 ? 2 : 1, 1, Pal.A(p.C, Math.Min(1, p.Life * 1.5f))); Raylib.DrawRectangle(x + (p.Vx > 0 ? 1 : -1), y + 1, 1, 1, Pal.A(p.C, Math.Min(1, p.Life)));
                    break;
                case "wisp":
                {
                    float on = Math.Clamp(Math.Min(p.Life, p.Max - p.Life), 0, 1) * (0.7f + 0.3f * MathF.Sin(t * 3 + p.G * 5));
                    Raylib.DrawCircle(x, y, 3, Pal.A(p.C, on * 0.25f)); Raylib.DrawCircle(x, y, 1.5f, Pal.A(p.C, on * 0.8f)); Raylib.DrawPixel(x, y, Pal.A(Color.White, on));
                    Raylib.DrawRectangle(x - (int)(p.Vx * 0.2f), y - (int)(p.Vy * 0.2f) + 2, 1, 2, Pal.A(p.C, on * 0.4f));
                    break;
                }
                case "bubble":
                    Raylib.DrawCircleLines(x, y, p.Size + 1, Pal.A(p.C, Math.Min(1, p.Life) * 0.8f)); Raylib.DrawPixel(x - 1, y - 1, Pal.A(Color.White, Math.Min(1, p.Life)));
                    break;
                case "ring":
                    Raylib.DrawEllipseLines(x, y, 2 + (1 - p.Life / p.Max) * 8, 1 + (1 - p.Life / p.Max) * 4, Pal.A(p.C, p.Life / p.Max));
                    break;
                case "burst": break;     // drawn after the light, in Composite: fireworks shine
                case "star":
                    for (int k = 0; k < 6; k++) Raylib.DrawPixel(x - (int)(p.Vx * k * 0.012f), y - (int)(p.Vy * k * 0.012f), Pal.A(p.C, 1 - k / 6f));
                    break;
                default:
                    Raylib.DrawRectangle(x, y, p.Size, p.Size, Pal.A(p.C, Math.Min(1, p.Life / Math.Max(0.01f, p.Max) * 2)));
                    break;
            }
        }

        // weather overlays
        if (s.P.Weather is "cloudy" or "rain" && !s.InCave && !(fancy && g.SkyFx))
        {
            float ox = cx * 1.0f - t * 8, oy = cy * 1.0f - t * 3;
            Raylib.DrawTexturePro(clouds, new Rectangle(ox * 0.5f, oy * 0.5f, Game.VW / 2f, Game.VH / 2f), new Rectangle(0, 0, Game.VW, Game.VH), Vector2.Zero, 0, Color.White);
        }
        if (s.P.Weather == "rain" && !s.InCave)
        {
            float dt = Raylib.GetFrameTime();
            for (int i = 0; i < rain.Count; i++)
            {
                var d = rain[i];
                d.X -= 70 * dt * d.Z; d.Y += 270 * dt * d.Z;
                if (d.Y > Game.VH)
                {
                    float sx = Util.Rand(0, Game.VW), sy = Util.Rand(0, Game.VH);
                    var z = W.ZoneAt(sx + cx, sy + cy);
                    if (z != null && z != "lava" && Util.Chance(0.5))
                        s.Parts.Add(new Particle { X = sx + cx, Y = sy + cy, Life = 0.4f, Max = 0.4f, C = new Color(200, 225, 240, 255), Kind = "ripple" });
                    d.Y -= Game.VH + 10; d.X = Util.Rand(0, Game.VW + 60);
                }
                if (d.X < -10) d.X += Game.VW + 20;
                rain[i] = d;
                Raylib.DrawLine((int)d.X, (int)d.Y, (int)(d.X - 2), (int)(d.Y + 6), new Color(175, 205, 235, 170));
            }
            foreach (var p in s.Parts.Where(p => p.Kind == "ripple"))
            {
                float rr = 1 + (0.4f - p.Life) * 18;
                Raylib.DrawEllipseLines((int)(p.X - cx), (int)(p.Y - cy), rr, rr / 2, Pal.A(p.C, p.Life * 2));
            }
        }
        if (s.P.Weather == "fog" && !fancy && !s.InCave)
        {
            float ox = cx * 0.5f + t * 6;
            Raylib.DrawTexturePro(fogTex, new Rectangle(ox * 0.25f, cy * 0.1f, Game.VW / 4f, Game.VH / 4f), new Rectangle(0, 0, Game.VW, Game.VH), Vector2.Zero, 0, new Color(255, 255, 255, 220));
        }
        Raylib.EndTextureMode();

        DrawLights(s, cx, cy);
    }

    /// <summary>Waterfalls (and one lavafall) pouring over the cliffs.</summary>
    static void DrawFalls(Session s, int cx, int cy, float t)
    {
        foreach (var (top, w, kind) in s.W.Falls)
        {
            int x0 = (int)(top.X - w / 2) - cx, y0 = (int)top.Y - 5 - cy, h = World.FaceH + 8;
            if (x0 < -40 || y0 < -60 || x0 > Game.VW + 40 || y0 > Game.VH + 40) continue;
            bool lava = kind == "lava";
            var (a, b, c) = lava ? (Pal.Hex("ff7a2a"), Pal.Hex("ffc050"), Pal.Hex("d8481a")) : (Pal.Hex("7cc8d8"), Pal.Hex("e8fbff"), Pal.Hex("5aa8c0"));
            float speed = lava ? 9 : 46;
            for (int x = 0; x < (int)w; x++)
            {
                int edge = Math.Min(x, (int)w - 1 - x), sy = edge == 0 ? 2 : edge == 1 ? 1 : 0;
                Raylib.DrawRectangle(x0 + x, y0 + sy, 1, h - sy, edge < 2 ? c : a);
                // streaks falling at their own pace
                float off = Util.Hash01(x, 7, 91) * 40, len = 4 + Util.Hash01(x, 8, 91) * 7, v = speed * (0.8f + Util.Hash01(x, 9, 91) * 0.5f);
                for (int k = 0; k < 2; k++)
                {
                    int yy = (int)((t * v + off + k * 19) % (h + len) - len), y1 = Math.Max(sy, yy), y2 = Math.Min(h, yy + (int)len);
                    if (y2 > y1 && Util.Hash01(x, k, 92) > 0.35f) Raylib.DrawRectangle(x0 + x, y0 + y1, 1, y2 - y1, Pal.A(b, lava ? 0.9f : 0.75f));
                }
            }
            // where it lands
            for (int k = 0; k < (lava ? 4 : 11); k++)
            {
                float ph = (t * (lava ? 0.8f : 1.9f) + Util.Hash01(k, 3, 93)) % 1f;
                int fx = x0 - 2 + (int)(Util.Hash01(k, 4, 93) * (w + 4)), r = 1 + (int)(MathF.Sin(ph * MathF.PI) * 3);
                Raylib.DrawCircle(fx, y0 + h - 1 - (int)(ph * 3), r, Pal.A(b, 0.85f - ph * 0.5f));
            }
        }
    }

    /// <summary>Dolphins that race the boat, the odd whale, and small fish jumping near the shore.</summary>
    static void DrawSeaLife(Session s, int cx, int cy, float t)
    {
        foreach (var d in s.SeaLife)
        {
            float k = d.T / d.Len;
            if (k < 0) continue;
            int x = (int)(d.X - cx), y = (int)(d.Y - cy);
            if (d.Kind == "whale")
            {
                float up = Math.Clamp(Math.Min(k, 1 - k) * 6, 0, 1);
                var w = k < 0.72f ? Art.T["whale"] : Art.T["fluke"];
                int show = (int)(w.Height * up);
                Raylib.DrawTextureRec(w, new Rectangle(0, 0, d.Right ? w.Width : -w.Width, show), new Vector2(x - w.Width / 2, y - show), Color.White);
                for (int i = -3; i <= 3; i++) Raylib.DrawRectangle(x + i * 9 - 4, y + (int)(MathF.Sin(t * 3 + i) * 1), 7, 1, new Color(240, 250, 255, (int)(200 * up)));
                continue;
            }
            float z = MathF.Sin(k * MathF.PI) * d.High;
            if (d.Kind == "dolphin")
            {
                var f = Art.Anim["dolphin"][Math.Clamp((int)(k * 5), 0, 4)];
                Raylib.DrawTextureRec(f, new Rectangle(0, 0, d.Right ? f.Width : -f.Width, f.Height), new Vector2(x - 16, y - 18 - z), Color.White);
            }
            else Raylib.DrawTextureRec(FishArt.Get(d.Kind), new Rectangle(0, 0, d.Right ? 24 : -24, 16), new Vector2(x - 12, y - 10 - z), Color.White);
        }
    }

    /// <summary>Puts whoever is sailing a boat on its bench, rod and all.</summary>
    static void SeatSailor(Session s) => s.Boat.DrawSailor = !s.InBoat ? null : (ox, oy, after) =>
    {
        bool behind = s.Fish.RodBehind;
        if (after) { if (!behind) s.Fish.DrawRod(ox, oy); return; }
        var at = s.Body;
        if (behind) s.Fish.DrawRod(ox, oy);
        bool rows = s.Boat.Id is "rowboat" or "kayak" && !s.Pl.Holding;
        People.Draw(s.Pl.Look, s.Pl.Face, s.Pl.Holding ? People.SitRod : rows ? People.Row + (MathF.Cos(s.Boat.Row) > 0 ? 0 : 1) : People.Sit, at.X - ox, at.Y - oy);
    };

    static void DrawHeldFish(Session s, float cx, float cy)
    {
        if (s.Fish.Busy || s.Pl.Swimming) return;
        var it = s.HeldFish;
        if (it == null) return;
        int scale = it.W >= 100 ? 3 : it.W >= 5 ? 2 : 1;
        float x = s.Body.X - 12 * scale - cx, y = s.Body.Y - s.Head + 5 - 13 * scale - cy;
        if (s.SwingT > 0)
        {
            // swung like a club: from over the head down to the front
            float k = 1 - s.SwingT / 0.28f, side = s.Pl.Face == Dir.Left ? -1 : 1;
            var f = Player.Vec(s.Pl.Face);
            float ang = s.Pl.Face is Dir.Left or Dir.Right ? side * (-80 + 130 * MathF.Min(1, k * 1.6f)) : side * (-60 + 120 * k);
            var at = new Vector2(s.Body.X - cx, s.Body.Y - 12 - cy) + f * (6 + 7 * MathF.Sin(k * MathF.PI));
            FishArt.Draw(it.Fid, it.Mut, new Rectangle(at.X, at.Y, 24 * scale, 16 * scale), false, side < 0, null, new Vector2(side < 0 ? 22 * scale : 2 * scale, 8 * scale), ang);
            return;
        }
        FishArt.Draw(it.Fid, it.Mut, new Rectangle((int)x, (int)y, 24 * scale, 16 * scale));
    }

    static void SimpleWater(Session s, int cx, int cy, float t)
    {
        var W = s.W;
        int x0 = cx / 16, y0 = cy / 16;
        for (int ty = Math.Max(0, y0); ty < Math.Min(World.H, y0 + Game.VH / 16 + 2); ty++)
            for (int tx = Math.Max(0, x0); tx < Math.Min(World.W, x0 + Game.VW / 16 + 2); tx++)
            {
                byte tt = W.T[ty * World.W + tx];
                if (!Tl.Water(tt)) continue;
                float h = Util.Hash01(tx, ty, 3);
                int X = tx * 16 - cx, Y = ty * 16 - cy;
                if (tt == Tl.Lava)
                {
                    float ph = (t * 0.5f + h * 10) % 1f;
                    if (h < 0.45f) Raylib.DrawCircle(X + (int)(h * 97) % 12 + 2, Y + (int)(h * 53) % 10 + 3, (int)(ph * 3), ph < 0.7f ? new Color(255, 200, 90, 255) : new Color(255, 150, 60, 255));
                    continue;
                }
                if (h < 0.5f)
                {
                    float ph = (t * 0.35f + h * 7) % 1f;
                    float a = MathF.Sin(ph * MathF.PI);
                    if (a > 0.2f) Raylib.DrawRectangle(X + (int)(h * 97) % 11 + (int)(ph * 3), Y + (int)(h * 53) % 12 + 2, 3, 1, Pal.A(Color.White, a * 0.6f));
                }
            }
    }

    static float DarkAt(Sky sky) => Math.Clamp((1 - Pal.Lum(sky.Ambient)) * 1.9f - 0.16f, 0, 1);

    static void DrawLights(Session s, int cx, int cy)
    {
        var amb = Ambient(s);
        float dark = DarkAt(Sky.At(s));
        Raylib.BeginTextureMode(LightRT);
        Raylib.ClearBackground(amb);
        if (dark > 0.02f)
        {
            Raylib.BeginBlendMode(BlendMode.Additive);
            foreach (var e in s.W.Visible(cx, cy, Game.VW, Game.VH, s.IsNight))
                foreach (var (x, y, r, c) in e.Lights(s.Time))
                    Glow(x - cx, y - cy, r, c, dark);
            foreach (var p in s.Parts) if (p.Kind == "firefly") Glow(p.X - cx, p.Y - cy, 12, new Color(150, 190, 70, 255), dark * Math.Clamp(MathF.Sin(s.Time * 2.4f + p.G * 4) * 1.6f, 0, 1));
            foreach (var l in s.W.LavaLights) Glow(l.X - cx, l.Y - cy, 120, new Color(255, 110, 40, 255), Math.Max(dark, 0.3f));
            if (s.InCave)
            {
                // a little lantern of your own, and daylight at the way out
                Glow(s.Pl.X - cx, s.Pl.Y - 8 - cy, 78 + MathF.Sin(s.Time * 7) * 1.5f, new Color(190, 160, 120, 255), dark);
                foreach (var c in World.Caves) Glow(c.DoorX * 16 + 8 - cx, c.DoorY * 16 + 8 - cy, 74, new Color(255, 244, 210, 255), 1);
            }
            else Glow(s.Pl.X - cx, s.Pl.Y - 8 - cy, 30, new Color(70, 58, 48, 255), dark);
            foreach (var fi in s.Here.Select(f => f.Puppet.Fish).Append(s.Fish)) if (fi.BossLight() is var (bx, by, br, bc)) Glow(bx - cx, by - cy, br, bc, dark);
            foreach (var f in s.W.Falls) if (f.kind == "lava") Glow(f.top.X - cx, f.top.Y + 14 - cy, 54, new Color(255, 120, 50, 255), Math.Max(dark, 0.3f));
            foreach (var (fx, fy, fc, ft) in s.Flashes) Glow(fx - cx, fy - cy, 150, fc, dark * Math.Min(1, ft) * 0.6f);
            // firework sparks shine on their own, or the night swallows them
            foreach (var p in s.Parts) if (p.Kind == "burst") Glow(p.X - cx, p.Y - cy, p.Size > 1 ? 9 : 6, p.C, dark * Math.Clamp(p.Life / p.Max * 1.6f, 0, 1));
            foreach (var r in s.Rockets) Glow(r.X - cx, r.Y - r.Z - cy, 40, new Color(255, 200, 120, 255), dark);
            foreach (var f in s.Here) { var b = f.Puppet.Body; Glow(b.X - cx, b.Y - 8 - cy, f.Puppet.InBoat ? 56 : s.InCave ? 78 : 30, f.Puppet.InBoat ? new Color(255, 200, 130, 255) : s.InCave ? new Color(190, 160, 120, 255) : new Color(70, 58, 48, 255), dark); }
            if (s.InBoat) Glow(s.Boat.X - cx, s.Boat.Y - cy - 4, 56, new Color(255, 200, 130, 255), dark);
            if (s.P.Flag("lighthouse_lit"))
            {
                var top = s.W.LighthouseTop;
                Glow(top.X - cx, top.Y - cy, 90, new Color(255, 240, 180, 255), dark * 0.5f);
                float ang = s.Time * 40 % 360;
                for (int k = 0; k < 2; k++)
                {
                    var tint = Pal.A(new Color(255, 245, 200, 255), dark * 0.4f);
                    Raylib.DrawTexturePro(Art.Beam, new Rectangle(0, 0, 128, 32), new Rectangle(top.X - cx, top.Y - cy, 520, 110),
                        new Vector2(0, 55), ang + k * 180, tint);
                }
            }
            foreach (var q in World.Seals)
                if (SealLooks[q.Kind].glow is { Length: > 0 } gl && s.SealOpen(q) is var op && op < 1)
                    for (int i = 0; i < 12; i++) { float a = i / 12f * MathF.Tau + s.Time * 0.03f; Glow(q.Cx + MathF.Cos(a) * q.Rx * 0.95f - cx, q.Cy + MathF.Sin(a) * q.Ry * 0.95f - cy, 150, Pal.Hex(gl), dark * 0.38f * (1 - op)); }
            if (s.Region == "starfall" || s.P.Weather == "starfall")
                Glow(World.Spot("starfall", 0, 3).X - cx, World.Spot("starfall", 0, 3).Y - cy, 300, new Color(120, 110, 220, 255), dark * 0.7f);
            Raylib.EndBlendMode();
        }
        Raylib.EndTextureMode();
    }

    static void Glow(float x, float y, float r, Color c, float k)
    {
        if (x < -r || y < -r || x > Game.VW + r || y > Game.VH + r) return;
        var tint = new Color((int)(c.R * k), (int)(c.G * k), (int)(c.B * k), 255);
        Raylib.DrawTexturePro(Art.Light, new Rectangle(0, 0, 64, 64), new Rectangle(x - r, y - r, r * 2, r * 2), Vector2.Zero, 0, tint);
    }

    /// <summary>Combines scene and lighting into Final. Leaves Final in texture mode for HUD drawing.</summary>
    public static void Composite(Session s, bool fancy)
    {
        fancy &= shadersOk;
        var sky = Sky.At(s);
        var amb = new Vector3(sky.Ambient.R / 255f, sky.Ambient.G / 255f, sky.Ambient.B / 255f);
        var g = Game.Settings;
        var src = new Rectangle(0, 0, Game.VW, -Game.VH);
        var dst = new Rectangle(0, 0, Game.VW, Game.VH);
        bool bloom = fancy && g.Bloom;
        if (bloom)
        {
            var small = new Rectangle(0, 0, BloomA.Texture.Width, BloomA.Texture.Height);
            var flip = new Rectangle(0, 0, BloomA.Texture.Width, -BloomA.Texture.Height);
            Raylib.BeginTextureMode(BloomA);
            brightPass.Begin(); brightPass.Set("amb", amb).Set("gain", 0.15f + 0.2f * sky.Low).Tex("lightTex", LightRT.Texture);
            Raylib.DrawTexturePro(Scene.Texture, src, small, Vector2.Zero, 0, Color.White);
            brightPass.End(); Raylib.EndTextureMode();
            for (int i = 0; i < 2; i++)
            {
                Raylib.BeginTextureMode(BloomB); blur.Begin(); blur.Set("dir", new Vector2((1f + i) / small.Width, 0));
                Raylib.DrawTexturePro(BloomA.Texture, flip, small, Vector2.Zero, 0, Color.White); blur.End(); Raylib.EndTextureMode();
                Raylib.BeginTextureMode(BloomA); blur.Begin(); blur.Set("dir", new Vector2(0, (1f + i) / small.Height));
                Raylib.DrawTexturePro(BloomB.Texture, flip, small, Vector2.Zero, 0, Color.White); blur.End(); Raylib.EndTextureMode();
            }
        }
        Raylib.BeginTextureMode(Final);
        Raylib.ClearBackground(Color.Black);
        if (fancy)
        {
            post.Begin();
            float fog = s.InCave ? 0 : s.P.Weather == "fog" ? 0.62f : sky.Mist;
            post.Set("amb", amb).Set("vignette", s.InCave ? 1.5f : 0.5f).Set("time", s.Time % 3600).Set("fog", fog).Set("fogCol", sky.FogColor)
                .Set("res", new Vector2(Game.VW, Game.VH)).Set("cam", new Vector2(MathF.Floor(s.CamX), MathF.Floor(s.CamY))).Set("bloom", bloom ? 0.85f : 0)
                .Set("cover", g.SkyFx && !s.InCave ? sky.Cover : 0).Set("rays", g.SkyFx && !s.InCave ? sky.Rays : 0).Set("rayCol", sky.RayColor).Set("raySide", sky.Shear >= 0 ? 1 : -1)
                .Set("grade", g.Grade ? 1 : 0).Set("shadowTint", sky.ShadowTone).Set("highTint", sky.HighTone).Set("sat", sky.Sat).Set("contrast", sky.Contrast)
                .Set("haze", g.SkyFx ? sky.Haze : 0).Set("bright", g.Brightness).Set("flash", s.Lightning).Set("night", 1 - sky.Sun)
                .Tex("lightTex", LightRT.Texture).Tex("bloomTex", BloomA.Texture);
            Raylib.DrawTexturePro(Scene.Texture, src, dst, Vector2.Zero, 0, Color.White);
            post.End();
        }
        else
        {
            Raylib.DrawTexturePro(Scene.Texture, src, dst, Vector2.Zero, 0, Color.White);
            Raylib.BeginBlendMode(BlendMode.Multiplied);
            Raylib.DrawTexturePro(LightRT.Texture, src, dst, Vector2.Zero, 0, Color.White);
            Raylib.EndBlendMode();
            if (g.Brightness > 1.01f) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(255, 255, 255, (int)((g.Brightness - 1) * 90)));
            else if (g.Brightness < 0.99f) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(0, 0, 0, (int)((1 - g.Brightness) * 255)));
            if (s.Lightning > 0.01f) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(220, 230, 255, (int)(Math.Min(1, s.Lightning) * 110)));
        }
        DrawBursts(s);
    }

    /// <summary>Firework sparks, on top of the lit scene so the night can't dim them: a bright head and a fading tail, twinkling as they die.</summary>
    static void DrawBursts(Session s)
    {
        int cx = (int)MathF.Floor(s.CamX), cy = (int)MathF.Floor(s.CamY);
        Raylib.BeginBlendMode(BlendMode.Additive);
        foreach (var p in s.Parts)
        {
            if (p.Kind != "burst") continue;
            int x = (int)(p.X - cx), y = (int)(p.Y - cy);
            float life = p.Life / p.Max, on = Math.Min(1, life * 2.2f);
            if (life < 0.35f && ((int)(s.Time * 24 + p.G * 3 + p.X) & 1) == 0) continue;
            for (int k = 4; k >= 1; k--) Raylib.DrawPixel(x - (int)(p.Vx * k * 0.02f), y - (int)(p.Vy * k * 0.02f), Pal.A(p.C, on * (0.7f - k * 0.15f)));
            Raylib.DrawRectangle(x, y, p.Size, p.Size, Pal.A(p.C, on));
            if (p.Size > 1 && life > 0.55f) Raylib.DrawPixel(x, y, Pal.A(Color.White, on));
        }
        Raylib.EndBlendMode();
    }
}
