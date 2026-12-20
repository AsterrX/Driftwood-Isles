using Raylib_cs;

namespace Driftwood;

/// <summary>Sound effect recipes.</summary>
public static class SfxLib
{
    const float TAU = MathF.PI * 2;
    static float M(float n) => Synth.Midi(n);

    // name -> (builder, base gain, category)
    public static readonly Dictionary<string, (Func<float[]> build, float gain, string cat)> All = new()
    {
        ["hover"] = (() => { var b = Synth.Buf(0.03f); Synth.Pluck(b, 0, 1400, 0.03f, 0.4f, 90, new[] { 1f }); return b; }, 0.18f, "ui"),
        ["click"] = (() => { var b = Synth.Buf(0.08f); Synth.Pluck(b, 0, 880, 0.08f, 0.6f, 45, new[] { 1f, 0.3f }); Synth.Noise(b, 0, 0.02f, 0.2f, 200, 0.9f); return b; }, 0.45f, "ui"),
        ["tab"] = (() => { var b = Synth.Buf(0.1f); Synth.Pluck(b, 0, 660, 0.05f, 0.5f, 40); Synth.Pluck(b, 0.04f, 990, 0.06f, 0.5f, 40); return b; }, 0.4f, "ui"),
        ["open"] = (() => { var b = Synth.Buf(0.22f); Synth.Pluck(b, 0, M(72), 0.12f, 0.5f, 18); Synth.Pluck(b, 0.06f, M(79), 0.15f, 0.5f, 16); return b; }, 0.42f, "ui"),
        ["close"] = (() => { var b = Synth.Buf(0.2f); Synth.Pluck(b, 0, M(79), 0.12f, 0.45f, 18); Synth.Pluck(b, 0.06f, M(72), 0.14f, 0.45f, 16); return b; }, 0.38f, "ui"),
        ["error"] = (() => { var b = Synth.Buf(0.25f); Synth.Pulse(b, 0, 180, 0.08f, 0.35f, 0.5f, release: 0.02f); Synth.Pulse(b, 0.1f, 140, 0.1f, 0.35f, 0.5f, release: 0.03f); return b; }, 0.32f, "ui"),
        ["page"] = (() => { var b = Synth.Buf(0.2f); Synth.Noise(b, 0, 0.18f, 0.5f, 18, 0.6f, 0.4f); return b; }, 0.35f, "ui"),
        ["blip"] = (() => { var b = Synth.Buf(0.05f); Synth.Pulse(b, 0, 520, 0.03f, 0.4f, 0.5f, 0.002f, 0.015f, 0); return b; }, 0.16f, "ui"),
        ["buy"] = (() => { var b = Synth.Buf(0.5f); Synth.Noise(b, 0, 0.05f, 0.3f, 60, 0.9f); Synth.Pluck(b, 0.03f, 1319, 0.1f, 0.5f, 18, new[] { 1f, 0, 0.25f }); Synth.Pluck(b, 0.1f, 1760, 0.35f, 0.55f, 8, new[] { 1f, 0, 0.25f }); return b; }, 0.42f, "sfx"),
        ["coin"] = (() => { var b = Synth.Buf(0.4f); Synth.Pluck(b, 0, 988, 0.08f, 0.6f, 20, new[] { 1f, 0, 0.25f }); Synth.Pluck(b, 0.07f, 1319, 0.3f, 0.7f, 9, new[] { 1f, 0, 0.25f }); return b; }, 0.38f, "sfx"),
        ["step_grass"] = (() => { var b = Synth.Buf(0.07f); Synth.Noise(b, 0, 0.07f, 0.5f, 60, 0.35f, 0.1f); return b; }, 0.12f, "sfx"),
        ["step_sand"] = (() => { var b = Synth.Buf(0.08f); Synth.Noise(b, 0, 0.08f, 0.5f, 45, 0.6f, 0.3f, seed: 4); return b; }, 0.12f, "sfx"),
        ["step_wood"] = (() => { var b = Synth.Buf(0.1f); Synth.Tom(b, 0, 210, 0.6f); Synth.Noise(b, 0, 0.03f, 0.2f, 120, 0.7f); return b; }, 0.16f, "sfx"),
        ["step_snow"] = (() => { var b = Synth.Buf(0.1f); Synth.Noise(b, 0, 0.1f, 0.5f, 35, 0.8f, 0.45f, seed: 9); return b; }, 0.12f, "sfx"),
        ["step_rock"] = (() => { var b = Synth.Buf(0.06f); Synth.Noise(b, 0, 0.06f, 0.5f, 80, 0.9f, 0.6f, seed: 7); Synth.Tom(b, 0, 400, 0.2f); return b; }, 0.12f, "sfx"),
        ["cast"] = (() =>
        {
            var b = Synth.Buf(0.4f); var r = new Random(3); float y = 0;
            for (int i = 0; i < b.Length; i++) { float t = i / (float)Synth.SR; float lp = 0.05f + 0.4f * MathF.Sin(MathF.PI * t / 0.4f); y += lp * ((float)(r.NextDouble() * 2 - 1) - y); b[i] = y * MathF.Pow(MathF.Sin(MathF.PI * t / 0.4f), 2); }
            return b;
        }, 0.32f, "sfx"),
        ["splash"] = (() =>
        {
            var b = Synth.Buf(0.55f); Synth.Noise(b, 0, 0.55f, 1f, 8, 0.28f);
            for (int i = 0; i < (int)(0.2f * Synth.SR); i++) { float t = i / (float)Synth.SR; b[i] += 0.5f * MathF.Sin(TAU * (220 - 500 * t) * t) * MathF.Exp(-14 * t); }
            return b;
        }, 0.42f, "sfx"),
        ["plop"] = (() =>
        {
            var b = Synth.Buf(0.2f);
            for (int i = 0; i < b.Length; i++) { float t = i / (float)Synth.SR; b[i] = MathF.Sin(TAU * (500 + 1500 * t) * t) * MathF.Exp(-25 * t); }
            return b;
        }, 0.3f, "sfx"),
        ["nibble"] = (() => { var b = Synth.Buf(0.08f); Synth.Pluck(b, 0, 520, 0.08f, 0.5f, 40); return b; }, 0.2f, "sfx"),
        ["bite"] = (() => { var b = Synth.Buf(0.35f); Synth.Pluck(b, 0, 784, 0.12f, 0.8f, 12); Synth.Pluck(b, 0.08f, 1175, 0.25f, 0.9f, 9); return b; }, 0.5f, "sfx"),
        ["hook"] = (() => { var b = Synth.Buf(0.25f); Synth.Noise(b, 0, 0.15f, 0.6f, 25, 0.5f, 0.2f); Synth.Pluck(b, 0, 330, 0.2f, 0.5f, 15); return b; }, 0.42f, "sfx"),
        ["tick"] = (() => { var b = Synth.Buf(0.035f); Synth.Noise(b, 0, 0.035f, 0.6f, 120, 0.9f, 0.5f); return b; }, 0.2f, "sfx"),
        ["catch"] = (() => { var b = Synth.Buf(1.0f); int[] ns = { 72, 76, 79, 84 }; for (int i = 0; i < 4; i++) Synth.Pluck(b, i * 0.08f, M(ns[i]), 0.7f, 0.6f, 5); Synth.Pluck(b, 0.32f, M(88), 0.6f, 0.35f, 6); return b; }, 0.48f, "sfx"),
        ["catch_rare"] = (() =>
        {
            var b = Synth.Buf(1.4f); int[] ns = { 67, 72, 76, 79, 84, 88 };
            for (int i = 0; i < ns.Length; i++) Synth.Pluck(b, i * 0.07f, M(ns[i]), 0.9f, 0.5f, 4);
            for (int i = 0; i < 5; i++) Synth.Pluck(b, 0.5f + i * 0.08f, M(96 + (i % 3) * 3), 0.25f, 0.15f, 12);
            return b;
        }, 0.5f, "sfx"),
        ["catch_legend"] = (() =>
        {
            var b = Synth.Buf(2.4f); int[] ns = { 60, 64, 67, 72, 76, 79, 84 };
            for (int i = 0; i < ns.Length; i++) { Synth.Pluck(b, i * 0.09f, M(ns[i]), 1.4f, 0.45f, 2.6f); Synth.Pulse(b, i * 0.09f, M(ns[i] + 12), 0.08f, 0.05f, 0.25f); }
            foreach (var n in new[] { 72, 76, 79, 84 }) Synth.Pad(b, 0.7f, M(n), 1.0f, 0.15f);
            for (int i = 0; i < 10; i++) Synth.Pluck(b, 0.7f + i * 0.08f, M(96 + (i % 4) * 2), 0.25f, 0.12f, 10);
            return b;
        }, 0.55f, "sfx"),
        ["escape"] = (() => { var b = Synth.Buf(0.7f); int[] ns = { 67, 63, 60 }; for (int i = 0; i < 3; i++) Synth.Pluck(b, i * 0.14f, M(ns[i]), 0.4f, 0.6f, 7); return b; }, 0.42f, "sfx"),
        ["snap"] = (() =>
        {
            var b = Synth.Buf(0.5f); Synth.Noise(b, 0, 0.05f, 1f, 80, 0.95f, 0.5f);
            for (int i = 0; i < (int)(0.4f * Synth.SR); i++) { float t = i / (float)Synth.SR; b[i] += MathF.Sin(TAU * (1400 - 2600 * t) * t) * MathF.Exp(-9 * t) * 0.4f; }
            return b;
        }, 0.48f, "sfx"),
        ["levelup"] = (() =>
        {
            var b = Synth.Buf(1.5f); int[] ns = { 60, 64, 67, 72, 76, 79, 84 };
            for (int i = 0; i < ns.Length; i++) Synth.Pluck(b, i * 0.07f, M(ns[i]), 0.9f, 0.5f, 4);
            for (int i = 0; i < 6; i++) Synth.Pluck(b, 0.5f + i * 0.09f, M(96 + (i % 3) * 3), 0.2f, 0.15f, 12);
            return b;
        }, 0.52f, "sfx"),
        ["quest"] = (() =>
        {
            var b = Synth.Buf(1.3f); int[] ns = { 67, 72, 74, 79 };
            for (int i = 0; i < ns.Length; i++) { Synth.String(b, i * 0.12f, M(ns[i]), 1f, 0.35f, 0.6f, false, i); Synth.Pluck(b, i * 0.12f, M(ns[i] + 12), 0.6f, 0.15f, 5); }
            Synth.Pluck(b, 0.5f, M(91), 0.8f, 0.2f, 4);
            return b;
        }, 0.5f, "sfx"),
        ["quest_new"] = (() => { var b = Synth.Buf(0.6f); Synth.Pluck(b, 0, M(79), 0.3f, 0.5f, 8); Synth.Pluck(b, 0.1f, M(84), 0.5f, 0.5f, 6); return b; }, 0.42f, "sfx"),
        ["meow"] = (() =>
        {
            var b = Synth.Buf(0.45f); float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Synth.SR;
                float f = 520 + 380 * MathF.Sin(MathF.PI * Math.Min(1f, t / 0.4f)) + 12 * MathF.Sin(TAU * 7 * t);
                ph += TAU * f / Synth.SR;
                float env = MathF.Pow(MathF.Sin(MathF.PI * Math.Min(1f, t / 0.45f)), 0.7f);
                b[i] = (MathF.Sin(ph) + 0.4f * MathF.Sin(2 * ph) + 0.2f * MathF.Sin(3 * ph)) * env * 0.5f;
            }
            return b;
        }, 0.36f, "sfx"),
        ["quack"] = (() =>
        {
            var b = Synth.Buf(0.3f); float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Synth.SR; float f = 420 - 200 * t;
                ph += f / Synth.SR; ph -= MathF.Floor(ph);
                b[i] = (ph < 0.3f ? 1 : -1) * MathF.Exp(-6 * t) * Math.Min(1, t * 80) * 0.5f;
            }
            Synth.LowPass(b, 0.3f, false);
            return b;
        }, 0.4f, "sfx"),
        ["chest"] = (() =>
        {
            var b = Synth.Buf(1.2f);
            for (int i = 0; i < (int)(0.3f * Synth.SR); i++) { float t = i / (float)Synth.SR; b[i] += MathF.Sin(TAU * (90 + 60 * MathF.Sin(t * 40)) * t) * 0.3f * MathF.Exp(-4 * t); }
            for (int i = 0; i < 6; i++) Synth.Pluck(b, 0.3f + i * 0.07f, M(84 + new[] { 0, 4, 7, 12, 16, 19 }[i]), 0.6f, 0.35f, 5);
            return b;
        }, 0.5f, "sfx"),
        ["gnome"] = (() => { var b = Synth.Buf(0.6f); for (int i = 0; i < 5; i++) Synth.Pulse(b, i * 0.08f, 900 + (i % 2) * 300 + i * 60, 0.05f, 0.3f, 0.25f, release: 0.02f); return b; }, 0.36f, "sfx"),
        ["board"] = (() => { var b = Synth.Buf(0.5f); Synth.Tom(b, 0, 120, 0.7f); Synth.Noise(b, 0.05f, 0.4f, 0.4f, 9, 0.3f); return b; }, 0.42f, "sfx"),
        ["paddle"] = (() =>
        {
            var b = Synth.Buf(0.35f); var r = new Random(12); float y = 0;
            for (int i = 0; i < b.Length; i++) { float t = i / (float)Synth.SR; y += 0.15f * ((float)(r.NextDouble() * 2 - 1) - y); b[i] = y * MathF.Sin(MathF.PI * t / 0.35f); }
            return b;
        }, 0.22f, "sfx"),
        ["sparkle"] = (() => { var b = Synth.Buf(0.6f); for (int i = 0; i < 5; i++) Synth.Pluck(b, i * 0.06f, M(96 + i * 2), 0.3f, 0.3f, 12, new[] { 1f }); return b; }, 0.3f, "sfx"),
        ["thud"] = (() =>
        {
            var b = Synth.Buf(0.2f);
            for (int i = 0; i < b.Length; i++) { float t = i / (float)Synth.SR; b[i] = MathF.Sin(TAU * (120 - 200 * t) * t) * MathF.Exp(-25 * t); }
            Synth.Noise(b, 0, 0.1f, 0.3f, 40, 0.2f);
            return b;
        }, 0.36f, "sfx"),
        ["drink"] = (() => { var b = Synth.Buf(0.6f); for (int i = 0; i < 4; i++) Synth.Pluck(b, i * 0.12f, 300 + i * 40, 0.12f, 0.5f, 25, new[] { 1f, 0.2f }); return b; }, 0.36f, "sfx"),
        ["charm"] = (() =>
        {
            var b = Synth.Buf(1.2f);
            for (int i = 0; i < 8; i++) Synth.Pluck(b, i * 0.07f, M(72 + i * 3), 0.6f, 0.3f, 5);
            Synth.Noise(b, 0, 1.0f, 0.15f, 3, 0.2f);
            return b;
        }, 0.42f, "sfx"),
        ["bell"] = (() => { var b = Synth.Buf(2.5f); Synth.Pluck(b, 0, M(64), 2.5f, 0.6f, 1.4f, new[] { 1f, 0.6f, 0.4f, 0.25f }, inharm: 1.18f); return b; }, 0.4f, "sfx"),
        ["rest"] = (() => { var b = Synth.Buf(1.6f); int[] ns = { 72, 67, 64, 60 }; for (int i = 0; i < 4; i++) Synth.Pluck(b, i * 0.25f, M(ns[i]), 1f, 0.4f, 3, new[] { 1f, 0, 0.3f }); return b; }, 0.42f, "sfx"),
        ["equip"] = (() => { var b = Synth.Buf(0.2f); Synth.Noise(b, 0, 0.06f, 0.4f, 60, 0.8f, 0.4f); Synth.Pluck(b, 0.02f, 600, 0.15f, 0.4f, 20); return b; }, 0.32f, "sfx"),
        ["hop"] = (() => { var b = Synth.Buf(0.16f); float ph = 0; for (int i = 0; i < b.Length; i++) { float u = i / (float)b.Length; ph += (260 + 420 * u) / Synth.SR; b[i] = MathF.Sin(TAU * ph) * MathF.Sin(MathF.PI * u) * 0.6f; } return b; }, 0.26f, "sfx"),
        ["cave_in"] = (() => { var b = Synth.Buf(1.5f); Synth.Noise(b, 0, 0.5f, 0.35f, 6, 0.12f); foreach (int k in new[] { 0, 1, 2, 3 }) Synth.Tom(b, 0.12f + k * 0.21f, 170 - k * 8, 0.5f / (1 + k)); Synth.Pad(b, 0.1f, M(45), 1.2f, 0.12f); return b; }, 0.4f, "sfx"),
        ["crack"] = (() => { var b = Synth.Buf(0.6f); Synth.Noise(b, 0, 0.06f, 0.8f, 70, 0.95f, 0.5f); Synth.Noise(b, 0.05f, 0.1f, 0.5f, 40, 0.7f); for (int i = 0; i < 4; i++) Synth.Pluck(b, 0.08f + i * 0.05f, M(91 + i * 4), 0.35f, 0.3f, 10, new[] { 1f }); return b; }, 0.42f, "sfx"),
        ["pop"] = (() => { var b = Synth.Buf(0.12f); float ph = 0; for (int i = 0; i < b.Length; i++) { float u = i / (float)b.Length; ph += (420 + 620 * u) / Synth.SR; b[i] = MathF.Sin(TAU * ph) * MathF.Exp(-5 * u) * Math.Min(1, u * 40); } return b; }, 0.28f, "sfx"),
        ["bonk"] = (() => { var b = Synth.Buf(0.3f); Synth.Tom(b, 0, 320, 0.9f); Synth.Pluck(b, 0, 240, 0.2f, 0.5f, 16, new[] { 1f, 0.5f }); Synth.Noise(b, 0, 0.05f, 0.4f, 60, 0.4f); return b; }, 0.5f, "sfx"),
        ["kick"] = (() => { var b = Synth.Buf(0.2f); Synth.Tom(b, 0, 190, 0.8f); Synth.Pluck(b, 0.01f, 520, 0.1f, 0.25f, 30, new[] { 1f }); return b; }, 0.4f, "sfx"),
        ["whistle"] = (() => { var b = Synth.Buf(0.75f); float ph = 0; for (int i = 0; i < b.Length; i++) { float t = i / (float)Synth.SR; bool two = t > 0.3f; float u = two ? (t - 0.3f) / 0.45f : t / 0.26f; ph += (two ? 1500 + 900 * MathF.Min(1, u * 2) - 500 * u : 1700 + 300 * u) / Synth.SR; b[i] = u > 1 ? 0 : MathF.Sin(TAU * ph) * MathF.Sin(MathF.PI * Math.Min(1, u)) * 0.5f; } return b; }, 0.34f, "sfx"),
        ["firework"] = (() => { var b = Synth.Buf(1.1f); Synth.Noise(b, 0, 0.5f, 0.9f, 9, 0.25f); Synth.Tom(b, 0, 90, 0.9f); var r = new Random(5); for (int i = 0; i < 26; i++) Synth.Noise(b, 0.15f + (float)r.NextDouble() * 0.8f, 0.02f, 0.25f, 160, 0.95f, 0.6f, seed: i); return b; }, 0.5f, "sfx"),
        ["launch"] = (() => { var b = Synth.Buf(0.7f); float ph = 0; for (int i = 0; i < b.Length; i++) { float u = i / (float)b.Length; ph += (500 + 1700 * u) / Synth.SR; b[i] = MathF.Sin(TAU * ph + 2 * MathF.Sin(u * 90)) * MathF.Sin(MathF.PI * u) * 0.3f; } Synth.Noise(b, 0, 0.6f, 0.2f, 4, 0.8f, 0.5f); return b; }, 0.28f, "sfx"),
        ["gull"] = (() => { var b = Synth.Buf(0.3f); float ph = 0; for (int i = 0; i < b.Length; i++) { float u = i / (float)b.Length; ph += (1250 + 700 * MathF.Sin(MathF.PI * MathF.Pow(u, 0.6f)) - 350 * u) / Synth.SR; b[i] = (MathF.Sin(TAU * ph) + 0.45f * MathF.Sin(TAU * 2 * ph)) * MathF.Sin(MathF.PI * u) * 0.4f; } return b; }, 0.22f, "sfx"),
        ["cluck"] = (() => { var b = Synth.Buf(0.14f); float ph = 0; for (int i = 0; i < b.Length; i++) { float u = i / (float)b.Length; ph += (760 - 260 * u + 160 * MathF.Sin(u * 20)) / Synth.SR; ph -= MathF.Floor(ph); b[i] = (ph < 0.35f ? 1 : -1) * MathF.Sin(MathF.PI * u) * 0.35f; } Synth.LowPass(b, 0.35f, false); return b; }, 0.24f, "sfx"),
        ["croak"] = (() => { var b = Synth.Buf(0.22f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Synth.SR, u = i / (float)b.Length; b[i] = MathF.Sin(TAU * 210 * (1 + 0.3f * u) * t) * MathF.Abs(MathF.Sin(TAU * 22 * t)) * MathF.Sin(MathF.PI * u) * 0.7f; } return b; }, 0.3f, "sfx"),
        ["surge"] = (() => { var b = Synth.Buf(0.8f); Synth.Noise(b, 0, 0.8f, 0.9f, 4, 0.35f); float ph = 0; for (int i = 0; i < b.Length; i++) { float u = i / (float)b.Length; ph += (120 + 160 * u) / Synth.SR; b[i] = b[i] * MathF.Min(1, u * 8) + MathF.Sin(TAU * ph) * MathF.Sin(MathF.PI * u) * 0.15f; } return b; }, 0.36f, "sfx"),
        ["thunder"] = (() => { var b = Synth.Buf(3.2f); Synth.Noise(b, 0, 0.35f, 0.8f, 9, 0.5f); Synth.Noise(b, 0.12f, 3f, 0.9f, 1.5f, 0.06f); Synth.Noise(b, 0.7f, 2.4f, 0.6f, 1.8f, 0.04f); Synth.Tom(b, 0.05f, 46, 0.8f); return b; }, 0.42f, "sfx"),
        ["bump"] = (() => { var b = Synth.Buf(0.25f); Synth.Tom(b, 0, 110, 0.9f); Synth.Noise(b, 0, 0.15f, 0.35f, 25, 0.3f); return b; }, 0.4f, "sfx"),
        ["tada"] = (() => { var b = Synth.Buf(1.6f); foreach (var (n, t) in new[] { (67, 0f), (72, 0.12f), (76, 0.24f), (79, 0.36f), (84, 0.36f) }) { Synth.Pulse(b, t, M(n), t < 0.3f ? 0.1f : 0.6f, 0.14f, 0.25f, release: 0.2f); Synth.Pluck(b, t, M(n + 12), 0.9f, 0.3f, 4); } return b; }, 0.5f, "sfx"),
        ["countdown"] = (() => { var b = Synth.Buf(0.2f); Synth.Pluck(b, 0, M(76), 0.2f, 0.7f, 14); return b; }, 0.4f, "sfx"),
        ["go"] = (() => { var b = Synth.Buf(0.5f); Synth.Pluck(b, 0, M(88), 0.5f, 0.8f, 6); Synth.Pluck(b, 0, M(76), 0.5f, 0.5f, 6); return b; }, 0.45f, "sfx"),
        ["sizzle"] = (() => { var b = Synth.Buf(1.2f); Synth.Noise(b, 0, 1.2f, 0.6f, 2, 0.95f, 0.6f); var r = new Random(8); for (int i = 0; i < 18; i++) Synth.Noise(b, (float)r.NextDouble() * 1.1f, 0.015f, 0.3f, 200, 0.9f, seed: i); return b; }, 0.22f, "sfx"),
        // a legend is landed: a hit, three stabs climbing, and one long chord held as its name goes up
        ["legend_sting"] = (() =>
        {
            var b = Synth.Buf(4.2f);
            void Stab(float t, int root, float dur, float amp)
            {
                foreach (var n in new[] { root - 12, root, root + 7, root + 12 }) { Synth.Pulse(b, t, M(n), dur, amp, 0.32f, 0.004f, 0.12f, 0, decay: 2.2f); Synth.Pluck(b, t, M(n + 12), dur, amp * 0.6f, 3.5f); }
                Synth.Tom(b, t, 62, 0.9f); Synth.Kick(b, t, 0.7f); Synth.Noise(b, t, 0.5f, 0.35f, 7, 0.75f, 0.3f, seed: root);
            }
            Stab(0, 50, 0.42f, 0.11f);                       // D
            Stab(0.52f, 46, 0.16f, 0.1f);                    // Bb
            Stab(0.70f, 48, 0.16f, 0.1f);                    // C
            for (int i = 0; i < 9; i++) Synth.Tom(b, 0.86f + i * 0.045f, 70 + i * 4, 0.25f + i * 0.05f);   // a drum roll into it
            Synth.Noise(b, 0.7f, 0.5f, 0.25f, 0.5f, 0.85f, 0.5f, seed: 5);                                // the cymbal coming up
            // the big one: D major, held, with the strings sawing away underneath
            Stab(1.28f, 50, 2.6f, 0.12f);
            foreach (var n in new[] { 62, 66, 69, 74, 78 }) Synth.Pad(b, 1.28f, M(n), 2.7f, 0.09f);
            for (int i = 0; i < 40; i++) Synth.String(b, 1.28f + i * 0.06f, M(i % 2 == 0 ? 50 : 57), 0.09f, 0.1f * (1 - i / 48f), 0.7f, seed: i);
            Synth.Noise(b, 1.28f, 2.6f, 0.4f, 1.3f, 0.6f, 0.45f, seed: 9);
            Synth.Reverb(b, 0.3f, 0.82f); Synth.Normalize(b, 0.92f);
            return b;
        }, 0.72f, "sfx"),
        // a legend shows itself for the first time: low hits, a creeping tremolo, a minor chord that doesn't resolve
        ["legend_omen"] = (() =>
        {
            var b = Synth.Buf(3.2f);
            void Hit(float t, int root, float dur, float amp)
            {
                foreach (var n in new[] { root - 12, root, root + 6 }) Synth.Pulse(b, t, M(n), dur, amp, 0.4f, 0.004f, 0.15f, 0, decay: 2.6f);
                Synth.Tom(b, t, 48, 1); Synth.Kick(b, t, 0.8f); Synth.Noise(b, t, 0.4f, 0.3f, 5, 0.8f, 0.3f, seed: root);
            }
            Hit(0, 38, 0.3f, 0.11f);                          // D, low
            Hit(0.36f, 39, 0.3f, 0.11f);                      // and up a half step: Eb
            for (int i = 0; i < 20; i++) Synth.String(b, 0.4f + i * 0.026f, M(i % 2 == 0 ? 62 : 63), 0.05f, 0.05f + i * 0.004f, 0.6f, seed: i);
            Hit(0.92f, 38, 2.1f, 0.12f);                      // the hit, as its eyes open
            foreach (var n in new[] { 50, 53, 56, 62 }) Synth.Pad(b, 0.92f, M(n), 2.2f, 0.09f);   // D diminished: no comfort here
            for (int i = 0; i < 30; i++) Synth.String(b, 0.92f + i * 0.06f, M(i % 2 == 0 ? 38 : 44), 0.09f, 0.09f * (1 - i / 36f), 0.7f, seed: 40 + i);
            Synth.Noise(b, 0.92f, 2.2f, 0.35f, 0.9f, 0.55f, 0.4f, seed: 3);
            Synth.Reverb(b, 0.34f, 0.85f); Synth.Normalize(b, 0.9f);
            return b;
        }, 0.7f, "sfx"),
        // something enormous opens its mouth
        ["roar"] = (() =>
        {
            var b = Synth.Buf(1.9f); var r = new Random(21); float y = 0, ph = 0, ph2 = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Synth.SR, f = 96 - 44 * t + 9 * MathF.Sin(TAU * 5.5f * t), env = Math.Min(1, t * 14) * MathF.Exp(-1.5f * t);
                ph += f / Synth.SR; ph2 += f * 1.51f / Synth.SR; y += 0.22f * ((float)(r.NextDouble() * 2 - 1) - y);
                float growl = 0.6f + 0.4f * MathF.Sin(TAU * 27 * t);
                b[i] = MathF.Tanh((MathF.Sin(TAU * ph) + 0.6f * MathF.Sin(TAU * ph * 2 + MathF.Sin(TAU * ph2)) + 0.35f * MathF.Sin(TAU * ph2 * 2)) * 1.6f + y * 1.4f) * env * growl;
            }
            return b;
        }, 0.6f, "sfx"),
        // the sea holding its breath
        ["swell"] = (() =>
        {
            var b = Synth.Buf(1.5f); var r = new Random(22); float y = 0, ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Synth.SR, k = t / 1.5f, env = k * k * Math.Min(1, (1.5f - t) * 12);
                ph += (34 + 46 * k * k) / Synth.SR; y += (0.02f + 0.12f * k) * ((float)(r.NextDouble() * 2 - 1) - y);
                b[i] = (MathF.Sin(TAU * ph) * 0.8f + MathF.Sin(TAU * ph * 1.5f) * 0.3f + y * 2.2f) * env;
            }
            return b;
        }, 0.55f, "sfx"),
        ["whoosh"] = (() =>
        {
            var b = Synth.Buf(0.5f); var r = new Random(13); float y = 0;
            for (int i = 0; i < b.Length; i++) { float t = i / (float)Synth.SR; y += (0.03f + 0.2f * t) * ((float)(r.NextDouble() * 2 - 1) - y); b[i] = y * MathF.Sin(MathF.PI * t / 0.5f); }
            return b;
        }, 0.3f, "sfx"),
    };
}

/// <summary>Plays sounds and music with per-category volume.</summary>
public static class Snd
{
    const string Version = "audio_v5";
    static readonly Dictionary<string, Sound[]> sounds = new();
    static readonly Dictionary<string, int> next = new();
    static readonly Dictionary<string, Music> streams = new();
    static readonly Dictionary<string, float> streamVol = new();
    static readonly Dictionary<string, float> ambTarget = new();
    static string curTrack, prevTrack;
    static float trackFade = 1f;
    static bool ok;
    public static SettingsData S;

    public static void Init(SettingsData s, Action<string> progress)
    {
        S = s;
        Raylib.InitAudioDevice();
        ok = Raylib.IsAudioDeviceReady();
        string dir = Path.Combine(Paths.Cache, Version);
        Directory.CreateDirectory(dir);
        foreach (var kv in SfxLib.All)
        {
            var bytes = Synth.Wav(kv.Value.build());
            if (!ok) continue;
            var w = Raylib.LoadWaveFromMemory(".wav", bytes);
            var baseSound = Raylib.LoadSoundFromWave(w);
            Raylib.UnloadWave(w);
            var pool = new Sound[kv.Key.StartsWith("step") || kv.Key == "tick" || kv.Key == "hover" || kv.Key == "blip" ? 4 : 3];
            pool[0] = baseSound;
            for (int i = 1; i < pool.Length; i++) pool[i] = Raylib.LoadSoundAlias(baseSound);
            sounds[kv.Key] = pool;
        }
        foreach (var name in Composer.Tracks.Concat(Composer.Ambience))
        {
            string path = Path.Combine(dir, name + ".wav");
            if (!File.Exists(path))
            {
                progress?.Invoke("Composing " + name + "...");
                File.WriteAllBytes(path, Synth.Wav(Composer.Build(name)));
            }
            if (!ok) continue;
            var m = Raylib.LoadMusicStream(path);
            m.Looping = true;
            streams[name] = m;
            streamVol[name] = 0;
        }
    }

    static float Cat(string c) => S.Master * (c == "ui" ? S.UiVol : c == "music" ? S.Music : c == "amb" ? S.Ambience : S.Sfx);

    /// <summary>Told about every sound as it plays (the trailer recorder listens, to put them in the video).</summary>
    public static Action<string, float, float> Heard;

    public static void Play(string name, float pitch = 1f, float vol = 1f)
    {
        Heard?.Invoke(name, pitch, vol);
        if (!ok || !sounds.TryGetValue(name, out var pool)) return;
        var def = SfxLib.All[name];
        float v = def.gain * vol * Cat(def.cat);
        if (v <= 0.001f) return;
        next.TryGetValue(name, out int i);
        var s = pool[i % pool.Length];
        next[name] = i + 1;
        Raylib.SetSoundVolume(s, Math.Clamp(v, 0, 1));
        Raylib.SetSoundPitch(s, pitch);
        Raylib.PlaySound(s);
    }

    public static void PlayVar(string name, float spread = 0.08f, float vol = 1f) =>
        Play(name, 1f + Util.Rand(-spread, spread), vol);

    static float hush, hushK;
    /// <summary>Turns the music down for a while, so a sound of its own can be heard (a legend's sting).</summary>
    public static void Hush(float seconds) => hush = Math.Max(hush, seconds);

    public static void SetTrack(string name)
    {
        if (name == curTrack || !streams.ContainsKey(name)) return;
        prevTrack = curTrack;
        curTrack = name;
        trackFade = 0;
        var m = streams[name];
        Raylib.SeekMusicStream(m, 0);
        Raylib.PlayMusicStream(m);
    }

    public static void Ambient(string name, float vol)
    {
        ambTarget[name] = vol;
    }

    public static void Update(float dt)
    {
        if (!ok) return;
        trackFade = Math.Min(1, trackFade + dt / 2.5f);
        hush = Math.Max(0, hush - dt);
        hushK = Util.Approach(hushK, hush > 0 ? 1 : 0, dt * (hush > 0 ? 4 : 0.7f));
        foreach (var kv in streams)
        {
            string name = kv.Key;
            var m = kv.Value;
            float target;
            bool isTrack = Composer.Tracks.Contains(name);
            if (isTrack)
                target = name == curTrack ? trackFade : name == prevTrack ? 1 - trackFade : 0;
            else
            {
                ambTarget.TryGetValue(name, out target);
                float cur = streamVol[name];
                target = Util.Approach(cur, target, dt * 0.6f);
            }
            streamVol[name] = target;
            float v = target * Cat(isTrack ? "music" : "amb") * (isTrack ? 0.75f * (1 - 0.88f * hushK) : 0.55f);
            bool playing = Raylib.IsMusicStreamPlaying(m);
            if (v > 0.001f)
            {
                if (!playing) Raylib.PlayMusicStream(m);
                Raylib.SetMusicVolume(m, v);
                Raylib.UpdateMusicStream(m);
            }
            else if (playing)
            {
                if (isTrack && name != curTrack) Raylib.StopMusicStream(m);
                else if (!isTrack) Raylib.PauseMusicStream(m);
                else { Raylib.SetMusicVolume(m, 0); Raylib.UpdateMusicStream(m); }
            }
        }
    }
}
