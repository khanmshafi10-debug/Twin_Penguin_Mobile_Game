using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace TwinPenguin
{
    /// <summary>Draws Penguin Island. The ground is cut into tiles of 32 m: fine close to the camera, coarse far away, and the fine ones are made only when somebody comes near.
    /// Trees far away are pictures made of two triangles, so the whole island can be seen even on a weak phone.</summary>
    public class Island : MonoBehaviour
    {
        const int T = 32, TX = Land.W / T, TZ = Land.H / T; struct Item { public int item, card; public Biome b; public Matrix4x4 m; public Vector3 c; public float r, h; public bool tree; }
        class Tile { public int i, j; public Bounds box; public readonly Mesh[] lod = new Mesh[3]; public int cur = -1; public MeshFilter mf; public readonly List<Item> items = new List<Item>(); }
        class Batch { public Mesh mesh; public Material[] mats; public ShadowCastingMode shadow; public readonly List<Matrix4x4> m = new List<Matrix4x4>(); }
        /// <summary>Trees that have a far picture, in the order of the picture sheet (4 in a row).</summary>
        public static readonly string[] FarTrees = { "PineA", "PineB", "PineC", "JTreeA", "JTreeB", "PalmA", "PalmB" }; public const float FarScale = 2.5f; public static float FarSize(Bounds b) => Mathf.Max(b.size.y, 2 * Mathf.Max(Mathf.Max(-b.min.x, b.max.x), Mathf.Max(-b.min.z, b.max.z))) * 1.03f;
        Tile[] tile; int q = 2; readonly Mesh[] card = new Mesh[FarTrees.Length]; Material[] cardMat; readonly Dictionary<int, Batch> batches = new Dictionary<int, Batch>(); readonly Matrix4x4[] buf = new Matrix4x4[250]; readonly List<Mesh> made = new List<Mesh>(); readonly Plane[] pl = new Plane[6]; Vector3 atP = new Vector3(1e6f, 0, 0); Quaternion atR = Quaternion.identity; float atF; readonly List<(Transform t, Vector3 p, float k)> balloons = new List<(Transform, Vector3, float)>();
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); } void OnDestroy() { foreach (var m in made) Kill(m); }

        /// <summary>Makes the island in small steps, so the loading screen can move meanwhile. Gives back how much is done, 0 to 1.</summary>
        public IEnumerable<float> Build()
        {
            Land.Load(); yield return .12f; var k = Kit.I; tile = new Tile[TX * TZ]; var ground = new GameObject("Ground").transform; ground.SetParent(transform, false); var sea = new GameObject("Sea").transform; sea.SetParent(transform, false);
            for (int j = 0; j < TZ; j++) for (int i = 0; i < TX; i++)
                {
                    var t = tile[j * TX + i] = new Tile { i = i, j = j }; float lo = 1e9f, hi = -1e9f; for (int b = 0; b <= T; b += 2) for (int a = 0; a <= T; a += 2) { float y = Land.At(i * T + a, j * T + b); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); } var c = new Vector3(Land.X0 + i * T + T / 2, (lo + hi) / 2, Land.Z0 + j * T + T / 2); t.box = new Bounds(c, new Vector3(T, hi - lo + 1, T));
                    if (hi > -4.5f) { var g = new GameObject("Tile" + i + "_" + j); g.transform.SetParent(ground, false); t.mf = g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = k.isleGround; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; Use(t, 2); }
                    if (lo < .1f) Water(sea, i, j, hi < -2.6f ? 8 : 2); yield return .12f + .70f * (j * TX + i + 1) / (TX * TZ);
                }
            Ring(sea); for (int i = 0; i < card.Length; i++) { float s = FarSize(k.Get(FarTrees[i]).near.bounds), y = k.Get(FarTrees[i]).near.bounds.min.y, u = i % 4 * .25f, v = i / 4 * .5f; const float e = .004f; var m = new Mesh { name = FarTrees[i] + "_card" }; m.vertices = new[] { new Vector3(-s / 2, y, 0), new Vector3(s / 2, y, 0), new Vector3(s / 2, y + s, 0), new Vector3(-s / 2, y + s, 0) }; m.uv = new[] { new Vector2(u + .25f - e, v + e), new Vector2(u + e, v + e), new Vector2(u + e, v + .5f - e), new Vector2(u + .25f - e, v + .5f - e) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; card[i] = m; made.Add(m); } cardMat = new[] { k.isleCards }; yield return .84f; int done = 0;
            foreach (var p in Land.puts)
            {
                if (++done % 150 == 0) yield return .84f + .16f * done / Land.puts.Count;
                if (p.item == "Balloon") { var g = k.Spawn(p.item, p.b, transform, true, false); g.transform.SetPositionAndRotation(p.p, p.Rot); g.transform.localScale = Vector3.one * p.size; balloons.Add((g.transform, p.p, p.yaw)); continue; }
                int id = k.Id(p.item), cd = System.Array.IndexOf(FarTrees, p.item); var bd = k.items[id].near.bounds; float e = bd.extents.magnitude; var m = Matrix4x4.TRS(p.p, p.Rot, Vector3.one * p.size); int i = Mathf.Clamp((int)(p.p.x - Land.X0) / T, 0, TX - 1), j = Mathf.Clamp((int)(p.p.z - Land.Z0) / T, 0, TZ - 1); var t = tile[j * TX + i]; var c = m.MultiplyPoint3x4(bd.center); t.items.Add(new Item { item = id, card = cd, tree = cd >= 0, b = p.b, m = m, c = c, r = e * p.size, h = bd.size.y * p.size }); t.box.Encapsulate(new Bounds(c, bd.size * p.size));
            }
        }
        void Use(Tile t, int l) { if (t.cur == l) return; t.cur = l; if (!t.lod[l]) t.lod[l] = Make(t, 1 << l); t.mf.sharedMesh = t.lod[l]; }
        /// <summary>One tile of ground. Its rim hangs down a little, so no gap shows next to a coarser tile.</summary>
        Mesh Make(Tile t, int st)
        {
            int n = T / st, w = n + 1, all = w * w; var v = new Vector3[all + n * 4]; var nn = new Vector3[v.Length]; var c = new Color32[v.Length]; var tr = new int[n * n * 6 + n * 4 * 6]; int o = 0;
            for (int b = 0; b < w; b++) for (int a = 0; a < w; a++) { int x = t.i * T + a * st, z = t.j * T + b * st, k = b * w + a; v[k] = new Vector3(Land.X0 + x, Land.At(x, z), Land.Z0 + z); nn[k] = new Vector3(Land.At(x - 1, z) - Land.At(x + 1, z), 2, Land.At(x, z - 1) - Land.At(x, z + 1)).normalized; c[k] = Land.col[Mathf.Min(z, Land.H) * (Land.W + 1) + Mathf.Min(x, Land.W)]; }
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int k = b * w + a; tr[o++] = k; tr[o++] = k + w; tr[o++] = k + 1; tr[o++] = k + 1; tr[o++] = k + w; tr[o++] = k + w + 1; }
            for (int s = 0; s < n * 4; s++) { int e = s % n, side = s / n; int k = side == 0 ? e : side == 1 ? e * w + n : side == 2 ? n * w + n - e : (n - e) * w, d = all + s; v[d] = v[k] + Vector3.down * (.5f + st * .7f); nn[d] = nn[k]; c[d] = c[k]; int e2 = (s + 1) % (n * 4), k2 = e2 / n == 0 ? e2 % n : e2 / n == 1 ? e2 % n * w + n : e2 / n == 2 ? n * w + n - e2 % n : (n - e2 % n) * w, d2 = all + e2; tr[o++] = k; tr[o++] = k2; tr[o++] = d; tr[o++] = k2; tr[o++] = d2; tr[o++] = d; }
            var m = new Mesh { name = $"Isle{t.i}_{t.j}_{st}" }; m.vertices = v; m.normals = nn; m.colors32 = c; m.triangles = tr; m.RecalculateBounds(); m.UploadMeshData(true); made.Add(m); return m;
        }
        static Color32 Wet(float y) { float d = Mathf.Max(0, -y); /* red: colour of the depth, green: how far from the foam of the shore */ return new Color(1 - Mathf.Exp(-d / 1.7f), 1 - Mathf.Exp(-d / .38f), 0, Mathf.SmoothStep(0, 1, d / .16f)); }
        void Water(Transform root, int i, int j, int st)
        {
            int n = T / st, w = n + 1; var v = new Vector3[w * w]; var uv = new Vector2[v.Length]; var c = new Color32[v.Length]; var t = new List<int>(); for (int b = 0; b < w; b++) for (int a = 0; a < w; a++) { int x = i * T + a * st, z = j * T + b * st, k = b * w + a; v[k] = new Vector3(Land.X0 + x, 0, Land.Z0 + z); uv[k] = new Vector2(v[k].x, v[k].z); c[k] = Wet(Land.At(x, z)); }
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { bool any = false; for (int f = 0; f <= st && !any; f++) for (int e = 0; e <= st && !any; e++) any = Land.At(i * T + a * st + e, j * T + b * st + f) < .12f; if (!any) continue; int k = b * w + a; t.AddRange(new[] { k, k + w, k + 1, k + 1, k + w, k + w + 1 }); } if (t.Count > 0) Sheet(root, v, uv, c, t.ToArray());
        }
        /// <summary>The open sea around the island, out to the horizon.</summary>
        void Ring(Transform root)
        {
            const int S = 8; int nx = Land.W / S, nz = Land.H / S, n = (nx + nz) * 2; float[] k = { 1, 1.35f, 2.1f, 4, 8 }; var v = new List<Vector3>(); var t = new List<int>(); for (int r = 0; r < k.Length; r++) for (int s = 0; s < n; s++) { float x, z; if (s < nx) { x = s * S; z = 0; } else if (s < nx + nz) { x = Land.W; z = (s - nx) * S; } else if (s < nx * 2 + nz) { x = Land.W - (s - nx - nz) * S; z = Land.H; } else { x = 0; z = Land.H - (s - nx * 2 - nz) * S; } v.Add(new Vector3((x + Land.X0) * k[r], 0, (z + Land.Z0) * k[r])); }
            for (int r = 0; r + 1 < k.Length; r++) for (int s = 0; s < n; s++) { int a = r * n + s, b = r * n + (s + 1) % n, c = a + n, d = b + n; t.AddRange(new[] { a, b, c, b, d, c }); } var uv = v.ConvertAll(p => new Vector2(p.x, p.z)); var col = new Color32[v.Count]; for (int i = 0; i < col.Length; i++) col[i] = i < n ? Wet(Land.Height(v[i].x, v[i].z)) : new Color32(255, 255, 0, 255); Sheet(root, v.ToArray(), uv.ToArray(), col, t.ToArray());
        }
        void Sheet(Transform root, Vector3[] v, Vector2[] uv, Color32[] c, int[] t) { var m = new Mesh { name = "Sea" }; m.vertices = v; m.uv = uv; m.colors32 = c; m.triangles = t; m.RecalculateBounds(); var bb = m.bounds; bb.Expand(1); m.bounds = bb; m.UploadMeshData(true); made.Add(m); var g = new GameObject("Sea"); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Kit.I.isleWater; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; }

        // ------------------------------------------------------------ drawing
        static readonly float[] Lod0 = { 14, 20, 34 }, Lod1 = { 62, 80, 125 }, TreeNear = { 19, 30, 44 }, TreeFar = { 44, 78, 125 }, Near = { 26, 32, 48 }, Gone = { 46, 70, 95 }, Shade = { 30, 38, 62 }; static readonly float[] Ease = { 1, .72f, .46f };
        public void SetQuality(int v) { q = v; atP.x = 1e6f; } public void Again() => atP.x = 1e6f;
        /// <summary>Called every frame. now: make everything that is missing at once (after a jump to another place).</summary>
        public void View(Camera cam, bool now = false)
        {
            var p = cam.transform.position; var rot = cam.transform.rotation; float f = cam.orthographic ? 0 : cam.fieldOfView; bool made1 = false; foreach (var b in balloons) { var bp = b.p + Vector3.up * Mathf.Sin(Time.time * .35f + b.k) * 1.3f; b.t.position = bp; }
            foreach (var t in tile) { if (!t.mf) continue; float dx = Mathf.Max(0, Mathf.Abs(p.x - t.box.center.x) - t.box.extents.x), dz = Mathf.Max(0, Mathf.Abs(p.z - t.box.center.z) - t.box.extents.z), d = Mathf.Sqrt(dx * dx + dz * dz); int want = f == 0 ? 0 : d < Lod0[q] ? 0 : d < Lod1[q] ? 1 : 2; if (want == t.cur) continue; if (!t.lod[want]) { if (made1 && !now && d > 3) continue; made1 = true; } Use(t, want); }
            if (now || (p - atP).sqrMagnitude > 4 || Quaternion.Angle(rot, atR) > 4 || Mathf.Abs(f - atF) > 2) { atP = p; atR = rot; atF = f; Gather(cam, p); } Draw();
        }
        void Gather(Camera cam, Vector3 p)
        {
            foreach (var b in batches.Values) b.m.Clear(); var kit = Kit.I; bool flat = cam.orthographic; var proj = flat ? cam.projectionMatrix : Matrix4x4.Perspective(Mathf.Min(120, cam.fieldOfView + 9), cam.aspect * 1.06f, .1f, 1200); GeometryUtility.CalculateFrustumPlanes(proj * cam.worldToCameraMatrix, pl); float ez = q == 0 ? Ease[World.Ease] : 1, tn = TreeNear[q] * ez, tf = TreeFar[q] * ez, nr = Near[q] * ez, sd = Shade[q] * (q == 0 ? ez : 1);
            foreach (var t in tile)
            {
                if (t.items.Count == 0) continue; bool seen = GeometryUtility.TestPlanesAABB(pl, t.box); float near = Mathf.Sqrt(t.box.SqrDistance(p)); if (!seen && near > sd) continue; var a = t.items;
                for (int i = 0; i < a.Count; i++)
                {
                    var x = a[i]; float l = (x.c - p).magnitude; bool see = seen; if (see) for (int k = 0; k < 4; k++) if (pl[k].GetDistanceToPoint(x.c) < -x.r) { see = false; break; } var it = kit.items[x.item]; bool shade = it.shadow && l < sd + x.r * .5f;
                    if (!see && !shade) continue; if (flat) { To(x.item * 16 + (int)x.b, it.near, it.Mats(true, x.b), ShadowCastingMode.On).m.Add(x.m); continue; }
                    int kind = x.tree ? l < tn ? 0 : l < tf ? 1 : 2 : l < nr * Mathf.Clamp(x.h / 2.2f, .5f, 1.4f) ? 0 : 1; if (!x.tree && l > Gone[q] * Mathf.Max(.45f, it.shadow ? x.h : x.h * .35f)) see = false;
                    if (q == 0) { if (see) To(x.item * 16 + kind * 2 + (int)x.b, kind == 2 ? card[x.card] : kind == 0 ? it.mid ? it.mid : it.near : it.far, kind == 2 ? cardMat : it.Mats(kind == 0, x.b), ShadowCastingMode.Off).m.Add(x.m); if (shade) To(x.item * 16 + 8 + (int)x.b, it.far, it.Mats(false, x.b), ShadowCastingMode.ShadowsOnly).m.Add(x.m); continue; }
                    if (see) To(x.item * 16 + kind * 2 + (int)x.b + (shade ? 0 : 4 * 2 + 2), kind == 2 ? card[x.card] : kind == 0 ? it.near : it.far, kind == 2 ? cardMat : it.Mats(kind == 0, x.b), shade && kind < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off).m.Add(x.m); else To(x.item * 16 + 6 + (int)x.b, it.far, it.Mats(false, x.b), ShadowCastingMode.ShadowsOnly).m.Add(x.m);
                }
            }
        }
        Batch To(int key, Mesh mesh, Material[] mats, ShadowCastingMode sh) { if (!batches.TryGetValue(key, out var b)) batches[key] = b = new Batch { mesh = mesh, mats = mats, shadow = sh }; return b; }
        void Draw() { foreach (var b in batches.Values) { int n = b.m.Count; for (int o = 0; o < n; o += buf.Length) { int k = Mathf.Min(buf.Length, n - o); b.m.CopyTo(o, buf, 0, k); for (int i = 0; i < b.mats.Length; i++) { var rp = new RenderParams(b.mats[i]) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000), receiveShadows = true, shadowCastingMode = b.shadow }; Graphics.RenderMeshInstanced(rp, b.mesh, i, buf, k); } } } }
        public string Stats() { int n = 0, t = 0, d = 0, g = 0; foreach (var b in batches.Values) { n += b.m.Count; d += b.m.Count > 0 ? b.mats.Length : 0; int k = 0; for (int i = 0; i < b.mesh.subMeshCount; i++) k += (int)b.mesh.GetIndexCount(i) / 3; t += k * b.m.Count; } foreach (var x in tile) if (x.mf) g += (int)x.mf.sharedMesh.GetIndexCount(0) / 3; return $"things {n}, draws {d}, tris {t / 1000}k, ground tris {g / 1000}k, meshes {made.Count}"; }
    }
}
