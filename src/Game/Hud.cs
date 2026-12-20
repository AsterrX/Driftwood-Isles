using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public static class Hud
{
    const int SlotW = 22, Gap = 2, Slots = 10;
    static int HotbarX => (Game.VW - (Slots * SlotW + (Slots - 1) * Gap)) / 2;
    static int HotbarY => Game.VH - 27;
    static int HotbarRight => HotbarX + Slots * (SlotW + Gap) - Gap;
    // dragging a slot: press, move, release over another slot to swap them
    static int dragFrom = -1;
    static bool dragMoved;
    static Vector2 dragStart;
    public static bool Dragging => dragFrom >= 0;
    static int lastSel = -1;
    static float nameT;

    static readonly (string icon, string name, string key)[] MenuButtons =
    {
        ("bag", "Bag", ""), ("book", "Bestiary", ""), ("map", "Map", ""), ("quest", "Quests", ""),
    };

    public static Rectangle SlotRect(int i) => new(HotbarX + i * (SlotW + Gap), HotbarY, SlotW, SlotW);
    static int MenuIndex(string e) => e switch { "menu:bag" => 0, "menu:bestiary" => 1, "menu:map" => 2, _ => 3 };

    static string MenuKeyLabel(int i) => Input.KeyName(i switch { 0 => Game.Settings.KeyBag, 1 => Game.Settings.KeyBestiary, 2 => Game.Settings.KeyMap, _ => Game.Settings.KeyQuests });

    public static bool OverUi(Vector2 m)
    {
        var bar = new Rectangle(HotbarX - 4, HotbarY - 6, HotbarRight - HotbarX + 8, SlotW + 10);
        return Raylib.CheckCollisionPointRec(m, bar) || Raylib.CheckCollisionPointRec(m, BaitRect.Inflate(3))
            || Raylib.CheckCollisionPointRec(m, DialRect.Inflate(2)) || Raylib.CheckCollisionPointRec(m, LevelRect.Inflate(2));
    }

    public static string EntryName(Session s, string e)
    {
        if (string.IsNullOrEmpty(e)) return "Empty slot";
        if (e.StartsWith("rod:"))
        {
            var r = Items.RodById[e[4..]];
            return s.P.Enchants.TryGetValue(r.Id, out var en) ? $"{Items.EnchantById[en].Name} {r.Name}" : r.Name;
        }
        if (e.StartsWith("fish:") && int.TryParse(e[5..], out int uid))
        {
            var f = s.P.Bag.FirstOrDefault(x => x.Uid == uid);
            return f == null ? "" : $"{(f.Mut != null ? f.Mut + " " : "")}{FishData.ById[f.Fid].Name} ({Util.Kg(f.W)})";
        }
        if (e.StartsWith("item:")) return $"{Items.ItemById[e[5..]].Name} x{s.P.Item(e[5..])}";
        if (e.StartsWith("menu:"))
        {
            int mi = MenuIndex(e);
            string kn = MenuKeyLabel(mi);
            return MenuButtons[mi].name + (kn != "" ? $"  [{kn}]" : "");
        }
        return e;
    }

    // ------------------------------------------------------------------ level, coins
    public static Rectangle LevelRect => new(4, 4, 27, 27);

    /// <summary>A round badge: the number is your level, the ring around it fills up with experience.</summary>
    public static void LevelBadge(float cx, float cy, Session s, int r = 13)
    {
        var c = new Vector2((int)cx, (int)cy);
        Raylib.DrawCircleV(c, r + 1, Pal.Outline);
        Raylib.DrawCircleV(c, r, Pal.Hex("3c3248"));
        float f = s.P.Xp / (float)FishData.XpToNext(s.P.Level);
        Raylib.DrawRing(c, r - 4, r, -90, -90 + 360 * Math.Clamp(f, 0.001f, 1), 40, s.PerkPoints > 0 ? Pal.Gold : Pal.Hex("7ac0e8"));
        Raylib.DrawCircleV(c, r - 4, Pal.Outline);
        Raylib.DrawCircleV(c, r - 5, Pal.Paper);
        Text.Draw(s.P.Level.ToString(), cx + 1, cy - 3, Pal.Ink, 1, Align.Center);
    }

    static Rectangle DialRect => new(Game.VW - 52, 4, 48, 24);

    static readonly (float h, string top)[] Sky = { (0, "1c2250"), (5, "2a3068"), (6.2f, "e8a08a"), (8, "8ad0f0"), (16.5f, "8ad0f0"), (18.6f, "f09a6a"), (20.2f, "5a4a8a"), (21.5f, "1c2250"), (24, "1c2250") };

    /// <summary>A little window on the sky: the sun and moon cross it as the day goes by.</summary>
    static void DrawDial(Session s)
    {
        var P = s.P;
        var r = DialRect;
        Ui.Shadow(r);
        Ui.RRect(r.Inflate(1), Pal.Outline);
        Ui.RRect(r, Pal.Hull);
        var w = r.Inflate(-2);
        float h = P.Clock;
        var sky = Pal.Hex(Sky[0].top);
        for (int i = 0; i + 1 < Sky.Length; i++) if (h >= Sky[i].h && h <= Sky[i + 1].h) sky = Pal.Mix(Pal.Hex(Sky[i].top), Pal.Hex(Sky[i + 1].top), (h - Sky[i].h) / (Sky[i + 1].h - Sky[i].h));
        if (P.Weather is "rain" or "fog" or "cloudy") sky = Pal.Mix(sky, Pal.Hex(s.IsNight ? "2a3040" : "a8b4c0"), P.Weather == "cloudy" ? 0.35f : 0.65f);
        Raylib.BeginScissorMode((int)w.X, (int)w.Y, (int)w.Width, (int)w.Height);
        Raylib.DrawRectangleRec(w, sky);
        if (s.IsNight) for (int i = 0; i < 8; i++) Raylib.DrawRectangle((int)w.X + 3 + (i * 17) % 42, (int)w.Y + 2 + (i * 7) % 11, 1, 1, Pal.A(Color.White, 0.5f + 0.5f * MathF.Sin(s.Time * 2 + i)));
        float k = s.IsNight ? ((h + 4) % 24) / 10f : (h - 6) / 14f;
        Pics.Icon(s.IsNight ? "moon" : "sun", w.X + 2 + k * (w.Width - 4), w.Bottom() - 4 - MathF.Sin(k * MathF.PI) * 11);
        if (P.Weather is "cloudy" or "rain" or "fog") { float dx = MathF.Sin(s.Time * 0.4f) * 3; Pics.Icon(P.Weather == "cloudy" ? "cloud" : P.Weather, w.X + 12 + dx, w.Y + 7); Pics.Icon(P.Weather == "cloudy" ? "cloud" : P.Weather, w.X + 31 - dx, w.Y + 9); }
        if (P.Weather == "starfall") Pics.Icon("starfall", w.X + 14, w.Y + 7);
        // hills along the bottom
        for (int x = 0; x < (int)w.Width; x++) { int hh = 3 + (int)(MathF.Sin(x * 0.22f) * 1.4f + 0.5f); Raylib.DrawRectangle((int)w.X + x, (int)w.Bottom() - hh, 1, hh, s.IsNight ? Pal.Hex("2a4a48") : Pal.Hex("5aa05a")); }
        Raylib.EndScissorMode();
        int hr = (int)h, m = (int)((h - hr) * 60) / 10 * 10;
        if (Input.Hover(r)) Ui.Tooltip($"Day {P.Day}   {hr:00}:{m:00}   {P.Weather switch { "clear" => "Clear", "cloudy" => "Cloudy", "rain" => "Rain: faster bites", "fog" => "Fog", _ => "Starfall" }}");
        // what you've eaten and drunk
        float bx = r.X - 20;
        void Buff(string icon, float left, float full, string tip)
        {
            if (left <= 0) return;
            var b = new Rectangle(bx, 5, 16, 16);
            Ui.Panel(b, Style.Dark, false);
            Pics.Icon(icon, b.CX(), b.CY());
            Raylib.DrawRectangle((int)b.X, (int)b.Bottom() + 2, 16, 2, Pal.Outline);
            Raylib.DrawRectangle((int)b.X, (int)b.Bottom() + 2, (int)(16 * Math.Clamp(left / full, 0, 1)), 2, left < 0.7f ? Pal.Red : Pal.Green);
            if (Input.Hover(b)) Ui.Tooltip(tip);
            bx -= 21;
        }
        Buff("tea", P.LuckHours, 3, $"+50% luck   {P.LuckHours:0.0}h");
        Buff("brew", P.GiantHours, 3, $"Fish are 40% heavier   {P.GiantHours:0.0}h");
        Buff("goldbrew", P.GoldHours, 3, $"Fish are worth 25% more   {P.GoldHours:0.0}h");
        Buff("smoothie", P.JuiceHours, 4, $"Bites come 25% faster   {P.JuiceHours:0.0}h");
        Buff("coffee", P.CoffeeHours, 3, $"Faster feet & bites   {P.CoffeeHours:0.0}h");
        if (s.Company) Buff("heart", 1, 1, $"Fishing together: +{Session.CompanyLuck * 100:0}% luck");
        Buff("pan", P.FedHours, 8, $"+{P.FedLuck * 100:0}% luck, faster bites   {P.FedHours:0.0}h");
    }

    // ------------------------------------------------------------------ the quest you're following
    static string trackKey;
    static float trackT;

    static float DrawTracker(Session s, float ty)
    {
        var (q, step, ready, npc) = s.Goal();
        if (q == null) return ty;
        var o = step >= 0 && !ready ? q.Objectives[step] : null;
        int have = o != null ? s.ObjProgress(q, step) : 0;
        // a fresh quest or some progress opens the card for a moment; after that the picture says enough
        string key = $"{q.Id}{step}{ready}{have}";
        if (key != trackKey) { trackKey = key; trackT = 6; }
        trackT = Math.Max(0, trackT - Raylib.GetFrameTime());
        var pic = new Rectangle(4, ty, 30, 24);
        string line = ready || o == null ? $"Talk to {Npcs.Name(npc)}" : Quests.ObjectiveText(o);
        bool open = trackT > 0 || Input.Hover(pic);
        int w = open ? Math.Clamp(Math.Max(Text.Width(q.Title), Text.Width(line)) + 42, 60, 230) : 34 + (o == null ? 0 : o.Type == "catch_heavy" ? 36 : o.Count == 1 ? 0 : o.Count <= 6 ? o.Count * 8 + 2 : 50);
        var r = new Rectangle(4, ty, w, open ? (o != null && o.Count > 1 && o.Type != "catch_heavy" ? 34 : 25) : 24);
        Ui.Panel(r, Style.Dark, false);
        if (o == null) { Pics.Head(npc, r.X + 14, r.Y + 12); Pics.Icon(ready ? "check" : "excl", r.X + 25, r.Y + 8 + (int)(MathF.Sin(s.Time * 4) * 1.5f)); }
        else Pics.Objective(o, r.X + 16, r.Y + 12);
        if (open)
        {
            Text.Draw(Text.Fit(q.Title, w - 40), r.X + 34, r.Y + 4, Pal.Hex("f0dca0"));
            Text.Draw(Text.Fit(line, w - 40), r.X + 34, r.Y + 14, ready ? Pal.Hex("a8e0a0") : Pal.White);
            if (o != null && o.Count > 1 && o.Type != "catch_heavy")
            {
                if (o.Count <= 6) Pics.Progress(o, have, r.X + 34, r.Y + 28, Pal.White);
                else Ui.Bar(new Rectangle(r.X + 35, r.Y + 27, w - 42, 3), have / (float)o.Count, Pal.Green);
            }
        }
        else if (o != null) Pics.Progress(o, have, r.X + 33, r.Y + 12, Pal.White);
        return ty + r.Height + 5;
    }

    /// <summary>A small arrow at the edge of the screen towards something out of sight.</summary>
    static void Pointer(Session s, Vector2 to, Action<float, float> pic, Color c)
    {
        float x = to.X - s.CamX, y = to.Y - s.CamY;
        var view = new Rectangle(14, 14, Game.VW - 28, Game.VH - 58);
        if (Raylib.CheckCollisionPointRec(new Vector2(x, y), view)) return;
        var mid = new Vector2(s.Body.X - s.CamX, s.Body.Y - s.CamY);
        var d = Vector2.Normalize(new Vector2(x, y) - mid);
        var box = new Rectangle(44, 66, Game.VW - 88, Game.VH - 136);
        float k = 1e9f;
        if (d.X > 0.001f) k = Math.Min(k, (box.Right() - mid.X) / d.X); if (d.X < -0.001f) k = Math.Min(k, (box.X - mid.X) / d.X);
        if (d.Y > 0.001f) k = Math.Min(k, (box.Bottom() - mid.Y) / d.Y); if (d.Y < -0.001f) k = Math.Min(k, (box.Y - mid.Y) / d.Y);
        var p = mid + d * (Math.Max(30, k) + MathF.Sin(s.Time * 4) * 2);
        Raylib.DrawCircleV(p, 12, Pal.A(Pal.Outline, 170));
        Raylib.DrawCircleV(p, 11, Pal.A(Pal.Hex("3c3248"), 170));
        var tip = p + d * 19; var n = new Vector2(-d.Y, d.X);
        Raylib.DrawTriangle(tip + d * 2, p + d * 11 - n * 7, p + d * 11 + n * 7, Pal.Outline);
        Raylib.DrawTriangle(tip, p + d * 12 - n * 5, p + d * 12 + n * 5, c);
        pic(p.X, p.Y);
    }

    static Rectangle BaitRect => new(HotbarX - 31, HotbarY, SlotW, SlotW);

    static void DrawBait(Session s)
    {
        var r = BaitRect;
        var b = s.Bait;
        bool hov = Input.Hover(r);
        Raylib.DrawCircle((int)r.CX(), (int)r.CY(), 12, Pal.Outline);
        Raylib.DrawCircle((int)r.CX(), (int)r.CY(), 11, hov ? Pal.PaperLight : Pal.PaperDark);
        if (b != null)
        {
            Pics.Bait(b.Id, r.CX(), r.CY() - 2);
            Text.DrawOutlined(s.P.Baits[b.Id].ToString(), r.Right() + 1, r.Bottom() - 7, Pal.White, Pal.Outline, 1, Align.Right);
        }
        else Pics.Icon("worm", r.CX(), r.CY(), 1, new Color(255, 255, 255, 70));
        if (s.P.Baits.Count > 1 && !s.Knows("bait", 3, false)) Pics.Key("Q", r.CX() - 5, r.Y - 17, s.Time % 1 < 0.3f);
        if (!hov) return;
        Ui.Tooltip(b != null ? $"{b.Name}: {b.Desc}" : "No bait");
        if (Input.Clicked(r) && s.Menu == null && s.Result == null && !s.Fish.Busy) s.CycleBait();
    }

    /// <summary>No HUD at all, just the world (and a catch when it lands): for recording the trailer.</summary>
    public static bool Clean;

    public static void Draw(Session s)
    {
        var P = s.P;
        if (s.Fish.Cinematic) { s.Fish.DrawCinema(s.Time); return; }
        if (s.Omen is Legend om)
        {
            var (_, colour) = Fishing.Legendary(om.Id);
            Fishing.Showcase(om.Fish, s.OmenT, Session.OmenLen, s.Time, Pal.Hex(colour), "SEA LEGEND", $"Circles {om.Near}", true);
            return;
        }
        if (Clean) { if (s.Result != null) DrawResult(s); return; }
        bool play = s.Menu == null && s.Result == null;
        // ---------------- level & coins
        string coins = Util.Coins(P.Coins);
        var cr = new Rectangle(24, 9, Text.Width(coins) + 32, 17);
        Ui.Panel(cr, Style.Paper);
        Pics.Icon("coin", cr.X + 18, cr.CY());
        Text.Draw(coins, cr.X + 27, cr.Y + 5, Pal.Ink);
        DrawNextRod(s, cr);
        LevelBadge(17, 17, s);
        if (s.PerkPoints > 0) Pics.Icon("up", 28, 27 + (int)(MathF.Abs(MathF.Sin(s.Time * 4)) * -3));
        if (Input.Hover(LevelRect))
        {
            Ui.Tooltip($"Level {P.Level}   {P.Xp}/{FishData.XpToNext(P.Level)} XP" + (s.PerkPoints > 0 ? $"   {s.PerkPoints} to spend!" : "") + "  [P]");
            if (play && Input.Clicked(LevelRect)) s.Open(new PerkMenu(s));
        }
        DrawDial(s);

        float ty = DrawTracker(s, 36);
        if (s.DerbyOn)
        {
            var dr = new Rectangle(4, ty, 92, 24);
            Ui.Panel(dr, Style.Dark, false);
            int sec = (int)Math.Ceiling(s.DerbyT);
            Pics.Icon("clock", dr.X + 10, dr.Y + 8);
            Text.Draw($"{sec / 60}:{sec % 60:00}", dr.X + 19, dr.Y + 5, sec < 30 ? Pal.Hex("ff9a8a") : Pal.Hex("f0dca0"));
            Text.Draw($"{s.DerbyKg:0.0} kg", dr.Right() - 4, dr.Y + 5, Pal.White, 1, Align.Right);
            Ui.Bar(new Rectangle(dr.X + 5, dr.Y + 17, 82, 3), s.DerbyKg / s.DerbyGoal, Pal.Hex("7ab87a"));
        }
        if (s.Race != null) DrawRaceUi(s);
        DrawFriends(s);
        if (play)
        {
            if (s.Race != null) { var rc = s.Race; Pointer(s, rc.Course.Gates[rc.Next % rc.Course.Gates.Count], (x, y) => Pics.Icon("flag", x, y), Pal.Hex("ffb030")); }
            foreach (var f in s.Here) Pointer(s, s.WayTo(new Vector2(f.Puppet.Pl.X, f.Puppet.Pl.Y)), (x, y) => Pics.Head(f.Hello.Look, x, y), FriendColor(f));
            if (s.Race == null && !s.Fish.Busy && s.GoalSpot() is Vector2 spot)
            {
                var (q, step, ready, npc) = s.Goal();
                Pointer(s, s.WayTo(spot), (x, y) => { if (npc != null) Pics.Head(npc, x, y); else if (q.Objectives[step].Type.StartsWith("catch") || q.Objectives[step].Type == "deliver") Pics.Icon("fish", x, y); else Pics.Objective(q.Objectives[step], x, y); }, ready ? Pal.Green : Pal.Gold);
            }
        }

        if (s.Fish.Boss == null || s.Fish.State != "reel") { DrawBait(s); DrawHotbar(s); }   // a boss fight needs the room
        s.DrawHelp();
        DrawRacePrompt(s);
        DrawTurnHint(s);
        if (s.WheelOpen && play) DrawWheel(s);
        DrawBanner(s);
        DrawLegendPlate(s);
        DrawToasts(s);
        if (s.Result != null) DrawResult(s);
    }

    static string readyRod;
    /// <summary>Beside your coins: the next rod worth saving for, and how close you are. Its name and shop are on hover.</summary>
    static void DrawNextRod(Session s, Rectangle coins)
    {
        var rod = Items.NextRod(s.P);
        if (rod == null || !s.P.Flag("intro")) return;
        float k = Math.Min(1, s.P.Coins / (float)rod.Price); bool ready = k >= 1;
        var r = new Rectangle(coins.Right() + 3, coins.Y, 50, coins.Height);
        Ui.Panel(r, Style.Dark, false);
        Pics.Rod(rod.Id, r.X + 9, r.CY());
        var bar = new Rectangle(r.X + 19, r.CY() - 1, r.Width - 25, 3);
        var c = ready ? Pal.Mix(Pal.Gold, Color.White, 0.5f + 0.5f * MathF.Sin(s.Time * 6)) : Pal.Gold;
        Ui.Bar(bar, k, c);
        if (ready)
        {
            Pics.Icon("excl", r.Right() - 3, r.Y + 2 + (int)(MathF.Sin(s.Time * 5) * 1.5f));
            if (readyRod != rod.Id) { if (s.Time > 3) { s.Toast($"You can afford the {rod.Name}!", Pal.Gold, "rod"); Snd.Play("sparkle", 1.2f, 0.5f); } readyRod = rod.Id; }
        }
        else if (readyRod == rod.Id) readyRod = null;
        if (Input.Hover(r))
            Ui.Tooltip(rod.Shop == "hidden"
                ? $"Next rod: {rod.Name}  {(ready ? "ready to buy!" : Util.Coins(rod.Price - s.P.Coins) + " to go")}\nSold somewhere secret: {rod.SecretHint}"
                : $"Next rod: {rod.Name}  {(ready ? "ready to buy!" : Util.Coins(rod.Price - s.P.Coins) + " to go")}\nFrom {Items.ShopName(rod.Shop)}");
    }

    static float promptT;
    /// <summary>A small invitation when you drift up to a starting buoy. It never starts by itself.</summary>
    /// <summary>Where the mountain path bends: which key takes you round, until you've gone round a few times.</summary>
    static void DrawTurnHint(Session s)
    {
        int way = s.TurnWay;
        if (way == 0 || s.Menu != null || s.P.Stat("h_climb") > 600) return;
        bool back = way == 1;
        float x = s.Pl.X - s.CamX, y = s.Pl.Y - s.CamY - 38 + MathF.Round(MathF.Sin(s.Time * 4) * 1.5f);
        // a little arrow: up and into the mountain for W, down and out toward you for S
        for (int pass = 0; pass < 2; pass++)
        {
            var c = pass == 0 ? Pal.Outline : Pal.White; int o = pass == 0 ? 1 : 0;
            Raylib.DrawRectangle((int)x + 9 - o, (int)y - 4 - o, 2 + o * 2, 9 + o * 2, c);
            for (int j = 0; j < 4; j++) Raylib.DrawRectangle((int)x + 10 - j - o, (int)(back ? y - 7 + j : y + 7 - j) - o, j * 2 + 1 + o * 2, 1 + o * 2, c);
        }
        Pics.Key(back ? "W" : "S", x - 6, y - 4, s.Time % 1 < 0.3f);
        Text.DrawOutlined(back ? "round the back" : "out front", x + 2, y - 18, Pal.White, Pal.Outline, 1, Align.Center);
    }

    static void DrawRacePrompt(Session s)
    {
        var c = s.Menu == null && s.Result == null && !s.Fish.Busy && s.LineT <= 0 && s.Boat.Speed < 90 ? s.RaceHere : null;
        promptT = Math.Clamp(promptT + Raylib.GetFrameTime() * (c != null ? 5 : -5), 0, 1);
        if (c == null) return;
        float best = s.Record("race_" + c.Id);
        string say = best > 0 ? $"Best {best:0.0}s" : $"Bronze: {c.Par(1):0}s";
        int w = Text.Width(say) + 74;
        var r = new Rectangle((Game.VW - w) / 2, HotbarY - 30 + (1 - promptT) * 8, w, 18);
        Ui.Panel(r, Style.Dark, false);
        Pics.Key("E", r.X + 5, r.Y + 3, s.Time % 1 < 0.3f); Pics.Icon("flag", r.X + 26, r.CY()); Text.Draw("Race", r.X + 34, r.Y + 6, Pal.Hex("f0dca0"));
        Text.Draw(say, r.Right() - 6, r.Y + 6, Pal.White, 1, Align.Right);
    }

    static void DrawRaceUi(Session s)
    {
        var r = s.Race;
        var p = new Rectangle(Game.VW / 2 - 52, 5, 104, 25);
        Ui.Panel(p, Style.Dark, false);
        int live = r.Course.Medal(r.T);
        BoardMenu.Medal(p.X + 13, p.Y + 14, live);
        var (place, of) = s.Placing();
        if (of > 1) Text.DrawOutlined($"{place}/{of}", p.CX(), p.Bottom() + 4, place == 1 ? Pal.Gold : Pal.White, Pal.Outline, 2, Align.Center);
        Text.Draw($"{r.T:0.0}", p.CX() + 6, p.Y + 4, r.PassT > 0 ? Pal.Gold : Pal.White, 1, Align.Center);
        Text.Draw($"{r.Next - 1}/{r.Course.Gates.Count}", p.Right() - 5, p.Y + 4, Pal.Hex("f0dca0"), 1, Align.Right);
        if (live > 0) Ui.Bar(new Rectangle(p.X + 27, p.Y + 17, 71, 3), 1 - (r.T - (live < 3 ? r.Course.Par(live + 1) : 0)) / (r.Course.Par(live) - (live < 3 ? r.Course.Par(live + 1) : 0)), live == 3 ? Pal.Gold : live == 2 ? Pal.Hex("d0d8e4") : Pal.Hex("d08a50"));
    }

    static readonly string[] FriendColors = { "ff9a5a", "7ad0ff", "c8f07a", "ff9ad0" };
    public static Color FriendColor(Friend f) => Pal.Hex(FriendColors[f.Id % FriendColors.Length]);

    /// <summary>Who is here: faces under the sky, with their haul during a derby. Also the countdown of a race.</summary>
    static void DrawFriends(Session s)
    {
        if (s.Online)
        {
            float y = 34;
            foreach (var f in s.Here.OrderByDescending(f => s.DerbyOn ? f.DerbyKg : -f.Id))
            {
                string say = s.DerbyOn ? $"{f.DerbyKg:0.0} kg" : f.Name;
                int w = 24 + Text.Width(say);
                var r = new Rectangle(Game.VW - 4 - w, y, w, 16);
                Ui.Panel(r, Style.Dark, false);
                Pics.Head(f.Hello.Look, r.X + 11, r.CY());
                Text.Draw(say, r.X + 20, r.Y + 5, FriendColor(f));
                y += 19;
            }
            if (s.Net == Session.Link.Lost) { var r = new Rectangle(Game.VW - 22, y, 18, 16); Ui.Panel(r, Style.Dark, false); if (s.Time % 1 < 0.6f) Pics.Icon("wifi", r.CX(), r.CY()); if (Input.Hover(r)) Ui.Tooltip("Reconnecting..."); }
        }
        if (s.LineT > 0)
        {
            int n = (int)MathF.Ceiling(s.LineT); float k = s.LineT - (n - 1);
            Text.DrawOutlined(n.ToString(), Game.VW / 2, Game.VH / 2 - 70 - (int)(k * 6), n == 1 ? Pal.Hex("ff9a8a") : Pal.Gold, Pal.Outline, 4, Align.Center);
        }
    }

    static void DrawWheel(Session s)
    {
        var c = s.WheelCentre;
        var m = Input.Mouse - c;
        int hover = m.Length() is > 18 and < 62 ? (int)MathF.Round((MathF.Atan2(m.Y, m.X) + MathF.PI / 2) / (MathF.PI / 4) + 8) % 8 : -1;
        for (int i = 0; i < 8; i++)
        {
            var p = c + s.WheelSpot(i);
            bool h = i == hover;
            Raylib.DrawCircleV(p, h ? 15 : 13, Pal.Outline);
            Raylib.DrawCircleV(p, h ? 14 : 12, h ? Pal.White : Pal.Paper);
            Pics.Icon(Session.Emotes[i], p.X, p.Y);
            Text.DrawOutlined((i + 1).ToString(), p.X + 11, p.Y + 4, Pal.Paper, Pal.Outline, 1, Align.Center);
        }
    }

    static void DrawHotbar(Session s)
    {
        var P = s.P;
        if (P.HotbarSel != lastSel) { lastSel = P.HotbarSel; nameT = 2f; }
        nameT = Math.Max(0, nameT - Raylib.GetFrameTime());
        bool active = s.Menu == null && s.Result == null;
        if (!active) { dragFrom = -1; dragMoved = false; }
        for (int i = 0; i < Slots; i++)
        {
            var sr = SlotRect(i);
            bool sel = i == P.HotbarSel;
            if (sel) sr = sr.Move(0, -2);
            bool hov = Input.Hover(sr);
            Ui.RRect(sr.Inflate(1), sel ? Pal.Hull : Pal.Outline);
            Ui.RRect(sr, sel ? Pal.PaperLight : hov ? Pal.Mix(Pal.Paper, Color.White, 0.25f) : Pal.Paper);
            if (!sel) Ui.RRect(sr.Inflate(-2), Pal.PaperDark);
            else { Ui.Frame(sr.Inflate(1), Pal.Hull); Raylib.DrawRectangle((int)sr.X + 3, (int)sr.Bottom() + 1, (int)sr.Width - 6, 1, Pal.Hull); }
            string e = P.Hotbar[i];
            if (!(dragFrom == i && dragMoved)) DrawEntry(s, e, sr);
            Text.Draw(((i + 1) % 10).ToString(), sr.X + 2, sr.Y + 1, e == "" ? Pal.A(Pal.InkLight, 150) : Pal.InkLight);
            if (hov)
            {
                if (!dragMoved) Ui.Tooltip(EntryName(s, e) + (e == "" ? "" : "   (drag to move)"));
                if (Input.Click && active) { Input.ClickConsumed = true; dragFrom = i; dragStart = Input.Mouse; dragMoved = false; }
                if (Input.RClick && e != "" && active && !Dragging) s.RemoveFromHotbar(e);
            }
        }
        if (Dragging) UpdateDrag(s);
        if (nameT > 0)
        {
            string nm = EntryName(s, s.SelEntry);
            float a = Math.Min(1, nameT * 2);
            Text.DrawOutlined(Text.Fit(nm, 220), Game.VW / 2, HotbarY - 14, Pal.A(Pal.White, a), Pal.Outline, 1, Align.Center);
        }
    }

    static void UpdateDrag(Session s)
    {
        string e = s.P.Hotbar[dragFrom];
        if (e != "" && Vector2.Distance(Input.Mouse, dragStart) > 4) dragMoved = true;
        if (Input.MouseDown)
        {
            if (!dragMoved) return;
            for (int i = 0; i < Slots; i++)
                if (i != dragFrom && Input.Hover(SlotRect(i).Inflate(1))) Ui.Frame(SlotRect(i).Inflate(2), Pal.Gold);
            var g = new Rectangle((int)Input.Mouse.X - SlotW / 2, (int)Input.Mouse.Y - SlotW / 2 - 3, SlotW, SlotW);
            Ui.Shadow(g);
            Ui.RRect(g.Inflate(1), Pal.Hull);
            Ui.RRect(g, Pal.PaperLight);
            DrawEntry(s, e, g);
            return;
        }
        // released: swap with the slot under the mouse; a plain click selects
        int from = dragFrom;
        bool moved = dragMoved;
        dragFrom = -1; dragMoved = false;
        if (!moved) { s.SelectSlot(from); return; }
        for (int i = 0; i < Slots; i++)
            if (Input.Hover(SlotRect(i).Inflate(1))) { s.SwapHotbar(from, i); return; }
    }

    /// <summary>Draws what's in a hotbar slot (the slot's background is drawn by the caller).</summary>
    public static void DrawEntry(Session s, string e, Rectangle sr)
    {
        var P = s.P;
        if (e.StartsWith("rod:"))
        {
            var rd = Items.RodById[e[4..]];
            bool ench = P.Enchants.ContainsKey(rd.Id);
            if (ench) Raylib.DrawLineEx(new Vector2(sr.X + 5, sr.Y + 17), new Vector2(sr.X + 17, sr.Y + 5), 4, Pal.A(Pal.Hex(Items.EnchantById[P.Enchants[rd.Id]].Color), 0.35f + 0.2f * MathF.Sin(s.Time * 3)));
            var ic = RodArt.Icon(rd.Id); Raylib.DrawTexture(ic, (int)(sr.CX() - ic.Width / 2f), (int)(sr.CY() - ic.Height / 2f), Color.White);
        }
        else if (e.StartsWith("fish:") && int.TryParse(e[5..], out int uid))
        {
            var f = P.Bag.FirstOrDefault(x => x.Uid == uid);
            if (f != null) Raylib.DrawTextureRec(FishArt.Get(f.Fid, f.Mut), new Rectangle(1, 0, 22, 16), new Vector2(sr.X, sr.Y + 3), Color.White);
        }
        else if (e.StartsWith("menu:"))
        {
            int mi = MenuIndex(e);
            Ui.RRect(sr.Inflate(-2), Pal.Mix(Pal.PaperDark, Pal.Hex("c8d4c0"), 0.4f));
            Ui.Icon(Art.Icons[MenuButtons[mi].icon], sr.X + 5, sr.Y + 6);
            if ((mi == 1 && s.RewardsReady > 0) || (mi == 3 && P.Quests.Keys.Any(k => s.QuestComplete(Quests.ById[k])))) Badge(sr);
        }
        else if (e.StartsWith("item:"))
        {
            var it = Items.ItemById[e[5..]];
            if (Art.Icons.TryGetValue(it.Icon ?? "", out var ic)) Ui.Icon(ic, sr.X + 5, sr.Y + 4);
            Text.Draw(P.Item(it.Id).ToString(), sr.Right() - 2, sr.Bottom() - 9, Pal.Ink, 1, Align.Right);
        }
    }

    static void Badge(Rectangle sr)
    {
        Raylib.DrawCircle((int)sr.Right() - 1, (int)sr.Y + 1, 4, Pal.Outline);
        Raylib.DrawCircle((int)sr.Right() - 1, (int)sr.Y + 1, 3, Pal.Hex("d86050"));
        Text.Draw("!", sr.Right() - 2, sr.Y - 3, Pal.White);
    }

    /// <summary>
    /// Shows a control as a moving picture at the moment it's useful, right by the player.
    /// After it has been used a few times it never comes back.
    /// </summary>
    static void DrawHints(Session s, float cx, float cy)
    {
        if (Clean || s.Menu != null || s.Result != null || s.Busy || s.WheelOpen) return;
        float x = s.Body.X - cx, y = s.Body.Y - cy + 8, t = s.Time;
        void Row(float yy, params (string key, string icon, bool down)[] items)
        {
            float w = items.Sum(i => (i.key != null ? Math.Max(11, Text.Width(i.key) + 6) + 3 : 0) + (i.icon != null ? 15 : 0));
            float xx = x - w / 2;
            foreach (var (key, icon, down) in items)
            {
                if (key != null) xx += Pics.Key(key, xx, yy, down);
                if (icon != null) { Pics.Icon(icon, xx + 6, yy + 6); xx += 15; }
            }
        }
        void Arrows(float yy)
        {
            int on = (int)(t * 2) % 4;
            Pics.Key("W", x - 5, yy, on == 0); Pics.Key("A", x - 19, yy + 15, on == 1); Pics.Key("S", x - 5, yy + 15, on == 2); Pics.Key("D", x + 9, yy + 15, on == 3);
        }
        string f = s.Fish.State;
        if (f == "charge") { if (!s.Knows("cast", 2)) Row(y, ("SPACE", s.Fish.Power > 0.85f ? "up" : null, s.Fish.Power <= 0.85f)); return; }
        if (f == "bite") { if (!s.Knows("hook", 3)) Row(y, ("SPACE", null, t * 5 % 1 < 0.5f)); return; }
        if (s.Fish.Busy) return;
        if (s.InBoat)
        {
            if (!s.Knows("sail", 300)) Arrows(y + 10);
            else if (!s.Knows("boost", 2, false) && s.Boat.Speed > 60) Row(y + 10, ("SHIFT", "wind", t % 1.4f < 0.9f));
            return;
        }
        if (!s.Knows("move", 220)) { Arrows(y); return; }
        if (s.RodSelected && !s.Pl.Swimming && s.Target == null && !s.Knows("cast", 2) && s.WaterAhead()) { Row(y, ("SPACE", "fish", t % 1.6f < 1.1f)); return; }
        if (s.SelEntry.StartsWith("fish:") && !s.Knows("bonk", 2, false)) { Row(y, ("SPACE", "wow", t % 1 < 0.3f)); return; }
        if (s.SelEntry.StartsWith("item:") && s.SelEntry != "item:relic" && !s.Knows("use", 2, false)) { Row(y, ("SPACE", Items.ItemById[s.SelEntry[5..]].Icon, t % 1 < 0.3f)); return; }
        if (s.PerkPoints > 0 && !s.Knows("perks", 1, false)) { Row(y, ("P", "up", t % 1 < 0.3f)); return; }
        if (s.P.Level >= 2 && !s.Knows("emote", 1, false) && s.W.Npcs.Any(n => n.Visible && n.Villager && Vector2.Distance(new(n.X, n.Y), new(s.Pl.X, s.Pl.Y)) < 60)) Row(y, ("T", "smile", t % 1 < 0.3f));
    }

    static void DrawBanner(Session s)
    {
        if (s.BannerT <= 0 || s.Banner == null) return;
        float t = s.BannerT;
        float a = Math.Clamp(Math.Min(t / 0.5f, (3.2f - t) / 0.5f), 0, 1);
        string txt = s.Banner;
        int w = Text.Width(txt, 2) + 24;
        Text.DrawOutlined(txt, Game.VW / 2, 44 - (1 - a) * 6, Pal.A(Pal.White, a), Pal.A(Pal.Outline, a), 2, Align.Center);
        int ln = (int)(w * 0.36f * a);
        Raylib.DrawRectangle(Game.VW / 2 - ln, 62, ln * 2, 1, Pal.A(Pal.Gold, a));
        if (s.RevealText is string says) Text.DrawOutlined(says, Game.VW / 2, 67, Pal.A(Pal.Hex("f4e6b8"), a), Pal.A(Pal.Outline, a), 1, Align.Center);
    }

    /// <summary>Whose shadow that is.</summary>
    static void DrawLegendPlate(Session s)
    {
        var l = s.LegendNear;
        if (l == null || s.Menu != null || s.Result != null || s.Fish.State == "reel" || s.BannerT > 0 && s.RevealText != null) return;
        float k = Math.Min(1, s.LegendNearT / 0.4f);
        string name = l.Fish.Name; bool ok = s.MaxKg >= l.Fish.WMin;
        string sub = ok ? "Sea Legend - cast beside the shadow" : $"Sea Legend - needs a rod for {l.Fish.WMax:0} kg";
        int w = Math.Max(Text.Width(name, 1), Text.Width(sub)) + 48;
        var r = new Rectangle((Game.VW - w) / 2, -26 + 34 * k, w, 26);
        Ui.Panel(r, Style.Dark, false);
        Ui.RRect(new Rectangle(r.X + 4, r.Y + 4, 27, 18), Pal.Hex("3f7fa8"));
        FishArt.Draw(l.Id, null, new Rectangle(r.X + 5, r.Y + 5, 24, 16), !s.LegendBeaten(l.Id));
        Text.Draw(name, r.X + 34, r.Y + 5, Pal.Rarity(l.Fish.Rarity)); Text.Draw(sub, r.X + 34, r.Y + 15, ok ? Pal.Hex("e8dcc0") : Pal.Hex("ff9a8a"));
        if (s.LegendBeaten(l.Id)) Pics.Icon("trophy", r.Right() - 8, r.Y + 8);
    }

    static void DrawToasts(Session s)
    {
        var shown = s.Toasts.TakeLast(3).ToList();
        float y = Game.VH - (s.Fish.Boss != null && s.Fish.State == "reel" ? 112 : 60) - 15 * (shown.Count - 1);
        foreach (var t in shown)
        {
            float a = Math.Min(1, t.T / 0.4f);
            string txt = Text.Fit(t.Text, 300);
            int w = Text.Width(txt) + 12 + (t.Icon != null ? 14 : 0);
            var r = new Rectangle(Game.VW / 2 - w / 2 - 20, y, w, 13);
            Ui.Soft(r, Pal.A(Pal.Deep, (int)(225 * a)));
            float tx = r.X + 6;
            if (t.Icon != null && Art.Icons.TryGetValue(t.Icon, out var ic)) { Ui.Icon(ic, r.X + 3, r.Y + 1, 1, Pal.A(Color.White, a)); tx += 13; }
            Text.Draw(txt, tx, r.Y + 3, Pal.A(t.Color, a));
            y += 15;
        }
    }

    /// <summary>Animated aura for the rarest fish.</summary>
    public static void Aura(float cx, float cy, float radius, string rarity, float t)
    {
        if (rarity is not ("Mythic" or "Exotic" or "Secret")) return;
        int rays = rarity == "Secret" ? 12 : 8;
        for (int i = 0; i < rays; i++)
        {
            float a = t * (rarity == "Secret" ? 0.9f : 0.5f) + i * MathF.PI * 2 / rays;
            var col = rarity == "Secret" ? Pal.HSV(i / (float)rays + t * 0.2f, 0.5f, 1f) : Pal.Rarity(rarity);
            var p1 = new Vector2(cx + MathF.Cos(a) * radius * 0.3f, cy + MathF.Sin(a) * radius * 0.3f);
            var p2 = new Vector2(cx + MathF.Cos(a - 0.12f) * radius, cy + MathF.Sin(a - 0.12f) * radius);
            var p3 = new Vector2(cx + MathF.Cos(a + 0.12f) * radius, cy + MathF.Sin(a + 0.12f) * radius);
            Raylib.DrawTriangle(p1, p3, p2, Pal.A(col, 0.28f));
        }
    }

    static void DrawResult(Session s)
    {
        var c = s.Result;
        var f = FishData.ById[c.Item.Fid];
        int W = 236, H = 134;
        float t = s.ResultT;
        int tier = c.Snapped || f.Junk ? 0 : Math.Max(0, Array.IndexOf(FishData.Rarities, f.Rarity));
        // the card springs up, overshooting a little for the good ones
        float pop = Math.Min(1, t / (tier >= 2 ? 0.26f : 0.18f)), back = tier >= 2 ? 1 + 2.4f * MathF.Pow(pop - 1, 3) + 1.4f * MathF.Pow(pop - 1, 2) : pop;
        var r = new Rectangle((Game.VW - W) / 2, (Game.VH - H) / 2 - 22 + (int)((1 - back) * 20), W, H);
        bool top = f.Rarity is "Mythic" or "Exotic" or "Secret";
        if (tier >= 2) Reveal(s, r, tier, Pal.Rarity(f.Rarity), t);
        if (top && !c.Snapped) Aura(r.CX(), r.Y + 50, 120, f.Rarity, t);
        Ui.Panel(r);
        var rc = c.Snapped ? Pal.Red : Pal.Rarity(f.Rarity);
        Raylib.DrawRectangle((int)r.X + 4, (int)r.Y + 4, W - 8, 3, rc);
        Text.Draw(c.Snapped ? "SNAP!" : f.Junk ? "" : f.Rarity.ToUpper(), r.CX(), r.Y + 10, c.Snapped ? Pal.Red : Pal.OnPaper(rc), 1, Align.Center);
        float cx = r.CX(), cy = r.Y + 50;
        for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)cx, (int)cy, 30 - i * 7, Pal.Mix(Pal.Paper, rc, 0.12f + i * 0.1f));
        int scale = 4;
        int bob = (int)(MathF.Sin(t * 4) * 2);
        if (top && !c.Snapped)
            foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                FishArt.Draw(c.Item.Fid, null, new Rectangle(cx - 12 * scale + dx * 2, cy - 8 * scale + bob + dy * 2, 24 * scale, 16 * scale), true, false, Pal.A(rc, 0.6f));
        FishArt.Draw(c.Item.Fid, c.Item.Mut, new Rectangle(cx - 12 * scale, cy - 8 * scale + bob, 24 * scale, 16 * scale), c.Snapped);
        if (!c.Snapped && (c.Item.Mut is "Shiny" or "Rainbow" or "Golden" or "Starry" or "Celestial" || top))
            for (int i = 0; i < 6; i++)
            {
                float a = t * 2 + i * 1.05f;
                int sx = (int)(cx + MathF.Cos(a) * 30), sy = (int)(cy + MathF.Sin(a * 1.3f) * 19);
                Raylib.DrawRectangle(sx, sy, 1, 3, Color.White);
                Raylib.DrawRectangle(sx - 1, sy + 1, 3, 1, Color.White);
            }
        if (c.Snapped)
        {
            // the fish against what the line can take, and what to do about it
            float by = r.Y + 94;
            Pics.Icon("fish", r.CX() - 62, by); Text.Draw(Util.Kg(c.Item.W), r.CX() - 52, by - 4, Pal.Red);
            Text.Draw(">", r.CX(), by - 4, Pal.Ink, 1, Align.Center);
            Pics.Rod(s.P.Rod, r.CX() + 20, by); Text.Draw($"{c.MaxKg:0} kg", r.CX() + 32, by - 4, Pal.Ink);
            Pics.Head("pip", r.CX() - 20, r.Y + 116); Pics.Icon("rod", r.CX(), r.Y + 116); Pics.Icon("up", r.CX() + 18, r.Y + 116 - (int)(MathF.Abs(MathF.Sin(t * 4)) * 3));
        }
        else
        {
            string name = (c.Item.Mut != null ? c.Item.Mut + " " : "") + f.Name;
            Text.Draw(Text.Fit(name, W - 16), r.CX(), r.Y + 82, Pal.OnPaper(rc), 1, Align.Center);
            // how rare, how heavy, how much
            int stars = Array.IndexOf(FishData.Rarities, f.Rarity);
            if (stars >= 0)
                for (int i = 0; i <= stars; i++) Raylib.DrawPoly(new Vector2((int)r.CX() - stars * 4 + i * 8, r.Y + 96), 4, t * 3 > i ? 3.5f : 1, 0, Pal.OnPaper(rc));
            float by = r.Y + 109;
            string kg = Util.Kg(c.Item.W), val = c.Item.Value.ToString(), xp = "+" + c.Xp;
            float x = r.CX() - (Text.Width(kg) + Text.Width(val) + Text.Width(xp) + 3 * 13 + 24) / 2f;
            Pics.Icon("anchor", x + 5, by); Text.Draw(kg, x + 13, by - 4, c.Record ? Pal.Hex("b07818") : Pal.Ink); x += Text.Width(kg) + 25;
            Pics.Icon("coin", x + 5, by); Text.Draw(val, x + 13, by - 4, Pal.Ink); x += Text.Width(val) + 25;
            Pics.Icon("star", x + 5, by); Text.Draw(xp, x + 13, by - 4, Pal.Ink);
            if (!c.Kept)
            {
                Pics.Icon("full", r.CX() - 22, r.Y + 123); Pics.Icon("x", r.CX() - 8, r.Y + 123);
                Text.Draw("Bag full!", r.CX() + 2, r.Y + 119, Pal.Red);
            }
            else if (c.Note2 != null) Text.Draw(c.Note2, r.CX(), r.Y + 119, Pal.Hex("a07020"), 1, Align.Center);
            if (c.New)
            {
                var nb = new Rectangle(r.Right() - 42, r.Y - 6, 40, 13);
                Ui.RRect(nb.Inflate(1), Pal.Outline); Ui.RRect(nb, Pal.Hex("c85a50"));
                Text.Draw("NEW!", nb.CX(), nb.Y + 3, Pal.White, 1, Align.Center);
            }
            if (c.Record) Pics.Icon("trophy", r.X + 16, r.Y + 18 + (int)(MathF.Sin(t * 5) * 1.5f), 2);
        }
        if (tier >= 3) Shine(r, t - 0.2f);
        if (!Clean && t > 0.5f && ((int)(t * 2)) % 2 == 0) Text.Draw("SPACE", r.CX(), r.Bottom() + 4, Pal.White, 1, Align.Center);
    }

    /// <summary>
    /// What goes on behind the card for a good catch, more of it the rarer the fish: rings going out, from epic
    /// up slow rays of light, and from legendary up a flash of white as it lands.
    /// </summary>
    static void Reveal(Session s, Rectangle r, int tier, Color c, float t)
    {
        float cx = r.CX(), cy = r.Y + 50;
        if (tier >= 4 && t < 0.14f) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, Pal.A(Color.White, 0.5f * (1 - t / 0.14f)));
        if (tier >= 3 && tier < 5)
        {
            float a = Math.Clamp(t / 0.35f, 0, 1) * (tier >= 4 ? 0.2f : 0.14f);
            int n = tier >= 4 ? 10 : 8;
            for (int i = 0; i < n; i++)
            {
                float ang = t * 0.4f + i * MathF.Tau / n, l = 150 + (i % 2) * 40;
                var p0 = new Vector2(cx, cy);
                Raylib.DrawTriangle(p0, p0 + new Vector2(MathF.Cos(ang + 0.13f), MathF.Sin(ang + 0.13f)) * l, p0 + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * l, Pal.A(c, a));
            }
        }
        int rings = tier >= 4 ? 3 : tier >= 3 ? 2 : 1;
        for (int i = 0; i < rings; i++)
        {
            float k = (t - i * 0.12f) / 0.7f; if (k is < 0 or > 1) continue;
            float e = 1 - MathF.Pow(1 - k, 2.2f), rad = 30 + e * (tier >= 4 ? 230 : 170);
            for (int w = 0; w < 3; w++) Raylib.DrawCircleLines((int)cx, (int)cy, rad + w, Pal.A(w == 1 ? Pal.Mix(c, Color.White, 0.5f) : c, (1 - k) * 0.8f));
        }
        // a few sparks thrown out from it
        if (tier >= 3)
            for (int i = 0; i < 14; i++)
            {
                float k = (t - Util.Hash01(i, 1, 9) * 0.25f) / 0.9f; if (k is < 0 or > 1) continue;
                float ang = Util.Hash01(i, 2, 9) * MathF.Tau, d = (40 + Util.Hash01(i, 3, 9) * 110) * (1 - MathF.Pow(1 - k, 2));
                int sx = (int)(cx + MathF.Cos(ang) * d * 1.3f), sy = (int)(cy + MathF.Sin(ang) * d * 0.8f + k * k * 20);
                var sc = Pal.A(i % 3 == 0 ? Color.White : Pal.Mix(c, Color.White, 0.3f), 1 - k);
                Raylib.DrawRectangle(sx, sy - 1, 1, 3, sc); Raylib.DrawRectangle(sx - 1, sy, 3, 1, sc);
            }
    }

    /// <summary>A gleam running across the card, once.</summary>
    static void Shine(Rectangle r, float t)
    {
        float k = t / 0.45f; if (k is < 0 or > 1) return;
        Raylib.BeginScissorMode((int)r.X + 3, (int)r.Y + 3, (int)r.Width - 6, (int)r.Height - 6);
        float x = r.X - 40 + (r.Width + 80) * k;
        for (int i = 0; i < 3; i++)
        {
            float w = i == 1 ? 10 : 4, off = i == 0 ? -9 : i == 2 ? 13 : 0;
            Quad(new(x + off, r.Y), new(x + off + w, r.Y), new(x + off + w - 30, r.Bottom()), new(x + off - 30, r.Bottom()), Pal.A(Color.White, i == 1 ? 0.32f : 0.18f));
        }
        Raylib.EndScissorMode();
    }

    static void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
    {
        Raylib.DrawTriangle(a, c, b, col); Raylib.DrawTriangle(a, d, c, col);
        Raylib.DrawTriangle(a, b, c, col); Raylib.DrawTriangle(a, c, d, col);
    }

    /// <summary>Labels drawn over the lit scene (names, interaction bubbles).</summary>
    public static void DrawWorldLabels(Session s)
    {
        float cx = s.CamX, cy = s.CamY;
        var tgt = s.Target;
        if (!Clean && tgt != null && s.Menu == null && s.Result == null && !s.Fish.Busy)
        {
            var ip = tgt.IPos;
            float top = tgt switch
            {
                Npc n => tgt.Y - (n.Small ? 27 : 33),
                Boat => tgt.Y - 18,
                Prop p => p.DrawY - 2,
                _ => tgt.Y - 20,
            };
            int bob = (int)(MathF.Sin(s.Time * 5) * 1.5f);
            if (tgt is not Npc { EmoteT: > 0, Words: not null } && s.Knows("move", 220)) Ui.Bubble(ip.X - cx, top - cy + bob, "E");
        }
        // stepping ashore: the key floats over the spot you'd land on
        if (!Clean && s.InBoat && s.Menu == null && s.Result == null && !s.Fish.Busy && s.Race == null && s.RaceHere == null && s.Helping == null && s.Boat.Speed < 60 && s.LandingSpot() is Vector2 land)
        {
            float k = s.Time * 1.6f % 1;
            Raylib.DrawEllipseLines((int)(land.X - cx), (int)(land.Y - cy), 3 + k * 6, 1.5f + k * 3, Pal.A(Color.White, 1 - k));
            Ui.Bubble(land.X - cx, land.Y - cy - 4 + (int)(MathF.Sin(s.Time * 5) * 1.5f), "E");
        }
        foreach (var n in s.W.Npcs)
        {
            if (!n.Visible) continue;
            float d2 = (n.X - s.Pl.X) * (n.X - s.Pl.X) + (n.Y - s.Pl.Y) * (n.Y - s.Pl.Y);
            string mark = null;
            if (Quests.All.Any(q => q.Giver == n.Key && s.P.Quests.ContainsKey(q.Id) && s.QuestComplete(q) && q.Objectives.All(o => o.Type != "talk"))) mark = "?";
            else if (Quests.All.Any(q => q.Giver == n.Key && s.QuestAvailable(q))) mark = "!";
            bool targeted = tgt == n && s.Menu == null;
            float nx = n.X - cx, ny = n.Y - cy - (n.Small ? 14 : 20) - n.Lift;
            if (n.EmoteT > 0 && (n.Words != null || n.Emote != null) && d2 < 260 * 260 && !(targeted && n.Words == null))
            {
                if (n.Words != null) Ui.Bubble(nx, ny, n.Words);
                else Ui.IconBubble(nx, ny, n.Emote, Math.Min(1, n.EmoteT * 5));
                continue;
            }
            if (mark != null && !targeted) Pics.Icon(mark == "!" ? "excl" : "check", nx, ny - 8 + MathF.Sin(s.Time * 4) * 1.5f);
            if (targeted && !Clean) Text.DrawOutlined(n.Name, nx, ny - 29, Pal.White, Pal.Outline, 1, Align.Center);
        }
        foreach (var f in s.Here)
        {
            var p = f.Puppet; var b = p.Body;
            float fx = b.X - cx, fy = b.Y - cy;
            if (fx < -40 || fy < -40 || fx > Game.VW + 40 || fy > Game.VH + 60) continue;
            var fish = p.HeldFish;
            int up = fish != null && !p.Fish.Busy && !p.Pl.Swimming ? 13 * (fish.W >= 100 ? 3 : fish.W >= 5 ? 2 : 1) : 0;
            if (p.EmoteT > 0) Ui.IconBubble(fx, fy - p.Head + 13 - up, p.Emote, Math.Min(1, p.EmoteT * 5));
            else if (p.Fish.State == "bite") Ui.Bubble(fx, fy - p.Head + 5 - (int)(MathF.Abs(MathF.Sin(s.Time * 14)) * 3), "!", Pal.Red);
            else Text.DrawOutlined(f.Name, fx, fy - p.Head - 1 - up, FriendColor(f), Pal.Outline, 1, Align.Center);
        }
        if (s.EmoteT > 0 && s.Emote != null) Ui.IconBubble(s.Body.X - cx, s.Body.Y - cy - s.Head + 13, s.Emote, Math.Min(1, Math.Min(s.EmoteT * 5, (2.2f - s.EmoteT) * 8 + 0.3f)));
        // what's left in the sails
        if (s.InBoat && (s.Boat.Wind < 0.99f))
        {
            var wr = new Rectangle((int)(s.Boat.X - cx) - 14, (int)(s.Boat.Y - cy) + 22, 28, 3);
            Ui.Bar(wr, s.Boat.Wind, s.Boat.Boosting ? Pal.Gold : Pal.Hex("8ad8f0"));
        }
        foreach (var f in s.Floats)
            Text.DrawOutlined(f.Text, f.X - cx, f.Y - cy, Pal.A(f.Color, Math.Min(1, f.T * 2)), Pal.Outline, 1, Align.Center);
        var held = s.HeldFish;
        if (held != null && !s.Fish.Busy && !s.Pl.Swimming)
        {
            int scale = held.W >= 100 ? 3 : held.W >= 5 ? 2 : 1;
            Text.DrawOutlined(Util.Kg(held.W), s.Body.X - cx, s.Body.Y - cy - s.Head + 5 - 13 * scale, Pal.White, Pal.Outline, 1, Align.Center);
        }
        s.Fish.DrawOverlay(cx, cy, s.Time);
        DrawHints(s, cx, cy);
    }
}
