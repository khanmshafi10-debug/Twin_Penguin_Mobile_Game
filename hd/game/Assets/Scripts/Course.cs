using System; using System.Collections.Generic; using UnityEngine;

namespace TwinPenguin
{
    public enum Biome { Alpine, Jungle }
    public enum MapId { Alpine, Jungle, Split }
    /// <summary>What a part of the route looks like.</summary>
    public enum Place { Village, Forest, Ridge, Chasm, Canyon, River, Slopes, RidgeB, Woods, Causeway, Cave, Lake, Flight, Camp, Festival }

    /// <summary>The 3 km route: a seamless loop of sixty 50 m pieces that chain for ever. All gameplay uses (s along, u across, h up).
    /// To change the route, change the lists below: the ground, the scenery, the set pieces and the tests all follow them.</summary>
    public static class Course
    {
        public const int Len = 3000, Chunk = 50, N = Len / Chunk;
        public const float Lane = 1.55f, Track = 2.72f, Half = 5.6f, WaterY = -.42f, ValleyY = -29.6f;
        /// <summary>One penguin alone uses the whole track: five lanes.</summary>
        public const float SoloLane = 1.72f; public const int SoloLanes = 5;

        public struct Span { public float a, b; public float Mid => (a + b) / 2; public float Half => (b - a) / 2; public Span(float a, float b) { this.a = a; this.b = b; } public bool Has(float s, float before = 0, float after = 0) => s > a - before && s < b + after; }
        public class Zone { public float from, to; public Place kind; public string alpine, jungle; }
        static Zone Z(float from, Place k, string alpine, string jungle) => new Zone { from = from, kind = k, alpine = alpine, jungle = jungle };
        public static readonly Zone[] Zones = {
            Z(0, Place.Village, "Penguin Village", "Ruin Village"), Z(110, Place.Forest, "Pine Forest", "Green Forest"), Z(250, Place.Ridge, "Eagle Ridge", "Cliff Path"), Z(344, Place.Chasm, "Rope Gap", "Rope Gap"),
            Z(388, Place.Canyon, "Ice Canyon", "Temple Canyon"), Z(515, Place.River, "Cold River", "Jungle River"), Z(605, Place.Slopes, "Ski Slopes", "Old Steps"), Z(760, Place.RidgeB, "Windy Ridge", "High Path"),
            Z(862, Place.Woods, "Silent Woods", "Deep Jungle"), Z(1000, Place.Causeway, "Sky Bridge", "Sky Bridge"), Z(1150, Place.Cave, "Crystal Cave", "Glow Cave"), Z(1300, Place.Lake, "Mirror Lake", "Lost Lagoon"),
            Z(1470, Place.Flight, "Glider Jump", "Glider Jump"), Z(1640, Place.Camp, "High Camp", "Explorer Camp"), Z(1760, Place.Slopes, "Avalanche Slope", "Rockfall Slope"), Z(1930, Place.River, "Long River", "Long River"),
            Z(2062, Place.Forest, "Snowy Pines", "Fern Valley"), Z(2190, Place.RidgeB, "Cloud Ridge", "Cloud Path"), Z(2290, Place.Chasm, "High Rope Gap", "High Rope Gap"), Z(2340, Place.Canyon, "Frozen Canyon", "Moss Canyon"),
            Z(2450, Place.Cave, "Deep Cave", "Deep Cave"), Z(2550, Place.Causeway, "Cloud Bridge", "Cloud Bridge"), Z(2650, Place.Flight, "Long Flight", "Long Flight"), Z(2820, Place.Festival, "Festival Street", "Festival Street") };
        public static readonly Span[] Chasms = { new Span(352, 378), new Span(2302, 2328) }, Rivers = { new Span(526, 594), new Span(1960, 2050) }, Flights = { new Span(1500, 1620), new Span(2680, 2800) }, Caves = { new Span(1150, 1300), new Span(2450, 2550) };
        /// <summary>Checkpoint arches. The last one is the start and finish line of the 3 km.</summary>
        public static readonly float[] Gates = { 498, 1000, 1480, 2072, 2560, 3000 };
        /// <summary>Five golden fish wait on every lap: metre and height.</summary>
        public static readonly Vector2[] Fish = { new Vector2(205, 1.75f), new Vector2(812, 1.75f), new Vector2(1224, .6f), new Vector2(1562, 2.5f), new Vector2(2412, 1.75f) };
        /// <summary>Places with a long clear stretch behind them, where an avalanche fits.</summary>
        static readonly Span[] StormStart = { new Span(625, 640), new Span(1668, 1683), new Span(2836, 2851) };

        // bank heights of every kind of place: left near/mid/far, right near/mid/far
        static readonly Dictionary<Place, float[]> Banks = new Dictionary<Place, float[]> {
            [Place.Village] = new[] { .35f, 1.6f, 8, .35f, 1.8f, 9 }, [Place.Forest] = new[] { 1.1f, 5.5f, 19, .9f, 4.5f, 17 }, [Place.Ridge] = new[] { 5.5f, 15, 27, -2.2f, -17, -24 }, [Place.Chasm] = new[] { 4, 13, 26, 1.5f, 7, 20 },
            [Place.Canyon] = new[] { 7.5f, 15, 25, 7, 14, 23 }, [Place.River] = new[] { 1.1f, 5, 17, 1, 5.5f, 19 }, [Place.Slopes] = new[] { .3f, 1.3f, 7, .5f, 3.4f, 15 }, [Place.RidgeB] = new[] { -2.2f, -16, -23, 5.5f, 14, 25 }, [Place.Woods] = new[] { 1f, 5, 18, 1, 5, 18 },
            [Place.Causeway] = new[] { -2.6f, -18, -26, -2.4f, -17, -24 }, [Place.Cave] = new[] { 9.5f, 17, 25, 9.5f, 17, 25 }, [Place.Lake] = new[] { -1.15f, -1.5f, 7, -1.15f, -1.5f, 9 }, [Place.Flight] = new[] { 2.5f, 8, 19, 2.2f, 7, 17 }, [Place.Camp] = new[] { .5f, 2.4f, 12, .5f, 2.2f, 10 }, [Place.Festival] = new[] { .35f, 1.8f, 9, .35f, 1.6f, 8 } };

        static float[][] lx, ly, lz, la; static Vector3[] dp; static float[] da; static byte[][] near;
        public struct Fr { public Vector3 p; public float yaw; }
        static readonly Fr[] chain = new Fr[4096]; static int made;

        public static float Win(float s, float a, float b, float soft) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a - soft, a, s)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(b + soft, b, s));
        static float Over(Span[] list, float s, float before, float after, float soft) { float m = 0; foreach (var q in list) m = Mathf.Max(m, Win(s, q.a - before, q.b + after, soft)); return m; }
        /// <summary>0 where the route must be straight and level.</summary>
        static float Mask(float s) => 1 - Mathf.Max(Over(Chasms, s, 17, 17, 22), Mathf.Max(Over(Rivers, s, 18, 18, 18), Over(Flights, s, 8, 22, 22)));

        public static void Init()
        {
            if (lx != null) return;
            for (int z = 0; z < Zones.Length; z++) Zones[z].to = z + 1 < Zones.Length ? Zones[z + 1].from : Len;
            near = new byte[Len / 10][]; var l = new List<byte>(); for (int i = 0; i < near.Length; i++) { l.Clear(); for (int z = 0; z < Zones.Length; z++) { float x = Around(i * 10 + 5, Zones[z]); if (x > Zones[z].from - 65 && x < Zones[z].to + 65) l.Add((byte)z); } near[i] = l.ToArray(); }

            float w = 2 * Mathf.PI / Len; var k = new float[Len + 1]; var g = new float[Len + 1]; float gs = 0, ms = 0;
            for (int i = 0; i <= Len; i++)
            {
                float m = Mask(i); k[i] = m * (.0078f * Mathf.Sin(w * 8 * i + .4f) + .0056f * Mathf.Sin(w * 21 * i + 2.1f));
                float c1 = Win(i, Caves[0].a, Caves[0].b, 24), c2 = Win(i, Caves[1].a, Caves[1].b, 24); k[i] = Mathf.Lerp(k[i], .0112f, c1); k[i] = Mathf.Lerp(k[i], -.0125f, c2);      // a cave always bends, so its far end stays out of sight
                g[i] = m * (.043f * Mathf.Sin(w * 5 * i + 1.2f) + .038f * Mathf.Sin(w * 16 * i)) * (1 - .6f * Mathf.Max(c1, c2)); if (i < Len) { gs += g[i]; ms += m; }
            }
            for (int i = 0; i <= Len; i++) g[i] -= gs / ms * Mask(i);
            var x0 = new float[N][]; var y0 = new float[N][]; lz = new float[N][]; la = new float[N][]; dp = new Vector3[N]; da = new float[N];
            for (int c = 0; c < N; c++)
            {
                x0[c] = new float[Chunk + 1]; y0[c] = new float[Chunk + 1]; lz[c] = new float[Chunk + 1]; la[c] = new float[Chunk + 1];
                for (int i = 0; i < Chunk; i++)
                {
                    int s = c * Chunk + i; float km = (k[s] + k[s + 1]) / 2, a = la[c][i] + km / 2;
                    x0[c][i + 1] = x0[c][i] + Mathf.Sin(a); lz[c][i + 1] = lz[c][i] + Mathf.Cos(a); y0[c][i + 1] = y0[c][i] + (g[s] + g[s + 1]) / 2; la[c][i + 1] = la[c][i] + km;
                }
                dp[c] = new Vector3(x0[c][Chunk], y0[c][Chunk], lz[c][Chunk]); da[c] = la[c][Chunk];
            }
            ly = y0; lx = x0; Restart(0);
        }

        // ---------------------------------------------------------------- endless chain of pieces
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
        /// <summary>Point inside chunk c (0-59) in the chunk's own space; t = metres from its start.</summary>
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
        /// <summary>Middle of a lane. Two penguins have three lanes each; one penguin alone has five lanes over the whole track.</summary>
        public static float LaneU(bool solo, int side, int lane) => solo ? (lane - SoloLanes / 2) * SoloLane : (side == 0 ? -1 : 1) * Track + (lane - 1) * Lane;

        // ---------------------------------------------------------------- what is where
        static float Around(float s, Zone z) => s < z.from - Len / 2f ? s + Len : s > z.to + Len / 2f ? s - Len : s;
        public static int ZoneAt(float s) { s = Wrap(s); for (int i = Zones.Length - 1; i > 0; i--) if (s >= Zones[i].from) return i; return 0; }
        public static string Name(float s, bool snow) { var z = Zones[ZoneAt(s)]; return snow ? z.alpine : z.jungle; }
        public static Place Kind(float s) => Zones[ZoneAt(s)].kind;
        static bool In(Span[] list, float s, float before = 0, float after = 0) { s = Wrap(s); foreach (var q in list) if (q.Has(s, before, after)) return true; return false; }
        public static bool OverChasm(float s) => In(Chasms, s);
        public static bool InRiver(float s) => In(Rivers, s);
        public static bool InFlight(float s) => In(Flights, s);
        public static bool InCave(float s) => In(Caves, s);
        public static bool StormFits(float s) => In(StormStart, s);
        /// <summary>The set piece of this kind that is nearest to s.</summary>
        static Span Near(Span[] list, float s) { s = Wrap(s); var best = list[0]; float d = 1e9f; foreach (var q in list) { float x = Mathf.Abs(s - q.Mid); if (x < d) { d = x; best = q; } } return best; }
        public static Span Chasm(float s) => Near(Chasms, s); public static Span River(float s) => Near(Rivers, s); public static Span Flight(float s) => Near(Flights, s);
        /// <summary>Clear of ropes, rivers and flights, with room to react.</summary>
        public static bool Clear(float s) => !In(Chasms, s, 26, 26) && !In(Rivers, s, 20, 22) && !In(Flights, s, 26, 26);
        /// <summary>0 outside, 1 inside a cave. The eye gets used to the light a little before the way out.</summary>
        public static float Dark(float s) { s = Wrap(s); float m = 0; foreach (var q in Caves) m = Mathf.Max(m, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(q.a - 3, q.a + 13, s)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(q.b - 1, q.b - 30, s))); return m; }
        /// <summary>1 in the air over a chasm or a flight, for the camera.</summary>
        public static float Air(float s) { s = Wrap(s); return Mathf.Max(Over(Chasms, s, -2, -2, 9), Over(Flights, s, -4, -6, 12)); }

        // ---------------------------------------------------------------- ground shape
        static float H1(int i, int j, int sd) { unchecked { uint n = (uint)(i * 374761393 + j * 668265263 + sd * 1442695041); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }
        /// <summary>Smooth noise that repeats with every lap, so the loop has no seam.</summary>
        public static float Noise(float s, float u, float cell, int sd)
        {
            int per = Mathf.RoundToInt(Len / cell); float x = s / cell, y = u / cell; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float fx = x - i, fy = y - j; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int i0 = ((i % per) + per) % per, i1 = (i0 + 1) % per; return Mathf.Lerp(Mathf.Lerp(H1(i0, j, sd), H1(i1, j, sd), fx), Mathf.Lerp(H1(i0, j + 1, sd), H1(i1, j + 1, sd), fx), fy) * 2 - 1;
        }
        static float Bank(float[] h, int o, float a) { if (a < 9.2f) return h[o] * Mathf.SmoothStep(0, 1, (a - Half) / 3.6f); if (a < 23) return Mathf.Lerp(h[o], h[o + 1], Mathf.SmoothStep(0, 1, (a - 9.2f) / 13.8f)); return Mathf.Lerp(h[o + 1], h[o + 2], Mathf.SmoothStep(0, 1, (a - 23) / 38)); }
        public static float Height(float s, float u, Biome b)
        {
            s = Wrap(s); float a = Mathf.Abs(u), h = 0, w = 0, sf = 12 + 26 * Mathf.SmoothStep(0, 1, (a - 8) / 18); int o = u < 0 ? 0 : 3;
            foreach (int z in near[Mathf.Min((int)(s / 10), near.Length - 1)])
            {
                var q = Zones[z]; float soft = q.kind == Place.Cave ? Mathf.Min(sf, 9) : sf, x = Around(s, q), k0 = Win(x, q.from + soft / 2, q.to - soft / 2, soft); if (k0 <= 0) continue; h += k0 * Bank(Banks[q.kind], o, a); w += k0;
            }
            h /= Mathf.Max(w, .001f); float k = Mathf.SmoothStep(0, 1, (a - 5.4f) / 9), rough = Mathf.Clamp01(Mathf.Abs(h) / 7);
            h += k * (Noise(s, u, 12.5f, 1) * (1.0f + rough * 1.6f) + Noise(s, u, 5, 2) * (.35f + rough * .9f) + Noise(s, u, 2.5f, 3) * (.10f + rough * .38f)); h += Mathf.SmoothStep(0, 1, (a - 5.5f) / 1.2f) * (b == Biome.Alpine ? .16f : .07f) * (1 + Noise(s, u, 4, 5));

            float so = Mathf.SmoothStep(0, 1, (a - 5.2f) / 3);
            foreach (var c in Chasms)       // two rock pillars carry the rope frame
            {
                if (!c.Has(s, 14, 14)) continue; float je = so * 1.7f * Noise(c.a, u, 5, 31), jf = so * 1.7f * Noise(c.b, u, 5, 33), ch = Win(s, c.a + 1.2f + je + so, c.b - 1.2f + jf - so, 1.8f + so * 2); if (ch <= 0) continue;
                float pil = Mathf.SmoothStep(1, 0, (Mathf.Abs(s - c.Mid) - 1.7f) / 1.6f) * Mathf.SmoothStep(0, 1, (a - 5.2f) / .8f) * Mathf.SmoothStep(1, 0, (a - 8.2f) / 2.2f); h = Mathf.Lerp(h, -27 + Noise(s, u, 4, 7) * 2.5f, ch * (1 - pil)); if (pil > 0) h = Mathf.Lerp(h, -.5f, ch * pil);
            }
            foreach (var c in Flights)      // a wide valley with a river at the bottom
            {
                if (!c.Has(s, 14, 14)) continue; float je = so * 2.4f * Noise(c.a, u, 5, 31), jf = so * 2.4f * Noise(c.b, u, 5, 33), ch = Win(s, c.a + 1.2f + je + so, c.b - 1.2f + jf - so, 1.8f + so * 2.4f); if (ch <= 0) continue;
                float mid = 9 * Noise(s, 0, 50, 41), d = Mathf.Abs(u - mid), floor = Mathf.Lerp(-32, -27, Mathf.SmoothStep(0, 1, (d - 8) / 7)) + Noise(s, u, 10, 7) * 1.4f + 17 * Mathf.SmoothStep(0, 1, (a - 26) / 46); h = Mathf.Lerp(h, floor, ch);
            }
            foreach (var c in Rivers) { if (!c.Has(s, 8, 8)) continue; float rv = Win(s, c.a + 1.5f, c.b - 1.5f, 5); if (rv > 0) { float wd = Mathf.SmoothStep(1, 0, (a - 9.5f) / 4.5f); h = Mathf.Lerp(h, -2.6f + Noise(s, u, 5, 9) * .35f, rv * wd); } }
            // valleys end in hills far out on both sides, so nobody sees where the ground stops
            if (a > 78) h = Mathf.Max(h, Mathf.Lerp(h, 15 + 6 * Noise(s, u, 25, 77), Mathf.SmoothStep(0, 1, (a - 78) / 62)));
            return h;
        }

        // ---------------------------------------------------------------- cave shape
        public const float CaveW = 7.7f, CaveH = 7.1f; public const int Arc = 44, Glows = 6;
        /// <summary>Cave wall at angle a (0 left, pi right).</summary>
        public static Vector2 CaveWall(float s, float a) { float r = 1 + .085f * Noise(s, a * 5 + 40, 6.25f, 51) + .045f * Noise(s, a * 9 + 90, 2.5f, 52) + .042f * Noise(s, a * 20 + 170, 2.5f, 53); return new Vector2(-Mathf.Cos(a) * CaveW * r, Mathf.Sin(a) * CaveH * r - .35f); }
        public static float CaveRoof(float u) => CaveH * Mathf.Sqrt(Mathf.Max(0, 1 - u * u / (CaveW * CaveW))) - .3f;
        /// <summary>Glowing crystal or mushroom number i of piece c: metres from the piece start and side.</summary>
        public static void Glow(int c, int i, out float t, out float u) { t = 4.2f + i * (Chunk / (float)Glows); u = ((c * Glows + i) % 2 == 0 ? -1 : 1) * 6.3f; }
        /// <summary>How brightly the glowing things light the point (0-1).</summary>
        public static float GlowLight(float s, float u, float h) { float g = 0; int c0 = Mathf.FloorToInt(s / Chunk); for (int c = c0 - 1; c <= c0 + 1; c++) for (int i = 0; i < Glows; i++) { Glow(c, i, out float t, out float gu); float ds = c * Chunk + t - s; if (ds > 11 || ds < -11) continue; float du = gu - u, dh = 1.6f - h; g += Mathf.Exp(-(ds * ds + du * du + dh * dh) / 17); } return Mathf.Min(1, g); }
    }
}
