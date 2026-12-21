using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The third batch of tall clips (DI_QUICK=clips, picked with DI_CLIP): the cinematic ones, few words and no jokes.
/// timelapse (one whole day on the dock), storm (one voyage through every kind of weather) and glowup (day 1 to day 100).
/// </summary>
public static partial class Tester
{
    static void CoolClips(Session S, Func<string, bool> Want, string tag)
    {
        var dock = Deck + new Vector2(-20, 0);     // off to the side of the dock end, so casts clear the moored rowboat

        // ---- 12. one whole day on the dock, sunrise to falling stars
        if (Want("timelapse"))
        {
            StartClip("tt_timelapse" + tag);
            const int len = 450; const float from = 5.2f, to = 23.6f;
            PlaceAt(S, dock, from, "clear", Dir.Down);
            S.P.Rod = "starlight"; Unarm(S);
            float ClockAt(int f) { float k = Math.Clamp(f / (float)len, 0, 1); return from + (to - from) * k; }
            string said = null;
            everyStep = () =>
            {
                S.P.Clock = ClockAt(recN); S.P.WeatherLeft = 99;
                if (S.P.Clock > 20.6f && S.P.Weather != "starfall") S.SetWeather("starfall", 99);
                string t = S.P.Clock switch { < 9 => "6 AM", < 15 => "12 PM", < 19 => "6 PM", < 22.5f => "9 PM", _ => "midnight" };
                if (t != said) { said = t; Label(t); }
            };
            Hook("one whole day, in 15 seconds");
            var catches = new[] { (40, "Common", 0), (150, "Rare", 0), (265, "Epic", 1), (375, "Legendary", 0) };
            var hits = new List<int>();
            foreach (var (at, rar, skip) in catches)
            {
                RecUntil("day", at);
                if (at == 150) caption = null;
                QuickCast(S, 7, 12);
                var fd = FishOf(rar, skip);
                S.Fish.DebugStart(new FishItem { Fid = fd.Id, W = MathF.Round((fd.WMin + fd.WMax) * 0.5f, 2), Value = fd.Value, Mut = rar == "Legendary" ? "Starry" : null }, BobSpot(S), "ocean");
                ReelLikeAPlayer(S, 18, 70);
                hits.Add(recN);
                Rec("card", 22); S.Result = null;
            }
            S.Feel("heart");
            RecUntil("night", len + 30);
            everyStep = null; label = null;
            int dusk = (int)(len * (19.5f - from) / (to - from));
            music.Add((0, dusk + 20, Composer.Build("village"), 0, 0.75f, 4, 40));
            music.Add((dusk - 20, recN, Composer.Build("night"), 0, 0.8f, 40, 24));
            EndClip("tt_timelapse" + tag);
        }

        // ---- 13. one voyage, every kind of weather: calm, fog, a lightning storm, then the stars
        if (Want("storm"))
        {
            StartClip("tt_storm" + tag);
            if (!S.P.Boats.Contains("sailboat")) S.P.Boats.Add("sailboat");
            var start = new Vector2(226 * World.TS, 374 * World.TS);     // along Coral Cay's south shore, toward Ember Rock
            PlaceAt(S, start, 17, "clear", Dir.Right);
            Put(S, start.X, start.Y, true);
            S.P.Boat = S.Boat.Id = "sailboat"; S.Boat.Heading = 0; S.Boat.Vx = 160; S.Boat.Wake.Clear();
            var mute = Snd.Heard; Snd.Heard = null; Frames(10); Snd.Heard = mute;
            zoomNow = 1.35f; ZoomTo(1.35f);
            float bar = 1.5f * 30;      // a bar of the sailing song's 6/8, in video frames
            int Bar(float n) => (int)MathF.Round(n * bar);
            var hits = new List<int>();
            int[] bolts = { Bar(4), Bar(5), Bar(5.5f), Bar(6), Bar(6.5f), Bar(6.75f), Bar(7) };
            int len = Bar(10.5f);
            everyStep = () =>
            {
                S.P.Clock = 17 + 5.5f * Math.Clamp(recN / (float)Bar(8), 0, 1); S.P.WeatherLeft = 99;
                // a gentle weave, the way a person sails
                Hold(S.Pl.Y < 372 * World.TS ? new[] { KeyboardKey.D, KeyboardKey.S } : S.Pl.Y > 377 * World.TS ? new[] { KeyboardKey.D, KeyboardKey.W } : new[] { KeyboardKey.D });
            };
            Hook("sailing straight into a storm");
            Rec("sail", 1, _ => hits.Add(recN));
            var plan = new (int at, Action act)[]
            {
                (Bar(2), () => { S.SetWeather("cloudy", 99); caption = null; }),
                (Bar(3), () => S.SetWeather("fog", 99)),
                (Bar(3.75f), () => S.SetWeather("rain", 99)),
                (Bar(8), () => { S.SetWeather("clear", 99); }),
                (Bar(8.5f), () => { S.SetWeather("starfall", 99); Hook("...worth it"); Flash(4); }),
            };
            for (int f = recN; f < len; f++)
            {
                foreach (var (at, act) in plan) if (at == f) act();
                if (bolts.Contains(f)) { S.Lightning = 1; Snd.PlayVar("thunder", 0.1f, 0.8f); Punch(0.12f, 6); hits.Add(f); }
                if (f == Bar(4)) ZoomTo(1.15f, 0.05f);
                if (f == Bar(8)) ZoomTo(1.35f, 0.03f);
                Rec("sail", 1);
            }
            everyStep = null; Hold();
            S.P.InBoat = false; S.Boat.Occupied = false;
            music.Add((0, recN, SongWithDrums("sailing", 0.25f, recN, 6, hits), 0, 0.85f, 0, 24));
            music.Add((Bar(3.5f), Bar(8.4f), Composer.Build("rain"), 0, 0.8f, 30, 20));
            EndClip("tt_storm" + tag);
        }

        // ---- 14. day 1 to day 100: a twig and a rowboat, a rod a beat, then a sea legend
        if (Want("glowup"))
        {
            StartClip("tt_glowup" + tag);
            var hits = new List<int>();
            S.P.Rod = "willow"; S.AddToHotbar("rod:willow", true, true); Unarm(S);
            PlaceAt(S, dock, 9, "clear", Dir.Down);
            Hook("day 1");
            ZoomTo(1.5f, 0.2f);
            Rec("day1", 12);
            QuickCast(S, 8, 14);
            var tiny = FishData.All.Where(f => !f.Junk && f.Rarity == "Common").OrderBy(f => f.WMin).ThenBy(f => f.Id, StringComparer.Ordinal).First();
            S.Fish.DebugStart(new FishItem { Fid = tiny.Id, W = tiny.WMin, Value = tiny.Value }, BobSpot(S), "coast");
            ReelLikeAPlayer(S, 24, 80);
            Rec("card", 30); S.Result = null;
            int calmEnd = recN;
            music.Add((0, calmEnd, Composer.Build("village"), 0, 0.7f, 4, 3));

            // a rod a beat, the days ticking by
            int m0 = recN; heard.Add((recN, "whoosh", 1, 1));
            var rods = new[] { ("bamboo", 4), ("coral", 11), ("sakura", 19), ("frostbite", 28), ("phantom", 39), ("magma", 52), ("abyss", 66), ("tidecaller", 81), ("starlight", 93) };
            for (int k = 0; k < rods.Length; k++)
            {
                var (id, day) = rods[k];
                if (!S.P.Rods.Contains(id)) S.P.Rods.Add(id);
                S.P.Rod = id; S.AddToHotbar("rod:" + id, true, true); Unarm(S);
                S.Fish.Cancel(); S.P.Clock = 9 + k * 1.3f;
                Hook($"day {day}"); Label(Items.RodById[id].Name);
                hits.Add(recN); Punch(0.08f, 2); Flash(2);
                int until = m0 + (int)MathF.Round((k + 1) * Beat104 * 2);
                Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space);
                RecUntil("rods", until, i => { if (i == 13) { Hold(); Input.SimReleased.Add(KeyboardKey.Space); } });
            }
            S.Fish.Cancel(); label = null;
            music.Add((m0, recN, SongWithDrums("coral", 60 / 104f, recN - m0, 4, hits.Select(h => h - m0)), 0, 0.9f, 0, 3));

            // day 100
            var l = Session.Legends[4];
            if (!S.P.Rods.Contains("leviathan")) S.P.Rods.Add("leviathan");
            S.P.Rod = "leviathan"; S.AddToHotbar("rod:leviathan", true, true); Unarm(S);
            if (!S.P.Boats.Contains("dragonboat")) S.P.Boats.Add("dragonboat");
            S.P.Boat = "dragonboat"; S.Boat.Id = "dragonboat";
            var mute = Snd.Heard; Snd.Heard = null;
            PlaceAt(S, new Vector2(l.X - 70, l.Y + 10), 20.5f);
            Put(S, l.X - 70, l.Y + 10, true); S.Boat.Heading = 0; S.Pl.Face = Dir.Right;
            Frames(20); Snd.Heard = mute;
            ZoomTo(1, 1);
            Flash(8); Punch(0.2f, 6);
            Hook("day 100");
            Rec("day100", 14);
            S.Fish.Aim = new(1, 0);
            QuickCast(S, 8, 12);
            int boss0 = recN;
            S.Fish.Boss = l; S.Fish.DebugBoss(l, new Vector2(l.X + 10, l.Y));
            Rec("rise", 2);
            recSteps = 3;
            while (S.Fish.Rising && recN - boss0 < 140) Rec("rise", 1);
            recSteps = 2;
            caption = null; Punch(0.12f, 5);
            Session.ShowReveals = true;
            recSteps = 3;     // the fight at one and a half speed: all of it, but quick
            ReelLikeAPlayer(S, 40, 600, i =>
            {
                if (S.Fish.State == "reel" && i % 18 == 0) { S.Shake = Math.Max(S.Shake, 0.35f); Punch(0.05f, 3); }
            }, () => S.Fish.Cinematic);
            recSteps = 2;
            Rec("reveal", 110);
            Session.ShowReveals = false;
            int sting = heard.Where(h => h.Item2 == "legend_sting").Select(h => h.Item1).DefaultIfEmpty(recN).First();
            music.Add((boss0, Math.Min(recN, sting + 6), Composer.Build("boss"), 0, 0.85f, 6, 8));
            S.Result = null; S.Fish.Cancel();
            EndClip("tt_glowup" + tag);
        }

        // ---- 15. the rarest fish in the game: night, fog, the deep, and the full Secret reveal
        if (Want("secret"))
        {
            StartClip("tt_secret" + tag);
            var at = new Vector2((World.Trench.cx - 26) * World.TS, World.Trench.cy * World.TS);
            if (!S.P.Rods.Contains("leviathan")) S.P.Rods.Add("leviathan");
            S.P.Rod = "leviathan"; S.AddToHotbar("rod:leviathan", true, true); Unarm(S);
            S.P.Boat = "dragonboat"; S.Boat.Id = "dragonboat";
            var mute = Snd.Heard; Snd.Heard = null;
            PlaceAt(S, at, 23.2f, "fog", Dir.Right);
            Put(S, at.X, at.Y, true); S.Boat.Heading = 0; S.Pl.Face = Dir.Right;
            Frames(30); Snd.Heard = mute;
            zoomNow = 1.4f; ZoomTo(1.4f);
            everyStep = () => { S.Boat.Vx = S.Boat.Vy = 0; };    // the boat holds still, so the line stays where it was cast
            Hook("the rarest fish in the game");
            Label("1 in 25,000");
            Rec("wait", 40);
            // the press aims where the angler faces (backwards, in a boat): point it ahead of the bow once the wind-up starts
            Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Rec("cast", 1);
            S.Fish.Aim = new(1, 0.15f); Rec("cast", 7);
            Hold(); Input.SimReleased.Add(KeyboardKey.Space); Rec("cast", 14);
            Rec("wait", 20);
            label = null;
            Session.ShowReveals = true;
            int bite0 = recN;
            S.Fish.DebugStart(new FishItem { Fid = "megalodon", W = 24800, Value = 120000, Mut = "Celestial" }, BobSpot(S, new Vector2(1, 0.15f)), "deep");
            Hook("don't. let. go.");
            ZoomTo(1.15f, 0.05f);
            bool slow = false;
            ReelLikeAPlayer(S, 120, 700, i =>
            {
                S.Shake = Math.Max(S.Shake, 0.1f + Math.Min(0.3f, i * 0.003f));
                if (i % 30 == 0) Punch(0.05f, 3);
                if (!slow && S.Fish.State == "reel" && S.Fish.Progress > 0.93f) { slow = true; recDt = 1 / 200f; ZoomTo(1.4f, 0.1f); caption = null; }
                if (slow && S.Fish.State != "reel") { recDt = 1 / 60f; ZoomTo(1, 0.15f); Flash(8); Punch(0.25f, 8); }
            });
            recDt = 1 / 60f; ZoomTo(1, 0.15f);
            Rec("reveal", 110);
            everyStep = null;
            Session.ShowReveals = false;
            S.Result = null; S.Fish.Cancel();
            music.Add((0, bite0, Composer.Build("drips"), 0, 0.6f, 6, 6));
            music.Add((bite0, recN, Composer.Build("boss"), 0, 0.8f, 4, 30));
            EndClip("tt_secret" + tag);
        }

        // ---- 16. fireworks over Lantern Isle, on the beat, to a finale
        if (Want("fireworks"))
        {
            StartClip("tt_fireworks" + tag);
            float beat = 30 * 60 / 84f;    // video frames per beat of Lantern Isle's song
            PlaceAt(S, World.Spot("lantern", 0, 4), 21.8f, "clear", Dir.Up);
            zoomNow = 1.6f; ZoomTo(1, 0.008f);
            Hook("Lantern Isle, after dark");
            var hits = new List<int>(); int fired = 0;
            void Fire(float side, float hue, float up = 70) { S.Rockets.Add(new Rocket { X = S.Pl.X + side, Y = S.Pl.Y + up, C = Pal.HSV(hue, 0.65f, 1) }); Snd.PlayVar("launch", 0.08f); fired++; }
            int total = (int)(beat * 22);
            for (int f = 0; f < total; f++)
            {
                int b = (int)(f / beat), at = (int)MathF.Round(b * beat);
                if (f == at && b >= 2)
                {
                    float h = b * 0.13f;
                    if (b < 10) Fire((b % 3 - 1) * 55, h);                                    // one a beat
                    else if (b < 16) { Fire(-60, h); Fire(60, h + 0.4f); }                  // two a beat
                    else if (b < 19) { Fire(-70, h); Fire(0, h + 0.3f, 90); Fire(70, h + 0.6f); }
                    else if (b == 19) { for (int r = 0; r < 7; r++) Fire((r - 3) * 32, r / 7f, 70 + (r % 2) * 20); Flash(6); Punch(0.15f, 5); }
                    if (b == 4) caption = null;
                    if (b == 10) S.Feel("wow");
                    if (b is 10 or 16 or 19) hits.Add(recN);
                }
                if (f == (int)(beat * 19)) Hook("happy new year");
                Rec("fireworks", 1);
            }
            S.Feel("heart");
            Rec("end", 40);
            music.Add((0, recN, SongWithDrums("lantern", 60 / 84f, recN, 4, hits), 0, 0.85f, 6, 30));
            EndClip("tt_fireworks" + tag);
        }
        label = null;
    }
}
