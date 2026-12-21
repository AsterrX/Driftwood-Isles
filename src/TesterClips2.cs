using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The second batch of tall clips (also DI_QUICK=clips, picked with DI_CLIP): each one is cut to a format that was
/// doing well on TikTok in December 2026. allin (a gamble that goes wrong), wrapped (a year-in-review), cozy (a calm
/// start that turns into chaos), guess (comment your guess before it lands) and islands (comment your number).
/// </summary>
public static partial class Tester
{
    // a second line of text, low in the picture (above TikTok's own caption), for numbers and names
    static string label; static int labelAt;
    static int bigScale = 2;
    static void Label(string text) { label = text; labelAt = recN; }

    static void DrawFx2()
    {
        DrawFx();
        if (label == null) return;
        float k = Math.Clamp((recN - labelAt) / 6f, 0, 1), e = k - 1, back = 1 + 2.7f * e * e * e + 1.7f * e * e;
        int w = Text.Width(label, 2) + 20, h = 26;
        float cx = Game.VW * 0.47f; int y = (int)(Game.VH * 0.66f) + (int)((1 - back) * 12);
        var r = new Rectangle(cx - w / 2, y, w, h);
        Raylib.DrawRectangleRec(r.Inflate(1), Pal.A(Pal.Outline, Math.Min(1, k * 2) * 0.9f));
        Raylib.DrawRectangleRec(r, Pal.A(Pal.Hex("f2c063"), Math.Min(1, k * 2) * 0.95f));
        Text.DrawOutlined(label, cx, y + 6, Pal.A(Pal.White, Math.Min(1, k * 2)), Pal.A(Pal.Outline, Math.Min(1, k * 2)), 2, Align.Center);
    }

    static FishDef FishOf(string rarity, int skip = 0) =>
        FishData.All.Where(f => !f.Junk && f.Rarity == rarity).OrderByDescending(f => f.Value).ThenBy(f => f.Id, StringComparer.Ordinal).Skip(skip).First();   // the same fish every run (string hashes change from run to run)

    /// <summary>Somewhere open to stand on an island, near the given spot: land all round, nothing in the way.</summary>
    static Vector2 Ashore(Session S, string isle, float dx, float dy)
    {
        var c = World.Spot(isle, dx, dy);
        int cx = (int)(c.X / World.TS), cy = (int)(c.Y / World.TS);
        bool Open(int x, int y)
        {
            for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) if (!S.W.IsLand(x + a, y + b)) return false;
            var px = new Vector2(x * World.TS + 8, y * World.TS + 8);
            return !S.W.Props.Any(p => Vector2.Distance(new Vector2(p.X, p.Y), px) < 26);
        }
        for (int r = 0; r < 14; r++)
            for (int a = -r; a <= r; a++) for (int b = -r; b <= r; b++)
                if (Math.Max(Math.Abs(a), Math.Abs(b)) == r && Open(cx + a, cy + b)) return new(( cx + a) * World.TS + 8, (cy + b) * World.TS + 8);
        return c;
    }

    /// <summary>Hands the angler a big fish to swing.</summary>
    static void GiveBat(Session S)
    {
        var bat = new FishItem { Uid = S.P.NextUid++, Fid = "manta_ray", W = 60, Value = 80 };
        S.P.Bag.Add(bat); S.AddToHotbar("fish:" + bat.Uid, true, true); S.SelectSlot(S.P.Hotbar.IndexOf("fish:" + bat.Uid));
    }
    /// <summary>Back to the rod in hand (the one in S.P.Rod, not just the first rod on the hotbar).</summary>
    static void Unarm(Session S)
    {
        string rod = S.P.Rod;
        int i = S.P.Hotbar.IndexOf("rod:" + rod);
        if (i < 0) { i = S.P.Hotbar.FindIndex(h => h.StartsWith("rod:")); if (i >= 0) S.P.Hotbar[i] = "rod:" + rod; }   // a full hotbar: swap it in
        S.SelectSlot(i);
    }

    /// <summary>A villager stood just above the angler, ready to be bonked.</summary>
    static Npc Victim(Session S, Vector2 me)
    {
        var n = S.W.Npcs.First(q => q.Visible && q.Villager && !q.Small);
        n.HomeX = n.X = me.X + 16; n.HomeY = n.Y = me.Y; n.Roam = 0; n.Home = Dir.Left; n.GoHome(); n.Face = Dir.Left;
        return n;
    }

    /// <summary>The roulette table, slid over so its wheel is in the picture on a tall clip.</summary>
    static CasinoMenu Roulette(Session S)
    {
        CasinoMenu.ShiftX = Game.VW < 452 ? 10 - (Game.VW - 452) / 2 : 0;
        var cm = new CasinoMenu(S); S.Menu = cm; cm.TestSit("roulette");
        return cm;
    }

    /// <summary>Where the bobber is: the cast's target if a cast really went out, else a little way ahead of the angler.</summary>
    static Vector2 BobSpot(Session S, Vector2? ahead = null)
    {
        var me = new Vector2(S.Pl.X, S.Pl.Y);
        if (Vector2.Distance(S.Fish.CastTo, me) is > 8 and < 140) return S.Fish.CastTo;
        return me + (ahead ?? S.Pl.FaceVec) * 46;
    }

    static void RecUntil(string scene, int until, Action<int> each = null) { if (until > recN) Rec(scene, until - recN, each); }

    static void MoreClips(Session S, Func<string, bool> Want, string tag)
    {
        var dock = Deck;
        if (!S.P.Rods.Contains("starlight")) S.P.Rods.Add("starlight");
        S.P.Rod = "starlight"; S.AddToHotbar("rod:starlight", true, true);
        var vera = S.W.Npcs.First(q => q.Key == "vera");
        var casinoSpot = new Vector2(vera.X - 50, vera.Y + 46);
        const float wheelX = 0.26f, wheelY = 0.43f;

        // ---- 7. ALL IN: sell the rarest fish, put every coin on red... and the wheel finds the zero
        if (Want("allin"))
        {
            StartClip("tt_allin" + tag);
            var hits = new List<int>();
            PlaceAt(S, dock, 17.6f, "clear", Dir.Down);
            Hook("I bet my rarest fish on ONE spin");
            QuickCast(S, 6, 10);
            var myth = FishOf("Mythic");
            S.Fish.DebugStart(new FishItem { Fid = myth.Id, W = MathF.Round(myth.WMax * 0.9f, 1), Value = myth.Value, Mut = "Golden" }, BobSpot(S), "ocean");
            ReelLikeAPlayer(S, 24, 90);
            Flash(6); Punch(0.18f, 5); hits.Add(recN); S.Feel("wow");
            Rec("card", 32);
            S.Result = null;
            int song0 = 0, casino0;

            PlaceAt(S, casinoSpot, 20.5f);
            S.P.Coins = 5000;
            var cm = Roulette(S);
            casino0 = recN; hits.Add(recN); Punch(0.08f, 3);
            Hook("sold it. every coin on red.");
            Rec("roulette", 40, i => { if (i == 8) cm.TestBet("red", 1000); if (i == 16) cm.TestBet("red", 1500); if (i == 24) cm.TestBet("red", 2500); if (i == 24) Punch(0.1f, 4); });
            int spin0 = recN;
            music.Add((song0, spin0, SongWithDrums("lantern", 60 / 84f, spin0, 4, hits), 0, 0.85f, 0, 4));
            cm.TestSpin(0);     // the green zero: 1 in 37
            Hook("come on... red... RED...");
            bool landed = false;
            Rec("spin", 1);
            for (int i = 0; i < 260 && !landed; i++)
            {
                if (i == 10) ZoomTo(1.5f, 0.05f, wheelX, wheelY);
                if (i == 70) { recDt = 1 / 110f; ZoomTo(2.1f, 0.05f, wheelX, wheelY); }
                Rec("spin", 1);
                if (!cm.Spinning) landed = true;
            }
            recDt = 0; Punch(0.25f, 8); Flash(5); heard.Add((recN, "thud", 0.6f, 1.4f));
            Hook("ZERO. it landed on ZERO.");
            Rec("spin", 8);
            recDt = 1 / 60f; ZoomTo(1.3f, 0.1f, wheelX, 0.5f);
            Rec("spin", 48);
            ZoomTo(1);
            S.Menu = null; S.Toasts.Clear();

            PlaceAt(S, dock, 22.5f, "rain", Dir.Down);
            int sad0 = recN;
            Hook("anyway. back to fishing");
            QuickCast(S, 8, 12);
            S.Fish.DebugStart(new FishItem { Fid = "old_boot", W = 0.8f, Value = 2 }, BobSpot(S), "coast");
            ReelLikeAPlayer(S, 16, 60);
            Rec("boot", 26);
            S.Result = null; S.Feel("dots");
            Rec("boot", 36);
            music.Add((sad0, recN, Composer.Build("rain"), 0, 0.7f, 8, 16));
            EndClip("tt_allin" + tag);
        }

        // ---- 8. the year in review, one stat a beat (it's December: everybody's posting theirs)
        if (Want("wrapped"))
        {
            StartClip("tt_wrapped" + tag);
            float B = Beat104; int s0 = 0, beats = 0; var hits = new List<int>();
            int Next(int n) { beats += n; return s0 + (int)MathF.Round(beats * B); }
            void Slide(string text) { hits.Add(recN); Hook(text); Punch(0.1f, 3); Flash(3); }

            PlaceAt(S, dock + new Vector2(0, -20), 18, "clear", Dir.Down);
            Hook("my Driftwood Isles Wrapped 2026");
            S.Feel("wave");
            RecUntil("hook", Next(4));

            PlaceAt(S, dock, 9, "clear", Dir.Down);
            Slide("hours spent fishing: 312");
            recSteps = 4;
            QuickCast(S, 4, 6);
            RecUntil("fish", Next(2));
            recSteps = 2; S.Fish.Cancel();

            var coral = Ashore(S, "coral", -4, 2);
            PlaceAt(S, coral, 12, "clear", Dir.Right);
            Slide("top island: Coral Cay");
            var walk = new Walker(S, coral + new Vector2(40, 6));
            RecUntil("coral", Next(2), _ => walk.Step());
            Hold();

            var at = Ashore(S, "willow", 2, 3);
            GiveBat(S);
            PlaceAt(S, at, 15, "clear", Dir.Right);
            var v = Victim(S, at); Frames(2); v.X = v.HomeX; v.Y = v.HomeY;
            Slide("villagers bonked: 1,204"); ZoomTo(1.6f, 0.3f);
            RecUntil("bonk", Next(2), i => { if (i == 3) { S.Pl.Face = Dir.Right; Input.SimPressed.Add(KeyboardKey.Space); } if (i == 6) Punch(0.15f, 5); });
            ZoomTo(1, 1);
            Unarm(S);

            PlaceAt(S, casinoSpot, 20.5f);
            S.P.Coins = 9000;
            var cm = Roulette(S); cm.TestBet("black", 3000); cm.TestSpin(9);
            Slide("coins lost at the casino: yes"); ZoomTo(1.5f, 0.2f, wheelX, wheelY);
            RecUntil("roulette", Next(2));
            S.Menu = null; S.Toasts.Clear(); ZoomTo(1, 1);

            PlaceAt(S, dock, 16, "clear", Dir.Down);
            Slide("biggest catch...");
            S.OnCatch(new CatchResult { Item = new FishItem { Fid = "megalodon", W = 15000, Value = 120000, Mut = "Celestial" }, Zone = "deep" });
            RecUntil("catch", Next(2));
            Hook("a 15,000 kg MEGALODON"); hits.Add(recN); Punch(0.2f, 6); Flash(6);
            RecUntil("catch", Next(3));
            S.Result = null;

            var l = Session.Legends[3];
            var mute = Snd.Heard; Snd.Heard = null;
            PlaceAt(S, new Vector2(l.X - 40, l.Y + 10), 21);
            Put(S, l.X - 40, l.Y + 10, true); S.Boat.Heading = 0;
            Snd.Heard = mute;
            Slide("top 0.1% of legend hunters");
            S.Omen = l; S.OmenT = 0.3f;
            RecUntil("omen", Next(4), i => { if (i == 24) Punch(0.12f, 5); });
            S.Omen = null;

            PlaceAt(S, World.Spot("lantern", 0, 4), 21.5f, "clear", Dir.Up);
            Slide("what was YOUR catch of the year?");
            int f0 = recN, rockets = 0;
            RecUntil("end", Next(5), i => { if (rockets < 5 && recN - f0 >= rockets * B) { float side = (rockets % 3 - 1) * 60; S.Rockets.Add(new Rocket { X = S.Pl.X + side, Y = S.Pl.Y + 70, C = Pal.HSV(rockets * 0.23f, 0.7f, 1) }); Snd.PlayVar("launch", 0.08f); if (rockets == 0) S.Feel("heart"); rockets++; } });
            music.Add((0, recN, SongWithDrums("coral", 60 / 104f, recN, 4, hits), 0, 0.85f, 0, 20));
            EndClip("tt_wrapped" + tag);
        }

        // ---- 9. "it's just a cozy fishing game" ... and then the beat drops
        if (Want("cozy"))
        {
            StartClip("tt_cozy" + tag);
            PlaceAt(S, dock, 7.2f, "clear", Dir.Down);
            Hook("it's just a cozy fishing game");
            QuickCast(S, 10, 16);
            var calm = FishOf("Common");
            S.Fish.DebugStart(new FishItem { Fid = calm.Id, W = calm.WMin, Value = calm.Value }, BobSpot(S), "coast");
            ReelLikeAPlayer(S, 26, 80);
            Rec("card", 16); S.Result = null; S.Feel("heart");
            Rec("calm", 22);
            music.Add((0, recN, Composer.Build("village"), 0, 0.7f, 6, 3));

            // the drop: a bar of Frostpine's song per bit of chaos
            float bar = 60 / 132f * 4 * 30; int d0 = recN, k = 0; var hits = new List<int>();
            int Bar(int n) => d0 + (int)MathF.Round(n * bar);
            void Drop(string text) { hits.Add(recN); Hook(text); Punch(0.14f, 5); Flash(4); }

            var at = Ashore(S, "willow", 2, 3);
            GiveBat(S);
            PlaceAt(S, at, 15, "clear", Dir.Right);
            var v = Victim(S, at); Frames(2); v.X = v.HomeX; v.Y = v.HomeY;
            Drop("the fish is a weapon"); ZoomTo(1.6f, 0.3f);
            RecUntil("bonk", Bar(++k), i => { if (i is 2 or 20) { S.Pl.Face = Dir.Right; Input.SimPressed.Add(KeyboardKey.Space); } if (i is 5 or 23) Punch(0.15f, 5); });
            ZoomTo(1, 1);
            Unarm(S);

            PlaceAt(S, casinoSpot, 20.5f);
            S.P.Coins = 20000;
            var cm = Roulette(S); cm.TestBet("n17", 500); cm.TestSpin(17);
            Drop("there's a CASINO"); ZoomTo(1.5f, 0.2f, wheelX, wheelY);
            RecUntil("roulette", Bar(++k));
            S.Menu = null; S.Toasts.Clear(); ZoomTo(1, 1);

            var sled = S.W.Props.First(q => q.Kind == "sled");
            PlaceAt(S, new Vector2(sled.X - 2, sled.Y + 10), 13, "snow", Dir.Up); S.Climbing = S.W.Peak.Legs - 1;
            Drop("you can sled off a mountain");
            Input.SimPressed.Add(KeyboardKey.E);
            RecUntil("sled", Bar(++k));
            S.Toasts.Clear();
            int drums = recN;
            music.Add((d0, drums, SongWithDrums("frost", 60 / 132f, drums - d0, 4, hits.Select(h => h - d0)), 0, 0.9f, 0, 2));

            // the music stops dead, and something wakes up
            var l = Session.Legends[5];
            var mute = Snd.Heard; Snd.Heard = null;
            PlaceAt(S, new Vector2(l.X - 40, l.Y + 10), 21);
            Put(S, l.X - 40, l.Y + 10, true); S.Boat.Heading = 0;
            Snd.Heard = mute;
            Hook("and then THIS shows up");
            S.Omen = l; S.OmenT = 0; Snd.Play("legend_omen"); ZoomTo(1.12f, 0.02f);
            Rec("omen", (int)(Session.OmenLen * 30) + 2, i => { if (i == 28) { Punch(0.18f, 7); Flash(4); } });
            S.Omen = null; ZoomTo(1, 0.2f);

            PlaceAt(S, dock, 7.4f, "clear", Dir.Down);
            int end0 = recN;
            Hook("10/10 very cozy");
            S.Feel("heart");
            Rec("calm", 50);
            music.Add((end0, recN, Composer.Build("village"), 0, 0.7f, 4, 14));
            EndClip("tt_cozy" + tag);
        }

        // ---- 10. guess the rarity before it lands (the comments do the rest)
        if (Want("guess"))
        {
            StartClip("tt_guess" + tag);
            var hits = new List<int>();
            PlaceAt(S, dock, 10.5f, "clear", Dir.Down);
            Hook("guess the rarity before it lands");
            var rounds = new[] { FishOf("Epic"), FishOf("Uncommon", 1), FishData.ById["old_boot"] };
            for (int r = 0; r < rounds.Length; r++)
            {
                var fd = rounds[r]; bool boot = r == rounds.Length - 1;
                QuickCast(S, r == 0 ? 8 : 6, 10);
                S.Fish.DebugStart(new FishItem { Fid = fd.Id, W = boot ? 0.9f : MathF.Round((fd.WMin + fd.WMax) * 0.5f, 2), Value = fd.Value }, BobSpot(S), boot ? "coast" : "ocean");
                ZoomTo(boot ? 1.7f : 1.55f, 0.12f, 0.5f, 0.34f);     // the reel bar (which would give the boot away) stays out of the picture
                if (boot) Hook("last one... it's HEAVY");
                int from = recN;
                ReelLikeAPlayer(S, boot ? 60 : 30, 200, i => { if (boot) S.Shake = Math.Max(S.Shake, 0.1f + i * 0.003f); }, () => recN - from >= (boot ? 40 : 18));
                // stop the clock and count down
                recDt = 0; bigScale = 6;
                if (!boot) Hook($"#{r + 1}: Common? Rare? Mythic?");
                foreach (var n in new[] { "3", "2", "1" }) { Big(n); heard.Add((recN, "countdown", 1, 0.8f)); Rec("guess", 12); }
                bigText = null; bigScale = 2; recDt = 1 / 60f;
                ReelLikeAPlayer(S, 8, 120, i => { if (boot) S.Shake = Math.Max(S.Shake, 0.2f); });
                hits.Add(recN); Flash(5); Punch(0.15f, 5);
                Hook(boot ? "...it's a boot." : $"{fd.Rarity}! did you get it?");
                ZoomTo(1, 0.25f);
                Rec("card", boot ? 30 : 34);
                S.Result = null;
            }
            S.Feel("dots");
            Hook("how many did you get?");
            Rec("end", 46);
            music.Add((0, recN, SongWithDrums("ember", 60 / 86f, recN, 4, hits), 0, 0.8f, 0, 20));
            EndClip("tt_guess" + tag);
        }

        // ---- 11. which island would you live on? comment your number
        if (Want("islands"))
        {
            StartClip("tt_islands" + tag);
            float B = Beat104; var hits = new List<int>(); int beats = 0;
            var isles = new (string id, string name, float dx, float dy, float clock, string weather)[]
            {
                ("willow", "Willowmere", -5, 3.4f, 8.5f, "clear"),
                ("marsh", "Mossy Marsh", 0, 2, 15, "rain"),
                ("coral", "Coral Cay", -4, 2, 12, "clear"),
                ("lantern", "Lantern Isle", 0, 4, 21.5f, "clear"),
                ("frost", "Frostpine", 0, 4, 13, "snow"),
                ("ember", "Ember Rock", 0, 3, 18.6f, "clear"),
            };
            for (int k = 0; k < isles.Length; k++)
            {
                var (id, name, dx, dy, clock, weather) = isles[k];
                var at = Ashore(S, id, dx, dy);
                PlaceAt(S, at, clock, weather, Dir.Right);
                if (k == 0) Hook("which island would you live on?");
                hits.Add(recN); Label($"{k + 1}. {name}"); Punch(0.08f, 2); if (k > 0) Flash(3);
                var walk = new Walker(S, at + new Vector2(34, k % 2 == 0 ? 8 : -8));
                int f0 = recN, rockets = 0; bool waved = false;
                beats += 4;
                RecUntil("isle_" + k, (int)MathF.Round(beats * B), i =>
                {
                    if (!walk.Done) walk.Step(); else if (!waved) { waved = true; S.Pl.Face = Dir.Down; S.Feel(k % 2 == 0 ? "wave" : "smile"); }
                    if (id == "lantern" && rockets < 3 && recN - f0 >= (rockets + 1) * B) { S.Rockets.Add(new Rocket { X = S.Pl.X + (rockets - 1) * 50, Y = S.Pl.Y + 70, C = Pal.HSV(rockets * 0.3f, 0.7f, 1) }); Snd.PlayVar("launch", 0.08f); rockets++; }
                });
                Hold();
            }
            label = null;
            Hook("comment your number!");
            hits.Add(recN);
            Rec("end", 40);
            music.Add((0, recN, SongWithDrums("coral", 60 / 104f, recN, 4, hits), 0, 0.85f, 0, 20));
            EndClip("tt_islands" + tag);
        }
        label = null; bigScale = 2; CasinoMenu.ShiftX = 0;
    }
}
