using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The second trailer (DI_QUICK=trailer): a cold open with a soggy boot, a title slam, a montage cut to the beat of
/// Coral Cay's song, a hush, a sea legend, and the name. Anglers walk like people do (curves, stops, a look around),
/// and every sound the game makes while recording goes into the soundtrack at the frame it happened.
/// Frames go to [shots]/trailer2; swift tools/make_promo.swift turns them into an MP4.
/// </summary>
public static partial class Tester
{
    // ------------------------------------------------------------------ what's drawn on top
    static int flashAt = -99, flashLen = 8, bigAt, captionPop;
    static bool blackout;
    static string bigText;

    static void Hold(params KeyboardKey[] keys) { Input.SimDown.Clear(); foreach (var k in keys) Input.SimDown.Add(k); }
    static void Flash(int len = 8) { flashAt = recN; flashLen = len; }
    static void Say(string text) { caption = text; captionAt = recN; }
    static void Big(string text) { bigText = text; bigAt = recN; }

    // ------------------------------------------------------------------ the edit: a camera on top of the game
    static RenderTexture2D camRT;
    static float zoomNow = 1, zoomGoal = 1, zoomEase = 0.15f, punch, jolt; static Vector2 focus = new(0.5f, 0.5f);
    static bool sepia; static int tbcAt = -1;
    /// <summary>A quick bump in: the beat landing.</summary>
    static void Punch(float k = 0.1f, float shake = 3) { punch = Math.Max(punch, k); jolt = Math.Max(jolt, shake); }
    /// <summary>Eases the camera to a zoom (1 is the whole picture), at a point of the picture (0..1 each way).</summary>
    static void ZoomTo(float z, float ease = 0.15f, float fx = 0.5f, float fy = 0.5f) { zoomGoal = z; zoomEase = ease; focus = new(fx, fy); }
    static void CamReset() { zoomNow = zoomGoal = 1; punch = jolt = 0; focus = new(0.5f, 0.5f); sepia = false; tbcAt = -1; recDt = 1 / 60f; }
    static void CamTick() { zoomNow += (zoomGoal - zoomNow) * zoomEase; punch *= 0.78f; jolt *= 0.8f; if (punch < 0.002f) punch = 0; if (jolt < 0.2f) jolt = 0; }
    /// <summary>Freezes on this frame, in sepia, with the arrow. You know the one.</summary>
    static void ToBeContinued() { sepia = true; tbcAt = recN; recDt = 0; }

    /// <summary>Takes what the game just drew and re-frames it: zoomed, shaken, or aged.</summary>
    static void Camera()
    {
        float z = zoomNow + punch;
        if (z <= 1.002f && jolt == 0 && !sepia) return;
        int W = Game.VW, H = Game.VH;
        if (camRT.Id == 0 || camRT.Texture.Width != W || camRT.Texture.Height != H) { if (camRT.Id != 0) Raylib.UnloadRenderTexture(camRT); camRT = Raylib.LoadRenderTexture(W, H); }
        Raylib.EndTextureMode();
        Raylib.BeginTextureMode(camRT);
        Raylib.DrawTexturePro(Render.Final.Texture, new Rectangle(0, 0, W, -H), new Rectangle(0, 0, W, H), Vector2.Zero, 0, Color.White);
        Raylib.EndTextureMode();
        Raylib.BeginTextureMode(Render.Final);
        float w = W / z, h = H / z;
        float left = Math.Clamp(focus.X * W - w / 2, 0, W - w), top = Math.Clamp(focus.Y * H - h / 2, 0, H - h);
        var shake = new Vector2(MathF.Sin(recN * 12.9f), MathF.Cos(recN * 9.7f)) * jolt;
        Raylib.DrawTexturePro(camRT.Texture, new Rectangle(left, H - top - h, w, -h), new Rectangle(shake.X - Math.Abs(shake.X), shake.Y - Math.Abs(shake.Y), W + Math.Abs(shake.X) * 2, H + Math.Abs(shake.Y) * 2), Vector2.Zero, 0, Color.White);
        if (sepia)
        {
            // old photograph: everything washed toward brown, then warmed
            Raylib.DrawRectangle(0, 0, W, H, new Color(120, 96, 64, 110));
            Raylib.BeginBlendMode(BlendMode.Multiplied);
            Raylib.DrawRectangle(0, 0, W, H, new Color(255, 222, 170, 255));
            Raylib.EndBlendMode();
        }
    }

    /// <summary>The arrow, sliding in from the left: "TO BE CONTINUED", pointing back the way it came.</summary>
    static void DrawTbc()
    {
        if (tbcAt < 0) return;
        float k = Math.Clamp((recN - tbcAt) / 9f, 0, 1), e = 1 - (1 - k) * (1 - k) * (1 - k);
        string t = "TO BE CONTINUED";
        int sc = Game.VH > Game.VW ? 2 : 1;
        int tw = Text.Width(t, sc), aw = tw + 24 + 10 * sc, ah = 12 + 8 * sc;
        float x = -aw + (8 + aw) * e, y = Game.VH > Game.VW ? Game.VH * 0.66f : Game.VH - 44;
        var ink = Pal.Hex("2a2010"); var fill = Pal.Hex("d8c088"); var hi = Pal.Hex("f4e6b8");
        Vector2 P(float u, float v) => new(x + u, y + v);
        foreach (var (o, c) in new[] { (2f, ink), (0f, fill) })
        {
            // a tip on the left, a long body, a notched tail
            Raylib.DrawTriangle(P(-o, ah / 2), P(8 + 8 * sc + o, ah + o + 2), P(8 + 8 * sc + o, -o - 2), c);
            Raylib.DrawRectangle((int)(x + 6 + 8 * sc - o), (int)(y + 3 - o), (int)(aw - 6 - 8 * sc + o * 2), (int)(ah - 6 + o * 2), c);
        }
        Raylib.DrawRectangle((int)x + 6 + 8 * sc, (int)y + 4, aw - 8 - 8 * sc, 1, hi);
        Text.Draw(t, x + 12 + 8 * sc, y + ah / 2 - 4 * sc + 1, ink, sc);
    }

    static void DrawFx()
    {
        Camera();
        if (blackout) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, Color.Black);
        if (bigText != null)
        {
            float k = Math.Clamp((recN - bigAt) / (bigScale > 2 ? 2f : 14f), 0, 1);
            Text.DrawOutlined(bigText, Game.VW / 2, Game.VH * (bigScale > 2 ? 0.4f : 0.5f) - 4 * bigScale, Pal.A(bigScale > 2 ? Pal.White : Pal.Rope, k), Pal.A(Pal.Outline, k), bigScale, Align.Center);
        }
        if (caption != null)
        {
            // pops in with a little overshoot, and the honey line sweeps across under it.
            // On a tall clip it sits below TikTok's tabs and clear of the buttons down the right, wrapped to two lines if it must be.
            bool tall = Game.VH > Game.VW;
            var lines = new List<string> { caption };
            if (tall && Text.Width(caption) * 2 > Game.VW - 70 && caption.Contains(' '))
            {
                int mid = caption.Length / 2, cut = Enumerable.Range(0, caption.Length).Where(i => caption[i] == ' ').OrderBy(i => Math.Abs(i - mid)).First();
                lines = new() { caption[..cut], caption[(cut + 1)..] };
            }
            float k = Math.Clamp((recN - captionAt) / 7f, 0, 1), e = k - 1, back = 1 + 2.7f * e * e * e + 1.7f * e * e;
            int w = lines.Max(l => Text.Width(l)) * 2 + 24, h = 10 + lines.Count * 18;
            float cx = tall ? Game.VW * 0.47f : Game.VW / 2;
            int y = (captionTop ? (tall ? (int)(Game.VH * 0.15f) : 8) : Game.VH - 42) + (int)((1 - back) * 16);
            var r = new Rectangle(cx - w / 2, y, w, h);
            Raylib.DrawRectangleRec(r.Inflate(1), Pal.A(Pal.Outline, Math.Min(1, k * 2) * 0.9f));
            Raylib.DrawRectangleRec(r, Pal.A(Pal.Hex("1c2a44"), Math.Min(1, k * 2) * 0.88f));
            float line = Math.Clamp((recN - captionAt - 3) / 8f, 0, 1);
            Raylib.DrawRectangle((int)r.X + 6, (int)r.Bottom() - 4, (int)((r.Width - 12) * line), 1, Pal.Accent);
            for (int i = 0; i < lines.Count; i++)
                Text.DrawOutlined(lines[i], cx, y + 6 + i * 18, Pal.A(Pal.White, Math.Min(1, k * 2)), Pal.A(Pal.Outline, Math.Min(1, k * 2)), 2, Align.Center);
        }
        DrawTbc();
        float f = 1 - (recN - flashAt) / (float)flashLen;
        if (f > 0) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, Pal.A(Pal.White, f * f * 0.9f));
    }

    // ------------------------------------------------------------------ walking like a person
    /// <summary>
    /// Steers the angler along a curve through the points with the arrow keys, the way a player would: a direction is
    /// kept until the path has really turned, and the walk ends a few pixels short instead of fiddling at the spot.
    /// </summary>
    sealed class Walker
    {
        readonly Session S; readonly List<Vector2> path = new(); int at; KeyboardKey[] keys = Array.Empty<KeyboardKey>();
        public bool Done => at >= path.Count;
        public Walker(Session s, params Vector2[] points)
        {
            S = s;
            var p = new List<Vector2> { new(s.Pl.X, s.Pl.Y) }; p.AddRange(points);
            // a smooth curve through the points (Catmull-Rom), sampled every 6 px or so
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector2 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Count - 1, i + 2)];
                int n = Math.Max(1, (int)(Vector2.Distance(b, c) / 6));
                for (int k = 1; k <= n; k++) { float t = k / (float)n; path.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); }
            }
        }
        public void Step()
        {
            var me = new Vector2(S.Pl.X, S.Pl.Y);
            while (at < path.Count && Vector2.Distance(me, path[at]) < (at == path.Count - 1 ? 3 : 10)) at++;
            if (Done) { Input.SimDown.Clear(); return; }
            var d = path[at] - me;
            float ang = MathF.Atan2(d.Y, d.X);
            int k = ((int)MathF.Round(ang / (MathF.PI / 4)) + 8) % 8;
            // keep going the way we're going unless the path is now well off it
            float keptAng = KeysAngle(keys);
            if (keys.Length == 0 || float.IsNaN(keptAng) || MathF.Abs(MathF.IEEERemainder(ang - keptAng, MathF.PI * 2)) > 0.62f)
            {
                var ks = new List<KeyboardKey>();
                if (k is 7 or 0 or 1) ks.Add(KeyboardKey.D); if (k is 3 or 4 or 5) ks.Add(KeyboardKey.A);
                if (k is 1 or 2 or 3) ks.Add(KeyboardKey.S); if (k is 5 or 6 or 7) ks.Add(KeyboardKey.W);
                keys = ks.ToArray();
            }
            Input.SimDown.Clear(); foreach (var key in keys) Input.SimDown.Add(key);
        }
        static float KeysAngle(KeyboardKey[] ks)
        {
            float x = (ks.Contains(KeyboardKey.D) ? 1 : 0) - (ks.Contains(KeyboardKey.A) ? 1 : 0), y = (ks.Contains(KeyboardKey.S) ? 1 : 0) - (ks.Contains(KeyboardKey.W) ? 1 : 0);
            return x == 0 && y == 0 ? float.NaN : MathF.Atan2(y, x);
        }
    }

    // ------------------------------------------------------------------ the sound
    static readonly List<(int frame, string name, float pitch, float vol)> heard = new();
    static readonly List<(int from, int to, float[] song, float offset, float gain, int fadeIn, int fadeOut)> music = new();
    const float Beat104 = 30 * 60 / 104f;     // video frames per beat of Coral Cay's song

    static float[] CoralWithDrums(int beats)
    {
        var song = Composer.Build("coral");
        float beat = 60 / 104f;
        var b = new float[Math.Max(song.Length, (int)((beats + 2) * beat * Synth.SR))];
        for (int i = 0; i < b.Length; i++) b[i] = song[i % song.Length] * 0.85f;
        var d = new float[b.Length];
        for (int q = 0; q < beats; q++)
        {
            float t = q * beat; bool lastBar = q >= beats - 4;
            if (q % 4 is 0 or 2 || q % 8 == 7) Synth.Kick(d, t, 0.9f);
            if (q % 4 is 1 or 3) Synth.Noise(d, t, 0.18f, 0.42f, 22, 0.55f, 0.15f, seed: 11 + q);
            Synth.Shaker(d, t + beat / 2, 0.16f, seed: q);
            if (q % 2 == 0) Synth.Shaker(d, t, 0.09f, seed: q + 99);
            if (lastBar && q == beats - 1) for (int r = 0; r < 4; r++) Synth.Noise(d, t + r * beat / 4, 0.1f, 0.3f + r * 0.08f, 30, 0.6f, 0.2f, seed: 300 + r);
        }
        for (int i = 0; i < b.Length; i++) b[i] += d[i] * 0.55f;
        return b;
    }

    /// <summary>
    /// One of the island songs with a beat under it, for the short clips. beat is the length of one beat in seconds;
    /// meter 6 is a 6/8 (beat = an eighth); hits are extra frames to land a crash on (cuts, catches).
    /// </summary>
    static float[] SongWithDrums(string name, float beat, int frames, int meter = 4, IEnumerable<int> hits = null, float songGain = 0.85f)
    {
        var song = Composer.Build(name);
        int beats = (int)(frames / 30f / beat) + 4;
        var b = new float[Math.Max(song.Length, (int)((beats + 2) * beat * Synth.SR))];
        for (int i = 0; i < b.Length; i++) b[i] = song[i % song.Length] * songGain;
        var d = new float[b.Length];
        for (int q = 0; q < beats; q++)
        {
            float t = q * beat;
            if (meter == 6)
            {
                if (q % 6 == 0) Synth.Kick(d, t, 0.9f);
                if (q % 6 == 3) Synth.Noise(d, t, 0.18f, 0.42f, 22, 0.55f, 0.15f, seed: 11 + q);
                if (q % 12 == 5) Synth.Kick(d, t, 0.6f);
                Synth.Shaker(d, t, q % 3 == 0 ? 0.14f : 0.08f, seed: q);
            }
            else
            {
                if (q % 4 is 0 or 2 || q % 8 == 7) Synth.Kick(d, t, 0.9f);
                if (q % 4 is 1 or 3) Synth.Noise(d, t, 0.18f, 0.42f, 22, 0.55f, 0.15f, seed: 11 + q);
                Synth.Shaker(d, t + beat / 2, 0.16f, seed: q);
                if (q % 2 == 0) Synth.Shaker(d, t, 0.09f, seed: q + 99);
            }
        }
        foreach (int f in hits ?? Enumerable.Empty<int>())
        {
            float t = f / 30f; if (t * Synth.SR >= d.Length) continue;
            Synth.Kick(d, t, 1); Synth.Noise(d, t, 0.6f, 0.4f, 0.9f, 0.7f, 0.4f, seed: f);
        }
        for (int i = 0; i < b.Length; i++) b[i] += d[i] * 0.55f;
        return b;
    }

    static void WriteSoundtrack(string folder, int frames)
    {
        int n = (int)(frames / 30f * Synth.SR);
        var mix = new float[n];
        float F(int frame) => frame / 30f * Synth.SR;
        foreach (var (from, to, song, offset, gain, fadeIn, fadeOut) in music)
        {
            int a = (int)F(from), z = Math.Min(n, (int)F(to)), off = (int)(offset * Synth.SR), fi = (int)F(fadeIn), fo = (int)F(fadeOut);
            for (int i = a; i < z; i++)
            {
                float g = gain * Math.Min(1, fi <= 0 ? 1 : (i - a) / (float)fi) * Math.Min(1, fo <= 0 ? 1 : (z - i) / (float)fo);
                mix[i] += song[(i - a + off) % song.Length] * g;
            }
        }
        var cache = new Dictionary<string, float[]>();
        foreach (var (frame, name, pitch, vol) in heard)
        {
            if (!SfxLib.All.TryGetValue(name, out var def) || def.cat == "ui" && name is "hover") continue;
            if (!cache.TryGetValue(name, out var buf)) cache[name] = buf = def.build();
            float g = def.gain * vol * (name.StartsWith("step") ? 0.8f : 1.1f);
            int a = (int)F(frame);
            for (int i = 0; ; i++)
            {
                float src = i * pitch; int s0 = (int)src;
                if (s0 + 1 >= buf.Length || a + i >= n) break;
                mix[a + i] += (buf[s0] + (buf[s0 + 1] - buf[s0]) * (src - s0)) * g;
            }
        }
        // gentle limiting, so the loud bits don't crackle
        for (int i = 0; i < n; i++) mix[i] = MathF.Tanh(mix[i] * 1.1f) * 0.92f;
        using var w = new BinaryWriter(File.Create(Path.Combine(dir, folder, "music.wav")));
        w.Write("RIFF"u8.ToArray()); w.Write(36 + n * 2); w.Write("WAVEfmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Synth.SR); w.Write(Synth.SR * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8.ToArray()); w.Write(n * 2);
        for (int i = 0; i < n; i++) w.Write((short)(Math.Clamp(mix[i], -1, 1) * 30000));
    }

    // ------------------------------------------------------------------ the film
    static void Trailer()
    {
        Game.ForcedSize = (480, 270);
        Game.Overlay = DrawFx;
        Session.ShowReveals = false;
        heard.Clear(); music.Clear();
        RecTo("trailer2");
        Snd.Heard = (name, pitch, vol) => heard.Add((recN, name, pitch, vol));

        var p = new Profile { Name = "Marina", Coins = 25000, Level = 24 };
        p.Look = new Look { Hat = "bucket", HatColor = "e06050", Hair = "long", HairColor = "c98a3a", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a" };
        p.Flags.Add("intro");
        Game.StartSession(p, 3);
        var S = ((PlayScreen)Game.Screen).S;
        S.Menu = null; Hud.Clean = true;
        foreach (var r in World.RegionIds) if (r != "") S.P.Visited.Add(r);
        S.P.SetFlag("open_trench");
        void Place(Vector2 at, float clock, string weather = "clear", Dir face = Dir.Down)
        {
            S.Fish.Cancel(); S.Result = null; S.Menu = null; S.P.InBoat = false; S.Boat.Occupied = false; S.Climbing = -1; S.Emote = null;
            Input.SimDown.Clear();
            S.Pl.X = at.X; S.Pl.Y = at.Y; S.Pl.Face = face;
            S.P.Clock = clock; S.P.Weather = weather; S.P.WeatherLeft = 99;
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            var mute = Snd.Heard; Snd.Heard = null;
            Frames(40); S.Toasts.Clear(); S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Snd.Heard = mute;
        }
        void Reel(Action<int> extra = null, int most = 400)
        {
            // like a decent player: hold while the fish is above the middle of the bar
            int i = 0;
            while (S.Fish.State is "reel" or "haul" && i < most)
            {
                var F = S.Fish; float ahead = F.BarX + F.BarW / 2 + F.BarV * 0.16f;
                if (F.State == "reel" && F.FishX > ahead) Input.SimDown.Add(KeyboardKey.Space); else Input.SimDown.Remove(KeyboardKey.Space);
                extra?.Invoke(i);
                Rec("reel", 1); i++;
            }
            Input.SimDown.Remove(KeyboardKey.Space);
        }
        int Bar(int start, int k) => start + (int)MathF.Round(k * 4 * Beat104);
        void RecTo_(string scene, int until, Action<int> each = null) { if (until > recN) Rec(scene, until - recN, each); }

        // ---- 1. cold open: dawn on the dock, a quiet cast... and a boot
        var waves = Composer.Build("waves");
        var dock = Deck;
        Place(dock + new Vector2(-14, -64), 6.4f, "clear", Dir.Down);
        int open = recN;
        Rec("dawn", 16);
        var walk = new Walker(S, dock + new Vector2(-6, -30), dock);
        Rec("dawn_walk", 70, _ => walk.Step());
        Input.SimDown.Clear(); S.Pl.Face = Dir.Down;
        Rec("dawn_look", 14);
        Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Rec("cast", 20);
        Hold(); Input.SimReleased.Add(KeyboardKey.Space); Rec("cast", 40);
        S.Fish.DebugStart(new FishItem { Fid = "old_boot", W = 0.8f, Value = 2 }, S.Fish.Bob, "coast");
        int boot0 = recN;
        Reel(_ => { var F = S.Fish; if (F.State == "reel") F.Progress = Math.Max(F.Progress, Math.Min(0.999f, (recN - boot0) / 40f)); }, 120);
        Rec("boot", 38);
        S.Result = null; S.Feel("dots");
        Rec("boot_dots", 40);
        music.Add((open, recN, waves, 0, 0.55f, 20, 4));

        // ---- 2. the name, with a bang
        blackout = true; Rec("cut", 5); blackout = false;
        Hud.Clean = false;
        var mute0 = Snd.Heard; Snd.Heard = null; Game.Screen = new TitleScreen(); Frames(50); Snd.Heard = mute0;
        int m0 = recN;
        Flash(12); heard.Add((recN, "thud", 0.8f, 1.4f)); heard.Add((recN, "tada", 1f, 0.9f));
        RecTo_("title", Bar(m0, 1));

        // ---- 3. the montage: one bar each, cut on the downbeat
        int shot = 1;
        Game.Screen = new PlayScreen(S); Hud.Clean = true;

        // a stroll through Willowmere, a wave at a neighbour
        Place(World.Spot("willow", -5, 3.4f), 10, "clear", Dir.Right);
        Flash(5); Say("Explore cosy islands");
        walk = new Walker(S, World.Spot("willow", -1.5f, 2.2f), World.Spot("willow", 2.5f, 2.8f));
        int wave = -1;
        RecTo_("village", Bar(m0, shot + 1), i => { if (!walk.Done) walk.Step(); else if (wave < 0) { wave = i; S.Pl.Face = Dir.Down; S.Feel("wave"); } });
        shot++;

        // out on the open sea
        var boat = Items.Boats.First(b => b.Id == "sailboat");
        if (!S.P.Boats.Contains(boat.Id)) S.P.Boats.Add(boat.Id);
        var sea = World.Spot("coral", -36, 18);
        Place(sea, 11);
        S.P.Boat = boat.Id; S.Boat.Id = boat.Id; S.P.InBoat = true; S.Boat.Occupied = true;
        S.Boat.X = sea.X; S.Boat.Y = sea.Y; S.Boat.Heading = -0.4f; S.Boat.Vx = boat.Speed * 0.7f; S.Boat.Vy = -boat.Speed * 0.3f; S.Boat.Wake.Clear();
        S.CamX = S.Boat.X - Game.VW / 2; S.CamY = S.Boat.Y - Game.VH / 2;
        Say("Sail a big open sea");
        RecTo_("sail", Bar(m0, shot + 1), i => Hold(i < 26 ? new[] { KeyboardKey.D, KeyboardKey.W } : i < 44 ? new[] { KeyboardKey.D } : new[] { KeyboardKey.D, KeyboardKey.S }));
        Hold(); S.P.InBoat = false; S.Boat.Occupied = false;
        shot++;

        // the casino: two bars, a few chips, and the wheel lands
        var vera = S.W.Npcs.First(q => q.Key == "vera");
        Place(new Vector2(vera.X - 50, vera.Y + 46), 19.5f);
        var cm = new CasinoMenu(S); S.Menu = cm; cm.TestSit("roulette"); captionTop = true;
        Say("Bet big at the Shell Casino");
        int c0 = recN;
        RecTo_("roulette", c0 + 24, i => { if (i == 3) cm.TestBet("red", 500); if (i == 9) cm.TestBet("n17", 100); if (i == 14) cm.TestBet("d2", 200); if (i == 19) cm.TestBet("n17", 400); });
        cm.TestSpin(17);
        RecTo_("spin", Bar(m0, shot + 2));
        S.Menu = null; S.Toasts.Clear(); captionTop = false;
        shot += 2;

        // up the mountain
        var m = S.W.Peak;
        Place(m.Ledge(2, 0.85f), 13, "snow", Dir.Left); S.Climbing = 4;
        Flash(5); Say("Climb the frozen peak");
        RecTo_("climb", Bar(m0, shot + 1), i => Hold(i < 50 ? new[] { KeyboardKey.A } : Array.Empty<KeyboardKey>()));
        Hold(); shot++;

        // ...and the sled back down
        var sled = S.W.Props.First(q => q.Kind == "sled");
        Place(new Vector2(sled.X - 2, sled.Y + 10), 13, "snow", Dir.Up); S.Climbing = m.Legs - 1;
        Say("...and sled back down!");
        Rec("summit", 10);
        Input.SimPressed.Add(KeyboardKey.E);
        RecTo_("sled", Bar(m0, shot + 1));
        S.Toasts.Clear(); shot++;

        // be anyone: a new look on every off-beat
        Hud.Clean = false;
        var cs = new CreatorScreen(0); Game.Screen = cs; captionTop = true;
        Say("Be anyone you like");
        int b0 = recN, looks = 0;
        RecTo_("creator", Bar(m0, shot + 1), i => { if (recN - b0 >= looks * Beat104 + Beat104 / 2) { LookEditor.Randomize(cs.Look, null); cs.Look.Build = Look.Builds[looks % 3]; cs.Look.Height = Look.Heights[(looks * 2 + 1) % 3]; looks++; heard.Add((recN, "pop", 1 + looks * 0.06f, 0.9f)); } });
        captionTop = false; shot++;

        // fireworks over Lantern Isle
        Game.Screen = new PlayScreen(S); Hud.Clean = true;
        Place(World.Spot("lantern", 0, 4), 21.5f, "clear", Dir.Up);
        Flash(5); Say("Light up the night");
        int f0 = recN, rockets = 0;
        RecTo_("fireworks", Bar(m0, shot + 2), i => { if (rockets < 6 && recN - f0 >= rockets * Beat104) { float side = (rockets % 3 - 1) * 70; S.Rockets.Add(new Rocket { X = S.Pl.X + side, Y = S.Pl.Y + 70, C = Pal.HSV(rockets * 0.23f, 0.7f, 1) }); Snd.PlayVar("launch", 0.08f); if (rockets == 0) S.Feel("wow"); rockets++; } });
        shot += 2;
        int montageEnd = recN;
        music.Add((m0, montageEnd, CoralWithDrums(shot * 4), 0, 0.9f, 0, 3));

        // ---- 4. the hush
        caption = null; blackout = true;
        Big("But out in the deep...");
        heard.Add((recN + 6, "swell", 0.7f, 1.2f));
        Rec("hush", 54);
        bigText = null; blackout = false;

        // ---- 5. a legend
        var l = Session.Legends[5];     // Magmaw, under Ember Rock
        S.P.Rods.Add("leviathan"); S.P.Rod = "leviathan"; S.AddToHotbar("rod:leviathan", true, true);
        Place(new Vector2(l.X - 60, l.Y + 10), 20, "clear", Dir.Right);
        if (!S.P.Boats.Contains("dragonboat")) S.P.Boats.Add("dragonboat");
        S.P.Boat = "dragonboat"; S.Boat.Id = "dragonboat";
        Put(S, l.X - 60, l.Y + 10, true); S.Boat.Heading = 0; S.Pl.Face = Dir.Right;
        var mute1 = Snd.Heard; Snd.Heard = null; Frames(20); Snd.Heard = mute1;
        int boss0 = recN;
        S.Fish.Boss = l; S.Fish.Aim = new(1, 0); S.Fish.DebugBoss(l, new Vector2(l.X + 20, l.Y));
        Rec("rise", 2);
        while (S.Fish.Rising && recN - boss0 < 200) Rec("rise", 1);
        captionTop = true; Say("Hook the legends");
        int fight0 = recN;
        Reel(i =>
        {
            // a good fight, but one that ends in time: the line creeps in at least this fast
            var F = S.Fish; if (F.State == "reel") F.Progress = Math.Max(F.Progress, Math.Min(0.999f, (recN - fight0) / 150f));
            if (i == 40) caption = null;
        }, 420);
        RecTo_("haul", recN + 70);
        int bossEnd = recN;
        music.Add((boss0, bossEnd + 20, Composer.Build("boss"), 0, 0.8f, 10, 24));
        S.Result = null;

        // ---- 6. the name again
        caption = null; captionTop = false; Hud.Clean = false;
        var mute2 = Snd.Heard; Snd.Heard = null; Game.Screen = new TitleScreen(); Frames(50); Snd.Heard = mute2;
        int end0 = recN;
        Flash(10);
        Say("Free on Windows and Mac");
        Rec("end", 150);
        music.Add((end0, recN, Composer.Build("title"), 0, 0.85f, 6, 40));

        caption = null; Game.Overlay = null; Snd.Heard = null;
        File.WriteAllLines(Path.Combine(recDir, "scenes.txt"), new[] { $"trailer 0 {recN}" });
        WriteSoundtrack("trailer2", recN);
        Console.WriteLine($"TRAILER OK: {recN} frames, {recN / 30f:0.0}s, {heard.Count} sounds");
    }
}
