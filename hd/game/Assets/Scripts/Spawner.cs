using System.Collections.Generic; using UnityEngine;
namespace TwinPenguin
{
    public enum Need { Free, Jump, Slide, Block }
    public class Ob { public GameObject go; public string kit; public int side, lane; public Need need; public float s, half, lo, hi, wide, vel, spin, y, row, pace; public bool passed, ball, chase; public Biome b; }
    public class Pick { public int side, kind; public float s, u, h, pull; public bool dead; }   // kind 0 coin, 1 gem, 2 magnet, 3 dash, 4 shield
    public struct Row { public float s; public int safe; public Need need; }
    /// <summary>Decides what comes next. Every row keeps one lane that can always be reached and passed.</summary>
    public class Spawner
    {
        public readonly List<Ob> obs = new List<Ob>(); public readonly List<Pick> picks = new List<Pick>(); public readonly List<Row>[] rows = { new List<Row>(), new List<Row>() }; readonly Dictionary<string, Stack<GameObject>> pool = new Dictionary<string, Stack<GameObject>>(); readonly Transform root; readonly World world; System.Random r; readonly System.Random[] rs = new System.Random[3]; public System.Func<float, float> speedAt = d => 12; readonly float[] next = new float[2]; readonly int[] safe = new int[2]; float nextPower, nextGem; public float quietTo = -1, extra; int sinceNeed0, sinceNeed1; Material warnMat;
        static readonly string[] PickKit = { "Coin", "Gem", "P_Magnet", "P_Dash", "P_Shield" }; static readonly float[] PickSize = { 1.0f, 1.0f, 1.5f, 1.6f, 1.5f }; readonly Matrix4x4[][] pm = { new Matrix4x4[250], new Matrix4x4[60], new Matrix4x4[30], new Matrix4x4[30], new Matrix4x4[30] };
        public Spawner(Transform root, World world) { this.root = root; this.world = world; }
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        public void Reset(int seed, float from) { foreach (var o in obs) Free(o); obs.Clear(); picks.Clear(); rows[0].Clear(); rows[1].Clear(); for (int i = 0; i < 3; i++) rs[i] = new System.Random(seed * 3 + i); r = rs[2]; next[0] = from + 34; next[1] = from + 42; safe[0] = safe[1] = 1; nextPower = from + 95; nextGem = from + 70; quietTo = -1; sinceNeed0 = sinceNeed1 = 0; }
        public void Rebase() { }
        void Free(Ob o) { if (!o.go) return; o.go.SetActive(false); string k = o.kit + (int)o.b; if (!pool.TryGetValue(k, out var st)) pool[k] = st = new Stack<GameObject>(); st.Push(o.go); o.go = null; }
        GameObject Take(string kit, Biome b) { if (pool.TryGetValue(kit + (int)b, out var st) && st.Count > 0) { var g = st.Pop(); g.SetActive(true); return g; } return Kit.I.Spawn(kit, b, root); }
        public static float Hard(float dist) => 1 - Mathf.Exp(-dist / 1500);
        public void Fill(float s, float v, float dist)
        {
            for (int sd = 0; sd < 2; sd++) { r = rs[sd]; while (next[sd] < s + 165) { float at = dist + next[sd] - s; MakeRow(sd, speedAt(at), at); } } r = rs[2];
            while (nextPower < s + 165) { if (Course.Clear(nextPower)) { int sd = r.Next(2); Pickup(2 + r.Next(3), sd, SafeAt(sd, nextPower), nextPower, .55f); nextPower += R(170, 260); } else nextPower += 20; }
            while (nextGem < s + 165) { if (Course.Clear(nextGem)) { int sd = r.Next(2); Pickup(1, sd, SafeAt(sd, nextGem), nextGem, .6f); } nextGem += R(110, 230); }
        }
        int SafeAt(int sd, float s) { int l = 1; foreach (var q in rows[sd]) { if (q.s > s) return q.safe; l = q.safe; } return l; }
        float LaneU(int sd, int l) => (sd == 0 ? -1 : 1) * Course.Track + (l - 1) * Course.Lane;
        void Pickup(int kind, int sd, int lane, float s, float h) { foreach (var q in rows[sd]) if (Mathf.Abs(q.s - s) < 3.2f) s = q.s + 4.2f; picks.Add(new Pick { kind = kind, side = sd, s = s, u = LaneU(sd, lane), h = h }); }
        void MakeRow(int sd, float v, float dist)
        {
            float s = next[sd], hd = Hard(dist + extra), w = Course.Wrap(s); float gap = Mathf.Max(8.5f, v * Mathf.Lerp(1.45f, .80f, hd)) * R(.95f, 1.22f); next[sd] = s + gap;
            if (Course.InRiver(w)) { River(sd, s, hd); return; } if (w > Course.ChasmA - 4 && w < Course.ChasmB + 2) { for (float q = Course.ChasmA + 3; q < Course.ChasmB - 2; q += 2.6f) picks.Add(new Pick { side = sd, s = s - w + q, u = LaneU(sd, safe[sd]), h = Runner.RopeH(q) + .35f }); next[sd] = s - w + Course.ChasmB + 15; return; } if (!Course.Clear(w)) { next[sd] = s + 4; return; }
            if (s < quietTo) return; int old = safe[sd]; int to = Mathf.Clamp(old + (R(0, 1) < .55f ? (r.Next(2) * 2 - 1) : 0), 0, 2); bool moved = to != old; safe[sd] = to; var need = new Need[3]; var b = world.Side(sd == 0 ? -1 : 1);
            int since = sd == 0 ? sinceNeed0 : sinceNeed1; float act = Mathf.Lerp(.25f, moved ? .40f : .72f, hd); need[to] = R(0, 1) < act + since * .12f ? (R(0, 1) < .54f ? Need.Jump : Need.Slide) : Need.Free; since = need[to] == Need.Free ? since + 1 : 0; if (sd == 0) sinceNeed0 = since; else sinceNeed1 = since;
            for (int l = 0; l < 3; l++) if (l != to) { float p = R(0, 1), open = Mathf.Lerp(.62f, .10f, hd); need[l] = p < open ? Need.Free : p < open + (1 - open) * .62f ? Need.Block : p < open + (1 - open) * .82f ? Need.Jump : Need.Slide; }
            if (need[0] == Need.Free && need[1] == Need.Free && need[2] == Need.Free) { int l = r.Next(3); if (l == to) need[l] = Need.Jump; else need[l] = Need.Block; }
            // the lane being crossed must stay open long enough to change
            rows[sd].Add(new Row { s = s, safe = to, need = need[to] }); for (int l = 0; l < 3; l++) if (need[l] != Need.Free) Put(sd, l, s + (l == to ? 0 : R(-.5f, .5f)), need[l], b, hd, v);
            Coins(sd, old, to, s - gap, s, need[to], v);
        }
        float lastRowEnd; void Coins(int sd, int a, int l, float s0, float s1, Need n, float v)
        {
            if (R(0, 1) < .34f) return; float u = LaneU(sd, l), hv = Runner.V0 * -2 / Runner.G * v / 2;
            if (n == Need.Jump) { for (int i = -3; i <= 3; i++) { float t = i / 3f * .92f; picks.Add(new Pick { side = sd, s = s1 + t * hv, u = u, h = .45f + 1.55f * (1 - t * t) }); } return; }
            float from = Mathf.Max(s0 + 4.5f, s1 - 10.5f); for (float q = from; q < s1 + (n == Need.Slide ? 1.5f : 3); q += 1.55f) if (Course.Clear(q)) picks.Add(new Pick { side = sd, s = q, u = u, h = n == Need.Slide && Mathf.Abs(q - s1) < 3 ? .30f : .45f });
        }
        void River(int sd, float s, float hd)
        {
            var b = world.Side(sd == 0 ? -1 : 1); int to = Mathf.Clamp(safe[sd] + r.Next(3) - 1, 0, 2); safe[sd] = to; next[sd] = s + R(13, 17); float w = Course.Wrap(s); if (w > Course.RiverA + 9 && w < Course.RiverB - 9) { var need = R(0, 1) < .3f + hd * .3f ? Need.Jump : Need.Free; rows[sd].Add(new Row { s = s, safe = to, need = need }); for (int l = 0; l < 3; l++) { var n = l == to ? need : R(0, 1) < .55f ? Need.Block : Need.Free; if (n == Need.Free) continue; var o = n == Need.Jump ? Make("Ob_Log", b, sd, l, s, n, 1, .45f) : Make(b == Biome.Alpine ? "Ob_Ice" : "Boulder", b, sd, l, s, n, b == Biome.Alpine ? .8f : 1.7f, .6f); o.y = n == Need.Jump ? -.62f : -.75f; o.lo += o.y; o.hi += o.y; } } for (float q = s + 3; q < s + 10; q += 1.6f) if (Course.InRiver(q)) picks.Add(new Pick { side = sd, s = q, u = LaneU(sd, to), h = -.05f });
        }
        Ob Make(string kit, Biome b, int sd, int lane, float s, Need n, float scale, float half)
        {
            var o = new Ob { go = Take(kit, b), kit = kit, b = b, side = sd, lane = lane, s = s, need = n, half = half, wide = .62f }; var bd = Kit.I.Get(kit).near.bounds; o.lo = 0; o.hi = bd.max.y * scale; o.go.transform.localScale = Vector3.one * scale; o.spin = R(0, 360); obs.Add(o); return o;
        }
        void Put(int sd, int l, float s, Need n, Biome b, float hd, float v)
        {
            bool al = b == Biome.Alpine; Ob o;
            if (n == Need.Slide) { o = Make(al ? "Ob_GateSnow" : "Ob_GateJungle", b, sd, l, s, n, .92f, .18f); o.lo = .70f; o.hi = 2.4f; o.spin = 180 + R(-4, 4); }
            else if (n == Need.Jump) { bool crate = R(0, 1) < .35f; o = Make(crate ? "Ob_Crate" : "Ob_Log", b, sd, l, s, n, crate ? 1.36f : .95f, crate ? .36f : .26f); if (!crate) { o.go.transform.localScale = new Vector3(.93f, 1.25f, 1.25f); o.hi = .52f; } o.spin = R(-7, 7); }
            else
            {
                if (hd > .22f && R(0, 1) < .20f + hd * .15f) { o = Make(al ? "Snowball" : "Boulder", b, sd, l, s, n, al ? .92f : 1.65f, .62f); o.ball = true; o.row = s; o.pace = Mathf.Lerp(3, 6, hd) / Mathf.Max(8, v); o.hi = 1.45f; o.y = al ? .72f : 0; return; }
                float p = R(0, 1); if (al) o = p < .55f ? Make("Ob_Ice", b, sd, l, s, n, .86f, .42f) : p < .8f ? Make("Boulder", b, sd, l, s, n, 1.75f, .62f) : Make("Statue", b, sd, l, s, n, 1.0f, .5f); else o = p < .45f ? Make("Statue", b, sd, l, s, n, 1.02f, .5f) : p < .8f ? Make("Boulder", b, sd, l, s, n, 1.85f, .65f) : Make("Stump", b, sd, l, s, n, 1.25f, .6f); if (o.kit == "Stump") { o.go.transform.localScale = new Vector3(1.1f, 2.6f, 1.1f); o.hi = 1.25f; } if (o.kit == "Statue") o.spin = 180; else o.hi = Mathf.Max(o.hi, 1.25f); if (o.kit == "Boulder") { o.go.transform.localScale = new Vector3(1.7f, 2.3f, 1.5f); }
            }
        }
        /// <summary>A rolling ball from behind during an avalanche.</summary>
        public Ob Chaser(int sd, int lane, float s, float vel) { var b = world.Side(sd == 0 ? -1 : 1); bool al = b == Biome.Alpine; var o = Make(al ? "Snowball" : "Boulder", b, sd, lane, s, Need.Block, al ? .98f : 1.8f, .6f); o.ball = o.chase = true; o.vel = vel; o.hi = 1.5f; o.y = al ? .74f : 0; return o; }
        public void ClearAhead(float s, float len) { for (int i = obs.Count - 1; i >= 0; i--) if (obs[i].s > s - 6 && obs[i].s < s + len) { Free(obs[i]); obs.RemoveAt(i); } }
        public void Remove(Ob o) { Free(o); obs.Remove(o); }
        public void Tick(float dt, float s, float v, Vector3 cam)
        {
            for (int i = obs.Count - 1; i >= 0; i--)
            {
                var o = obs[i]; if (o.pace > 0) { float to = o.row + (o.row - s) * o.pace; o.vel = dt > 0 ? (to - o.s) / dt : 0; if (Mathf.Abs(o.vel) > 60) o.vel = 0; o.s = to; } /* a rolling ball always meets the penguin exactly at its own row */ else o.s += o.vel * dt; if (o.s < s - 16 && !o.chase || o.s < s - 60 || o.chase && o.s > s + 75) { Free(o); obs.RemoveAt(i); continue; }
                float u = LaneU(o.side, o.lane), y = o.y; if (o.y < 0) y += Mathf.Sin(Time.time * 1.6f + o.s) * .05f; var t = o.go.transform; if (o.ball) { float roll = (o.chase ? o.vel : o.vel - 0) * dt / .74f * Mathf.Rad2Deg; o.spin += roll; bool snow = o.kit == "Snowball"; t.rotation = Course.Face(o.s) * Quaternion.Euler(o.spin, 0, 0); t.position = Course.Pos(o.s, u, .74f) - (snow ? Vector3.zero : t.rotation * new Vector3(0, .5f, 0)); } else { t.position = Course.Pos(o.s, u, y); t.rotation = Course.Face(o.s) * Quaternion.Euler(0, o.spin, 0); }
            }
            for (int q = 0; q < 2; q++) while (rows[q].Count > 0 && rows[q][0].s < s - 30) rows[q].RemoveAt(0); picks.RemoveAll(p => p.dead || p.s < s - 7); Draw(s);
        }
        void Draw(float s)
        {
            int[] n = new int[5]; float t = Time.time; foreach (var p in picks) { if (p.dead || p.s > s + 130 || n[p.kind] >= pm[p.kind].Length) continue; bool coin = p.kind == 0; float bob = coin ? 0 : Mathf.Sin(t * 2.6f + p.s) * .08f; pm[p.kind][n[p.kind]++] = Matrix4x4.TRS(Course.Pos(p.s, p.u, p.h + bob), Course.Face(p.s) * Quaternion.Euler(0, coin ? t * 170 + p.s * 24 : t * 110, 0), Vector3.one * PickSize[p.kind]); }
            for (int k = 0; k < 5; k++) if (n[k] > 0) { var it = Kit.I.Get(PickKit[k]); for (int m = 0; m < it.near.subMeshCount; m++) Graphics.RenderMeshInstanced(new RenderParams(it.nearJungle[m]) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000), receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On }, it.near, m, pm[k], n[k]); }
        }
    }
}
