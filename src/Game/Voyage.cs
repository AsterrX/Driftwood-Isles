using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The walls of weather around the later islands, and storms.</summary>
public sealed partial class Session
{
    // ------------------------------------------------------------------ closed seas
    /// <summary>An island stays closed until the quest that calms its weather is done. Anyone who has already been there can go back.</summary>
    public bool IsOpen(Seal q) => P.QuestsDone.Contains(q.Opens) || P.Visited.Contains(q.Id) || P.Flag("open_" + q.Id);
    public bool IsOpen(string region) => !World.SealById.TryGetValue(region ?? "", out var q) || IsOpen(q);

    /// <summary>0 while the wall stands, 1 when it's gone.</summary>
    public float SealOpen(Seal q) => reveal == q ? Math.Clamp((revealT - 1.3f) / 2.4f, 0, 1) : IsOpen(q) && !toReveal.Contains(q) ? 1 : 0;

    Seal SealAhead(float x, float y)
    {
        foreach (var q in World.Seals)
            if (q.Reach(x, y) is var r && r < 1.1f && r < q.Reach(Boat.X, Boat.Y) && !IsOpen(q)) return q;
        return null;
    }

    bool SeaBlocked(float x, float y) => W.BoatBlocked(Boat.Hull(x, y)) || SealAhead(x, y) != null;

    /// <summary>The closed wall over a spot, if there is one (no fishing through the fog either).</summary>
    public Seal SealOver(float x, float y) => World.Seals.FirstOrDefault(q => q.Reach(x, y) < 1.02f && !IsOpen(q));

    float sealHintT;
    void SealHint(Seal q) => SealHint(q, new Vector2(Boat.X, Boat.Y));
    void SealHint(Seal q, Vector2 at)
    {
        if (Time < sealHintT) return;
        sealHintT = Time + 5;
        Shake = Math.Max(Shake, 0.15f);
        Snd.PlayVar("whoosh", 0.1f, 0.8f);
        for (int i = 0; i < 12; i++) Parts.Add(new Particle { X = at.X + Util.Rand(-16, 16), Y = at.Y + Util.Rand(-10, 8), Vx = Util.Rand(-40, 40), Vy = Util.Rand(-55, -15), G = 130, Life = 0.6f, Max = 0.6f, C = new Color(240, 250, 255, 240), Kind = "drop" });
        string what = q.Kind switch
        {
            "current" => "The currents are too wild!", "mist" => "The mist turns you around!", "ice" => "Pack ice! No way through.", "ghost" => "The fog whispers: go back...",
            "ash" => "A burning ash storm!", "star" => "The star veil pushes you away!", "maelstrom" => "A maelstrom! Turn back!", _ => "A wall of water!",
        };
        Toast(what, Pal.Paper, "x");
        Toast(P.Level < 0 ? "" : $"{Npcs.Name(q.Helper)} may know a way.", Pal.Gold, "quest");
    }

    // ------------------------------------------------------------------ an island opens
    readonly List<Seal> toReveal = new();
    Seal reveal; float revealT;
    const float RevealLen = 5.4f;
    float RevealDark => Math.Clamp(Math.Max(1.1f - MathF.Abs(revealT - 0.5f) / 0.42f, 1.1f - MathF.Abs(revealT - (RevealLen - 0.45f)) / 0.42f), 0, 1);
    public Seal Revealing => reveal;
    /// <summary>The line under the island's name while its weather clears.</summary>
    public string RevealText => reveal != null && revealT > 1.4f && revealT < RevealLen - 0.5f ? reveal.Says : null;

    public static bool ShowReveals = true;      // the tests don't want to wait for them
    public void QueueReveals(string quest)
    {
        if (!ShowReveals) return;
        foreach (var q in World.Seals) if (q.Opens == quest && !P.Visited.Contains(q.Id)) toReveal.Add(q);
    }

    void UpdateReveal(float dt)
    {
        Pl.Moving = false; Boat.Vx = Boat.Vy = 0;
        float before = revealT;
        revealT += dt;
        if (before < 1.3f && revealT >= 1.3f) { Snd.Play("tada"); Banner = reveal.Title; BannerT = 3.4f; }
        if (before < RevealLen && revealT >= RevealLen)
        {
            reveal = null;
            CamX = Pl.X - Game.VW / 2f; CamY = Pl.Y - 10 - Game.VH / 2f; ClampCamera(); RememberPositions();
        }
    }

    bool RevealCamera()
    {
        if (revealT < 0.5f || revealT > RevealLen - 0.45f) return revealT > 0.5f ? Home() : false;
        CamX = reveal.Cx - Game.VW / 2f + (revealT - 2.5f) * 6; CamY = reveal.Cy - Game.VH / 2f;
        ClampCamera();
        if (revealT < 0.52f) RememberPositions();
        return true;
        bool Home() { CamX = Pl.X - Game.VW / 2f; CamY = Pl.Y - 10 - Game.VH / 2f; ClampCamera(); RememberPositions(); return true; }
    }

    // ------------------------------------------------------------------ storms
    public float Lightning;
    float thunderT = -1;
    /// <summary>Some rainy days bring thunder.</summary>
    public const int StormNeed = 20;
    public bool Stormy => P.Weather == "rain" && (P.Day * 7 + 3) % 5 < 2;

    void UpdateVoyage(float dt)
    {
        if (reveal == null && toReveal.Count > 0 && Menu == null && Result == null && going == null && Pl.HopT <= 0 && !Fish.Busy) { reveal = toReveal[0]; toReveal.RemoveAt(0); revealT = 0; Snd.Play("sparkle"); }
        Lightning = Math.Max(0, Lightning - dt * (Lightning > 0.5f ? 3.5f : 1.1f));
        if (thunderT > 0 && (thunderT -= dt) <= 0) { Snd.PlayVar("thunder", 0.15f, InCave ? 0.3f : 0.8f); if (!InCave) Shake = Math.Max(Shake, 0.1f); }
        if (Stormy && Util.Chance(dt * 0.085)) { if (!InCave) Lightning = 1; thunderT = Util.Rand(0.3f, 1.6f); }
    }
}
