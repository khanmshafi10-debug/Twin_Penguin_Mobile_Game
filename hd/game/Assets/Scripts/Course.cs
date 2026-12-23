using UnityEngine;

namespace TwinPenguin
{
    public enum Biome { Alpine, Jungle }
    public enum MapId { Alpine, Jungle, Split }

    /// <summary>The 1 km route: a seamless loop of twenty 50 m pieces that chain for ever. All gameplay uses (s along, u across, h up).</summary>
    public static class Course
    {
        public const int Len = 1000, Chunk = 50, N = Len / Chunk;
        public const float Lane = 1.55f, Track = 2.72f, Half = 5.6f;
        public const float ChasmA = 352, ChasmB = 378, RiverA = 526, RiverB = 594, WaterY = -.42f;
        // zone starts: village, forest, ridge, chasm, canyon, river, slopes, ridge 2, forest 2
        static readonly float[] ZS = { 0, 110, 250, 344, 388, 515, 605, 760, 862, 1000 };
        // left near/mid/far bank height, right near/mid/far bank height
        static readonly float[][] ZH = {
            new[] { .35f, 1.6f, 8, .35f, 1.8f, 9 }, new[] { 1.1f, 5.5f, 19, .9f, 4.5f, 17 }, new[] { 5.5f, 15, 27, -2.2f, -17, -24 }, new[] { 4, 13, 26, 1.5f, 7, 20 },
            new[] { 7.5f, 15, 25, 7, 14, 23 }, new[] { 1.1f, 5, 17, 1, 5.5f, 19 }, new[] { .3f, 1.3f, 7, .5f, 3.4f, 15 }, new[] { -2.2f, -16, -23, 5.5f, 14, 25 }, new[] { 1f, 5, 18, 1, 5, 18 } };
        static float[][] lx, ly, lz, la; static Vector3[] dp; static float[] da;
        public struct Fr { public Vector3 p; public float yaw; }
        static Fr[] chain = new Fr[4096]; static int made;

        static float Mask(float s) => 1 - Mathf.Max(Win(s, 335, 395, 22), Win(s, 508, 612, 18));
        public static float Win(float s, float a, float b, float soft) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a - soft, a, s)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(b + soft, b, s));
        public static void Init()
        {
            if (lx != null) return;
            float w = 2 * Mathf.PI / Len; var k = new float[Len + 1]; var g = new float[Len + 1]; float gs = 0, ms = 0;
            for (int i = 0; i <= Len; i++)
            {
                float m = Mask(i); k[i] = m * (.0082f * Mathf.Sin(w * 3 * i + .4f) + .0058f * Mathf.Sin(w * 7 * i + 2.1f));
                g[i] = m * (.045f * Mathf.Sin(w * 2 * i + 1.2f) + .040f * Mathf.Sin(w * 5 * i)); if (i < Len) { gs += g[i]; ms += m; }
            }
            for (int i = 0; i <= Len; i++) g[i] -= gs / ms * Mask(i);
            lx = new float[N][]; ly = new float[N][]; lz = new float[N][]; la = new float[N][]; dp = new Vector3[N]; da = new float[N];
            for (int c = 0; c < N; c++)
            {
                lx[c] = new float[Chunk + 1]; ly[c] = new float[Chunk + 1]; lz[c] = new float[Chunk + 1]; la[c] = new float[Chunk + 1];
                for (int i = 0; i < Chunk; i++)
                {
                    int s = c * Chunk + i; float km = (k[s] + k[s + 1]) / 2, a = la[c][i] + km / 2;
                    lx[c][i + 1] = lx[c][i] + Mathf.Sin(a); lz[c][i + 1] = lz[c][i] + Mathf.Cos(a); ly[c][i + 1] = ly[c][i] + (g[s] + g[s + 1]) / 2; la[c][i + 1] = la[c][i] + km;
                }
                dp[c] = new Vector3(lx[c][Chunk], ly[c][Chunk], lz[c][Chunk]); da[c] = la[c][Chunk];
            }
            Restart(0);
        }
        public static int Base { get; private set; }
        public static void Restart(int firstChunk) { Base = firstChunk; made = 1; chain[0] = new Fr(); }
        /// <summary>World frame of chunk n (n counts up for ever from Base).</summary>
        public static Fr At(int n)
        {
            int i = Mathf.Clamp(n - Base, 0, chain.Length - 1);
            while (made <= i) { var f = chain[made - 1]; int c = Mod(Base + made - 1); chain[made] = new Fr { p = f.p + Rot(f.yaw, dp[c]), yaw = f.yaw + da[c] }; made++; }
            return chain[i];
        }
        /// <summary>Starts the chain again at piece n, keeping direction and height, so positions stay near zero on endless runs.</summary>
        public static void Rebase(int n) { var f = At(n); Base = n; made = 1; f.p.x = f.p.z = 0; chain[0] = f; }
        public static int Mod(int n) => ((n % N) + N) % N;
        static Vector3 Rot(float a, Vector3 v) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); }
        /// <summary>Point inside chunk c (0-19) in the chunk's own space; t = metres from its start.</summary>
        public static Vector3 Local(int c, float t, float u, float h)
        {
            t = Mathf.Clamp(t, 0, Chunk); int i = Mathf.Min((int)t, Chunk - 1); float f = t - i, a = Mathf.Lerp(la[c][i], la[c][i + 1], f);
            return new Vector3(Mathf.Lerp(lx[c][i], lx[c][i + 1], f) + Mathf.Cos(a) * u, Mathf.Lerp(ly[c][i], ly[c][i + 1], f) + h, Mathf.Lerp(lz[c][i], lz[c][i + 1], f) - Mathf.Sin(a) * u);
        }
        public static float LocalYaw(int c, float t) { t = Mathf.Clamp(t, 0, Chunk); int i = Mathf.Min((int)t, Chunk - 1); return Mathf.Lerp(la[c][i], la[c][i + 1], t - i); }
        public static Vector3 Pos(float s, float u = 0, float h = 0) { int n = Mathf.FloorToInt(s / Chunk); var f = At(n); return f.p + Rot(f.yaw, Local(Mod(n), s - n * Chunk, u, h)); }
        public static float Yaw(float s) { int n = Mathf.FloorToInt(s / Chunk); return At(n).yaw + LocalYaw(Mod(n), s - n * Chunk); }
        public static Quaternion Face(float s) => Quaternion.LookRotation(Pos(s + 1) - Pos(s - 1), Vector3.up);
        public static float Wrap(float s) => Mathf.Repeat(s, Len);
        public static int Zone(float s) { s = Wrap(s); for (int i = ZS.Length - 2; i > 0; i--) if (s >= ZS[i]) return i; return 0; }
        public static bool OverChasm(float s) { s = Wrap(s); return s > ChasmA && s < ChasmB; }
        public static bool InRiver(float s) { s = Wrap(s); return s > RiverA && s < RiverB; }
        /// <summary>Clear of rope and river set pieces, with room to react.</summary>
        public static bool Clear(float s) { s = Wrap(s); return !(s > 326 && s < 392) && !(s > 506 && s < 604); }

        // ---------------------------------------------------------------- ground shape
        static float H1(int i, int j, int sd) { unchecked { uint n = (uint)(i * 374761393 + j * 668265263 + sd * 1442695041); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }
        /// <summary>Smooth noise that repeats every kilometre, so the loop has no seam.</summary>
        public static float Noise(float s, float u, float cell, int sd)
        {
            int per = Mathf.RoundToInt(Len / cell); float x = s / cell, y = u / cell; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float fx = x - i, fy = y - j; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int i0 = ((i % per) + per) % per, i1 = (i0 + 1) % per; return Mathf.Lerp(Mathf.Lerp(H1(i0, j, sd), H1(i1, j, sd), fx), Mathf.Lerp(H1(i0, j + 1, sd), H1(i1, j + 1, sd), fx), fy) * 2 - 1;
        }
        static float Bank(int z, int o, float a) { var h = ZH[z]; if (a < 9.2f) return h[o] * Mathf.SmoothStep(0, 1, (a - Half) / 3.6f); if (a < 23) return Mathf.Lerp(h[o], h[o + 1], Mathf.SmoothStep(0, 1, (a - 9.2f) / 13.8f)); return Mathf.Lerp(h[o + 1], h[o + 2], Mathf.SmoothStep(0, 1, (a - 23) / 38)); }
        public static float Height(float s, float u, Biome b)
        {
            s = Wrap(s); float a = Mathf.Abs(u), h = 0, w = 0, sf = 12 + 26 * Mathf.SmoothStep(0, 1, (a - 8) / 18); int o = u < 0 ? 0 : 3;
            for (int z = 0; z < 9; z++) { float q = Win(s, ZS[z] + sf / 2, ZS[z + 1] - sf / 2, sf); if (z == 0 && s > 940) q = Win(s - 1000, ZS[0] + sf / 2, ZS[1] - sf / 2, sf); if (z == 8 && s < 60) q = Win(s + 1000, ZS[8] + sf / 2, ZS[9] - sf / 2, sf); if (q > 0) { h += q * Bank(z, o, a); w += q; } }
            h /= Mathf.Max(w, .001f); float k = Mathf.SmoothStep(0, 1, (a - 5.4f) / 9), rough = Mathf.Clamp01(Mathf.Abs(h) / 7);
            h += k * (Noise(s, u, 12.5f, 1) * (1.0f + rough * 1.6f) + Noise(s, u, 5, 2) * (.35f + rough * .9f) + Noise(s, u, 2.5f, 3) * (.10f + rough * .38f)); h += Mathf.SmoothStep(0, 1, (a - 5.5f) / 1.2f) * (b == Biome.Alpine ? .16f : .07f) * (1 + Noise(s, u, 4, 5)) - Mathf.SmoothStep(1, 0, a / 6) * 0;
            // chasm with two rock pillars that carry the rope frame
            float so = Mathf.SmoothStep(0, 1, (a - 5.2f) / 3), je = so * 1.7f * Noise(ChasmA, u, 5, 31), jf = so * 1.7f * Noise(ChasmB, u, 5, 33); float ch = Win(s, ChasmA + 1.2f + je + so, ChasmB - 1.2f + jf - so, 1.8f + so * 2); if (ch > 0) { float pil = Mathf.SmoothStep(1, 0, (Mathf.Abs(s - 365) - 1.7f) / 1.6f) * Mathf.SmoothStep(0, 1, (a - 5.2f) / .8f) * Mathf.SmoothStep(1, 0, (a - 8.2f) / 2.2f); h = Mathf.Lerp(h, -27 + Noise(s, u, 4, 7) * 2.5f, ch * (1 - pil)); if (pil > 0) h = Mathf.Lerp(h, -.5f, ch * pil); }
            float rv = Win(s, RiverA + 1.5f, RiverB - 1.5f, 5); if (rv > 0) { float wd = Mathf.SmoothStep(1, 0, (a - 9.5f) / 4.5f); h = Mathf.Lerp(h, -2.6f + Noise(s, u, 5, 9) * .35f, rv * wd); }
            return h;
        }
    }
}
