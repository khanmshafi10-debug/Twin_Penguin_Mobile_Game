using System;
namespace TwinPenguin
{
    /// <summary>Fast Fourier transform for sizes made of 2 and 5.</summary>
    [Unity.IL2CPP.CompilerServices.Il2CppSetOption(Unity.IL2CPP.CompilerServices.Option.ArrayBoundsChecks, false)] [Unity.IL2CPP.CompilerServices.Il2CppSetOption(Unity.IL2CPP.CompilerServices.Option.NullChecks, false)]
    public class Fourier
    {
        const float C1 = .309016994f, C2 = -.809016994f, S1 = .951056516f, S2 = .587785252f; readonly int size; readonly float[] cs, sn, tr = new float[5], ti = new float[5]; public Fourier(int n) { size = n; cs = new float[n]; sn = new float[n]; for (int i = 0; i < n; i++) { cs[i] = (float)Math.Cos(-2 * Math.PI * i / n); sn[i] = (float)Math.Sin(-2 * Math.PI * i / n); } }
        public void Run(float[] ir, float[] ii, float[] or, float[] oi) => Go(ir, ii, 0, 1, or, oi, 0, size);
        void Go(float[] ir, float[] ii, int at, int step, float[] or, float[] oi, int to, int n)
        {
            if (n == 5)           // the smallest group, written out
            {
                float r0 = ir[at], i0 = ii[at], r1 = ir[at + step], i1 = ii[at + step], r2 = ir[at + 2 * step], i2 = ii[at + 2 * step], r3 = ir[at + 3 * step], i3 = ii[at + 3 * step], r4 = ir[at + 4 * step], i4 = ii[at + 4 * step];
                float ar = r1 + r4, ai = i1 + i4, br = r2 + r3, bi = i2 + i3, cr = r1 - r4, ci = i1 - i4, dr = r2 - r3, di = i2 - i3, pr = r0 + C1 * ar + C2 * br, pi = i0 + C1 * ai + C2 * bi, qr = r0 + C2 * ar + C1 * br, qi = i0 + C2 * ai + C1 * bi, ur = S1 * ci + S2 * di, ui = S1 * cr + S2 * dr, vr = S2 * ci - S1 * di, vi = S2 * cr - S1 * dr;
                or[to] = r0 + ar + br; oi[to] = i0 + ai + bi; or[to + 1] = pr + ur; oi[to + 1] = pi - ui; or[to + 2] = qr + vr; oi[to + 2] = qi - vi; or[to + 3] = qr - vr; oi[to + 3] = qi + vi; or[to + 4] = pr - ur; oi[to + 4] = pi + ui; return;
            }
            if (n == 1) { or[to] = ir[at]; oi[to] = ii[at]; return; } int p = n % 2 == 0 ? 2 : 5, m = n / p; for (int k = 0; k < p; k++) Go(ir, ii, at + k * step, step * p, or, oi, to + k * m, m); int s = size / n;
            if (p == 2) { for (int k = 0; k < m; k++) { float c = cs[k * s], d = sn[k * s], r = or[to + m + k], i = oi[to + m + k], a = r * c - i * d, b = r * d + i * c; r = or[to + k]; i = oi[to + k]; or[to + k] = r + a; oi[to + k] = i + b; or[to + m + k] = r - a; oi[to + m + k] = i - b; } return; }
            for (int k = 0; k < m; k++) { for (int j = 0; j < 5; j++) { float r = or[to + j * m + k], i = oi[to + j * m + k], c = cs[j * k * s % size], d = sn[j * k * s % size]; tr[j] = r * c - i * d; ti[j] = r * d + i * c; } for (int q = 0; q < 5; q++) { float a = 0, b = 0; for (int j = 0; j < 5; j++) { int x = j * q % 5 * (size / 5); a += tr[j] * cs[x] - ti[j] * sn[x]; b += tr[j] * sn[x] + ti[j] * cs[x]; } or[to + q * m + k] = a; oi[to + q * m + k] = b; } }
        }
    }

    /// <summary>Makes speech small enough for a phone connection: 16 kHz sound goes in, about 3 KB a second come out. Own transform codec; plain C#, so it is the same on every phone and can be tested without Unity.
    /// 20 ms pieces go through an MDCT; the loudness of 27 bands and the rounded values inside them are written with a range coder. Every packet can be decoded alone.</summary>
    public static class VoiceCodec
    {
        public const int Rate = 16000, N = 320, Frames = 2, MaxBytes = 150;
        /// <summary>First bin of every band (25 Hz per bin): narrow where the ear is exact, wide above.</summary>
        public static readonly int[] Edge = { 2, 5, 8, 12, 16, 20, 24, 28, 32, 36, 41, 46, 52, 58, 65, 73, 82, 92, 103, 116, 131, 148, 167, 188, 211, 236, 262, 288 }; public const int Bands = 27;

        // ------------------------------------------------------------ MDCT
        static readonly float[] win = Make(2 * N, i => Math.Sin(Math.PI * (i + .5) / (2 * N))), twR = Make(N / 2, i => Math.Cos(-Math.PI * (4 * i + 1) / (4.0 * N))), twI = Make(N / 2, i => Math.Sin(-Math.PI * (4 * i + 1) / (4.0 * N)));
        static float[] Make(int n, Func<int, double> f) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = (float)f(i); return a; }
        /// <summary>Work space of one speaker, so that several threads can code at the same time.</summary>
        public class Space { public readonly float[] u = new float[N], zr = new float[N / 2], zi = new float[N / 2], yr = new float[N / 2], yi = new float[N / 2]; readonly Fourier f = new Fourier(N / 2); public void Fft() => f.Run(zr, zi, yr, yi); }
        static void Dct4(Space w, float[] x, float scale) { for (int n = 0; n < N / 2; n++) { float a = x[2 * n], b = x[N - 1 - 2 * n]; w.zr[n] = a * twR[n] - b * twI[n]; w.zi[n] = a * twI[n] + b * twR[n]; } w.Fft(); for (int k = 0; k < N / 2; k++) { float a = w.yr[k] * twR[k] - w.yi[k] * twI[k], b = w.yr[k] * twI[k] + w.yi[k] * twR[k]; x[2 * k] = a * scale; x[N - 1 - 2 * k] = -b * scale; } }
        /// <summary>old and now: two pieces of 320 samples that follow each other; X: 320 values from low to high.</summary>
        public static void Forward(Space w, float[] old, float[] now, float[] X)
        {
            float In(int i) => (i < N ? old[i] : now[i - N]) * win[i]; for (int n = 0; n < N / 2; n++) X[n] = -In(3 * N / 2 - 1 - n) - In(3 * N / 2 + n); for (int n = N / 2; n < N; n++) X[n] = In(n - N / 2) - In(3 * N / 2 - 1 - n); Dct4(w, X, (float)Math.Sqrt(2.0 / N));
        }
        /// <summary>X is used up. tail keeps the second half for the next piece.</summary>
        public static void Inverse(Space w, float[] X, float[] tail, float[] pcm)
        {
            Dct4(w, X, (float)Math.Sqrt(2.0 / N)); for (int n = 0; n < N; n++) pcm[n] = tail[n] + win[n] * (n < N / 2 ? X[N / 2 + n] : -X[3 * N / 2 - 1 - n]); for (int n = 0; n < N; n++) tail[n] = win[N + n] * -(n < N / 2 ? X[N / 2 - 1 - n] : X[n - N / 2]);
        }

        // ------------------------------------------------------------ range coder
        class Writer
        {
            byte[] b; int n, start, end, pending; ulong low; uint range; byte cache; bool first; public bool full;
            public void Begin(byte[] to, int at, int limit) { b = to; n = start = at; end = at + limit; low = 0; range = 0xFFFFFFFF; cache = 0; pending = 1; first = true; full = false; }
            void Put(byte x) { if (first) { first = false; return; } /* the first byte is always 0 */ if (n < end) b[n++] = x; else full |= x != 0; }
            void Shift() { if ((uint)low < 0xFF000000 || low >> 32 != 0) { byte carry = (byte)(low >> 32), x = cache; do { Put((byte)(x + carry)); x = 0xFF; } while (--pending != 0); cache = (byte)(low >> 24); } pending++; low = (uint)low << 8; }
            public void Code(uint from, uint size, int bits) { uint r = range >> bits; low += (ulong)r * from; range = r * size; while (range < 1u << 24) { range <<= 8; Shift(); } }
            public int End() { for (int i = 0; i < 5; i++) Shift(); while (n > start && b[n - 1] == 0) n--; return n - start; }
        }
        class Reader
        {
            byte[] b; int n, end; uint range, code; byte Get() => n < end ? b[n++] : (byte)0; public void Begin(byte[] from, int at, int len) { b = from; n = at; end = at + len; range = 0xFFFFFFFF; code = 0; for (int i = 0; i < 4; i++) code = code << 8 | Get(); } uint r;
            public uint Peek(int bits) { r = range >> bits; uint v = code / r; uint top = (1u << bits) - 1; return v > top ? top : v; } public void Take(uint from, uint size) { code -= r * from; range = r * size; while (range < 1u << 24) { range <<= 8; code = code << 8 | Get(); } }
        }

        // ------------------------------------------------------------ how likely is each value: whole numbers only, so that every phone gets the same table
        const int Tops = 16, Levels = 20, Near = 3; static readonly ushort[,,] cum = Tables(); static readonly ushort[] dCum = Deltas(12, 20000), eCum = Deltas(12, 25500);
        /// <summary>Values fall off like a Laplace curve. level: loudness of the band against the rounding step (half steps of 3 dB); near: what the neighbours were like.</summary>
        static ushort[,,] Tables()
        {
            // chance of zero and of going one higher, of 32768, for scale = 2^(level/4 - 2) steps
            int[] zero = { 32300, 31700, 30800, 29600, 28000, 26100, 23900, 21500, 19100, 16700, 14500, 12500, 10700, 9100, 7750, 6550, 5550, 4680, 3950, 3330, 2810, 2370, 2000, 1690, 1420, 1200, 1010, 860 }, more = { 2000, 2600, 3500, 4700, 6200, 8000, 10100, 12300, 14600, 16800, 19000, 21000, 22700, 24200, 25500, 26600, 27500, 28300, 29000, 29550, 30050, 30450, 30800, 31100, 31350, 31550, 31720, 31860 };
            var t = new ushort[Levels, Near, Tops + 1]; for (int l = 0; l < Levels; l++) for (int c = 0; c < Near; c++) { int k = Math.Max(0, Math.Min(27, l + (c == 0 ? -1 : c == 1 ? 1 : 4))); var p = new int[Tops]; int left = 32768 - zero[k]; p[0] = zero[k]; for (int i = 1; i < Tops - 1; i++) { int stay = (int)((long)left * (32768 - more[k]) >> 15); p[i] = stay; left -= stay; } p[Tops - 1] = left; Fill(p, out var q); for (int i = 0; i <= Tops; i++) t[l, c, i] = q[i]; } return t;
        }
        /// <summary>Every value gets at least 4 of 32768, the sum is exact.</summary>
        static void Fill(int[] p, out ushort[] q) { int n = p.Length, sum = 0, big = 0; for (int i = 0; i < n; i++) { p[i] = Math.Max(4, p[i]); sum += p[i]; if (p[i] > p[big]) big = i; } p[big] += 32768 - sum; if (p[big] < 4) throw new Exception("voice table"); q = new ushort[n + 1]; int a = 0; for (int i = 0; i < n; i++) { q[i] = (ushort)a; a += p[i]; } q[n] = 32768; }
        static ushort[] Deltas(int span, int keep) { var p = new int[2 * span + 1]; int w = (int)((long)(32768 - keep) * 32768 / (32768 + keep)); p[span] = w; for (int i = 1; i <= span; i++) { w = w * keep >> 15; p[span + i] = p[span - i] = w; } Fill(p, out var q); return q; }

        // ------------------------------------------------------------ both sides work these out alike
        /// <summary>The rounding step follows the loudness, but less than fully: loud bands hide more noise.</summary>
        static void Steps(int[] L, int gain, int[] S) { for (int b = 0; b < Bands; b++) { int m = L[b]; if (b > 0) m = Math.Max(m, L[b - 1] - 5); if (b < Bands - 1) m = Math.Max(m, L[b + 1] - 8); S[b] = gain + (m * 9 >> 4); } }
        static float Pow(int half) => (float)Math.Pow(2, half * .5); const int Quiet = -3;

        /// <summary>From clean sound to a packet. One for the own microphone.</summary>
        public class Encoder
        {
            readonly Space w = new Space(); readonly Writer rc = new Writer(); readonly int[][] L = { new int[Bands], new int[Bands] }, q = { new int[N], new int[N] }; readonly int[] S = new int[Bands]; public int gain;
            /// <summary>Two pieces of MDCT values (full scale 1). Returns how many bytes were written.</summary>
            public int Write(float[][] X, byte[] to, int at)
            {
                for (int f = 0; f < Frames; f++) for (int b = 0; b < Bands; b++) { double e = 0; for (int i = Edge[b]; i < Edge[b + 1]; i++) e += X[f][i] * X[f][i]; L[f][b] = Math.Max(0, Math.Min(34, (int)Math.Round(Math.Log(Math.Sqrt(e / (Edge[b + 1] - Edge[b])) * 32768 + 1e-9, 2) * 2))); }
                int lo = Best, hi = 30, len = 0; if ((len = Try(X, lo, to, at)) > 0) { gain = lo; return len; } while (hi - lo > 1) { int mid = (lo + hi) / 2; if (Try(X, mid, to, at) > 0) hi = mid; else lo = mid; } gain = hi; return Try(X, hi, to, at);
            }
            public int Best = -1, Limit = 128;
            int Try(float[][] X, int g, byte[] to, int at)
            {
                rc.Begin(to, at, Limit); rc.Code((uint)(g + 8), 1, 6); for (int f = 0; f < Frames; f++)
                {
                    int prev = 0; for (int b = 0; b < Bands; b++) { if (f == 0 && b == 0) { LL[0][0] = prev = L[0][0]; rc.Code((uint)prev, 1, 6); continue; } int guess = f == 0 ? prev : LL[0][b]; var t = f == 0 ? dCum : eCum; int d = Math.Max(-12, Math.Min(12, L[f][b] - guess)); rc.Code(t[d + 12], (uint)(t[d + 13] - t[d + 12]), 15); LL[f][b] = Math.Max(0, Math.Min(34, guess + d)); prev = LL[f][b]; } Steps(LL[f], g, S); int a1 = 0, a2 = 0;
                    for (int b = 0; b < Bands; b++)
                    {
                        int r = LL[f][b] - S[b]; if (r <= Quiet) { for (int i = Edge[b]; i < Edge[b + 1]; i++) q[f][i] = 0; a1 = a2 = 0; continue; } int lev = Level(r); float inv = 32768 / Pow(S[b]); for (int i = Edge[b]; i < Edge[b + 1]; i++)
                        {
                            float x = X[f][i] * inv; int m = (int)(Math.Abs(x) + .36f), c = Ctx(f, i, a1, a2); int s = Math.Min(m, Tops - 1); rc.Code(cum[lev, c, s], (uint)(cum[lev, c, s + 1] - cum[lev, c, s]), 15); if (s == Tops - 1) { int rest = Math.Min(m - s, 255); m = s + rest; rc.Code((uint)rest, 1, 8); } if (m > 0) rc.Code(x < 0 ? 1u : 0u, 1, 1); q[f][i] = m; a2 = a1; a1 = m;
                        }
                    }
                }
                int n = rc.End(); return rc.full ? 0 : n;
            }
            readonly int[][] LL = { new int[Bands], new int[Bands] }; int Ctx(int f, int i, int a1, int a2) => Context(f, a1, a2, f > 0 ? q[0] : null, i);
        }
        static int Level(int r) => Math.Max(0, Math.Min(Levels - 1, (r - Quiet) * 2)); static int Context(int f, int a1, int a2, int[] before, int i) { int s = 2 * a1 + a2; if (before != null) s = (s + 2 * before[i] + (i > 0 ? before[i - 1] : 0) + (i < N - 1 ? before[i + 1] : 0) + 1) / 2; return s == 0 ? 0 : s < 3 ? 1 : 2; }

        /// <summary>From packets back to sound. One for every friend.</summary>
        public class Decoder
        {
            readonly Space w = new Space(); readonly Reader rc = new Reader(); readonly int[][] L = { new int[Bands], new int[Bands] }, q = { new int[N], new int[N] }; readonly int[] S = new int[Bands]; readonly float[] X = new float[N], tail = new float[N]; uint seed = 12345; float Rnd() { seed = seed * 1664525 + 1013904223; return (int)seed / 2147483648f; }
            /// <summary>Writes 640 samples (full scale 1) to pcm from at on.</summary>
            public void Read(byte[] from, int at, int len, float[] pcm, int to, float[] piece)
            {
                rc.Begin(from, at, len); int g = (int)rc.Peek(6); rc.Take((uint)g, 1); g -= 8; for (int f = 0; f < Frames; f++)
                {
                    int prev = 0; for (int b = 0; b < Bands; b++) { if (f == 0 && b == 0) { prev = (int)rc.Peek(6); rc.Take((uint)prev, 1); L[0][0] = prev = Math.Min(34, prev); continue; } var t = f == 0 ? dCum : eCum; uint v = rc.Peek(15); int d = 0; while (d < 24 && t[d + 1] <= v) d++; rc.Take(t[d], (uint)(t[d + 1] - t[d])); L[f][b] = Math.Max(0, Math.Min(34, (f == 0 ? prev : L[0][b]) + d - 12)); prev = L[f][b]; } Steps(L[f], g, S); int a1 = 0, a2 = 0; Array.Clear(X, 0, N);
                    for (int b = 0; b < Bands; b++)
                    {
                        int r = L[f][b] - S[b]; float st = Pow(S[b]) / 32768, all = Pow(L[f][b]) / 32768; if (r <= Quiet) { for (int i = Edge[b]; i < Edge[b + 1]; i++) { q[f][i] = 0; X[i] = L[f][b] <= 1 ? 0 : Rnd() * all * 1.35f; } a1 = a2 = 0; continue; } int lev = Level(r), zeros = 0; double have = 0; for (int i = Edge[b]; i < Edge[b + 1]; i++)
                        {
                            int c = Context(f, a1, a2, f > 0 ? q[0] : null, i); uint v = rc.Peek(15); int s = 0; while (s < Tops - 1 && cum[lev, c, s + 1] <= v) s++; rc.Take(cum[lev, c, s], (uint)(cum[lev, c, s + 1] - cum[lev, c, s])); int m = s; if (s == Tops - 1) { uint e = rc.Peek(8); rc.Take(e, 1); m += (int)e; } float x = 0; if (m > 0) { uint n = rc.Peek(1); rc.Take(n, 1); x = (m + .04f) * st; if (n == 1) x = -x; have += x * x; } else zeros++; X[i] = x; q[f][i] = m; a2 = a1; a1 = m;
                        }
                        if (zeros > 0 && L[f][b] > 1) { double miss = Math.Max(0, (double)all * all * (Edge[b + 1] - Edge[b]) - have) / zeros; float am = Math.Min(st * .42f, (float)Math.Sqrt(miss * 3) * .8f); for (int i = Edge[b]; i < Edge[b + 1]; i++) if (X[i] == 0) X[i] = Rnd() * am; }
                    }
                    Inverse(w, X, tail, piece); Array.Copy(piece, 0, pcm, to + f * N, N);
                }
            }
            /// <summary>The friend stopped talking: the sound fades out instead of ending with a click.</summary>
            public void Finish(float[] pcm, int to) { Array.Copy(tail, 0, pcm, to, N); Array.Clear(tail, 0, N); }
        }
    }
}
