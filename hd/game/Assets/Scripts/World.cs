using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace TwinPenguin
{
    /// <summary>Builds the course for the chosen map, keeps the pieces around the players alive and draws thousands of props with instancing.</summary>
    public class World : MonoBehaviour
    {
        struct Put { public int item; public Biome b; public Matrix4x4 m; public Vector3 p; }
        static readonly float[] U = { 0, 1.1f, 2.2f, 3.3f, 4.4f, 5.4f, 6.0f, 6.7f, 7.5f, 8.4f, 9.5f, 10.8f, 12.3f, 14.2f, 16.5f, 19.2f, 22.5f, 26.5f, 31, 37, 44, 53, 64, 80, 104, 140 };
        GameObject[] piece; readonly List<Put>[] puts = new List<Put>[Course.N]; int[] placedAt; MapId map; Transform root, peaks; int shown = -1; float built = -999; int quality = 2;
        class Batch { public Mesh mesh; public Material[] mats; public ShadowCastingMode shadow; public readonly List<Matrix4x4> m = new List<Matrix4x4>(); }
        readonly Dictionary<int, Batch> batches = new Dictionary<int, Batch>(); readonly Matrix4x4[] buf = new Matrix4x4[250];
        public static bool NoProps, NoLeaves; public void Ground(bool on) { if (root) foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on; if (peaks) peaks.GetComponent<Renderer>().forceRenderingOff = !on; } public int View = 6; public float NearDist = 46;
        public Biome Side(float u) => map == MapId.Alpine ? Biome.Alpine : map == MapId.Jungle ? Biome.Jungle : u < 0 ? Biome.Jungle : Biome.Alpine;
        public void SetQuality(int q) { quality = q; View = q == 0 ? 4 : q == 1 ? 5 : 6; Shader.SetGlobalFloat("_TPFar", View * Course.Chunk); NearDist = q == 0 ? 32 : q == 1 ? 34 : 52; built = -999; }

        public void Build(MapId id)
        {
            Course.Init(); map = id; if (root) { if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject); }
            root = new GameObject("Course").transform; root.SetParent(transform, false); piece = new GameObject[Course.N]; placedAt = new int[Course.N]; var kit = Kit.I;
            for (int c = 0; c < Course.N; c++)
            {
                puts[c] = new List<Put>(); placedAt[c] = -1; piece[c] = new GameObject("Piece" + c); piece[c].transform.SetParent(root, false); piece[c].SetActive(false);
                foreach (int sd in new[] { -1, 1 })
                {
                    var b = Side(sd); int from = puts[c].Count; Scatter(c, sd, b); var g = new GameObject(sd < 0 ? "Left" : "Right"); g.transform.SetParent(piece[c].transform, false); g.AddComponent<MeshFilter>().sharedMesh = Ground(c, sd, b, puts[c], from); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = b == Biome.Alpine ? kit.terrainAlpine : kit.terrainJungle; r.shadowCastingMode = ShadowCastingMode.On;
                    if (c * Course.Chunk + Course.Chunk > Course.RiverA - 12 && c * Course.Chunk < Course.RiverB + 12) { var w = new GameObject("Water"); w.transform.SetParent(piece[c].transform, false); w.AddComponent<MeshFilter>().sharedMesh = Water(c, sd, b); var wr = w.AddComponent<MeshRenderer>(); wr.sharedMaterial = b == Biome.Alpine ? kit.waterAlpine : kit.waterJungle; wr.shadowCastingMode = ShadowCastingMode.Off; }
                }
            }
            for (int c = 0; c < Course.N; c++) puts[c].Sort((x, y) => x.p.z.CompareTo(y.p.z)); Peaks(); shown = -1; built = -999;
        }

        // ------------------------------------------------------------ ground mesh for one side of one 50 m piece
        static Mesh Ground(int c, int sd, Biome b, List<Put> pl, int from)
        {
            int R = Course.Chunk + 1, K = U.Length; var v = new Vector3[R * K]; var uv = new Vector2[R * K]; var col = new Color[R * K]; var hh = new float[R + 2, K]; float s0 = c * Course.Chunk;
            for (int i = -1; i <= R; i++) for (int j = 0; j < K; j++) hh[i + 1, j] = Course.Height(s0 + i, sd * U[j], b);
            for (int i = 0; i < R; i++)
            {
                float arc = 0;
                for (int j = 0; j < K; j++)
                {
                    int k = i * K + j; float h = hh[i + 1, j]; if (j > 0) arc += Mathf.Sqrt((U[j] - U[j - 1]) * (U[j] - U[j - 1]) + (h - hh[i + 1, j - 1]) * (h - hh[i + 1, j - 1]));
                    v[k] = Course.Local(c, i, sd * U[j], h); uv[k] = new Vector2(sd * arc, s0 + i);
                    float sl = j > 0 && j < K - 1 ? Mathf.Abs(hh[i + 1, j + 1] - hh[i + 1, j - 1]) / (U[j + 1] - U[j - 1]) : 0, ss = Mathf.Abs(hh[i + 2, j] - hh[i, j]) / 2, st = Mathf.Max(sl, ss); float avg = (hh[i + 2, j] + hh[i, j] + hh[i + 1, Mathf.Max(0, j - 1)] + hh[i + 1, Mathf.Min(K - 1, j + 1)]) / 4;
                    float n = Course.Noise(s0 + i, sd * U[j], 6.25f, 21) * .5f + .5f, path = Mathf.SmoothStep(1, 0, (U[j] - 4.9f + n * .5f) / 1.1f); float rock = Mathf.SmoothStep(0, 1, (st - (b == Biome.Alpine ? .72f : .95f) + n * .25f) / .55f); if (h < -3) rock = 1;
                    float ao = Mathf.Clamp(1 - (avg - h) * .85f, .45f, 1.05f); if (h < -1.5f) ao *= Mathf.Lerp(1, .38f, Mathf.InverseLerp(-1.5f, -24, h)); col[k] = new Color(path, rock, n, ao);
                }
            }
            for (int q = from; q < pl.Count; q++)            // soft contact shade under every prop
            {
                float r = Mathf.Clamp(pl[q].m.lossyScale.x * (Kit.I.items[pl[q].item].near.bounds.extents.x + .1f), .3f, 2.6f); var p = pl[q].p; float r2 = r * r * 1.5f;
                for (int k = 0; k < v.Length; k++) { float dx = v[k].x - p.x, dz = v[k].z - p.z, d2 = dx * dx + dz * dz; if (d2 < r2 * 4) col[k].a *= 1 - .48f * Mathf.Exp(-d2 / r2); }
            }
            var t = new int[(R - 1) * (K - 1) * 6]; int w = 0;
            for (int i = 0; i < R - 1; i++) for (int j = 0; j < K - 1; j++) { int a = i * K + j, d = a + K; if (sd > 0) { t[w++] = a; t[w++] = d; t[w++] = a + 1; t[w++] = a + 1; t[w++] = d; t[w++] = d + 1; } else { t[w++] = a; t[w++] = a + 1; t[w++] = d; t[w++] = a + 1; t[w++] = d + 1; t[w++] = d; } }
            var nor = new Vector3[v.Length];                  // normals from the height field, so neighbours match exactly
            for (int i = 0; i < R; i++) { float yaw = Course.LocalYaw(c, i); var rt = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); var fw = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); for (int j = 0; j < K; j++) { int j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(K - 1, j + 1); float du = (hh[i + 1, j1] - hh[i + 1, j0]) / (U[j1] - U[j0]) * sd, ds = (hh[i + 2, j] - hh[i, j]) / 2; if (j == 0) du = 0; nor[i * K + j] = (Vector3.up - rt * du - fw * ds).normalized; } }
            var m = new Mesh { name = "Ground" + c + (sd < 0 ? "L" : "R") }; m.vertices = v; m.normals = nor; m.uv = uv; m.colors = col; m.triangles = t; m.RecalculateBounds(); m.UploadMeshData(false); return m;
        }
        static Mesh Water(int c, int sd, Biome b)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>(); float[] W = { 0, 3, 6, 9, 11, 12.5f, 14, 16 }; float s0 = c * Course.Chunk; int rows = Course.Chunk / 2 + 1, K = W.Length;
            for (int i = 0; i < rows; i++) for (int j = 0; j < K; j++) { float s = s0 + i * 2, d = Course.WaterY - Course.Height(s, sd * W[j], b); v.Add(Course.Local(c, i * 2, sd * W[j], Course.WaterY)); uv.Add(new Vector2(sd * W[j], s)); col.Add(new Color(Mathf.Clamp01(d / 1.6f), 0, 0, Mathf.Clamp01(d * 3 + .6f))); }
            for (int i = 0; i < rows - 1; i++) { float s = s0 + i * 2; if (s < Course.RiverA - 8 || s > Course.RiverB + 6) continue; for (int j = 0; j < K - 1; j++) { int a = i * K + j, d = a + K; if (sd > 0) t.AddRange(new[] { a, d, a + 1, a + 1, d, d + 1 }); else t.AddRange(new[] { a, a + 1, d, a + 1, d + 1, d }); } }
            var m = new Mesh { name = "Water" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        // ------------------------------------------------------------ props
        System.Random rnd; float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        void Add(int c, string n, Biome b, float t, float u, float yaw, float sc, float sink = 0, float tilt = 0, float hy = float.NaN) { float s = c * Course.Chunk + t, h = float.IsNaN(hy) ? Course.Height(s, u, b) : hy; var p = Course.Local(c, t, u, h - sink); puts[c].Add(new Put { item = Kit.I.Id(n), b = b, p = p, m = Matrix4x4.TRS(p, Quaternion.Euler(Rf(-tilt, tilt), Course.LocalYaw(c, t) * Mathf.Rad2Deg + yaw, Rf(-tilt, tilt)), Vector3.one * sc) }); }
        bool Steep(int c, float t, float u, Biome b, float lim) { float s = c * Course.Chunk + t; float h = Course.Height(s, u, b); return h < -2.5f || Mathf.Abs(Course.Height(s, u + 1, b) - Course.Height(s, u - 1, b)) > lim * 2 || Mathf.Abs(Course.Height(s + 1, u, b) - Course.Height(s - 1, u, b)) > lim * 2; }
        void Many(int c, int sd, Biome b, string[] n, int cnt, float u0, float u1, float s0, float s1, float lim, float sink, float tilt, float bias = 1.6f)
        { for (int i = 0; i < cnt; i++) for (int tr = 0; tr < 4; tr++) { float t = Rf(0, Course.Chunk), u = u0 + (u1 - u0) * Mathf.Pow(Rf(0, 1), bias); if (Steep(c, t, sd * u, b, lim)) continue; if (Course.InRiver(c * 50 + t + 8) && u < 14 || Course.InRiver(c * 50 + t - 8) && u < 14) continue; if (Course.Win(c * 50 + t, 348, 382, 1) > 0 && u < 12) continue; float k = Rf(s0, s1); Add(c, n[rnd.Next(n.Length)], b, t, sd * u, Rf(0, 360), k, sink * k, tilt); break; } }
        void Scatter(int c, int sd, Biome b)
        {
            rnd = new System.Random(c * 97 + (sd > 0 ? 13 : 0) + (b == Biome.Jungle ? 5000 : 0)); int z = Course.Zone(c * 50 + 25); float cs = c * 50; string[] rocks = { "RockA", "RockB", "RockC", "RockD", "RockE", "RockF", "RockG" }, big = { "Boulder", "RockA", "RockD", "RockF" };
            if (b == Biome.Alpine)
            {
                string[] pines = { "PineA", "PineB", "PineC", "PineA" }; int[] near = { 5, 13, 7, 7, 5, 8, 4, 7, 13 }; Many(c, sd, b, pines, near[z], 9.5f, 30, .75f, 1.25f, .75f, .15f, 3); Many(c, sd, b, pines, z == 6 ? 9 : 17, 24, 61, .9f, 1.5f, .9f, .2f, 3, 1);
                Many(c, sd, b, rocks, 7, 6.6f, 16, .5f, 1.5f, 1.4f, .10f, 14); Many(c, sd, b, big, 4, 11, 40, 1.6f, 4.2f, 2.2f, .14f, 18); if (z != 4) Many(c, sd, b, new[] { "Stump", "Ob_Log" }, 2, 7.2f, 14, .8f, 1.3f, .6f, .05f, 5);
                if (z == 0 || z == 6 && c % 2 == 0) { float t = Rf(14, 34), u = z == 0 ? 14.5f : 18; Add(c, "Chalet", b, t, sd * u, sd > 0 ? 90 + Rf(-14, 14) : -90 + Rf(-14, 14), 1, .25f); }
                if (z == 0 || z == 6) for (float t = 2; t < 50; t += 4) if (rnd.Next(6) > 0) Add(c, "Fence", b, t, sd * 6.5f, 90, 1, 0, 1.5f);
                if (z == 0 || z == 1 || z == 6 || z == 8) for (float t = 8 + sd * 4; t < 50; t += 25) Add(c, "LanternPost", b, t, sd * 6.1f, sd > 0 ? 180 : 0, 1);
                if (z == 6 && sd > 0) { Add(c, "Pylon", b, 25, 12.5f, 0, 1, .1f); for (float t = 5; t < 50; t += 12.5f) foreach (float o in new[] { -2.2f, 2.2f }) Add(c, "Chair", b, t + o, 12.5f + o, o > 0 ? 0 : 180, 1, 0, 0, Course.Height(cs + 25, 12.5f, b) + 8.45f - .9f * Mathf.Sin((t % 50) / 50 * Mathf.PI)); }
                if (z == 4) { Many(c, sd, b, new[] { "Ob_Ice" }, 9, 6.7f, 10.5f, .8f, 2.3f, 2.6f, .15f, 14, 1); if (c % 2 == 0) Add(c, "Statue", b, 25, sd * 5.95f, sd > 0 ? -115 : 115, 1.25f, 0, 0, 0); }
                if (z == 2 || z == 7) for (float t = 12; t < 50; t += 24) Add(c, "Statue", b, t, sd * 5.95f, sd > 0 ? -100 : 100, 1.05f, 0, 0, 0);
                if (z == 5) Many(c, sd, b, rocks, 9, 9.5f, 14, 1, 2.4f, 1.5f, .2f, 16); if (z == 0 && c == 0) Add(c, "Sign", b, 12, sd * 6.0f, 180, 1);
            }
            else
            {
                string[] trees = { "JTreeA", "JTreeB", "JTreeB", "PalmA", "PalmB" }, fern = { "FernA", "FernB", "FernA", "Sorrel" }; int[] near = { 5, 9, 5, 5, 4, 6, 4, 5, 9 }; Many(c, sd, b, trees, near[z], 9.6f, 28, .7f, 1.1f, .9f, .2f, 4); Many(c, sd, b, trees, 13, 22, 60, .85f, 1.35f, 1.3f, .3f, 5, 1);
                Many(c, sd, b, fern, 58, 5.7f, 11.5f, 1.2f, 2.8f, .9f, .03f, 9, 1.25f); Many(c, sd, b, fern, 40, 10, 26, 2.2f, 4.6f, 1.2f, .04f, 10, 1); Many(c, sd, b, rocks, 8, 6.6f, 16, .6f, 1.8f, 1.5f, .12f, 14); Many(c, sd, b, big, 4, 11, 38, 1.6f, 4, 2.4f, .15f, 16);
                Many(c, sd, b, new[] { "Stump", "Roots", "Ob_Log" }, 4, 7.4f, 15, .8f, 1.3f, .8f, .06f, 5);
                if (z == 0 || z == 6) { Add(c, "RuinWall", b, Rf(6, 18), sd * 8.3f, 90 + Rf(-12, 12), 1.15f, .1f, 2); Add(c, "RuinWall", b, Rf(28, 44), sd * 9.5f, 90 + Rf(-20, 20), 1.3f, .1f, 2); for (float t = 4; t < 50; t += 12.5f) if (rnd.Next(5) > 0) Add(c, "Pillar", b, t, sd * 7.0f, Rf(0, 90), Rf(.8f, 1.05f), .1f, 2.5f); }
                if (z == 4) for (float t = 6.25f; t < 50; t += 12.5f) Add(c, "Pillar", b, t, sd * 6.05f, Rf(0, 90), Rf(.95f, 1.15f), .15f, 1.5f, 0); if (z == 2 || z == 7 || z == 4) Add(c, "Statue", b, 25, sd * 5.95f, sd > 0 ? -108 : 108, 1.25f, 0, 0, 0);
                if ((z == 4 || z == 0 || z == 6) && sd < 0 && map != MapId.Split) Add(c, "RuinArch", b, z == 4 ? 37.5f : 45, 0, 0, 1.08f, .2f, 0, 0); if (z == 1 || z == 8) for (float t = 12; t < 50; t += 25) Add(c, "LanternPost", b, t, sd * 6.1f, sd > 0 ? 180 : 0, 1);
            }
            if (map == MapId.Split && sd < 0) for (float t = .4f; t < 50; t += Rf(.62f, .95f)) { float w = cs + t; if (Course.Win(w, 350, 380, 1) > 0 || Course.InRiver(w)) continue; Add(c, rocks[rnd.Next(7)], rnd.Next(2) == 0 ? Biome.Alpine : Biome.Jungle, t, Rf(-.14f, .14f), Rf(0, 360), Rf(.55f, .95f), .08f, 14, 0); if (rnd.Next(4) == 0) Add(c, "FernB", Biome.Jungle, t, -.35f, Rf(0, 360), Rf(.7f, 1.1f), 0, 8, 0); }
            if (sd < 0 && c == 7) Add(c, "RopeFrame", map == MapId.Alpine ? Biome.Alpine : Biome.Jungle, 15, 0, 0, 1, 0, 0, .15f);
        }
        void Peaks()
        {
            if (peaks) { if (Application.isPlaying) Destroy(peaks.gameObject); else DestroyImmediate(peaks.gameObject); }
            peaks = new GameObject("Peaks").transform; peaks.SetParent(transform, false); const int A = 420, R = 22; var v = new Vector3[(A + 1) * R]; var uv = new Vector2[v.Length]; var col = new Color[v.Length]; var t = new List<int>(); bool snow = map != MapId.Jungle;
            for (int i = 0; i <= A; i++) for (int j = 0; j < R; j++)
                { float a = (i % A) / (float)A * Mathf.PI * 2, f = j / (R - 1f), r = 420 + 330 * f, rg = 0, amp = 1, fr = 7; float px = Mathf.Cos(a) * (1 + f * .8f), pz = Mathf.Sin(a) * (1 + f * .8f), wx = Mathf.PerlinNoise(px * 5 + 60, pz * 5 + 60) * .35f; fr = 1.5f; float pn = 1; for (int o = 0; o < 6; o++) { float n = 1 - Mathf.Abs(Mathf.PerlinNoise(40 + (px + wx) * fr + o * 9, 40 + (pz - wx) * fr) * 2 - 1); n *= n; rg += n * amp * pn; pn = Mathf.Clamp01(n * 1.7f); amp *= .46f; fr *= 2.0f; } float pr = Mathf.SmoothStep(0, 1, f * 1.15f); int k = i * R + j; v[k] = new Vector3(Mathf.Sin(a) * r, -48 + pr * (snow ? 10 + 150 * rg : 26 + 80 * rg), Mathf.Cos(a) * r); uv[k] = new Vector2(i / (float)A * 2700, f * 330 + v[k].y); col[k] = new Color(0, snow ? .9f : .35f, .5f, 1); }
            for (int i = 0; i < A; i++) for (int j = 0; j < R - 1; j++) { int a = i * R + j, d = a + R; t.AddRange(new[] { a, a + 1, d, a + 1, d + 1, d }); }
            var m = new Mesh { name = "Peaks" }; m.vertices = v; m.uv = uv; m.colors = col; m.SetTriangles(t, 0); m.RecalculateNormals(); m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); peaks.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var mr = peaks.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = snow ? Kit.I.peaksAlpine : Kit.I.peaksJungle; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------ streaming and drawing
        public void Tick(float s, Vector3 cam)
        {
            int cur = Mathf.FloorToInt(s / Course.Chunk); if (cur != shown) { shown = cur; for (int c = 0; c < Course.N; c++) placedAt[c] = -1; for (int n = Mathf.Max(Course.Base, cur - (look != Vector3.zero ? 2 : 1)); n <= cur + View; n++) { int c = Course.Mod(n); placedAt[c] = n; var f = Course.At(n); piece[c].transform.SetPositionAndRotation(f.p, Quaternion.Euler(0, f.yaw * Mathf.Rad2Deg, 0)); } for (int c = 0; c < Course.N; c++) if (piece[c].activeSelf != placedAt[c] >= 0) piece[c].SetActive(placedAt[c] >= 0); built = -999; }
            if (peaks) peaks.position = new Vector3(cam.x, cam.y * .85f, cam.z); if (Mathf.Abs(s - built) > 6) { built = s; Gather(s, cam); } Draw();
        }
        /// <summary>In the camp and at the start the camera looks back at the penguins, so things on that side must be drawn. Zero: look along the track.</summary>
        public void Look(Vector3 v) { v.y = 0; v = v.sqrMagnitude > .01f ? v.normalized : Vector3.zero; if ((v - look).sqrMagnitude > .03f) { look = v; shown = -1; built = -999; } } Vector3 look;
        void Gather(float s, Vector3 cam)
        {
            foreach (var q in batches.Values) q.m.Clear(); var kit = Kit.I; var fwd = look != Vector3.zero ? look : Course.Face(s) * Vector3.forward; var right = Vector3.Cross(Vector3.up, fwd);
            for (int o = look != Vector3.zero ? -2 : -1; o <= View; o++) // nearest first, so things hidden behind others cost nothing
            {
                if (shown + o < 0) continue; int c = Course.Mod(shown + o); if (placedAt[c] != shown + o) continue; var f = Course.At(placedAt[c]); var M = Matrix4x4.TRS(f.p, Quaternion.Euler(0, f.yaw * Mathf.Rad2Deg, 0), Vector3.one);
                foreach (var p in puts[c]) { var w = M.MultiplyPoint3x4(p.p); var d = w - cam; if (Vector3.Dot(d, fwd) < -9) continue; float l = d.magnitude; bool near = l < (quality == 0 ? NearDist * EaseNear[Ease] : NearDist) * Mathf.Clamp(p.m.lossyScale.x * kit.items[p.item].near.bounds.extents.y / 2.2f, quality == 0 && !kit.items[p.item].name.StartsWith("Ob_") ? .24f : .5f, 1.35f); if (!near && l > 75 && kit.items[p.item].near.bounds.size.y * p.m.lossyScale.x < 1.1f) continue; if (quality == 0 && l > 40 && kit.items[p.item].near.bounds.size.y < 1.1f) continue; if (quality == 0) { Light(p, M, d, l, near, fwd, right); continue; } int key = p.item * 4 + (near ? 2 : 0) + (int)p.b; if (!batches.TryGetValue(key, out var b)) { var it = kit.items[p.item]; batches[key] = b = new Batch { mesh = near ? it.near : it.far, mats = it.Mats(near, p.b), shadow = near && it.shadow ? ShadowCastingMode.On : ShadowCastingMode.Off }; } b.m.Add(M * p.m); }
            }
        }
        /// <summary>Weak phones: things beside the picture are skipped, only what is close enough to throw a visible shadow is drawn for shadows, and pines use the lighter model.</summary>
        void Light(Put p, Matrix4x4 M, Vector3 d, float l, bool near, Vector3 fwd, Vector3 right)
        {
            var it = Kit.I.items[p.item]; float size = p.m.lossyScale.x, x = Mathf.Abs(Vector3.Dot(d, right)), z = Vector3.Dot(d, fwd), r = Mathf.Max(it.near.bounds.extents.x, it.near.bounds.extents.z) * size; bool snow = p.b == Biome.Alpine;
            if (x < (z + 9) * 1.55f + r + 2) To(p.item * 16 + (near ? 2 : 0) + (int)p.b, near ? it.mid ? it.mid : it.near : it.far, it.Mats(near, p.b), ShadowCastingMode.Off).m.Add(M * p.m);
            if (it.shadow && l < EaseShade[Ease] + r) { To(p.item * 16 + 8 + (int)p.b, it.far, it.Mats(false, p.b), ShadowCastingMode.ShadowsOnly).m.Add(M * p.m); }
        }
        Batch To(int key, Mesh mesh, Material[] mats, ShadowCastingMode sh) { if (!batches.TryGetValue(key, out var b)) batches[key] = b = new Batch { mesh = mesh, mats = mats, shadow = sh }; return b; }
        void Draw()
        {
            if (NoProps) return; foreach (var b in batches.Values) { int n = b.m.Count; for (int o = 0; o < n; o += buf.Length) { int k = Mathf.Min(buf.Length, n - o); b.m.CopyTo(o, buf, 0, k); for (int i = 0; i < b.mats.Length; i++) { if (NoLeaves && b.mats[i].renderQueue > 2400) continue; var rp = new RenderParams(b.mats[i]) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000), receiveShadows = true, shadowCastingMode = b.shadow }; Graphics.RenderMeshInstanced(rp, b.mesh, i, buf, k); } } }
        }
        public void Moved() { shown = -1; built = -999; }
        /// <summary>Weak phones only: 0 full, 1 and 2 use the simple models and shadows from closer by. Changed while running, when frames come late.</summary>
        public static int Ease; static readonly float[] EaseNear = { 1, .68f, .42f }, EaseShade = { 34, 24, 15 };
        public string Stats() { int i = 0, t = 0, d = 0; foreach (var b in batches.Values) { i += b.m.Count; d += b.m.Count > 0 ? b.mats.Length : 0; t += b.m.Count * Tris(b.mesh); } var top = new List<Batch>(batches.Values); top.Sort((x, y) => (y.m.Count * Tris(y.mesh)).CompareTo(x.m.Count * Tris(x.mesh))); string s = ""; for (int k = 0; k < 14 && k < top.Count; k++) s += $" {top[k].mesh.name}{(top[k].shadow == ShadowCastingMode.ShadowsOnly ? "(shadow)" : "")} {top[k].m.Count}x{Tris(top[k].mesh)}"; return $"props {i}, instanced draws {d}, tris {t / 1000}k, most:{s}"; }
        static int Tris(Mesh m) { int n = 0; for (int k = 0; k < m.subMeshCount; k++) n += (int)m.GetIndexCount(k) / 3; return n; }
    }
}
