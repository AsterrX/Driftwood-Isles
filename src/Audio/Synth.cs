namespace Driftwood;

/// <summary>Tiny offline synthesizer used to compose all music and sound effects.</summary>
public static class Synth
{
    public const int SR = 32000;
    const float TAU = MathF.PI * 2;

    public static float[] Buf(float sec) => new float[(int)(sec * SR)];
    public static float Midi(float n) => 440f * MathF.Pow(2, (n - 69) / 12f);

    static void Add(float[] b, int i, float v, bool wrap)
    {
        if (wrap) b[((i % b.Length) + b.Length) % b.Length] += v;
        else if (i >= 0 && i < b.Length) b[i] += v;
    }

    /// <summary>Additive pluck (electric piano / kalimba / bell depending on harmonics).</summary>
    public static void Pluck(float[] b, float start, float freq, float dur, float amp, float decay = 4f,
        float[] harm = null, float attack = 0.004f, bool wrap = false, float inharm = 1f)
    {
        harm ??= new[] { 1f, 0.35f, 0.12f };
        int n0 = (int)(start * SR), n = (int)(dur * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Math.Min(1f, t / attack) * MathF.Exp(-decay * t);
            if (env < 0.0004f && t > attack) break;
            float v = 0;
            for (int k = 0; k < harm.Length; k++)
            {
                float mult = (k + 1) * (k == 0 ? 1 : inharm);
                v += harm[k] * MathF.Sin(TAU * freq * mult * t) * (k == 0 ? 1 : MathF.Exp(-decay * k * 0.5f * t));
            }
            Add(b, n0 + i, v * env * amp, wrap);
        }
    }

    /// <summary>Karplus-Strong plucked string: soft acoustic guitar / ukulele / harp.</summary>
    public static void String(float[] b, float start, float freq, float dur, float amp, float bright = 0.5f,
        bool wrap = false, int seed = 0, float damp = 0.996f)
    {
        int period = Math.Max(2, (int)(SR / freq));
        var line = new float[period];
        var r = new Random(seed + (int)(freq * 10));
        float lp = 0;
        for (int i = 0; i < period; i++)
        {
            float x = (float)(r.NextDouble() * 2 - 1);
            lp += (0.25f + bright * 0.7f) * (x - lp);
            line[i] = lp;
        }
        int n0 = (int)(start * SR), n = (int)(dur * SR);
        int idx = 0;
        float prev = 0;
        for (int i = 0; i < n; i++)
        {
            float cur = line[idx];
            float nv = damp * 0.5f * (cur + prev);
            prev = cur;
            line[idx] = nv;
            idx = (idx + 1) % period;
            float fade = i > n - 400 ? (n - i) / 400f : 1f;
            Add(b, n0 + i, cur * amp * fade, wrap);
        }
    }

    /// <summary>Chiptune pulse wave with soft envelope and vibrato.</summary>
    public static void Pulse(float[] b, float start, float freq, float dur, float amp, float duty = 0.5f,
        float attack = 0.01f, float release = 0.08f, float vib = 0.004f, bool wrap = false, float decay = 0f)
    {
        int n0 = (int)(start * SR), n = (int)((dur + release) * SR);
        float ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Math.Min(1f, t / attack);
            if (t > dur) env *= Math.Max(0, 1 - (t - dur) / release);
            if (decay > 0) env *= MathF.Exp(-decay * t);
            float f = freq * (1 + vib * MathF.Sin(TAU * 5.5f * t) * Math.Min(1, t * 4));
            ph += f / SR;
            ph -= MathF.Floor(ph);
            float v = ph < duty ? 1f : -1f;
            Add(b, n0 + i, v * env * amp, wrap);
        }
    }

    public static void Tri(float[] b, float start, float freq, float dur, float amp, float release = 0.05f, bool wrap = false, float decay = 0)
    {
        int n0 = (int)(start * SR), n = (int)((dur + release) * SR);
        float ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Math.Min(1f, t / 0.005f);
            if (t > dur) env *= Math.Max(0, 1 - (t - dur) / release);
            if (decay > 0) env *= MathF.Exp(-decay * t);
            ph += freq / SR; ph -= MathF.Floor(ph);
            float v = 4 * MathF.Abs(ph - 0.5f) - 1;
            Add(b, n0 + i, v * env * amp, wrap);
        }
    }

    /// <summary>Soft detuned pad with slow attack.</summary>
    public static void Pad(float[] b, float start, float freq, float dur, float amp, bool wrap = false)
    {
        int n0 = (int)(start * SR), n = (int)((dur + 0.8f) * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float env = Math.Min(1f, t / 0.6f);
            if (t > dur) env *= Math.Max(0, 1 - (t - dur) / 0.8f);
            float v = MathF.Sin(TAU * freq * t) + 0.5f * MathF.Sin(TAU * freq * 1.003f * t + 1) + 0.3f * MathF.Sin(TAU * freq * 2.002f * t);
            Add(b, n0 + i, v * env * amp * 0.5f, wrap);
        }
    }

    public static void Noise(float[] b, float start, float dur, float amp, float decay = 20, float lp = 0.5f,
        float hp = 0f, bool wrap = false, int seed = 1)
    {
        var r = new Random(seed);
        int n0 = (int)(start * SR), n = (int)(dur * SR);
        float y = 0, yh = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float x = (float)(r.NextDouble() * 2 - 1);
            y += lp * (x - y);
            float o = y;
            if (hp > 0) { yh += hp * (y - yh); o = y - yh; }
            Add(b, n0 + i, o * amp * MathF.Exp(-decay * t) * Math.Min(1, t / 0.002f), wrap);
        }
    }

    public static void Kick(float[] b, float start, float amp, bool wrap = false)
    {
        int n0 = (int)(start * SR), n = (int)(0.25f * SR);
        float ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = 50 + 90 * MathF.Exp(-30 * t);
            ph += f / SR;
            Add(b, n0 + i, MathF.Sin(TAU * ph) * MathF.Exp(-12 * t) * amp, wrap);
        }
    }

    public static void Tom(float[] b, float start, float freq, float amp, bool wrap = false)
    {
        int n0 = (int)(start * SR), n = (int)(0.35f * SR);
        float ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            ph += freq * (1 + 0.5f * MathF.Exp(-20 * t)) / SR;
            Add(b, n0 + i, MathF.Sin(TAU * ph) * MathF.Exp(-9 * t) * amp, wrap);
        }
    }

    public static void Shaker(float[] b, float start, float amp, bool wrap = false, int seed = 3) =>
        Noise(b, start, 0.06f, amp, 55, 0.9f, 0.5f, wrap, seed);

    /// <summary>Circular Schroeder reverb so loops stay seamless.</summary>
    public static void Reverb(float[] b, float mix = 0.22f, float room = 0.78f)
    {
        int L = b.Length;
        int[] combs = { 1116, 1188, 1277, 1356 };
        int[] alls = { 556, 441 };
        var wet = new float[L];
        foreach (int cl0 in combs)
        {
            int cl = cl0 * SR / 44100;
            var d = new float[cl];
            int p = 0;
            float store = 0;
            // run twice over the loop so the tail wraps around
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < L; i++)
                {
                    float o = d[p];
                    store = o * 0.7f + store * 0.3f;
                    d[p] = b[i] + store * room;
                    p = (p + 1) % cl;
                    if (pass == 1) wet[i] += o * 0.25f;
                }
        }
        foreach (int al0 in alls)
        {
            int al = al0 * SR / 44100;
            var d = new float[al];
            int p = 0;
            var o2 = new float[L];
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < L; i++)
                {
                    float bo = d[p];
                    float o = -wet[i] + bo;
                    d[p] = wet[i] + bo * 0.5f;
                    p = (p + 1) % al;
                    if (pass == 1) o2[i] = o;
                }
            wet = o2;
        }
        for (int i = 0; i < L; i++) b[i] = b[i] * (1 - mix * 0.5f) + wet[i] * mix;
    }

    public static void LowPass(float[] b, float k, bool circular = true)
    {
        float y = circular ? b[^1] : 0;
        for (int pass = 0; pass < (circular ? 2 : 1); pass++)
            for (int i = 0; i < b.Length; i++) { y += k * (b[i] - y); if (pass == (circular ? 1 : 0)) b[i] = y; }
    }

    public static void Normalize(float[] b, float peak)
    {
        float m = 1e-6f;
        foreach (var v in b) m = Math.Max(m, MathF.Abs(v));
        float g = peak / m;
        for (int i = 0; i < b.Length; i++) b[i] = MathF.Tanh(b[i] * g * 1.1f) / MathF.Tanh(1.1f);
    }

    public static byte[] Wav(float[] samples)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        int dataLen = samples.Length * 2;
        w.Write("RIFF"u8.ToArray()); w.Write(36 + dataLen); w.Write("WAVE"u8.ToArray());
        w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(SR); w.Write(SR * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(dataLen);
        foreach (var s in samples) w.Write((short)(Math.Clamp(s, -1f, 1f) * 32767));
        return ms.ToArray();
    }
}
