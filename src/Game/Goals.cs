using System.Numerics;

namespace Driftwood;

/// <summary>Knows where to go next, and which controls the player has already got the hang of.</summary>
public sealed partial class Session
{
    // ------------------------------------------------------------------ learning by doing
    /// <summary>Counts each time a control is used; its picture hint stops showing after a few.</summary>
    public void Learn(string what) { if (P.Stat("h_" + what) < 1000) P.AddStat("h_" + what); }

    /// <summary>The basics count as known for anyone who's been playing a while.</summary>
    public bool Knows(string what, int times, bool basic = true) => P.Stat("h_" + what) >= times || basic && P.Level >= 5;

    /// <summary>Is there water a cast away, the way you're facing?</summary>
    public bool WaterAhead()
    {
        var f = Player.Vec(Pl.Face);
        for (float d = 20; d < 84; d += 8) if (W.WaterTypePx(Pl.X + f.X * d, Pl.Y - 4 + f.Y * d) is not (255 or Tl.Void)) return true;
        return false;
    }

    // ------------------------------------------------------------------ what to do next
    /// <summary>The quest on screen: the one being followed, or whoever has the next chapter of the story.</summary>
    public (QuestDef quest, int step, bool ready, string npc) Goal()
    {
        string id = P.TrackedQuest;
        if (id != null && P.Quests.ContainsKey(id))
        {
            var q = Quests.ById[id];
            if (QuestComplete(q)) return (q, 0, true, q.Giver);
            for (int i = 0; i < q.Objectives.Length; i++)
                if (ObjProgress(q, i) < q.Objectives[i].Count) return (q, i, false, q.Objectives[i].Type == "talk" ? q.Objectives[i].Target : null);
        }
        var next = Quests.All.FirstOrDefault(q => q.Main && QuestAvailable(q));
        return next != null ? (next, -1, false, next.Giver) : (null, 0, false, null);
    }

    readonly Dictionary<string, List<Vector2>> zoneSpots = new();

    Vector2? ZoneSpot(string zone)
    {
        if (zone == "lava") return W.LavaLights.Count > 0 ? W.LavaLights.MinBy(l => Vector2.Distance(l, new(Pl.X, Pl.Y))) : null;
        if (zoneSpots.Count == 0)
            foreach (var (x, y) in W.HotspotSpots)
            {
                var p = new Vector2(x * 16 + 8, y * 16 + 8);
                var z = W.ZoneAt(p.X, p.Y);
                if (z == null) continue;
                if (!zoneSpots.TryGetValue(z, out var l)) zoneSpots[z] = l = new();
                l.Add(p);
            }
        if (zone == "abyss") return new Vector2(World.Trench.cx * 16, World.Trench.cy * 16);
        if (zone is "coast" or "ocean" or "deep") return null;   // it's all around
        return zoneSpots.TryGetValue(zone, out var s) ? s.MinBy(p => Vector2.Distance(p, new(Pl.X, Pl.Y))) : null;
    }

    /// <summary>Where the current quest wants you to be, or null when it could be anywhere.</summary>
    public Vector2? GoalSpot()
    {
        var (q, step, _, npc) = Goal();
        if (q == null) return null;
        if (npc != null) return At(npc);
        var o = q.Objectives[step];
        var spot = o.Type switch
        {
            "catch_species" => ZoneSpot(FishData.ById[o.Target].Zone == "junk" ? "pond" : FishData.ById[o.Target].Zone),
            "catch_zone" or "catch_night_zone" => ZoneSpot(o.Target),
            "deliver" => ZoneSpot(FishData.ById[o.Target].Zone),
            "sell_coins" => P.Bag.Count > 0 ? At("marla") : null,
            "buy_rod" => P.Coins >= 250 ? At("pip") : P.Bag.Count >= 5 ? At("marla") : null,
            "enchant" => W.Props.FirstOrDefault(p => p.Kind == "altar") is Prop a ? new Vector2(a.X, a.Y) : null,
            "have_item" => null,
            "legend" => Legends.First(l => l.Id == o.Target) is var lg && LegendAwake(lg) ? new Vector2(lg.X, lg.Y) : null,
            "dig" => MapTarget() is var (dx, dy) ? new Vector2(dx * 16 + 8, dy * 16 + 8) : null,
            "find" => Hunting(o.Target),
            _ => null,
        };
        return spot;
    }

    /// <summary>The closest thing still to be found. Little things are only pointed out from far away.</summary>
    Vector2? Hunting(string group)
    {
        var left = W.Props.Where(p => p.Kind == "questobj" && p.Key.StartsWith(group + "#") && !P.Flag("found_" + p.Key)).ToList();
        if (left.Count == 0) return null;
        var at = left.Select(p => new Vector2(p.X, p.Y)).MinBy(p => Vector2.Distance(p, new(Pl.X, Pl.Y)));
        return group is "spirit_lantern" or "tide_rune" or "marsh_lamp" || Vector2.Distance(at, new(Pl.X, Pl.Y)) > 420 ? at : null;
    }

    Vector2? At(string npc) => W.Npcs.FirstOrDefault(n => n.Key == npc) is Npc n ? new Vector2(n.X, n.Y - 8) : null;

    /// <summary>Turns a far-off spot into the next thing to walk to, through cave mouths when needed.</summary>
    public Vector2 WayTo(Vector2 to)
    {
        string here = W.CaveAt(Pl.X, Pl.Y)?.Id, there = W.CaveAt(to.X, to.Y)?.Id;
        if (here == there) return to;
        var door = here != null ? W.Portals.FirstOrDefault(p => !p.In && p.Cave == here) : W.Portals.FirstOrDefault(p => p.In && p.Cave == there);
        return door != null ? new Vector2(door.Area.CX(), door.Area.CY()) : to;
    }
}
