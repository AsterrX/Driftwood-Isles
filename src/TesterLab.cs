using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Small tools for looking at one thing at a time (DI_QUICK=people, or DI_QUICK=at with DI_AT).</summary>
public static partial class Tester
{
    /// <summary>Every body type, from every side, and no hat is cut off at the top when tall (DI_QUICK=bodies).</summary>
    static void Bodies()
    {
        var baseLook = new Look { Hat = "straw", Hair = "long", HairColor = "c98a3a", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a", Outfit = "vest" };
        var sheet = new Canvas(People.CW * 12, People.FH * 9);
        int row = 0;
        foreach (var h in Look.Heights) foreach (var b in Look.Builds)
        {
            var l = baseLook.Clone(); l.Build = b; l.Height = h;
            var s = People.BuildSheet(l);
            for (int d = 0; d < 4; d++) for (int k = 0; k < 3; k++)
            {
                int pose = new[] { 0, 2, 6 }[k];
                for (int y = 0; y < People.FH; y++) for (int x = 0; x < People.CW; x++) sheet.Set((d * 3 + k) * People.CW + x, row * People.FH + y, s.Get(pose * People.CW + x, d * People.FH + y));
            }
            row++;
        }
        sheet.Scaled(3).SavePng(Path.Combine(dir, "bodies.png"));
        // tall must not lose the top of any hat or hairdo
        int cut = 0;
        foreach (var hat in Items.Hats) foreach (var hair in Items.HairStyles)
        {
            var l = baseLook.Clone(); l.Hat = hat.Id; l.Hair = hair; l.Height = "tall";
            var s = People.BuildSheet(l);
            bool hit = false; for (int d = 0; d < 4 && !hit; d++) for (int x = 0; x < s.W; x++) if (s.Get(x, d * People.FH).A > 0) { hit = true; break; }
            if (hit) { cut++; Console.WriteLine($"  cut off: {hat.Id} {hair}"); }
        }
        Check(cut == 0, "tall anglers keep the whole of every hat and hairdo");
        Console.WriteLine(fails == 0 ? "BODIES OK" : $"BODIES: {fails} FAILED");
    }

    static void PeopleSheet()
    {
        var looks = People.NpcLooks.Values.ToList();
        foreach (var h in Items.Hats) looks.Add(new Look { Hat = h.Id, Hair = Items.HairStyles[looks.Count % Items.HairStyles.Length], HatColor = Items.ClothColors[looks.Count % 10] });
        foreach (var h in Items.HairStyles) looks.Add(new Look { Hat = "none", Hair = h, HairColor = Items.HairColors[looks.Count % 8] });
        foreach (var o in Items.Outfits) looks.Add(new Look { Hat = "none", Outfit = o.Id, Extra = Items.Extras[looks.Count % Items.Extras.Length], Shirt = Items.ClothColors[looks.Count % 10] });
        int cols = 4, cell = 24 * 9;
        var c = new Canvas(cols * cell + 8, (looks.Count + cols - 1) / cols * 38);
        c.Fill(Pal.Hex("7cb35e"));
        for (int i = 0; i < looks.Count; i++)
        {
            var s = People.BuildSheet(looks[i]);
            int x = i % cols * cell, y = i / cols * 38;
            foreach (var (k, dir, pose) in new[] { (0, 0, 0), (1, 1, 0), (2, 2, 0), (3, 2, 1), (4, 0, 1), (5, 2, 6), (6, 0, 7), (7, 2, 8), (8, 1, 7) })
                for (int py = 0; py < 36; py++) for (int px = 0; px < 24; px++) { var q = s.Get(pose * 24 + px, dir * 36 + py); if (q.A > 0) c.Set(x + k * 23 + px, y + py, q); }
        }
        c.Scaled(2).SavePng(Path.Combine(dir, "people.png"));
    }

    /// <summary>Every fish portrait, and one fish in every mutation.</summary>
    static void FishSheet()
    {
        var all = FishData.All.Where(f => !f.Junk).Select(f => (f.Id, (string)null)).Concat(Items.Mutations.Keys.Select(m => ("ryu_of_the_river", m))).ToList();
        int cols = 16; var c = new Canvas(cols * 50, (all.Count + cols - 1) / cols * 34); c.Fill(Pal.Paper);
        for (int i = 0; i < all.Count; i++)
        {
            var f = BigFish.Draw(FishData.ById[all[i].Item1]); if (all[i].Item2 != null) FishArt.Mutate(f, all[i].Item2);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 48; x++) { var q = f.Get(x, y); if (q.A > 0) c.Set(i % cols * 50 + x, i / cols * 34 + y, Pal.Mix(Pal.Paper, Pal.A(q, 255), q.A / 255f)); }
        }
        c.Scaled(2).SavePng(Path.Combine(dir, "fish.png"));
    }

    /// <summary>Every named prop picture on one sheet.</summary>
    static void PropSheet()
    {
        Raylib.BeginTextureMode(Render.Final); Raylib.ClearBackground(Pal.Hex("7cb35e"));
        int x = 4, y = 4, row = 0, page = 0;
        void Save() { Raylib.EndTextureMode(); var img = Raylib.LoadImageFromTexture(Render.Final.Texture); Raylib.ImageFlipVertical(ref img); Raylib.ImageResizeNN(ref img, Game.VW * 3, Game.VH * 3); Raylib.ExportImage(img, Path.Combine(dir, $"props{page++}.png")); Raylib.UnloadImage(img); Raylib.BeginTextureMode(Render.Final); Raylib.ClearBackground(Pal.Hex("7cb35e")); x = y = 4; row = 0; }
        foreach (var t in Art.T.Where(q => Environment.GetEnvironmentVariable("DI_ALL") == "1" || q.Value.Width > 13 && !q.Key.StartsWith("tree") && !q.Key.StartsWith("boat")).Select(q => q.Value).Concat(Art.Anim.Values.Select(a => a[0])).OrderByDescending(q => q.Height))
        {
            if (x + t.Width > Game.VW) { x = 4; y += row + 4; row = 0; }
            if (y + t.Height > Game.VH) Save();
            Raylib.DrawTexture(t, x, y, Color.White); x += t.Width + 4; row = Math.Max(row, t.Height);
        }
        Save(); Raylib.EndTextureMode();
    }

    /// <summary>How long a frame takes to draw at each quality, in milliseconds.</summary>
    static void Bench()
    {
        Game.StartSession(new Profile { Name = "Robin" }, 2);
        var S = ((PlayScreen)Game.Screen).S; S.Menu = null;
        S.Pl.X = Sq.X; S.Pl.Y = Sq.Y; S.P.Clock = 18;
        Raylib.SetTargetFPS(0);
        foreach (var size in new[] { (480, 270), (960, 600) })
            for (int p = 0; p < 4; p++)
            {
                Game.ForcedSize = size; Game.Settings.UsePreset(p); Frames(30);
                var w = System.Diagnostics.Stopwatch.StartNew(); Frames(200);
                Console.WriteLine($"bench {size} {SettingsData.Presets[p]}: {w.Elapsed.TotalMilliseconds / 200:0.00} ms");
            }
    }

    /// <summary>DI_AT="name:tx,ty,clock,weather;..." with real map tiles.</summary>
    static void ShotsAt(string list)
    {
        Game.StartSession(new Profile { Name = "Robin" }, 2);
        var S = ((PlayScreen)Game.Screen).S;
        S.Menu = null;
        Hud.Clean = Environment.GetEnvironmentVariable("DI_CLEAN") == "1";
        if (Environment.GetEnvironmentVariable("DI_TALL") == "1") { Game.ForcedSize = (1080, 1920); Frames(2); }
        if (Environment.GetEnvironmentVariable("DI_SEALED") != "1") { foreach (var r in World.RegionIds) if (r != "") S.P.Visited.Add(r); S.P.SetFlag("open_trench"); }
        foreach (var one in list.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var q = one.Split(':'); var a = q[1].Split(',');
            if (a[0].Contains('@')) { var h = a[0].Split('@'); var at = World.Spot(h[0], float.Parse(h[1]), float.Parse(a[1])); S.Pl.X = at.X; S.Pl.Y = at.Y; }
            else { S.Pl.X = float.Parse(a[0]) * 16 + 8; S.Pl.Y = float.Parse(a[1]) * 16 + 8; }
            S.P.Clock = float.Parse(a[2]); S.P.Weather = a[3]; S.P.WeatherLeft = 99;
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(60); S.Toasts.Clear(); Frames(1); S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            if (a.Length > 4) { S.QueueReveals(a[4]); Frames(175); Shot(q[0] + "_a"); Frames(220); }
            Shot(q[0]);
        }
    }
}
