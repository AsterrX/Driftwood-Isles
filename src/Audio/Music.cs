namespace Driftwood;

/// <summary>Composes the soundtrack: cozy acoustic + 8-bit loops, one per mood/island.</summary>
public static class Composer
{
    const float TAU = MathF.PI * 2;
    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
    static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
    static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
    static readonly int[] Lydian = { 0, 2, 4, 6, 7, 9, 11 };
    static readonly int[] PentaMaj = { 0, 2, 4, 7, 9 };

    public static readonly string[] Tracks = { "title", "village", "night", "marsh", "coral", "frost", "ember", "starfall", "sailing", "cave", "lantern", "hollow", "thalassa", "boss" };
    public static readonly string[] Ambience = { "waves", "rain", "wind", "lava", "birds", "crickets", "drips", "frogs", "gulls" };

    public static float[] Build(string name) => name switch
    {
        "title" => Title(),
        "village" => Village(),
        "night" => Night(),
        "marsh" => Marsh(),
        "coral" => Coral(),
        "frost" => Frost(),
        "ember" => Ember(),
        "starfall" => Starfall(),
        "sailing" => Sailing(),
        "waves" => Waves(),
        "rain" => Rain(),
        "wind" => Wind(),
        "lava" => Lava(),
        "birds" => Birds(),
        "crickets" => Crickets(),
        "cave" => Cave(),
        "lantern" => LanternIsle(),
        "hollow" => Hollow(),
        "thalassa" => Thalassa(),
        "boss" => Boss(),
        "drips" => Drips(),
        "frogs" => Frogs(),
        "gulls" => Gulls(),
        _ => new float[Synth.SR],
    };

    // --------------------------------------------------------------- helpers
    static int[] Chord(int root, string q) => q switch
    {
        "maj" => new[] { root, root + 4, root + 7 },
        "min" => new[] { root, root + 3, root + 7 },
        "maj7" => new[] { root, root + 4, root + 7, root + 11 },
        "min7" => new[] { root, root + 3, root + 7, root + 10 },
        "7" => new[] { root, root + 4, root + 7, root + 10 },
        "6" => new[] { root, root + 4, root + 7, root + 9 },
        "sus" => new[] { root, root + 5, root + 7 },
        _ => new[] { root, root + 4, root + 7 },
    };

    /// <summary>Motif-based melody: A A' B A'' phrases of 2 bars each, chord tones on strong beats.</summary>
    static List<(float beat, int note, float len)> Melody(int seed, int key, int[] scale, int[][] chords, int bars,
        int beatsPerBar, float density, int lowOct = 5, int steps = 2)
    {
        var r = new Random(seed);
        var pitches = new List<int>();
        for (int o = lowOct - 1; o <= lowOct + 1; o++)
            foreach (var s in scale) pitches.Add(12 * (o + 1) + key + s);
        int sub = steps;                      // subdivisions per beat
        int slots = 2 * beatsPerBar * sub;    // 2-bar phrase
        List<int> MakeRhythm()
        {
            var on = new List<int> { 0 };
            for (int i = 1; i < slots - 1; i++)
            {
                bool strong = i % sub == 0;
                if (r.NextDouble() < (strong ? density + 0.25 : density * 0.6)) on.Add(i);
            }
            return on;
        }
        var rhyA = MakeRhythm();
        var rhyB = MakeRhythm();
        var outp = new List<(float, int, float)>();
        int idx = pitches.Count / 2;
        List<int> phraseA = null;
        for (int ph = 0; ph < bars / 2; ph++)
        {
            if (ph > 0 && ph % 4 == 0) { rhyA = MakeRhythm(); rhyB = MakeRhythm(); phraseA = null; }
            bool isB = ph % 4 == 2;
            var rhy = isB ? rhyB : rhyA;
            var pitchList = new List<int>();
            for (int k = 0; k < rhy.Count; k++)
            {
                int slot = rhy[k];
                int bar = ph * 2 + slot / (beatsPerBar * sub);
                var ch = chords[bar % chords.Length];
                bool strong = slot % (sub * 2) == 0;
                if (phraseA != null && !isB && k < phraseA.Count - (ph % 4 == 3 ? 1 : 2) && k < phraseA.Count)
                {
                    idx = phraseA[k];
                }
                else if (strong || k == 0)
                {
                    int best = idx, bd = 99;
                    for (int j = Math.Max(0, idx - 4); j <= Math.Min(pitches.Count - 1, idx + 4); j++)
                        if (ch.Any(c => (pitches[j] - c) % 12 == 0) && Math.Abs(j - idx) < bd) { bd = Math.Abs(j - idx); best = j; }
                    idx = best;
                }
                else
                {
                    int step = r.Next(-2, 3);
                    if (idx > pitches.Count * 0.7) step = -Math.Abs(step);
                    if (idx < pitches.Count * 0.3) step = Math.Abs(step);
                    idx = Math.Clamp(idx + step, 0, pitches.Count - 1);
                }
                pitchList.Add(idx);
                int next = k + 1 < rhy.Count ? rhy[k + 1] : slots;
                float len = Math.Min(next - slot, sub * 2) / (float)sub;
                outp.Add((ph * 2 * beatsPerBar + slot / (float)sub, pitches[idx], len));
            }
            if (ph % 4 == 0) phraseA = pitchList;
        }
        return outp;
    }

    static void Flute(float[] b, float start, float freq, float dur, float amp)
    {
        int n0 = (int)(start * Synth.SR), n = (int)((dur + 0.12f) * Synth.SR);
        float ph = 0;
        var r = new Random((int)(freq * 7));
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Synth.SR;
            float env = Math.Min(1f, t / 0.05f);
            if (t > dur) env *= Math.Max(0, 1 - (t - dur) / 0.12f);
            float f = freq * (1 + 0.006f * MathF.Sin(TAU * 5f * t) * Math.Min(1, t * 2));
            ph += f / Synth.SR;
            float v = MathF.Sin(TAU * ph) + 0.18f * MathF.Sin(2 * TAU * ph) + 0.06f * MathF.Sin(3 * TAU * ph);
            v += (float)(r.NextDouble() * 2 - 1) * 0.04f * Math.Max(0, 1 - t * 8);
            int idx = (n0 + i) % b.Length;
            b[idx] += v * env * amp;
        }
    }

    static float[] Finish(float[] b, float reverb = 0.22f, float lp = 0.55f, float peak = 0.75f)
    {
        Synth.LowPass(b, lp);
        Synth.Reverb(b, reverb);
        Synth.Normalize(b, peak);
        // balance perceived loudness between tracks
        double sum = 0;
        for (int i = 0; i < b.Length; i += 3) sum += b[i] * b[i];
        float rms = (float)Math.Sqrt(sum / (b.Length / 3.0));
        float g = Math.Min(1.15f, 0.19f / Math.Max(0.01f, rms));
        for (int i = 0; i < b.Length; i++) b[i] = Math.Clamp(b[i] * g, -0.97f, 0.97f);
        return b;
    }

    static float M(int n) => Synth.Midi(n);

    // --------------------------------------------------------------- tracks
    static float[] Title()
    {
        float bpm = 76, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        int key = 0;
        var chords = new[] { Chord(48, "maj"), Chord(45, "min"), Chord(41, "maj"), Chord(43, "maj"), Chord(48, "maj"), Chord(45, "min"), Chord(41, "maj"), Chord(43, "7") };
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 1.8f, 0.22f, wrap: true);
            Synth.Tri(b, t0 + 2 * beat, M(ch[0] - 5), beat * 1.8f, 0.18f, wrap: true);
            for (int s = 0; s < 16; s++)
            {
                int n = ch[new[] { 0, 1, 2, 1 }[s % 4] % ch.Length] + 12 + (s % 8 >= 4 ? 12 : 0);
                Synth.Pulse(b, t0 + s * beat / 4, M(n), beat / 4 * 0.8f, 0.03f, 0.125f, release: 0.04f, wrap: true);
            }
        }
        foreach (var (bt, n, len) in Melody(11, key, Major, chords, bars, 4, 0.45f, 5))
            Synth.Pulse(b, bt * beat, M(n), len * beat * 0.85f, 0.085f, 0.25f, attack: 0.02f, release: 0.12f, wrap: true);
        foreach (var (bt, n, len) in Melody(12, key, PentaMaj, chords, bars, 4, 0.2f, 6))
            Synth.Pluck(b, bt * beat + beat / 2, M(n), 1.2f, 0.05f, 3f, new[] { 1f, 0, 0.3f, 0, 0.1f }, wrap: true);
        return Finish(b, 0.3f, 0.5f);
    }

    static float[] Village()
    {
        float bpm = 92, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        int key = 7;
        var chords = new[] { Chord(55, "maj"), Chord(52, "min"), Chord(48, "maj"), Chord(50, "maj"), Chord(55, "maj"), Chord(52, "min"), Chord(48, "maj"), Chord(50, "7") };
        int seed = 0;
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            int[] pat = { 0, 2, 1, 2, 0, 2, 1, 3 };
            for (int e = 0; e < 8; e++)
            {
                int note = e == 0 || e == 4 ? ch[0] - 12 : ch[pat[e] % ch.Length] + (pat[e] >= 3 ? 12 : 0);
                Synth.String(b, t0 + e * beat / 2, M(note), 1.6f, e % 4 == 0 ? 0.24f : 0.16f, 0.45f, true, seed++);
            }
            for (int q = 0; q < 4; q++) Synth.Shaker(b, t0 + q * beat + beat / 2, 0.035f, true, seed++);
            Synth.Kick(b, t0, 0.2f, true);
            Synth.Kick(b, t0 + 2 * beat, 0.14f, true);
        }
        foreach (var (bt, n, len) in Melody(21, key, Major, chords, bars, 4, 0.42f, 5))
            Flute(b, bt * beat, M(n), len * beat * 0.9f, 0.1f);
        return Finish(b, 0.24f, 0.55f);
    }

    static float[] Night()
    {
        float bpm = 62, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(53, "maj7"), Chord(52, "min7"), Chord(50, "min7"), Chord(48, "maj7"), Chord(53, "maj7"), Chord(52, "min7"), Chord(50, "min7"), Chord(43, "6") };
        int seed = 0;
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            foreach (var n in ch) Synth.Pad(b, t0, M(n), beat * 3.8f, 0.035f, true);
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 3, 0.12f, 0.4f, true, 0.5f);
            for (int e = 0; e < 4; e++)
                Synth.String(b, t0 + e * beat + 0.03f * e, M(ch[e % ch.Length] + 12), 2.5f, 0.1f, 0.3f, true, seed++, 0.998f);
        }
        foreach (var (bt, n, len) in Melody(31, 5, PentaMaj, chords, bars, 4, 0.3f, 6))
            Synth.Pluck(b, bt * beat, M(n), 2f, 0.07f, 2.2f, new[] { 1f, 0, 0.35f, 0, 0.12f }, wrap: true);
        return Finish(b, 0.38f, 0.45f, 0.65f);
    }

    static readonly int[] Yo = { 0, 2, 4, 7, 9 }, InSen = { 0, 1, 5, 7, 10 };

    /// <summary>Plucked strings, a soft flute and a festival drum a few streets away.</summary>
    static float[] LanternIsle()
    {
        float bpm = 84, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(50, "sus"), Chord(57, "min"), Chord(55, "maj"), Chord(50, "sus"), Chord(47, "min7"), Chord(55, "maj"), Chord(57, "sus"), Chord(50, "sus") };
        int seed = 900;
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat; var ch = chords[bar % chords.Length];
            Synth.Pad(b, t0, M(ch[0]), beat * 3.9f, 0.03f, true);
            foreach (var (at, n) in new[] { (0f, 0), (0.75f, 2), (1.5f, 1), (2.5f, 2), (3f, 1) }) Synth.String(b, t0 + at * beat, M(ch[n % ch.Length] + (at > 2 ? 12 : 0)), 1.4f, 0.13f, 0.7f, true, seed++, 0.994f);
            Synth.Tom(b, t0, 78, 0.16f, true); Synth.Tom(b, t0 + beat * 2.5f, 78, 0.1f, true); if (bar % 4 == 3) { Synth.Tom(b, t0 + beat * 3.25f, 98, 0.1f, true); Synth.Tom(b, t0 + beat * 3.5f, 98, 0.12f, true); }
            if (bar % 2 == 1) Synth.Pluck(b, t0 + beat * 3, M(86), 1.4f, 0.03f, 3f, new[] { 1f, 0, 0.4f, 0, 0.2f }, wrap: true);
        }
        foreach (var (bt, n, len) in Melody(137, 2, Yo, chords, bars, 4, 0.34f, 5)) Flute(b, bt * beat, M(n), len * beat * 0.95f, 0.085f);
        return Finish(b, 0.34f, 0.5f);
    }

    /// <summary>A creaky waltz for a ship that never left.</summary>
    static float[] Hollow()
    {
        float bpm = 96, beat = 60 / bpm; int bars = 24;
        var b = Synth.Buf(bars * 3 * beat);
        var chords = new[] { Chord(45, "min"), Chord(45, "min"), Chord(41, "maj"), Chord(40, "maj"), Chord(45, "min"), Chord(50, "min"), Chord(40, "7"), Chord(45, "min") };
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 3 * beat; var ch = chords[bar % chords.Length];
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 0.9f, 0.22f, 0.15f, true);
            for (int k = 1; k < 3; k++) foreach (var n in ch.Skip(1)) Synth.Pluck(b, t0 + k * beat, M(n + 12), 0.4f, 0.05f, 9f, new[] { 1f, 0.2f, 0, 0.3f }, wrap: true);
            if (bar % 4 == 2) Synth.Pad(b, t0, M(ch[2] + 12), beat * 5.5f, 0.035f, true);
            if (bar % 8 == 7) Synth.Noise(b, t0 + beat * 2, 0.7f, 0.02f, 4, 0.12f);
        }
        foreach (var (bt, n, len) in Melody(63, 9, new[] { 0, 2, 3, 5, 7, 8, 11 }, chords, bars, 3, 0.34f, 5))
        {
            // a music box with a ghost humming along
            Synth.Pluck(b, bt * beat, M(n + 12), 1.3f, 0.075f, 4.5f, new[] { 1f, 0, 0, 0.45f, 0, 0.2f }, wrap: true);
            if (len >= 1) Synth.Pad(b, bt * beat, M(n), len * beat, 0.022f, true);
        }
        return Finish(b, 0.42f, 0.5f, 0.7f);
    }

    /// <summary>Harps and distant voices over a slow tide.</summary>
    static float[] Thalassa()
    {
        float bpm = 66, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(48, "maj7"), Chord(52, "min7"), Chord(53, "maj7"), Chord(55, "sus"), Chord(45, "min7"), Chord(52, "min7"), Chord(53, "maj7"), Chord(55, "maj") };
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat; var ch = chords[bar % chords.Length];
            foreach (var n in ch) Synth.Pad(b, t0, M(n + 12), beat * 3.9f, 0.028f, true);
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 3.6f, 0.14f, 0.4f, true);
            for (int s = 0; s < 12; s++) { int up = s < 6 ? s : 11 - s; Synth.Pluck(b, t0 + s * beat / 3, M(ch[up % ch.Length] + 12 * (1 + up / ch.Length)), 1.5f, 0.05f, 3.2f, new[] { 1f, 0.25f, 0, 0.12f }, wrap: true); }
        }
        foreach (var (bt, n, len) in Melody(201, 0, Lydian, chords, bars, 4, 0.24f, 5)) { Synth.Pad(b, bt * beat, M(n + 12), len * beat * 1.1f, 0.045f, true); Flute(b, bt * beat, M(n + 12), len * beat, 0.035f); }
        return Finish(b, 0.5f, 0.5f, 0.72f);
    }

    /// <summary>Something enormous is on the line.</summary>
    static float[] Boss()
    {
        float bpm = 138, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(50, "min"), Chord(50, "min"), Chord(46, "maj"), Chord(48, "maj"), Chord(50, "min"), Chord(55, "min"), Chord(46, "maj"), Chord(45, "maj") };
        int seed = 700;
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat; var ch = chords[bar % chords.Length];
            for (int e = 0; e < 8; e++) Synth.String(b, t0 + e * beat / 2, M(ch[0] - 12 + (e % 8 == 3 ? 12 : e % 8 == 6 ? 7 : 0)), 0.22f, 0.2f, 0.5f, true, seed++, 0.98f);
            foreach (float k in new[] { 0f, 1.5f, 2, 3.5f }) Synth.Kick(b, t0 + k * beat, 0.34f, true);
            foreach (float k in new[] { 1f, 3 }) Synth.Noise(b, t0 + k * beat, 0.16f, 0.09f, 26, 0.6f);
            for (int e = 0; e < 8; e++) Synth.Shaker(b, t0 + (e + 0.5f) * beat / 2, 0.035f, true, seed + e);
            if (bar % 4 == 3) for (int k = 0; k < 4; k++) Synth.Tom(b, t0 + (3 + k * 0.25f) * beat, 160 - k * 22, 0.2f, true);
            foreach (var n in ch) { Synth.Pulse(b, t0, M(n + 12), beat * 0.4f, 0.035f, 0.4f, 0.01f, 0.1f, wrap: true); Synth.Pulse(b, t0 + beat * 1.5f, M(n + 12), beat * 0.9f, 0.035f, 0.4f, 0.01f, 0.1f, wrap: true); }
        }
        foreach (var (bt, n, len) in Melody(333, 2, Minor, chords, bars, 4, 0.5f, 5)) Synth.Pulse(b, bt * beat, M(n + 12), len * beat * 0.85f, 0.075f, 0.3f, 0.01f, 0.1f, 0.006f, true);
        return Finish(b, 0.2f, 0.55f);
    }

    static float[] Marsh()
    {
        float bpm = 72, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(50, "min7"), Chord(55, "maj"), Chord(57, "min7"), Chord(50, "min7"), Chord(50, "min7"), Chord(55, "maj"), Chord(48, "maj"), Chord(57, "min") };
        var r = new Random(4);
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            Synth.Pad(b, t0, M(ch[0]), beat * 3.8f, 0.04f, true);
            Synth.Pad(b, t0, M(ch[2 % ch.Length]), beat * 3.8f, 0.03f, true);
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 1.5f, 0.2f, 0.1f, true);
            Synth.Tri(b, t0 + beat * 2.5f, M(ch[0] - 12 + 7), beat, 0.15f, 0.1f, true);
            for (int e = 0; e < 8; e++)
                if (e % 3 != 1) Synth.Pluck(b, t0 + e * beat / 2, M(ch[e % ch.Length] + 12), 0.6f, 0.07f, 7f, new[] { 1f, 0, 0, 0.25f }, wrap: true);
            if (r.NextDouble() < 0.6)
                Synth.Pulse(b, t0 + beat * (1 + r.Next(3)), 90 + r.Next(30), 0.08f, 0.05f, 0.5f, release: 0.03f, wrap: true);
        }
        foreach (var (bt, n, len) in Melody(41, 2, Dorian, chords, bars, 4, 0.35f, 5))
            Synth.Pluck(b, bt * beat, M(n), 0.9f, 0.12f, 5f, new[] { 1f, 0, 0, 0.3f, 0, 0.1f }, wrap: true);
        return Finish(b, 0.32f, 0.5f);
    }

    static float[] Coral()
    {
        float bpm = 104, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(48, "maj"), Chord(45, "min"), Chord(41, "maj"), Chord(43, "7"), Chord(48, "maj"), Chord(45, "min"), Chord(41, "maj"), Chord(43, "7") };
        int seed = 100;
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            float[] bassAt = { 0, 1.5f, 2, 3.5f };
            for (int i = 0; i < bassAt.Length; i++)
                Synth.Tri(b, t0 + bassAt[i] * beat, M(ch[i % 2 == 0 ? 0 : 2 % ch.Length] - 12), beat * 0.45f, 0.2f, 0.05f, true);
            for (int e = 0; e < 8; e++)
            {
                if (e == 3 || e == 7) continue;
                foreach (var (n, k) in ch.Select((n, k) => (n, k)))
                    Synth.String(b, t0 + e * beat / 2 + k * 0.012f, M(n + 12), 0.5f, 0.05f, 0.75f, true, seed++, 0.99f);
            }
            for (int e = 0; e < 8; e++) Synth.Shaker(b, t0 + e * beat / 2, e % 2 == 1 ? 0.04f : 0.02f, true, seed++);
            Synth.Tom(b, t0 + beat * 1.5f, 220, 0.1f, true);
            Synth.Tom(b, t0 + beat * 3, 180, 0.1f, true);
            Synth.Tom(b, t0 + beat * 3.5f, 220, 0.08f, true);
        }
        foreach (var (bt, n, len) in Melody(51, 0, Major, chords, bars, 4, 0.5f, 5))
            Synth.Pluck(b, bt * beat, M(n), 0.9f, 0.12f, 4.5f, new[] { 1f, 0.55f, 0.3f, 0.15f }, wrap: true, inharm: 1.003f);
        return Finish(b, 0.2f, 0.6f);
    }

    static float[] Frost()
    {
        float bpm = 66, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(52, "min"), Chord(48, "maj7"), Chord(55, "maj"), Chord(50, "maj"), Chord(52, "min"), Chord(48, "maj7"), Chord(55, "maj"), Chord(47, "7") };
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            foreach (var n in ch) Synth.Pad(b, t0, M(n), beat * 3.8f, 0.04f, true);
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 2, 0.1f, 0.4f, true, 0.6f);
            for (int s = 0; s < 8; s++)
                Synth.Pluck(b, t0 + s * beat / 2, M(ch[(s * 2) % ch.Length] + 24), 1.2f, 0.03f, 3.5f, new[] { 1f, 0, 0.4f, 0, 0.15f }, wrap: true);
            Synth.Noise(b, t0 + beat, 0.4f, 0.012f, 5, 0.95f, 0.6f, true, bar);
        }
        foreach (var (bt, n, len) in Melody(61, 4, Minor, chords, bars, 4, 0.32f, 6))
            Synth.Pluck(b, bt * beat, M(n), 1.8f, 0.09f, 2.4f, new[] { 1f, 0, 0.4f, 0, 0.15f }, wrap: true);
        return Finish(b, 0.4f, 0.5f, 0.68f);
    }

    static float[] Ember()
    {
        float bpm = 86, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(45, "min"), Chord(41, "maj"), Chord(43, "maj"), Chord(40, "min"), Chord(45, "min"), Chord(41, "maj"), Chord(43, "maj"), Chord(40, "maj") };
        int seed = 300;
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            for (int e = 0; e < 8; e++)
                Synth.String(b, t0 + e * beat / 2, M(ch[0] - (e % 4 == 3 ? 5 : 0)), 0.3f, 0.16f, 0.35f, true, seed++, 0.985f);
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 1.6f, 0.2f, 0.1f, true);
            Synth.Tri(b, t0 + beat * 2, M(ch[0] - 12), beat * 1.6f, 0.18f, 0.1f, true);
            Synth.Kick(b, t0, 0.3f, true);
            Synth.Tom(b, t0 + beat * 1.5f, 110, 0.16f, true);
            Synth.Kick(b, t0 + beat * 2, 0.24f, true);
            Synth.Tom(b, t0 + beat * 3, 140, 0.14f, true);
            Synth.Tom(b, t0 + beat * 3.5f, 120, 0.14f, true);
            Synth.Pad(b, t0, M(ch[1] + 12), beat * 3.6f, 0.025f, true);
        }
        foreach (var (bt, n, len) in Melody(71, 9, Minor, chords, bars, 4, 0.38f, 5))
            Synth.Pulse(b, bt * beat, M(n), len * beat * 0.8f, 0.07f, 0.25f, 0.01f, 0.1f, 0.006f, true);
        return Finish(b, 0.22f, 0.5f);
    }

    static float[] Starfall()
    {
        float bpm = 64, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(53, "maj7"), Chord(55, "maj"), Chord(52, "min7"), Chord(57, "min7"), Chord(53, "maj7"), Chord(55, "maj"), Chord(50, "min7"), Chord(48, "sus") };
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            foreach (var n in ch) Synth.Pad(b, t0, M(n), beat * 3.9f, 0.035f, true);
            Synth.Tri(b, t0, M(41 - (bar % 2 == 1 ? 0 : 0)), beat * 3.5f, 0.09f, 0.5f, true, 0.4f);
            for (int s = 0; s < 16; s++)
            {
                int n = ch[new[] { 0, 1, 2, 3, 2, 1 }[s % 6] % ch.Length] + 24;
                Synth.Pluck(b, t0 + s * beat / 4, M(n), 0.8f, 0.025f, 4f, new[] { 1f, 0, 0.3f }, wrap: true);
            }
        }
        foreach (var (bt, n, len) in Melody(81, 5, Lydian, chords, bars, 4, 0.3f, 5))
            Flute(b, bt * beat, M(n), len * beat * 0.95f, 0.08f);
        return Finish(b, 0.45f, 0.45f, 0.66f);
    }

    static float[] Sailing()
    {
        float eighth = 0.25f; int bars = 32;  // 6/8
        var b = Synth.Buf(bars * 6 * eighth);
        var chords = new[] { Chord(50, "maj"), Chord(55, "maj"), Chord(57, "maj"), Chord(50, "maj"), Chord(47, "min"), Chord(55, "maj"), Chord(57, "7"), Chord(50, "maj") };
        int seed = 500;
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 6 * eighth;
            var ch = chords[bar % 8];
            Synth.Tri(b, t0, M(ch[0] - 12), eighth * 2.5f, 0.22f, 0.05f, true);
            Synth.Tri(b, t0 + 3 * eighth, M(ch[2] - 12), eighth * 2.5f, 0.18f, 0.05f, true);
            for (int e = 0; e < 6; e++)
            {
                if (e == 0 || e == 3)
                    foreach (var (n, k) in ch.Select((n, k) => (n, k))) Synth.String(b, t0 + e * eighth + k * 0.015f, M(n), 0.6f, 0.06f, 0.5f, true, seed++, 0.993f);
                else Synth.String(b, t0 + e * eighth, M(ch[e % 3] + 12), 0.4f, 0.06f, 0.6f, true, seed++, 0.99f);
            }
            Synth.Tom(b, t0, 90, 0.18f, true);
            Synth.Tom(b, t0 + 3 * eighth, 100, 0.12f, true);
        }
        foreach (var (bt, n, len) in Melody(91, 2, Major, chords, 16, 6, 0.5f, 5, 1))
        {
            Synth.Pulse(b, bt * eighth, M(n), len * eighth * 0.9f, 0.065f, 0.5f, 0.015f, 0.08f, 0.008f, true);
            Synth.Pulse(b, bt * eighth + 16 * 6 * eighth, M(n), len * eighth * 0.9f, 0.065f, 0.5f, 0.015f, 0.08f, 0.008f, true);
        }
        return Finish(b, 0.22f, 0.55f);
    }

    // --------------------------------------------------------------- ambience
    static float[] Loopify(float[] b, float fadeSec = 1f)
    {
        int fade = (int)(fadeSec * Synth.SR), n = b.Length;
        var o = new float[n - fade];
        Array.Copy(b, o, o.Length);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            o[i] = b[i] * a + b[n - fade + i] * (1 - a);
        }
        return o;
    }

    static float[] Waves()
    {
        var b = Synth.Buf(13);
        var r = new Random(5);
        float y1 = 0, y2 = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Synth.SR;
            float x = (float)(r.NextDouble() * 2 - 1);
            y1 += 0.015f * (x - y1); y2 += 0.07f * (x - y2);
            float swell = 0.5f + 0.5f * MathF.Pow(MathF.Sin(TAU * t / 6.5f), 2);
            b[i] = (y1 * 3f + y2 * 0.35f * swell) * swell;
        }
        Synth.Normalize(b, 0.7f);
        return Loopify(b);
    }

    static float[] Rain()
    {
        var b = Synth.Buf(9);
        var r = new Random(6);
        float y = 0, yh = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float x = (float)(r.NextDouble() * 2 - 1);
            y += 0.5f * (x - y); yh += 0.1f * (y - yh);
            b[i] = (y - yh) * 0.4f;
        }
        for (int k = 0; k < 900; k++)
            Synth.Noise(b, (float)r.NextDouble() * 8.8f, 0.02f, 0.25f + (float)r.NextDouble() * 0.3f, 150, 0.8f, 0.3f, false, k);
        Synth.Normalize(b, 0.6f);
        return Loopify(b);
    }

    static float[] Wind()
    {
        var b = Synth.Buf(11);
        var r = new Random(7);
        float y = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Synth.SR;
            float k = 0.01f + 0.02f * (0.5f + 0.5f * MathF.Sin(TAU * t / 5f));
            y += k * ((float)(r.NextDouble() * 2 - 1) - y);
            b[i] = y * (0.6f + 0.4f * MathF.Sin(TAU * t / 3.3f));
        }
        Synth.Normalize(b, 0.6f);
        return Loopify(b);
    }

    static float[] Lava()
    {
        var b = Synth.Buf(9);
        var r = new Random(8);
        float y = 0;
        for (int i = 0; i < b.Length; i++) { y += 0.01f * ((float)(r.NextDouble() * 2 - 1) - y); b[i] = y * 2; }
        for (int k = 0; k < 40; k++)
        {
            float t0 = (float)r.NextDouble() * 8.6f, f = 60 + (float)r.NextDouble() * 80;
            int n0 = (int)(t0 * Synth.SR);
            for (int i = 0; i < (int)(0.18f * Synth.SR) && n0 + i < b.Length; i++)
            {
                float t = i / (float)Synth.SR;
                b[n0 + i] += MathF.Sin(TAU * (f + 300 * t) * t) * MathF.Exp(-20 * t) * 0.4f;
            }
        }
        Synth.Normalize(b, 0.6f);
        return Loopify(b);
    }

    static float[] Birds()
    {
        var b = Synth.Buf(15);
        var r = new Random(9);
        for (int k = 0; k < 14; k++)
        {
            float t0 = (float)r.NextDouble() * 14f;
            float f0 = 2200 + (float)r.NextDouble() * 1800;
            int notes = r.Next(2, 6);
            for (int j = 0; j < notes; j++)
            {
                int n0 = (int)((t0 + j * 0.09f) * Synth.SR);
                float ph = 0;
                for (int i = 0; i < (int)(0.07f * Synth.SR) && n0 + i < b.Length; i++)
                {
                    float t = i / (float)Synth.SR;
                    float f = f0 * (1 + 0.25f * MathF.Sin(t * 70)) + (j % 2) * 300;
                    ph += f / Synth.SR;
                    b[n0 + i] += MathF.Sin(TAU * ph) * MathF.Sin(MathF.PI * t / 0.07f) * 0.25f;
                }
            }
        }
        Synth.Normalize(b, 0.45f);
        return Loopify(b, 0.5f);
    }

    /// <summary>Slow glassy bells over a low drone, with lots of room around them.</summary>
    static float[] Cave()
    {
        float bpm = 56, beat = 60 / bpm; int bars = 16;
        var b = Synth.Buf(bars * 4 * beat);
        var chords = new[] { Chord(45, "min7"), Chord(41, "maj7"), Chord(50, "min7"), Chord(40, "sus"), Chord(45, "min7"), Chord(48, "maj7"), Chord(41, "maj7"), Chord(40, "min7") };
        var r = new Random(12);
        for (int bar = 0; bar < bars; bar++)
        {
            float t0 = bar * 4 * beat;
            var ch = chords[bar % chords.Length];
            Synth.Pad(b, t0, M(ch[0]), beat * 4, 0.05f, true);
            Synth.Pad(b, t0, M(ch[1] + 12), beat * 3.8f, 0.022f, true);
            Synth.Tri(b, t0, M(ch[0] - 12), beat * 3.6f, 0.13f, 0.6f, true, 0.3f);
            for (int e = 0; e < 8; e++)
                if (r.NextDouble() < 0.42) Synth.Pluck(b, t0 + e * beat / 2 + 0.02f, M(ch[r.Next(ch.Length)] + 24 + 12 * r.Next(2)), 2.4f, 0.045f, 2.4f, new[] { 1f, 0, 0, 0.22f }, wrap: true);
        }
        foreach (var (bt, n, len) in Melody(88, 9, PentaMaj, chords, bars, 4, 0.18f, 5))
            Synth.Pluck(b, bt * beat, M(n - 9 + 0), 2.6f, 0.06f, 1.8f, new[] { 1f, 0.3f, 0, 0.15f }, wrap: true);
        return Finish(b, 0.5f, 0.45f, 0.62f);
    }

    static float[] Drips()
    {
        var b = Synth.Buf(13);
        var r = new Random(21);
        for (int k = 0; k < 11; k++)
        {
            float t0 = (float)r.NextDouble() * 12.2f, f0 = 900 + (float)r.NextDouble() * 900, a = 0.25f + (float)r.NextDouble() * 0.35f;
            for (int echo = 0; echo < 4; echo++)
            {
                int n0 = (int)((t0 + echo * 0.19f) * Synth.SR);
                float ph = 0;
                for (int i = 0; i < (int)(0.12f * Synth.SR); i++)
                {
                    float t = i / (float)Synth.SR;
                    ph += f0 * (1 + 2.2f * t) / Synth.SR;
                    b[(n0 + i) % b.Length] += MathF.Sin(TAU * ph) * MathF.Exp(-38 * t) * a * MathF.Pow(0.42f, echo);
                }
            }
        }
        Synth.Normalize(b, 0.5f);
        return Loopify(b, 0.4f);
    }

    static float[] Frogs()
    {
        var b = Synth.Buf(12);
        var r = new Random(31);
        for (int frog = 0; frog < 4; frog++)
        {
            float f = 170 + frog * 95;
            for (float t0 = (float)r.NextDouble() * 2; t0 < 11; t0 += 1.1f + (float)r.NextDouble() * 2.6f)
                for (int c = 0; c < 2 + frog % 2; c++)
                {
                    int n0 = (int)((t0 + c * 0.21f) * Synth.SR);
                    for (int i = 0; i < (int)(0.15f * Synth.SR) && n0 + i < b.Length; i++)
                    {
                        float t = i / (float)Synth.SR, u = t / 0.15f;
                        float buzz = MathF.Pow(MathF.Abs(MathF.Sin(TAU * 21 * t)), 0.6f);
                        b[n0 + i] += (MathF.Sin(TAU * f * (1 + 0.35f * u) * t) + 0.4f * MathF.Sin(TAU * f * 2 * t)) * buzz * MathF.Sin(MathF.PI * u) * 0.16f;
                    }
                }
        }
        Synth.Normalize(b, 0.4f);
        return Loopify(b, 0.5f);
    }

    static float[] Gulls()
    {
        var b = Synth.Buf(16);
        var r = new Random(41);
        for (int k = 0; k < 6; k++)
        {
            float t0 = k * 2.5f + (float)r.NextDouble() * 1.5f, p = 0.85f + (float)r.NextDouble() * 0.3f, a = 0.12f + (float)r.NextDouble() * 0.2f;
            int n = r.Next(2, 5);
            for (int c = 0; c < n; c++)
            {
                int n0 = (int)((t0 + c * 0.32f) * Synth.SR);
                float ph = 0, d = 0.27f;
                for (int i = 0; i < (int)(d * Synth.SR) && n0 + i < b.Length; i++)
                {
                    float u = i / (d * Synth.SR);
                    ph += p * (1250 + 700 * MathF.Sin(MathF.PI * MathF.Pow(u, 0.6f)) - 350 * u) / Synth.SR;
                    b[n0 + i] += (MathF.Sin(TAU * ph) + 0.45f * MathF.Sin(TAU * 2 * ph) + 0.2f * MathF.Sin(TAU * 3 * ph)) * MathF.Sin(MathF.PI * u) * a;
                }
            }
        }
        Synth.Normalize(b, 0.35f);
        return Loopify(b, 0.5f);
    }

    static float[] Crickets()
    {
        var b = Synth.Buf(9);
        var r = new Random(10);
        for (int k = 0; k < 3; k++)
        {
            float f = 4200 + k * 500, period = 0.55f + k * 0.13f;
            for (float t0 = (float)r.NextDouble(); t0 < 8.5f; t0 += period + (float)r.NextDouble() * 0.3f)
                for (int c = 0; c < 3; c++)
                {
                    int n0 = (int)((t0 + c * 0.045f) * Synth.SR);
                    for (int i = 0; i < (int)(0.03f * Synth.SR) && n0 + i < b.Length; i++)
                    {
                        float t = i / (float)Synth.SR;
                        b[n0 + i] += MathF.Sin(TAU * f * t) * MathF.Sin(MathF.PI * t / 0.03f) * 0.18f;
                    }
                }
        }
        Synth.Normalize(b, 0.4f);
        return Loopify(b, 0.5f);
    }
}
