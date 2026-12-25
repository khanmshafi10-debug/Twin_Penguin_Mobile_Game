using System.Collections.Generic; using System.Threading.Tasks; using UnityEngine; using UnityEngine.Rendering;
namespace TwinPenguin
{
    /// <summary>Builds the course for the chosen map, keeps the pieces around the players alive and draws thousands of props with instancing.
    /// The heavy sums for a piece run on other processor cores (see Maker), so a long course does not make loading or running slower.</summary>
    public class World : MonoBehaviour
    {
        struct Put { public int item; public Biome b; public Matrix4x4 m; public Vector3 p; }
        class Raw { public string name; public Vector3[] v, n; public Vector2[] uv; public Color32[] c; public int[] t; public int mat; }     // mat: 0 snow, 1 jungle, 2 cold water, 3 jungle water
        class Done { public List<Put> puts; public List<Raw> raws; }
        class Piece { public int c; public Task<Done> task; public float began; public bool live; public GameObject go; public List<Put> puts; public readonly List<Mesh> meshes = new List<Mesh>(); }
        class Batch { public Mesh mesh; public Material[] mats; public ShadowCastingMode shadow; public readonly List<Matrix4x4> m = new List<Matrix4x4>(); }
        Piece[] piece; int[] placedAt; MapId map; bool one; Transform root; readonly Transform[] range = new Transform[2]; Transform peaks; int shown = -1; float built = -999; int quality = 2;
        readonly Dictionary<int, Batch> batches = new Dictionary<int, Batch>(); readonly Matrix4x4[] buf = new Matrix4x4[250];
        public static bool NoProps, NoLeaves; public int View = 6; public float NearDist = 46;
        public void Ground(bool on) { if (root) foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on; if (peaks) peaks.GetComponent<Renderer>().forceRenderingOff = !on; }

        /// <summary>Hides the whole course while the penguins are on the island, and brings it back.</summary>
        public void Show(bool on) { if (root) root.gameObject.SetActive(on); if (peaks) peaks.gameObject.SetActive(on); if (on) { Shader.SetGlobalFloat("_TPFar", View * Course.Chunk); Moved(); } }

        /// <summary>Snow or jungle at this place. Split map: two penguins have one world each; one penguin alone runs through both, changing inside the caves.</summary>
        public static Biome SideOf(MapId map, bool one, float u, float s)
        {
            if (map != MapId.Split) return map == MapId.Alpine ? Biome.Alpine : Biome.Jungle; if (!one) return u < 0 ? Biome.Jungle : Biome.Alpine;
            s = Course.Wrap(s); return s >= 1250 && s < 2500 ? Biome.Alpine : Biome.Jungle;
        }
        public Biome Side(float u, float s) => SideOf(map, one, u, s);
        public void SetQuality(int q) { quality = q; View = q == 0 ? 4 : q == 1 ? 5 : 6; Shader.SetGlobalFloat("_TPFar", View * Course.Chunk); NearDist = q == 0 ? 32 : q == 1 ? 34 : 52; built = -999; shown = -1; }

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        void OnDestroy() => Drop();
        void Drop() { if (piece != null) foreach (var p in piece) foreach (var m in p.meshes) Kill(m); piece = null; if (root) Kill(root.gameObject); root = null; }
        public void Build(MapId id, bool alone = false)
        {
            Course.Init(); Drop(); map = id; one = alone; root = new GameObject("Course").transform; root.SetParent(transform, false); piece = new Piece[Course.N]; placedAt = new int[Course.N]; Maker.Learn(Kit.I);
            for (int c = 0; c < Course.N; c++) { piece[c] = new Piece { c = c }; placedAt[c] = -1; }
            if (map == MapId.Split && one) Peaks(1300); Peaks(0); /* both kinds now, so nothing has to be made while running */ shown = -1; built = -999; clock = System.Diagnostics.Stopwatch.StartNew();
        }
        System.Diagnostics.Stopwatch clock; string took = "";
        /// <summary>For tests: size of the course in memory and how long it took to make.</summary>
        public string Weight() { long v = 0, t = 0; int n = 0; foreach (var p in piece) foreach (var m in p.meshes) { n++; v += m.vertexCount; t += m.GetIndexCount(0); } return $"course: {n} meshes, {v / 1000}k corners, about {(v * 36 + t * 2) / 1048576f:0.0} MB, {took}, clean-up {UnityEngine.Scripting.GarbageCollector.GCMode}"; }

        // ------------------------------------------------------------ pieces made on other cores
        static readonly int Crew = Mathf.Clamp(System.Environment.ProcessorCount / 2, 1, 4);
        void Begin(Piece p) { if (p.task != null) return; var id = map; bool alone = one; p.began = Time.realtimeSinceStartup; int c = p.c; Hush(); p.task = Task.Run(() => new Maker(id, alone).Make(c)); running.Add((p.task, p.began)); }
        // No memory clean-up while other cores make pieces: it would have to stop them half-way, and phone emulators and some laptops damage their work then. All pieces together leave about 15 MB, which is cleaned up right after.
        static readonly List<(Task t, float at)> running = new List<(Task, float)>(); static bool hush; static long had;
        static void Hush() { if (hush) return; hush = true; had = System.GC.GetTotalMemory(false); Clean(false); }
        static bool Full => hush && System.GC.GetTotalMemory(false) - had > 64 << 20;
        static void Clean(bool on)
        {
#if !UNITY_EDITOR
            UnityEngine.Scripting.GarbageCollector.GCMode = on ? UnityEngine.Scripting.GarbageCollector.Mode.Enabled : UnityEngine.Scripting.GarbageCollector.Mode.Disabled;
#endif
        }
        void Update() { if (!hush) return; for (int i = running.Count - 1; i >= 0; i--) if (running[i].t.IsCompleted || Time.realtimeSinceStartup - running[i].at > Late) running.RemoveAt(i); if (running.Count == 0) { hush = false; Clean(true); } }
        /// <summary>Gives the finished numbers to the graphics chip. Quick, runs on the main thread.</summary>
        void Finish(Piece p)
        {
            if (p.live) return; Begin(p); Done d = null; try { if (p.task.Wait(Mathf.Clamp((int)((p.began + Late - Time.realtimeSinceStartup) * 1000), 0, (int)(Late * 1000)))) d = p.task.Result; } catch (System.Exception e) { Debug.LogWarning("Piece " + p.c + ": " + e.Message); }
            if (!Whole(d)) { Remade++; Debug.LogWarning("Piece " + p.c + " made again" + Sizes(d)); d = new Maker(map, one).Make(p.c); } p.puts = d.puts; p.task = null; var k = Kit.I; p.go = new GameObject("Piece" + p.c); p.go.transform.SetParent(root, false); p.go.SetActive(false);
            foreach (var r in d.raws)
            {
                var g = new GameObject(r.name); g.transform.SetParent(p.go.transform, false); var m = new Mesh { name = r.name + p.c }; m.vertices = r.v; if (r.n != null) m.normals = r.n; m.uv = r.uv; m.colors32 = r.c; m.triangles = r.t; m.RecalculateBounds(); m.UploadMeshData(Application.isPlaying); p.meshes.Add(m);
                g.AddComponent<MeshFilter>().sharedMesh = m; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = r.mat == 0 ? k.terrainAlpine : r.mat == 1 ? k.terrainJungle : r.mat == 2 ? k.waterAlpine : k.waterJungle; q.shadowCastingMode = r.mat > 1 ? ShadowCastingMode.Off : r.name == "Cave" ? ShadowCastingMode.TwoSided : ShadowCastingMode.On; q.lightProbeUsage = LightProbeUsage.Off;
            }
            p.live = true;
        }
        /// <summary>A piece takes some milliseconds. After this many seconds nobody waits for the other core any more.</summary>
        const float Late = 2.5f;
        /// <summary>How often a piece came back late or damaged from another core and was made again here. Should stay 0.</summary>
        public static int Remade;
        static bool Whole(Done p)
        {
            if (p == null || p.raws == null || p.puts == null || p.raws.Count < 2) return false;
            foreach (var r in p.raws) { if (r == null || r.v == null || r.uv == null || r.c == null || r.t == null) return false; int n = r.v.Length; if (n == 0 || r.uv.Length != n || r.c.Length != n || r.n != null && r.n.Length != n || r.t.Length % 3 != 0) return false; foreach (int i in r.t) if ((uint)i >= (uint)n) return false; }
            return true;
        }
        static string Sizes(Done p) { string s = ""; if (p?.raws != null) foreach (var r in p.raws) s += r == null ? " null" : $" {r.name} v{r.v?.Length} n{r.n?.Length} uv{r.uv?.Length} c{r.c?.Length} t{r.t?.Length}"; return s; }
        /// <summary>For tests: makes every piece again and again, first on this core, then on several at once, and compares each number with the first result. The plain sums at the start share nothing at all: if those differ, the machine itself counts wrong.</summary>
        public static System.Collections.IEnumerator Stress(float secs, int crew)
        {
            static ulong Sum(Done p)
            {
                ulong h = 1469598103934665603; void I(int x) { h = (h ^ (uint)x) * 1099511628211; } void F(float x) => I(System.BitConverter.SingleToInt32Bits(x));
                foreach (var r in p.raws) { I(r.v.Length); I(r.t.Length); foreach (var q in r.v) { F(q.x); F(q.y); F(q.z); } if (r.n != null) foreach (var q in r.n) { F(q.x); F(q.y); F(q.z); } foreach (var q in r.uv) { F(q.x); F(q.y); } foreach (var q in r.c) I(q.r | q.g << 8 | q.b << 16 | q.a << 24); foreach (int q in r.t) I(q); }
                I(p.puts.Count); foreach (var q in p.puts) { I(q.item); F(q.p.x); F(q.p.z); F(q.m.m00); F(q.m.m12); } return h;
            }
            static float Plain() { float a = 1.37f, b = .21f, c = 0; for (int i = 0; i < 60000; i++) { a = a * 1.0003f + b; b = b * .9991f - a * .0007f; if (a > 50 || a < -50) a *= .01f; c = c * .5f + Mathf.Sqrt(a * a + b * b + 1) * Mathf.Sin(b); } return c; }
            Course.Init(); Maker.Learn(Kit.I); var kind = new[] { (MapId.Alpine, false), (MapId.Jungle, false), (MapId.Split, false), (MapId.Split, true) }; var want = new ulong[4, Course.N];
            { int n = 0, bad = 0; float w = Plain(), end = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < end) { for (int i = 0; i < 8; i++) { n++; if (Plain() != w) bad++; } yield return null; } Debug.Log($"TEST pieces plain sums only: {n}, wrong {bad}"); }
            for (int k = 0; k < 4; k++) { for (int c = 0; c < Course.N; c++) want[k, c] = Sum(new Maker(kind[k].Item1, kind[k].Item2).Make(c)); yield return null; }
            for (int turn = 0; turn < 3; turn++)
            {
                int n = 0, bad = 0, torn = 0, err = 0, stuck = 0, next = 0; string first = ""; float end = Time.realtimeSinceStartup + secs; if (turn == 2) UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Disabled; var job = new List<(Task<Done> t, int k, int c, float at)>();
                void Judge(Done d, int k, int c) { n++; if (!Whole(d)) { torn++; if (first == "") first = " first: " + Sizes(d); } else if (Sum(d) != want[k, c]) { bad++; if (first == "") first = " first: other numbers in piece " + c; } }
                while (Time.realtimeSinceStartup < end && (turn < 2 || n < 500) || job.Count > 0)
                {
                    bool more = Time.realtimeSinceStartup < end && (turn < 2 || n < 500);
                    if (turn == 0) { for (int i = 0; i < 4 && more; i++) { int k = next / Course.N % 4, c = next % Course.N; next++; Judge(new Maker(kind[k].Item1, kind[k].Item2).Make(c), k, c); } yield return null; continue; }
                    while (more && job.Count < crew) { int k = next / Course.N % 4, c = next % Course.N; next++; var mk = new Maker(kind[k].Item1, kind[k].Item2); job.Add((Task.Run(() => mk.Make(c)), k, c, Time.realtimeSinceStartup)); }
                    for (int i = job.Count - 1; i >= 0; i--) { var j = job[i]; if (!j.t.IsCompleted) { if (Time.realtimeSinceStartup - j.at > 5) { stuck++; job.RemoveAt(i); } continue; } job.RemoveAt(i); if (j.t.IsFaulted) { n++; err++; if (first == "") first = " first: " + j.t.Exception.InnerException.Message; } else Judge(j.t.Result, j.k, j.c); }
                    yield return null;
                }
                UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Enabled; Debug.Log($"TEST pieces {(turn == 0 ? "one core" : turn == 1 ? crew + " cores" : crew + " cores, no clean-up")}: made {n}, wrong size {torn}, wrong numbers {bad}, errors {err}, stuck {stuck}{first}"); System.GC.Collect(); yield return null;
            }
            Debug.Log("TEST device pieces done");
        }
        /// <summary>Set behind a loading screen: nothing moves there, so many pieces may be handed over per frame.</summary>
        public bool hurry; readonly System.Diagnostics.Stopwatch pumpT = new System.Diagnostics.Stopwatch();
        /// <summary>Prepares what comes next while the game is running: a few pieces at a time, one hand-over per frame.</summary>
        void Pump(int cur)
        {
            pumpT.Restart(); int busy = 0; bool gave = false; for (int o = 0; o < Course.N; o++) { var p = piece[Course.Mod(cur + o)]; if (p.live) continue; if (p.task == null) { if (busy >= Crew || Full) return; Begin(p); busy++; } else if (p.task.IsCompleted || Time.realtimeSinceStartup - p.began > Late) { if (!gave) { gave = !hurry || pumpT.ElapsedMilliseconds > 14; Finish(p); } } else busy++; }
        }
        /// <summary>How much of the whole course is made, 0 to 1.</summary>
        public float Part { get { if (piece == null) return 0; int n = 0; foreach (var p in piece) if (p.live) n++; return n / (float)piece.Length; } }
        public bool AllReady { get { foreach (var p in piece) if (!p.live) return false; return true; } }

        // ------------------------------------------------------------ far mountains
        void Peaks(float s)
        {
            bool snow = map == MapId.Alpine || map == MapId.Split && (!one || Side(0, s) == Biome.Alpine); int kind = snow ? 1 : 0; if (peaks && peaks == range[kind]) return; if (peaks) peaks.gameObject.SetActive(false); if (range[kind]) { peaks = range[kind]; peaks.gameObject.SetActive(true); return; }
            peaks = range[kind] = new GameObject("Peaks").transform; peaks.SetParent(transform, false); const int A = 420, R = 22; var v = new Vector3[(A + 1) * R]; var uv = new Vector2[v.Length]; var col = new Color[v.Length]; var t = new List<int>();
            for (int i = 0; i <= A; i++) for (int j = 0; j < R; j++)
                { float a = (i % A) / (float)A * Mathf.PI * 2, f = j / (R - 1f), r = 420 + 330 * f, rg = 0, amp = 1, fr = 7; float px = Mathf.Cos(a) * (1 + f * .8f), pz = Mathf.Sin(a) * (1 + f * .8f), wx = Mathf.PerlinNoise(px * 5 + 60, pz * 5 + 60) * .35f; fr = 1.5f; float pn = 1; for (int o = 0; o < 6; o++) { float n = 1 - Mathf.Abs(Mathf.PerlinNoise(40 + (px + wx) * fr + o * 9, 40 + (pz - wx) * fr) * 2 - 1); n *= n; rg += n * amp * pn; pn = Mathf.Clamp01(n * 1.7f); amp *= .46f; fr *= 2.0f; } float pr = Mathf.SmoothStep(0, 1, f * 1.15f); int k = i * R + j; v[k] = new Vector3(Mathf.Sin(a) * r, -48 + pr * (snow ? 10 + 150 * rg : 26 + 80 * rg), Mathf.Cos(a) * r); uv[k] = new Vector2(i / (float)A * 2700, f * 330 + v[k].y); col[k] = new Color(0, snow ? .9f : .35f, 1, 1); }
            for (int i = 0; i < A; i++) for (int j = 0; j < R - 1; j++) { int a = i * R + j, d = a + R; t.AddRange(new[] { a, a + 1, d, a + 1, d + 1, d }); }
            var m = new Mesh { name = "Peaks" }; m.vertices = v; m.uv = uv; m.colors = col; m.SetTriangles(t, 0); m.RecalculateNormals(); m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); peaks.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var mr = peaks.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = snow ? Kit.I.peaksAlpine : Kit.I.peaksJungle; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------ streaming and drawing
        public void Tick(float s, Vector3 cam)
        {
            int cur = Mathf.FloorToInt(s / Course.Chunk);
            if (cur != shown)
            {
                shown = cur; int from = Mathf.Max(Course.Base, cur - (look != Vector3.zero ? 2 : 1)); for (int c = 0; c < Course.N; c++) placedAt[c] = -1; for (int n = from; n <= cur + View; n++) Begin(piece[Course.Mod(n)]);
                for (int n = from; n <= cur + View; n++) { int c = Course.Mod(n); Finish(piece[c]); placedAt[c] = n; var f = Course.At(n); piece[c].go.transform.SetPositionAndRotation(f.p, Quaternion.Euler(0, f.yaw * Mathf.Rad2Deg, 0)); }
                for (int c = 0; c < Course.N; c++) { var g = piece[c].go; if (g && g.activeSelf != placedAt[c] >= 0) g.SetActive(placedAt[c] >= 0); } built = -999;
            }
            Pump(cur); if (clock != null) { if (took == "" || !took.StartsWith("start")) took = $"start {clock.ElapsedMilliseconds} ms"; if (AllReady) { took += $", all {clock.ElapsedMilliseconds} ms"; clock = null; } } Peaks(s); if (peaks) peaks.position = new Vector3(cam.x, cam.y * .85f, cam.z); if (Mathf.Abs(s - built) > 6) { built = s; Gather(s, cam); } Draw();
        }
        /// <summary>In the camp and at the start the camera looks back at the penguins, so things on that side must be drawn. Zero: look along the track.</summary>
        public void Look(Vector3 v) { v.y = 0; v = v.sqrMagnitude > .01f ? v.normalized : Vector3.zero; if ((v - look).sqrMagnitude > .03f) { look = v; shown = -1; built = -999; } } Vector3 look;
        void Gather(float s, Vector3 cam)
        {
            foreach (var q in batches.Values) q.m.Clear(); var kit = Kit.I; var fwd = look != Vector3.zero ? look : Course.Face(s) * Vector3.forward; var right = Vector3.Cross(Vector3.up, fwd);
            for (int o = look != Vector3.zero ? -2 : -1; o <= View; o++) // nearest first, so things hidden behind others cost nothing
            {
                if (shown + o < Course.Base) continue; int c = Course.Mod(shown + o); if (placedAt[c] != shown + o) continue; var f = Course.At(placedAt[c]); var M = Matrix4x4.TRS(f.p, Quaternion.Euler(0, f.yaw * Mathf.Rad2Deg, 0), Vector3.one);
                foreach (var p in piece[c].puts) { var w = M.MultiplyPoint3x4(p.p); var d = w - cam; if (Vector3.Dot(d, fwd) < -9) continue; float l = d.magnitude; bool near = l < (quality == 0 ? NearDist * EaseNear[Ease] : NearDist) * Mathf.Clamp(p.m.lossyScale.x * kit.items[p.item].near.bounds.extents.y / 2.2f, quality == 0 && !kit.items[p.item].name.StartsWith("Ob_") ? .24f : .5f, 1.35f); if (!near && l > 75 && kit.items[p.item].near.bounds.size.y * p.m.lossyScale.x < 1.1f) continue; if (quality == 0 && l > 40 && kit.items[p.item].near.bounds.size.y < 1.1f) continue; if (quality == 0) { Light(p, M, d, l, near, fwd, right); continue; } int key = p.item * 4 + (near ? 2 : 0) + (int)p.b; if (!batches.TryGetValue(key, out var b)) { var it = kit.items[p.item]; batches[key] = b = new Batch { mesh = near ? it.near : it.far, mats = it.Mats(near, p.b), shadow = near && it.shadow ? ShadowCastingMode.On : ShadowCastingMode.Off }; } b.m.Add(M * p.m); }
            }
        }
        /// <summary>Weak phones: things beside the picture are skipped, only what is close enough to throw a visible shadow is drawn for shadows, and pines use the lighter model.</summary>
        void Light(Put p, Matrix4x4 M, Vector3 d, float l, bool near, Vector3 fwd, Vector3 right)
        {
            var it = Kit.I.items[p.item]; float size = p.m.lossyScale.x, x = Mathf.Abs(Vector3.Dot(d, right)), z = Vector3.Dot(d, fwd), r = Mathf.Max(it.near.bounds.extents.x, it.near.bounds.extents.z) * size;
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
        public int Triangles { get { int t = 0; foreach (var b in batches.Values) t += b.m.Count * Tris(b.mesh); return t; } }
        static int Tris(Mesh m) { int n = 0; for (int k = 0; k < m.subMeshCount; k++) n += (int)m.GetIndexCount(k) / 3; return n; }

        // ================================================================= works out one 50 m piece; uses no Unity objects, so it can run on any core
        class Maker
        {
            static readonly float[] U = { 0, 1.1f, 2.2f, 3.3f, 4.4f, 5.4f, 6.0f, 6.7f, 7.5f, 8.4f, 9.5f, 10.8f, 12.3f, 14.2f, 16.5f, 19.2f, 22.5f, 26.5f, 31, 37, 44, 53, 64, 80, 104, 140 };
            static Dictionary<string, int> ids; static float[] wide;
            public static void Learn(Kit k) { if (ids != null && ids.Count == k.items.Count) return; var d = new Dictionary<string, int>(); wide = new float[k.items.Count]; for (int i = 0; i < k.items.Count; i++) { d[k.items[i].name] = i; wide[i] = k.items[i].near.bounds.extents.x; } ids = d; }

            readonly MapId map; readonly bool one; int c; float cs; List<Put> puts; System.Random rnd; bool cave;
            public Maker(MapId map, bool one) { this.map = map; this.one = one; }
            public Done Make(int piece)
            {
                c = piece; cs = c * Course.Chunk; puts = new List<Put>(260); var raws = new List<Raw>(5); cave = Course.InCave(cs + 25);
                foreach (int sd in new[] { -1, 1 })
                {
                    var b = SideOf(map, one, sd, cs + 25); int from = puts.Count; rnd = new System.Random(c * 97 + (sd > 0 ? 13 : 0) + (b == Biome.Jungle ? 5000 : 0)); if (cave) Inside(sd, b); else Scatter(sd, b); raws.Add(Ground(sd, b, from)); int k = b == Biome.Alpine ? 2 : 3;
                    foreach (var q in Course.Rivers) if (cs + 50 > q.a - 12 && cs < q.b + 12) raws.Add(Water(sd, b, k, new[] { 0, 3, 6, 9, 11, 12.5f, 14, 16f }, Course.WaterY, q.a - 8, q.b + 6));
                    foreach (var z in Course.Zones) if (z.kind == Place.Lake && cs + 50 > z.from - 8 && cs < z.to + 8) raws.Add(Water(sd, b, k, new[] { 5.4f, 6.6f, 8, 10, 14, 20, 28, 36, 46 }, Course.WaterY - .12f, z.from - 8, z.to + 8));
                    foreach (var q in Course.Flights) if (cs + 50 > q.a && cs < q.b) raws.Add(Water(sd, b, k, new[] { 0f, 5, 10, 16, 22, 28 }, Course.ValleyY, q.a - 2, q.b + 4));
                }
                if (cave) { var b = SideOf(map, one, 0, cs + 25); if (map == MapId.Split && !one) { raws.Add(Cave(Biome.Jungle, 0, Course.Arc / 2)); raws.Add(Cave(Biome.Alpine, Course.Arc / 2, Course.Arc)); } else raws.Add(Cave(b, 0, Course.Arc)); }
                puts.Sort((x, y) => x.p.z.CompareTo(y.p.z)); return new Done { puts = puts, raws = raws };
            }

            // -------------------------------------------------------- ground mesh for one side
            Raw Ground(int sd, Biome b, int from)
            {
                int R = Course.Chunk + 1, K = U.Length; var v = new Vector3[R * K]; var uv = new Vector2[R * K]; var col = new Color32[R * K]; var shade = new float[R * K]; var hh = new float[R + 2, K]; float s0 = cs;
                for (int i = -1; i <= R; i++) for (int j = 0; j < K; j++) hh[i + 1, j] = Course.Height(s0 + i, sd * U[j], b);
                for (int i = 0; i < R; i++)
                {
                    float arc = 0, deep = 0; if (cave) foreach (var q in Course.Caves) deep = Mathf.Max(deep, Mathf.InverseLerp(q.a, q.a + 5, s0 + i) * Mathf.InverseLerp(q.b, q.b - 5, s0 + i));
                    for (int j = 0; j < K; j++)
                    {
                        int k = i * K + j; float h = hh[i + 1, j]; if (j > 0) arc += Mathf.Sqrt((U[j] - U[j - 1]) * (U[j] - U[j - 1]) + (h - hh[i + 1, j - 1]) * (h - hh[i + 1, j - 1]));
                        v[k] = Course.Local(c, i, sd * U[j], h); uv[k] = new Vector2(sd * arc, s0 + i);
                        float sl = j > 0 && j < K - 1 ? Mathf.Abs(hh[i + 1, j + 1] - hh[i + 1, j - 1]) / (U[j + 1] - U[j - 1]) : 0, ss = Mathf.Abs(hh[i + 2, j] - hh[i, j]) / 2, st = Mathf.Max(sl, ss); float avg = (hh[i + 2, j] + hh[i, j] + hh[i + 1, Mathf.Max(0, j - 1)] + hh[i + 1, Mathf.Min(K - 1, j + 1)]) / 4;
                        float n = Course.Noise(s0 + i, sd * U[j], 6.25f, 21) * .5f + .5f, path = Mathf.SmoothStep(1, 0, (U[j] - 4.9f + n * .5f) / 1.1f); float rock = Mathf.SmoothStep(0, 1, (st - (b == Biome.Alpine ? .72f : .95f) + n * .25f) / .55f); bool valley = h < -10 && Course.InFlight(s0 + i); if (h < -3) rock = valley ? rock * .8f : 1;
                        float ao = Mathf.Clamp(1 - (avg - h) * .85f, .45f, 1.05f); if (h < -1.5f && !valley) ao *= Mathf.Lerp(1, .38f, Mathf.InverseLerp(-1.5f, -24, h)); float open = 1;
                        if (deep > 0 && U[j] < 9) { float g = Course.GlowLight(s0 + i, sd * U[j], h); ao = Mathf.Lerp(ao, Mathf.Min(ao, 1) * (.34f + .66f * g), deep); rock = Mathf.Lerp(rock, Mathf.Max(rock, 1 - path), deep); open = 1 - deep; }
                        col[k] = new Color(path, rock, open, 0); shade[k] = ao;           // blue: how much sun can reach it (0 inside a cave)
                    }
                }
                for (int q = from; q < puts.Count; q++)            // soft contact shade under every prop
                {
                    float r = Mathf.Clamp(puts[q].m.lossyScale.x * (wide[puts[q].item] + .1f), .3f, 2.6f); var p = puts[q].p; float r2 = r * r * 1.5f, far = Mathf.Sqrt(r2 * 4) + 1.5f; int i0 = Mathf.Clamp((int)(p.z - far - 14), 0, R - 1);
                    for (int i = i0; i < R; i++) { int row = i * K; if (v[row].z > p.z + far + 60) break; for (int k = row; k < row + K; k++) { float dx = v[k].x - p.x, dz = v[k].z - p.z, d2 = dx * dx + dz * dz; if (d2 < r2 * 4) shade[k] *= 1 - .48f * Mathf.Exp(-d2 / r2); } }
                }
                for (int k = 0; k < col.Length; k++) col[k].a = (byte)Mathf.RoundToInt(Mathf.Clamp01(shade[k]) * 255);
                var t = new int[(R - 1) * (K - 1) * 6]; int w = 0;
                for (int i = 0; i < R - 1; i++) for (int j = 0; j < K - 1; j++) { int a = i * K + j, d = a + K; if (sd > 0) { t[w++] = a; t[w++] = d; t[w++] = a + 1; t[w++] = a + 1; t[w++] = d; t[w++] = d + 1; } else { t[w++] = a; t[w++] = a + 1; t[w++] = d; t[w++] = a + 1; t[w++] = d + 1; t[w++] = d; } }
                var nor = new Vector3[v.Length];                  // normals from the height field, so neighbours match exactly
                for (int i = 0; i < R; i++) { float yaw = Course.LocalYaw(c, i); var rt = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); var fw = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); for (int j = 0; j < K; j++) { int j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(K - 1, j + 1); float du = (hh[i + 1, j1] - hh[i + 1, j0]) / (U[j1] - U[j0]) * sd, ds = (hh[i + 2, j] - hh[i, j]) / 2; if (j == 0) du = 0; nor[i * K + j] = (Vector3.up - rt * du - fw * ds).normalized; } }
                return new Raw { name = sd < 0 ? "Left" : "Right", v = v, n = nor, uv = uv, c = col, t = t, mat = (int)b };
            }
            Raw Water(int sd, Biome b, int mat, float[] W, float y, float s0, float s1)
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color32>(); var t = new List<int>(); int rows = Course.Chunk / 2 + 1, K = W.Length;
                for (int i = 0; i < rows; i++) for (int j = 0; j < K; j++) { float s = cs + i * 2, d = y - Course.Height(s, sd * W[j], b); v.Add(Course.Local(c, i * 2, sd * W[j], y)); uv.Add(new Vector2(sd * W[j], s)); col.Add(new Color(Mathf.Clamp01(d / 1.6f), 0, 0, Mathf.Clamp01(d * 3 + .6f))); }
                for (int i = 0; i < rows - 1; i++) { float s = cs + i * 2; if (s < s0 || s > s1) continue; for (int j = 0; j < K - 1; j++) { int a = i * K + j, d = a + K; if (sd > 0) t.AddRange(new[] { a, d, a + 1, a + 1, d, d + 1 }); else t.AddRange(new[] { a, a + 1, d, a + 1, d + 1, d }); } }
                return new Raw { name = "Water", v = v.ToArray(), uv = uv.ToArray(), c = col.ToArray(), t = t.ToArray(), mat = mat };
            }
            /// <summary>Walls and roof of a cave, seen from inside, with a rock face around both mouths.</summary>
            Raw Cave(Biome b, int k0, int k1)
            {
                int K = k1 - k0 + 1, R = Course.Chunk + 1; var v = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color32>(); var t = new List<int>();
                Vector2 Wall(float s, int j) => Course.CaveWall(s, Mathf.PI * (j + k0) / Course.Arc);
                for (int i = 0; i < R; i++)
                {
                    float s = cs + i, yaw = Course.LocalYaw(c, i), arc = 0; var rt = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); float deep = 0; foreach (var q in Course.Caves) deep = Mathf.Max(deep, Mathf.InverseLerp(q.a - .5f, q.a + 5, s) * Mathf.InverseLerp(q.b + .5f, q.b - 5, s));
                    for (int j = 0; j < K; j++)
                    {
                        var p = Wall(s, j); var q0 = Wall(s, j - 1); var q1 = Wall(s, j + 1); arc = Mathf.PI * (j + k0) / Course.Arc * 7.4f; var d = (q1 - q0).normalized; v.Add(Course.Local(c, i, p.x, p.y)); nn.Add((rt * d.y - Vector3.up * d.x).normalized); uv.Add(new Vector2(arc, s));
                        float g = Course.GlowLight(s, p.x, p.y); col.Add(new Color(0, 1, 1 - deep, .30f + .70f * g));
                    }
                }
                void Quads(int at, int rows, bool flip) { for (int i = 0; i < rows - 1; i++) for (int j = 0; j < K - 1; j++) { int a = at + i * K + j, d = a + K; if (flip) t.AddRange(new[] { a, d, a + 1, a + 1, d, d + 1 }); else t.AddRange(new[] { a, a + 1, d, a + 1, d + 1, d }); } }
                Quads(0, R, false);
                foreach (var q in Course.Caves) for (int end = 0; end < 2; end++)
                    {
                        float s = end == 0 ? q.a : q.b, lt = s - cs; if (lt < 0 || lt > 50 || end == 0 && lt == 50 || end == 1 && lt == 0) continue; int at = v.Count; float yaw = Course.LocalYaw(c, lt); var fw = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * (end == 0 ? -1 : 1);
                        for (int r = 0; r < 5; r++) for (int j = 0; j < K; j++) { var p = Wall(s, j); float f = r / 4f, an = Mathf.PI * (j + k0) / Course.Arc, big = 1 + f * 1.75f + (r > 0 ? .16f * Course.Noise(s, (j + k0) * 24f / Course.Arc * 1.7f + r * 5.3f, 5, 61) : 0); var w = new Vector2(p.x * big, p.y * (1 + (big - 1) * .80f)); v.Add(Course.Local(c, lt, w.x, w.y) + fw * (Mathf.Sin(f * Mathf.PI) * 1.5f - f * f * 2.2f)); nn.Add((fw + Vector3.up * .25f * f).normalized); uv.Add(w); col.Add(new Color(0, 1, r == 0 ? .5f : 1, r == 0 ? .5f : .95f)); }
                        Quads(at, 5, end == 0);
                    }
                return new Raw { name = "Cave", v = v.ToArray(), n = nn.ToArray(), uv = uv.ToArray(), c = col.ToArray(), t = t.ToArray(), mat = (int)b };
            }

            // -------------------------------------------------------- props
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            void Add(string n, Biome b, float t, float u, float yaw, float sc, float sink = 0, float tilt = 0, float hy = float.NaN) { float s = cs + t, h = float.IsNaN(hy) ? Course.Height(s, u, b) : hy; var p = Course.Local(c, t, u, h - sink); puts.Add(new Put { item = ids[n], b = b, p = p, m = Matrix4x4.TRS(p, Quaternion.Euler(Rf(-tilt, tilt), Course.LocalYaw(c, t) * Mathf.Rad2Deg + yaw, Rf(-tilt, tilt)), Vector3.one * sc) }); }
            bool Steep(float t, float u, Biome b, float lim, float low = -2.5f) { float s = cs + t; float h = Course.Height(s, u, b); return h < low || Mathf.Abs(Course.Height(s, u + 1, b) - Course.Height(s, u - 1, b)) > lim * 2 || Mathf.Abs(Course.Height(s + 1, u, b) - Course.Height(s - 1, u, b)) > lim * 2; }
            Place Kind(float t) => Course.Kind(cs + t);
            void Many(int sd, Biome b, string[] n, int cnt, float u0, float u1, float s0, float s1, float lim, float sink, float tilt, float bias = 1.6f)
            {
                for (int i = 0; i < cnt; i++) for (int tr = 0; tr < 4; tr++)
                    {
                        float t = Rf(0, Course.Chunk), u = u0 + (u1 - u0) * Mathf.Pow(Rf(0, 1), bias), s = cs + t; if (u < 14 && (Course.InRiver(s + 8) || Course.InRiver(s - 8))) continue; if (Course.InCave(s) || Course.InCave(s + 5) || Course.InCave(s - 5)) continue; if (Kind(t) == Place.Lake && Course.Height(s, sd * u, b) < -.3f) continue; if (u < 12) { var q = Course.Chasm(s); if (Course.Win(s, q.a - 4, q.b + 4, 1) > 0) continue; }
                        if (Steep(t, sd * u, b, lim)) continue; float k = Rf(s0, s1); Add(n[rnd.Next(n.Length)], b, t, sd * u, Rf(0, 360), k, sink * k, tilt); break;
                    }
            }
            static readonly string[] Rocks = { "RockA", "RockB", "RockC", "RockD", "RockE", "RockF", "RockG" }, Big = { "Boulder", "RockA", "RockD", "RockF" }, Pines = { "PineA", "PineB", "PineC", "PineA" }, Trees = { "JTreeA", "JTreeB", "JTreeB", "PalmA", "PalmB" }, Fern = { "FernA", "FernB", "FernA", "Sorrel" }, Low = { "Stump", "Ob_Log" }, JLow = { "Stump", "Roots", "Ob_Log" }, IceOnly = { "Ob_Ice" };
            static int NearTrees(Place k, bool snow)
            {
                switch (k) { case Place.Forest: return snow ? 13 : 9; case Place.Woods: return snow ? 13 : 9; case Place.River: return snow ? 8 : 6; case Place.Village: return 5; case Place.Canyon: return snow ? 5 : 4; case Place.Slopes: return 4; case Place.Causeway: return 2; case Place.Lake: return 4; case Place.Camp: case Place.Festival: return 5; default: return snow ? 7 : 5; }
            }
            /// <summary>Things that stand beside the track, by the kind of place. Runs once per side.</summary>
            void Scatter(int sd, Biome b)
            {
                var z = Course.Kind(cs + 25); bool snow = b == Biome.Alpine, open = z == Place.Slopes, houses = z == Place.Village;
                if (snow)
                {
                    Many(sd, b, Pines, NearTrees(z, true), 9.5f, 30, .75f, 1.25f, .75f, .15f, 3); Many(sd, b, Pines, open ? 9 : z == Place.Lake || z == Place.Causeway ? 11 : 17, 24, 61, .9f, 1.5f, .9f, .2f, 3, 1);
                    Many(sd, b, Rocks, 7, 6.6f, 16, .5f, 1.5f, 1.4f, .10f, 14); Many(sd, b, Big, 4, 11, 40, 1.6f, 4.2f, 2.2f, .14f, 18); if (z != Place.Canyon) Many(sd, b, Low, 2, 7.2f, 14, .8f, 1.3f, .6f, .05f, 5);
                    if (z == Place.Canyon) Many(sd, b, IceOnly, 9, 6.7f, 10.5f, .8f, 2.3f, 2.6f, .15f, 14, 1); if (z == Place.River) Many(sd, b, Rocks, 9, 9.5f, 14, 1, 2.4f, 1.5f, .2f, 16);
                }
                else
                {
                    Many(sd, b, Trees, NearTrees(z, false), 9.6f, 28, .7f, 1.1f, .9f, .2f, 4); Many(sd, b, Trees, z == Place.Lake || z == Place.Causeway ? 9 : 13, 22, 60, .85f, 1.35f, 1.3f, .3f, 5, 1);
                    Many(sd, b, Fern, 58, 5.7f, 11.5f, 1.2f, 2.8f, .9f, .03f, 9, 1.25f); Many(sd, b, Fern, 40, 10, 26, 2.2f, 4.6f, 1.2f, .04f, 10, 1); Many(sd, b, Rocks, 8, 6.6f, 16, .6f, 1.8f, 1.5f, .12f, 14); Many(sd, b, Big, 4, 11, 38, 1.6f, 4, 2.4f, .15f, 16); Many(sd, b, JLow, 4, 7.4f, 15, .8f, 1.3f, .8f, .06f, 5);
                }
                float inward = sd > 0 ? -1 : 1;
                switch (z)
                {
                    case Place.Village:
                    case Place.Slopes:
                        if (snow)
                        {
                            if (houses || c % 2 == 0) Add("Chalet", b, Rf(14, 34), sd * (houses ? 14.5f : 18), sd > 0 ? 90 + Rf(-14, 14) : -90 + Rf(-14, 14), 1, .25f); Fences(sd, b); Lanterns(sd, b);
                            if (open && sd > 0) { Add("Pylon", b, 25, 12.5f, 0, 1, .1f); for (float t = 5; t < 50; t += 12.5f) foreach (float o in new[] { -2.2f, 2.2f }) Add("Chair", b, t + o, 12.5f + o, o > 0 ? 0 : 180, 1, 0, 0, Course.Height(cs + 25, 12.5f, b) + 8.45f - .9f * Mathf.Sin((t % 50) / 50 * Mathf.PI)); }
                            if (open && sd < 0 && c % 3 == 1) Add("Windmill", b, 26, -21, -70, 1, .4f); if (houses && rnd.Next(2) == 0) Add("Ob_Snowman", b, Rf(38, 46), sd * 8.6f, inward * 70, 1.1f, .05f, 2); if (c == 0) Add("Sign", b, 12, sd * 6.0f, 180, 1);
                        }
                        else { Add("RuinWall", b, Rf(6, 18), sd * 8.3f, 90 + Rf(-12, 12), 1.15f, .1f, 2); Add("RuinWall", b, Rf(28, 44), sd * 9.5f, 90 + Rf(-20, 20), 1.3f, .1f, 2); for (float t = 4; t < 50; t += 12.5f) if (rnd.Next(5) > 0) Add("Pillar", b, t, sd * 7.0f, Rf(0, 90), Rf(.8f, 1.05f), .1f, 2.5f); if (houses || c % 2 == 0) Add("Ob_Totem", b, 21, sd * 7.6f, inward * 60 + 180, 1.5f, .1f, 2); if (sd < 0 && map != MapId.Split) Add("RuinArch", b, 45, 0, 0, 1.08f, .2f, 0, 0); }
                        break;
                    case Place.Canyon:
                        if (snow) { if (c % 2 == 0) Add("Statue", b, 25, sd * 5.95f, sd > 0 ? -115 : 115, 1.25f, 0, 0, 0); } else { for (float t = 6.25f; t < 50; t += 12.5f) Add("Pillar", b, t, sd * 6.05f, Rf(0, 90), Rf(.95f, 1.15f), .15f, 1.5f, 0); Add("Statue", b, 25, sd * 5.95f, sd > 0 ? -108 : 108, 1.25f, 0, 0, 0); if (sd < 0 && map != MapId.Split) Add("RuinArch", b, 37.5f, 0, 0, 1.08f, .2f, 0, 0); }
                        break;
                    case Place.Ridge: case Place.RidgeB: if (snow) for (float t = 12; t < 50; t += 24) Add("Statue", b, t, sd * 5.95f, sd > 0 ? -100 : 100, 1.05f, 0, 0, 0); else Add("Statue", b, 25, sd * 5.95f, sd > 0 ? -108 : 108, 1.25f, 0, 0, 0); break;
                    case Place.Forest: case Place.Woods: Lanterns(sd, b); if (c % 2 == 0 && sd > 0) { Add("Campfire", b, 30, 10.5f, 0, 1, .05f); Add(snow ? "Tent" : "TentGreen", b, 26, 13.2f, -60, 1, .1f); } break;
                    case Place.Causeway: for (float t = 2; t < 50; t += 4) Add("Fence", b, t, sd * 6.0f, 90, 1, 0, 1, .02f); for (float t = 12.5f; t < 50; t += 25) Add("LanternPost", b, t, sd * 6.0f, sd > 0 ? 180 : 0, 1.05f, 0, 0, .02f); break;
                    case Place.Lake: for (float t = 9 + sd * 3; t < 50; t += 25) { Add("Boat", b, t, sd * Rf(9, 13), Rf(0, 360), 1.15f, .16f, 2, Course.WaterY - .12f); Add("LanternPost", b, t + 7, sd * 6.0f, sd > 0 ? 180 : 0, 1); } if (snow) Add("Igloo", b, Rf(20, 32), sd * 40, inward * 90, 1.6f, .2f); break;
                    case Place.Camp:
                        for (int i = 0; i < 3; i++) { float t = 7 + i * 16; if (snow && i == 1) Add("Igloo", b, t, sd * 11.5f, sd > 0 ? 90 : -90, 1.25f, .15f); else Add((i + c) % 2 == 0 ? "Tent" : "TentGreen", b, t, sd * 10.4f, sd > 0 ? 90 + Rf(-20, 20) : -90 + Rf(-20, 20), 1.15f, .1f); } Add("Campfire", b, 17, sd * 8.3f, 0, 1, .02f); if (snow) { Fences(sd, b); Add("Ob_Snowman", b, 31, sd * 7.9f, inward * 80, 1.05f, .05f, 2); } else Add("Ob_Totem", b, 31, sd * 7.6f, inward * 70 + 180, 1.4f, .1f, 2); Lanterns(sd, b); if (sd > 0) Add("Balloon", b, 40, 19, 20, 3.6f, 0, 0, 7.5f); break;
                    case Place.Festival:
                        if (snow) { for (float t = 10; t < 50; t += 22) Add("Chalet", b, t + sd * 3, sd * 13.6f, sd > 0 ? 90 + Rf(-8, 8) : -90 + Rf(-8, 8), .96f, .25f); Add("Ob_Snowman", b, 27, sd * 7.9f, inward * 80, 1.15f, .05f, 2); } else { Add("RuinWall", b, 10, sd * 9f, 90, 1.25f, .1f, 2); Add("Ob_Totem", b, 27, sd * 7.5f, inward * 70 + 180, 1.6f, .1f, 2); Add("TentGreen", b, 38, sd * 10.4f, sd > 0 ? 90 : -90, 1.2f, .1f); } Fences(sd, b); Lanterns(sd, b);
                        if (sd < 0) { for (float t = 8; t < 50; t += 16) Add("Bunting", b, t, 0, 0, 1, 0, 0, 0); Add("Balloon", b, 18, -17, 40, 3.2f, 0, 0, 9); } else Add("Balloon", b, 42, 21, 10, 4.2f, 0, 0, 12); break;
                    case Place.Flight: Valley(sd, b); break;
                }
                if (sd < 0)
                {
                    foreach (var q in Course.Chasms) if (q.Mid >= cs && q.Mid < cs + 50) Add("RopeFrame", map == MapId.Alpine || map == MapId.Split && one && b == Biome.Alpine ? Biome.Alpine : Biome.Jungle, q.Mid - cs, 0, 0, 1, 0, 0, .15f);
                    foreach (float g in Course.Gates) { float x = g >= Course.Len ? g - Course.Len : g; if (x >= cs && x < cs + 50) Add("Arch", b, x - cs, 0, 180, 1, 0, 0, 0); }
                    foreach (var q in Course.Flights) if (q.a >= cs && q.a < cs + 50 || q.a == cs + 50) { float x = Mathf.Min(q.a - cs, 50) - 1.25f; if (x > 0) for (int i = -3; i <= 3; i++) Add("Ramp", b, x, i * 1.46f, 0, 1.03f, 0, 0, 0); }
                    if (map == MapId.Split && !one) for (float t = .4f; t < 50; t += Rf(.62f, .95f)) { float s = cs + t; bool gap = Course.InRiver(s) || Course.InFlight(s) || Course.InFlight(s + 4); foreach (var q in Course.Chasms) gap |= q.Has(s, 3, 3); if (gap) continue; Add(Rocks[rnd.Next(7)], rnd.Next(2) == 0 ? Biome.Alpine : Biome.Jungle, t, Rf(-.14f, .14f), Rf(0, 360), Rf(.55f, .95f), .08f, 14, 0); if (rnd.Next(4) == 0) Add("FernB", Biome.Jungle, t, -.35f, Rf(0, 360), Rf(.7f, 1.1f), 0, 8, 0); }
                }
            }
            void Fences(int sd, Biome b) { for (float t = 2; t < 50; t += 4) if (rnd.Next(6) > 0) Add("Fence", b, t, sd * 6.5f, 90, 1, 0, 1.5f); }
            void Lanterns(int sd, Biome b) { for (float t = 8 + sd * 4; t < 50; t += 25) Add("LanternPost", b, t, sd * 6.1f, sd > 0 ? 180 : 0, 1); }
            /// <summary>Deep below a flight: a forest along the river, and balloons on both sides.</summary>
            void Valley(int sd, Biome b)
            {
                var kinds = b == Biome.Alpine ? Pines : Trees; for (int i = 0; i < 16; i++) for (int tr = 0; tr < 5; tr++) { float t = Rf(0, 50), u = sd * (4 + 46 * Mathf.Pow(Rf(0, 1), 1.3f)), h = Course.Height(cs + t, u, b); if (h > -14 || h < Course.ValleyY + .4f || !Course.InFlight(cs + t) || Steep(t, u, b, 1.1f, -40)) continue; Add(kinds[rnd.Next(kinds.Length)], b, t, u, Rf(0, 360), Rf(.9f, 1.35f), .2f, 3); break; }
                for (int i = 0; i < 2; i++) { float t = 10 + i * 27 + sd * 4; if (!Course.InFlight(cs + t)) continue; Add("Balloon", b, t, sd * Rf(11, 19), Rf(0, 360), Rf(2.2f, 3.6f), 0, 0, Rf(-6, 5)); }
            }
            /// <summary>Cave: glowing crystals or mushrooms, stones hanging from the roof.</summary>
            void Inside(int sd, Biome b)
            {
                bool snow = b == Biome.Alpine; for (int i = 0; i < Course.Glows; i++) { Course.Glow(c, i, out float t, out float u); if (u * sd < 0) continue; Add(snow ? "Crystals" : "Mushroom", b, t, u, Rf(0, 360), snow ? Rf(.62f, 1.0f) : Rf(1.0f, 1.5f), .08f, snow ? 9 : 4); Add(Rocks[rnd.Next(7)], b, t + Rf(1.2f, 2), u + sd * .2f, Rf(0, 360), Rf(.5f, .9f), .08f, 12); }
                for (int i = 0; i < 5; i++) { float u = sd * Rf(.3f, 5.6f), t = Rf(1, 49), k = Mathf.Abs(u) < 4 ? Rf(.45f, .75f) : Rf(.7f, 1.05f); Add("Stalac", b, t, u, Rf(0, 360), k, 0, 4, Course.CaveRoof(u) + .12f); }
                for (int i = 0; i < 3; i++) Add(Rocks[rnd.Next(7)], b, Rf(1, 49), sd * Rf(5.9f, 6.6f), Rf(0, 360), Rf(.6f, 1.2f), .1f, 12); if (!snow) for (int i = 0; i < 3; i++) Add("Roots", b, Rf(3, 47), sd * 6.5f, Rf(0, 360), Rf(.7f, 1), .1f, 6);
                foreach (var q in Course.Caves) if (q.a == cs) { for (int i = 0; i < 4; i++) { float u = sd * (1 + i * 1.6f); Add("Stalac", b, .25f, u, Rf(0, 360), Rf(.55f, .8f), 0, 3, Course.CaveRoof(u) + .5f); } Add("LanternPost", b, .4f, sd * 6.0f, sd > 0 ? 180 : 0, 1.1f, 0, 0, 0); }
            }
        }
    }
}
