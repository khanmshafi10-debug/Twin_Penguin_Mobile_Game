using System; using System.Threading;
namespace TwinPenguin
{
    /// <summary>A queue of sound between two threads: one writes, one reads, nobody waits.</summary>
    public class SoundPipe
    {
        readonly float[] b; readonly int mask; int w, r; public SoundPipe(int bits) { b = new float[1 << bits]; mask = b.Length - 1; } public int Count => Volatile.Read(ref w) - Volatile.Read(ref r); public int Room => b.Length - Count;
        public void Put(float x) { if (Room <= 0) return; b[w & mask] = x; Volatile.Write(ref w, w + 1); } public void Put(float[] x, int at, int n) { n = Math.Min(n, Room); for (int i = 0; i < n; i++) b[w + i & mask] = x[at + i]; Volatile.Write(ref w, w + n); }
        public float Look(int i) => b[r + i & mask]; public void Drop(int n) => Volatile.Write(ref r, r + Math.Min(n, Count)); public int Take(float[] x, int n) { n = Math.Min(n, Count); for (int i = 0; i < n; i++) x[i] = b[r + i & mask]; Drop(n); return n; }
    }

    /// <summary>Learns how the phone's own speaker sounds in its microphone (up to 0.32 s late) and takes that away, so friends don't hear themselves. A Kalman filter in the frequency domain: it learns fast and holds still while the player talks.</summary>
    [Unity.IL2CPP.CompilerServices.Il2CppSetOption(Unity.IL2CPP.CompilerServices.Option.ArrayBoundsChecks, false)] [Unity.IL2CPP.CompilerServices.Il2CppSetOption(Unity.IL2CPP.CompilerServices.Option.NullChecks, false)]
    public class EchoCanceller
    {
        const int N = 320, M = 2 * N, F = N + 1, K = 16; const float A = .9995f; readonly Fourier fft = new Fourier(M); readonly float[] a = new float[M], b = new float[M], c = new float[M], d = new float[M], old = new float[N], Er = new float[F], Ei = new float[F], S = new float[F], near = new float[F]; readonly float[][] Xr = J(), Xi = J(), Wr = J(), Wi = J(), P = J(); int turn; static float[][] J() { var x = new float[K][]; for (int i = 0; i < K; i++) x[i] = new float[F]; return x; }
        /// <summary>What was found to be echo in the last piece.</summary>
        public readonly float[] echo = new float[N]; public EchoCanceller() { Reset(); } public void Reset() { for (int p = 0; p < K; p++) for (int f = 0; f < F; f++) { P[p][f] = 1; Wr[p][f] = Wi[p][f] = Xr[p][f] = Xi[p][f] = 0; } }
        public void Run(float[] mic, float[] played)
        {
            var tr = Xr[K - 1]; var ti = Xi[K - 1]; for (int p = K - 1; p > 0; p--) { Xr[p] = Xr[p - 1]; Xi[p] = Xi[p - 1]; } Xr[0] = tr; Xi[0] = ti; for (int i = 0; i < N; i++) { a[i] = old[i]; a[N + i] = old[i] = played[i]; } Array.Clear(b, 0, M); fft.Run(a, b, c, d); Array.Copy(c, tr, F); Array.Copy(d, ti, F);
            Array.Clear(a, 0, M); Array.Clear(b, 0, M); for (int p = 0; p < K; p++) { var xr = Xr[p]; var xi = Xi[p]; var wr = Wr[p]; var wi = Wi[p]; for (int f = 0; f < F; f++) { a[f] += xr[f] * wr[f] - xi[f] * wi[f]; b[f] += xr[f] * wi[f] + xi[f] * wr[f]; } } Back(); for (int i = 0; i < N; i++) { float y = echo[i] = c[N + i]; mic[i] -= y; }
            Array.Clear(a, 0, N); Array.Copy(mic, 0, a, N, N); Array.Clear(b, 0, M); fft.Run(a, b, c, d); Array.Copy(c, Er, F); Array.Copy(d, Ei, F); for (int f = 0; f < F; f++) { near[f] = .7f * near[f] + .3f * (Er[f] * Er[f] + Ei[f] * Ei[f]); S[f] = 2 * near[f] + 1e-3f; } for (int p = 0; p < K; p++) { var xr = Xr[p]; var xi = Xi[p]; var q = P[p]; for (int f = 0; f < F; f++) S[f] += (xr[f] * xr[f] + xi[f] * xi[f]) * q[f]; }
            for (int p = 0; p < K; p++) { var xr = Xr[p]; var xi = Xi[p]; var wr = Wr[p]; var wi = Wi[p]; var q = P[p]; for (int f = 0; f < F; f++) { float g = q[f] / S[f]; wr[f] = A * (wr[f] + g * (xr[f] * Er[f] + xi[f] * Ei[f])); wi[f] = A * (wi[f] + g * (xr[f] * Ei[f] - xi[f] * Er[f])); q[f] = A * A * (1 - .5f * g * (xr[f] * xr[f] + xi[f] * xi[f])) * q[f] + (1 - A * A) * (wr[f] * wr[f] + wi[f] * wi[f]) + 1e-9f; } }
            for (int k = 0; k < 2; k++) { turn = (turn + 1) % K; int two = turn; turn = (turn + 1) % K; Trim(Wr[two], Wi[two], Wr[turn], Wi[turn]); }   // the answer of the room has a beginning and an end
        }
        /// <summary>Keeps only the first half of two answers in time. Both go through one transform: the first as the real part, the second as the imaginary part.</summary>
        void Trim(float[] ur, float[] ui, float[] vr, float[] vi)
        {
            a[0] = ur[0]; b[0] = -vr[0]; a[N] = ur[N]; b[N] = -vr[N]; for (int f = 1; f < N; f++) { a[f] = ur[f] - vi[f]; b[f] = -(ui[f] + vr[f]); a[M - f] = ur[f] + vi[f]; b[M - f] = ui[f] - vr[f]; }
            fft.Run(a, b, c, d); for (int i = 0; i < N; i++) { a[i] = c[i] / M; b[i] = -d[i] / M; a[N + i] = b[N + i] = 0; } fft.Run(a, b, c, d); ur[0] = c[0]; vr[0] = d[0]; ur[N] = c[N]; vr[N] = d[N]; ui[0] = vi[0] = ui[N] = vi[N] = 0;
            for (int f = 1; f < N; f++) { float pr = c[f], pi = d[f], qr = c[M - f], qi = d[M - f]; ur[f] = (pr + qr) * .5f; ui[f] = (pi - qi) * .5f; vr[f] = (pi + qi) * .5f; vi[f] = (qr - pr) * .5f; }
        }
        /// <summary>From half a spectrum in a, b to real sound in c.</summary>
        void Back() { b[0] = b[N] = 0; for (int f = 1; f < N; f++) { a[M - f] = a[f]; b[M - f] = -b[f]; } for (int i = 0; i < M; i++) b[i] = -b[i]; fft.Run(a, b, c, d); for (int i = 0; i < M; i++) c[i] /= M; }
    }

    /// <summary>Makes the microphone sound clean before it is sent: takes away rumble, steady noise and what comes out of the phone's own speaker, brings the voice to a good loudness and finds out when somebody talks. Works on 20 ms pieces.</summary>
    public class VoiceCleaner
    {
        public readonly EchoCanceller cancel = new EchoCanceller();
        const int B = VoiceCodec.Bands, N = VoiceCodec.N, H = 28, Part = 25; static readonly int[] Edge = VoiceCodec.Edge; readonly VoiceCodec.Space w = new VoiceCodec.Space(); float[] old = new float[N], now = new float[N], oldR = new float[N], nowR = new float[N]; readonly float[] XR = new float[N];
        readonly float[] P = new float[B], prev = new float[B], G = new float[B], D = new float[B], floor = new float[B], C = new float[B], tail = new float[B], smooth = new float[B]; readonly float[,] low = new float[B, 6], hist = new float[H, B]; readonly float[] env = new float[H], mr = new float[H], vr = new float[H], cv = new float[H]; float mm, vm, hx, hy, hz, lev = .03f; int part, slot, h, n, hang;
        /// <summary>How sure it is that the speaker can be heard in the microphone (0 to 1), and after how many pieces.</summary>
        public float echo; public int delay; public float score, gain = 1; public bool talking;
        public VoiceCleaner() { for (int b = 0; b < B; b++) { floor[b] = 1e-7f; C[b] = .02f; G[b] = 1; for (int i = 0; i < 6; i++) low[b, i] = 1; } }
        static void Energy(float[] X, float[] e) { for (int b = 0; b < B; b++) { float s = 0; for (int i = Edge[b]; i < Edge[b + 1]; i++) s += X[i] * X[i]; e[b] = s / (Edge[b + 1] - Edge[b]) + 1e-12f; } } readonly float[] e1 = new float[B];
        /// <summary>mic: 320 new samples. played: what the phone played in that time. X gets the clean sound as MDCT values. True while somebody talks.</summary>
        public bool Frame(float[] mic, float[] played, float[] X)
        {
            var t = old; old = now; now = t; t = oldR; oldR = nowR; nowR = t; if (played != null) cancel.Run(mic, played); for (int i = 0; i < N; i++) { float x = mic[i]; hy = .966f * (hy + x - hx); hx = x; now[i] = hy; nowR[i] = played != null ? played[i] : 0; } VoiceCodec.Forward(w, old, now, X); VoiceCodec.Forward(w, oldR, nowR, XR);
            Energy(X, e1); float me = 0; for (int b = 0; b < B; b++) { P[b] = .55f * e1[b] + .45f * prev[b]; prev[b] = e1[b]; if (b > 3 && b < 22) me += (float)Math.Log10(e1[b]); } me /= 18;
            Energy(XR, e1); h = (h + 1) % H; float re = 0; for (int b = 0; b < B; b++) { hist[h, b] = e1[b]; if (b > 3 && b < 22) re += (float)Math.Log10(e1[b] + 1e-10f); } env[h] = re / 18; n++;
            // which delay fits best: compare the ups and downs of both sounds
            float a = Math.Max(1f / 140, 1f / n); mm += (me - mm) * a; vm += ((me - mm) * (me - mm) - vm) * a; int best = 0; float top = -1; for (int d = 0; d < H; d++) { float x = env[(h - d + H) % H]; mr[d] += (x - mr[d]) * a; vr[d] += ((x - mr[d]) * (x - mr[d]) - vr[d]) * a; cv[d] += ((x - mr[d]) * (me - mm) - cv[d]) * a; float q = cv[d] / (float)Math.Sqrt(vr[d] * vm + 1e-4f); if (q > top) { top = q; best = d; } } delay = best; float sure = n < 25 ? 0 : Math.Max(0, Math.Min(1, (top - .28f) / .25f)); echo += (sure - echo) * (sure > echo ? .2f : .02f);
            // steady noise: the quietest moments of the last seconds
            if (++part >= Part) { part = 0; slot = (slot + 1) % 6; for (int b = 0; b < B; b++) low[b, slot] = 1; } score = 0; float all = 0; for (int b = 0; b < B; b++)
            {
                smooth[b] = n < 3 ? P[b] : smooth[b] + (P[b] - smooth[b]) * .3f; low[b, slot] = Math.Min(low[b, slot], smooth[b]); float m = 1; for (int i = 0; i < 6; i++) m = Math.Min(m, low[b, i]); floor[b] += (Math.Max(m * 1.7f, 2e-9f) - floor[b]) * (n < 25 ? 1 : .1f);
                float R = 0; for (int d = Math.Max(0, best - 1); d <= Math.Min(H - 1, best + 2); d++) R = Math.Max(R, hist[(h - d + H) % H, b]); tail[b] = Math.Max(R, tail[b] * .62f); if (R > 1e-7f) { float q = P[b] / tail[b]; if (q < C[b]) C[b] *= .93f; else if (echo > .6f && n > 50) C[b] *= 1.045f; C[b] = Math.Max(1e-5f, Math.Min(8, C[b])); }
                float E = tail[b] * C[b] * (echo > .15f ? 5.5f : 2); D[b] = floor[b] + E; float g = P[b] / D[b]; if (b > 1 && b < 23) { score += Math.Min(18, Math.Max(0, 10 * (float)Math.Log10(g) - 2.5f)); }
                float xi = .82f * G[b] * G[b] * g + .18f * Math.Max(0, g - 1); G[b] = Math.Max(.09f, xi / (1 + xi)); all += P[b] * G[b] * G[b] * (Edge[b + 1] - Edge[b]);
            }
            score /= 21; float heard = Math.Max(0, Math.Min(1.5f, (env[(h - best + H) % H] + 7) * .8f)); /* while a friend is loud in this phone, talking has to be clearer */ float rms = (float)Math.Sqrt(all / N); bool loud = n > 12 && score > (talking ? 1.7f : 2.7f) + echo * heard * .5f && rms > .0009f; if (loud) hang = 15; else hang--; talking = hang > 0;
            if (loud && score > (heard > .2f ? 6 : 3)) { lev += (rms - lev) * (rms > lev ? .08f : .012f); float want = Math.Max(.5f, Math.Min(12, .11f / Math.Max(lev, .001f))); gain += (want - gain) * (want < gain ? .1f : .03f); }
            for (int b = 0; b < B; b++) { float g0 = b > 0 ? G[b - 1] : G[b], g1 = b < B - 1 ? G[b + 1] : G[b]; int from = Edge[b], len = Edge[b + 1] - from; for (int i = 0; i < len; i++) { float k = (i + .5f) / len - .5f; X[from + i] *= gain * (k < 0 ? G[b] + (g0 - G[b]) * -k : G[b] + (g1 - G[b]) * k); } } X[0] = X[1] = 0; for (int i = Edge[B]; i < N; i++) X[i] = 0; return talking;
        }
    }

    /// <summary>Turns clean pieces into packets while somebody talks: 40 ms each, numbered, with the moment before the first word.</summary>
    public class VoiceSender
    {
        readonly VoiceCodec.Encoder enc = new VoiceCodec.Encoder(); readonly float[][] X = { new float[VoiceCodec.N], new float[VoiceCodec.N] }, before = { new float[VoiceCodec.N], new float[VoiceCodec.N] }; readonly byte[] buf = new byte[VoiceCodec.MaxBytes + 4]; bool a, sent; int no; public Action<byte[]> Send; public int Limit { set => enc.Limit = value; }
        /// <summary>The place for the next 20 ms piece.</summary>
        public float[] Next => X[half]; int half; public void Done(bool talk) { a |= talk; if (++half < 2) return; half = 0; no++; if (a) { if (!sent) Pack(before, no - 1, false); Pack(X, no, false); } else if (sent) Pack(null, no, true); sent = a; a = false; for (int f = 0; f < 2; f++) Array.Copy(X[f], before[f], VoiceCodec.N); }
        void Pack(float[][] x, int nr, bool end) { buf[0] = 3; buf[1] = (byte)nr; buf[2] = (byte)(nr >> 8 & 127 | (end ? 128 : 0)); int len = end ? 0 : enc.Write(x, buf, 3); var p = new byte[3 + len]; Array.Copy(buf, p, 3 + len); Send?.Invoke(p); }
        public void Stop() { if (sent) Pack(null, ++no, true); sent = a = false; half = 0; }
    }

    /// <summary>Plays one friend's voice. Packets come in uneven steps over the internet, so it keeps a small reserve: more on a bad connection, less on a good one.</summary>
    public class VoicePlayer
    {
        readonly VoiceCodec.Decoder dec = new VoiceCodec.Decoder(); readonly SoundPipe pipe = new SoundPipe(15); readonly float[] pcm = new float[640], piece = new float[VoiceCodec.N]; int last = -1; volatile bool more; bool playing; float at, target = 1600, vol, calm; public volatile float level, volume = 1; public int late, packets; public float Reserve => target / 16; public int Waiting => pipe.Count / 16;
        /// <summary>A packet from the friend: number (15 bits, highest bit: end of talking) and the coded sound.</summary>
        public void Push(byte[] d, int from, int len)
        {
            if (len < 2) return; int no = d[from] | (d[from + 1] & 127) << 8; bool end = (d[from + 1] & 128) != 0; packets++; if (end) { dec.Finish(pcm, 0); for (int i = 0; i < VoiceCodec.N; i++) pcm[i] = Math.Max(-1, Math.Min(1, pcm[i])); pipe.Put(pcm, 0, VoiceCodec.N); more = false; last = -1; return; } if (last >= 0 && no != (last + 1 & 32767)) dec.Finish(piece, 0); last = no;
            if (len - 2 > VoiceCodec.MaxBytes) return; dec.Read(d, from + 2, len - 2, pcm, 0, piece); float e = 0; for (int i = 0; i < 640; i++) { float x = pcm[i] = Math.Max(-1, Math.Min(1, pcm[i])); e += x * x; } level = (float)Math.Sqrt(e / 640); if (pipe.Count > 24000) return; pipe.Put(pcm, 0, 640); more = true;
        }
        /// <summary>Adds the voice to the sound of the phone. Called by the sound thread.</summary>
        public void Mix(float[] o, int channels, float step)
        {
            int have = pipe.Count; if (!playing) { if (have == 0) { if (level > 0) level = 0; return; } if (have < target && more) return; playing = true; at = 0; vol = 0; } if (have > 16000) { pipe.Drop(have - (int)target); have = pipe.Count; }
            float over = have - target, s = step * (over > 2400 ? 1.12f : over > 1100 ? 1.05f : more && over < -target * .6f ? .97f : 1); int n = o.Length / channels, used = 0; for (int i = 0; i < n; i++)
            {
                if (used + 3 >= have) { pipe.Drop(have); playing = false; if (more) { late++; target = Math.Min(target + 960, 7200); calm = 0; } else level = 0; return; }
                float x0 = pipe.Look(used), x1 = pipe.Look(used + 1), x2 = pipe.Look(used + 2), x3 = pipe.Look(used + 3), c = (x2 - x0) * .5f, v = x1 - x2, ww = c + v, q = ww + v + (x3 - x1) * .5f, y = (((q * at) - (ww + q)) * at + c) * at + x1; vol = Math.Min(1, vol + .004f); y *= vol * volume; for (int k = 0; k < channels; k++) o[i * channels + k] += y; at += s; while (at >= 1) { at -= 1; used++; }
            }
            pipe.Drop(used); calm += n * step; if (calm > 80000 && target > 1300) { calm = 0; target -= 240; }
        }
    }
}
