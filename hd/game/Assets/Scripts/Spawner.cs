using System.Collections.Generic; using UnityEngine;
namespace TwinPenguin
{
    public enum Need { Free, Jump, Slide, Block, Ramp }
    /// <summary>One obstacle. A swaying one slides between two lanes (uA, uB) and is always fully in lane A when the penguin gets there.</summary>
    public class Ob
    {
        public GameObject go; public string kit; public int side, lane; public Need need; public float s, half, lo, hi, wide, vel, spin, y, row, pace, uA, uB, sway; public bool passed, ball, chase; public Biome b;
        public float U(float S) => sway > 0 ? (uA + uB) / 2 + (uA - uB) / 2 * Mathf.Cos((s - S) * sway) : uA;
    }
    /// <summary>Something to collect. Kinds: 0 coin, 1 gem, 2 magnet, 3 dash, 4 shield, 5 double, 6 golden fish, 7 ring in the air.</summary>
    public class Pick { public int side, kind; public float s, u, h, pull; public bool dead; public const int Kinds = 8, Double = 5, Fish = 6, Ring = 7; }
    public struct Row { public float s; public int safe; public Need need; }
    /// <summary>Decides what comes next. Every row keeps one lane that can always be reached and passed.</summary>
    public class Spawner
    {
        public readonly List<Ob> obs = new List<Ob>(); public readonly List<Pick> picks = new List<Pick>(); public readonly List<Row>[] rows = { new List<Row>(), new List<Row>() }; readonly Dictionary<string, Stack<GameObject>> pool = new Dictionary<string, Stack<GameObject>>(); readonly Transform root; readonly World world; System.Random r; readonly System.Random[] rs = new System.Random[3]; public System.Func<float, float> speedAt = d => 12; readonly float[] next = new float[2]; readonly int[] safe = new int[2], calm = new int[2], sinceNeed = new int[2]; float nextPower, nextGem; int nextFish; public float quietTo = -1, extra; public bool fish;
        static readonly string[] PickKit = { "Coin", "Gem", "P_Magnet", "P_Dash", "P_Shield", "P_Double", "GoldFish", "Ring" }; static readonly float[] PickSize = { 1.0f, 1.0f, 1.5f, 1.6f, 1.5f, 1.35f, 1.5f, 1.0f }; static readonly int[] PickMax = { 250, 60, 30, 30, 30, 30, 8, 30 }; readonly Matrix4x4[][] pm = System.Array.ConvertAll(PickMax, n => new Matrix4x4[n]); readonly int[] pn = new int[Pick.Kinds];
        bool solo; int one, lanes = 3; int From => solo ? one : 0; int To => solo ? one : 1;
        public Spawner(Transform root, World world) { this.root = root; this.world = world; }
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        public void Reset(int seed, float from, bool solo = false, int one = 0)
        {
            this.solo = solo; this.one = one; lanes = solo ? Course.SoloLanes : 3; foreach (var o in obs) Free(o); obs.Clear(); picks.Clear(); for (int i = 0; i < 2; i++) { rows[i].Clear(); safe[i] = lanes / 2; calm[i] = sinceNeed[i] = 0; } for (int i = 0; i < 3; i++) rs[i] = new System.Random(seed * 3 + i); r = rs[2]; next[0] = from + 34; next[1] = from + (solo ? 34 : 42); nextPower = from + 95; nextGem = from + 70; quietTo = -1; nextFish = 0; while (FishAt(nextFish) < from + 40) nextFish++;
        }
        static float FishAt(int i) => i / Course.Fish.Length * Course.Len + Course.Fish[i % Course.Fish.Length].x;
        void Free(Ob o) { if (!o.go) return; o.go.SetActive(false); string k = o.kit + (int)o.b; if (!pool.TryGetValue(k, out var st)) pool[k] = st = new Stack<GameObject>(); st.Push(o.go); o.go = null; }
        GameObject Take(string kit, Biome b) { if (pool.TryGetValue(kit + (int)b, out var st) && st.Count > 0) { var g = st.Pop(); g.SetActive(true); return g; } return Kit.I.Spawn(kit, b, root); }
        public static float Hard(float dist) => 1 - Mathf.Exp(-dist / 1500);
        public void Fill(float s, float v, float dist)
        {
            for (int sd = From; sd <= To; sd++) { r = rs[sd]; while (next[sd] < s + 165) { float at = dist + next[sd] - s; MakeRow(sd, speedAt(at), at); } } r = rs[2]; int Any() => solo ? one : r.Next(2);
            while (nextPower < s + 165) { if (Course.Clear(nextPower)) { int sd = Any(); Pickup(2 + r.Next(4), sd, nextPower, .55f); nextPower += R(170, 260); } else nextPower += 20; }
            while (nextGem < s + 165) { if (Course.Clear(nextGem)) Pickup(1, Any(), nextGem, .6f); nextGem += R(110, 230); }
            while (FishAt(nextFish) < s + 150) { if (fish) Pickup(Pick.Fish, solo ? one : nextFish % 2, FishAt(nextFish), Course.Fish[nextFish % Course.Fish.Length].y); nextFish++; }
        }
        int SafeAt(int sd, float s) { int l = lanes / 2; foreach (var q in rows[sd]) { if (q.s > s) return q.safe; l = q.safe; } return l; }
        float LaneU(int sd, int l) => Course.LaneU(solo, sd, l); Biome Side(int sd, float s) => world.Side(sd == 0 ? -1 : 1, s);
        void Pickup(int kind, int sd, float s, float h) { int l = SafeAt(sd, s); foreach (var q in rows[sd]) if (Mathf.Abs(q.s - s) < 3.2f) { s = q.s + 4.2f; l = SafeAt(sd, s); } picks.Add(new Pick { kind = kind, side = sd, s = s, u = LaneU(sd, l), h = h }); }
        void Coin(int sd, float s, float u, float h) => picks.Add(new Pick { side = sd, s = s, u = u, h = h });

        void MakeRow(int sd, float v, float dist)
        {
            float s = next[sd], hd = Hard(dist + extra), w = Course.Wrap(s), gap = Mathf.Max(8.5f, v * Mathf.Lerp(1.45f, .80f, hd)) * R(.95f, 1.22f); next[sd] = s + gap;
            if (Course.InRiver(w)) { River(sd, s, hd, v); return; } if (Course.InFlight(w)) { Sky(sd, s, hd, v); return; }
            var c = Course.Chasm(w); if (w > c.a - 4 && w < c.b + 2) { for (float q = c.a + 3; q < c.b - 2; q += 2.6f) Coin(sd, s - w + q, LaneU(sd, safe[sd]), Runner.RopeH(q) + .35f); next[sd] = s - w + c.b + 15; return; }
            if (!Course.Clear(w)) { next[sd] = s + 4; return; } if (s < quietTo) return;

            int old = safe[sd], to = Mathf.Clamp(old + (R(0, 1) < (solo ? .62f : .55f) ? r.Next(2) * 2 - 1 : 0), 0, lanes - 1); bool moved = to != old; safe[sd] = to; var need = new Need[lanes]; var b = Side(sd, s); calm[sd]++;
            float act = Mathf.Lerp(.25f, moved ? .40f : .72f, hd); need[to] = R(0, 1) < act + sinceNeed[sd] * .12f ? (R(0, 1) < .54f ? Need.Jump : Need.Slide) : Need.Free; sinceNeed[sd] = need[to] == Need.Free ? sinceNeed[sd] + 1 : 0;
            for (int l = 0; l < lanes; l++) if (l != to) { float p = R(0, 1), open = Mathf.Lerp(.62f, solo ? .22f : .10f, hd); need[l] = p < open ? Need.Free : p < open + (1 - open) * .62f ? Need.Block : p < open + (1 - open) * .82f ? Need.Jump : Need.Slide; }
            if (System.Array.TrueForAll(need, x => x == Need.Free)) { int l = r.Next(lanes); need[l] = l == to ? Need.Jump : Need.Block; }
            for (int l = 0; l < lanes; l++) if (Shut(need, l)) need[l] = R(0, 1) < .5f ? Need.Jump : Need.Slide;            // from every lane there is a way through, not only from the safe one

            bool ramp = !moved && calm[sd] > 4 && dist > 90 && R(0, 1) < .16f && RampFits(s, v, b); if (ramp) { calm[sd] = 0; need[to] = Need.Ramp; }
            int mover = -1, away = 0; if (!ramp && hd > .10f && R(0, 1) < (Course.Kind(s) == Place.Lake ? .60f : .20f)) for (int k = 0, l = r.Next(lanes); k < lanes; k++, l = (l + 1) % lanes) { int m = l + (r.Next(2) * 2 - 1); if (l == to || m == to || m < 0 || m >= lanes) continue; need[l] = Need.Block; need[m] = Need.Free; mover = l; away = m; if (Shut(need, l)) { mover = -1; need[l] = Need.Free; } break; }

            rows[sd].Add(new Row { s = s, safe = to, need = need[to] == Need.Ramp ? Need.Free : need[to] });
            for (int l = 0; l < lanes; l++)
            {
                if (need[l] == Need.Free) continue; if (l == mover) { Sway(sd, l, away, s, b, v); continue; }
                if (need[l] == Need.Ramp) { var o = Make("Ramp", b, sd, l, s, Need.Ramp, 1, Runner.RampLen / 2); o.spin = 0; continue; } Put(sd, l, s + (l == to ? 0 : R(-.5f, .5f)), need[l], b, hd, v);
            }
            if (ramp) { float air = 2 * Runner.RampV / -Runner.G, s1 = s + Runner.RampLen / 2; for (float t = .06f; t < air; t += .092f) Coin(sd, s1 + t * v, LaneU(sd, to), Runner.RampH + .45f + Runner.RampV * t + Runner.G / 2 * t * t); next[sd] = s1 + v * (air + .06f) + Mathf.Max(9, v * .62f); return; }
            Coins(sd, to, s - gap, s, need[to], v);
        }
        /// <summary>True when lane l and every lane next to it are blocked.</summary>
        static bool Shut(Need[] n, int l) => n[l] == Need.Block && (l == 0 || n[l - 1] == Need.Block) && (l == n.Length - 1 || n[l + 1] == Need.Block);
        /// <summary>A big jump needs open sky and flat ground to land on: no caves, arches, flags, ropes or rivers on the way.</summary>
        static bool RampFits(float s, float v, Biome b)
        {
            float end = s + v * 1.75f + 14; for (float q = s - 6; q < end; q += 6) { if (!Course.Clear(q) || Course.InCave(q)) return false; var k = Course.Kind(q); if (k == Place.Festival || b == Biome.Jungle && (k == Place.Village || k == Place.Slopes || k == Place.Canyon)) return false; }
            float w = Course.Wrap(s); foreach (float g in Course.Gates) if (w < g + 3 && w + end - s > g - 3 || w + end - s > g + Course.Len - 3) return false; return true;
        }
        void Coins(int sd, int l, float s0, float s1, Need n, float v)
        {
            if (R(0, 1) < (solo ? .16f : .34f)) return; float u = LaneU(sd, l), hv = Runner.V0 * -2 / Runner.G * v / 2;
            if (n == Need.Jump) { for (int i = -3; i <= 3; i++) { float t = i / 3f * .92f; Coin(sd, s1 + t * hv, u, .45f + 1.55f * (1 - t * t)); } return; }
            float from = Mathf.Max(s0 + 4.5f, s1 - 10.5f); for (float q = from; q < s1 + (n == Need.Slide ? 1.5f : 3); q += 1.55f) if (Course.Clear(q)) Coin(sd, q, u, n == Need.Slide && Mathf.Abs(q - s1) < 3 ? .30f : .45f);
        }
        void River(int sd, float s, float hd, float v)
        {
            var b = Side(sd, s); int to = Mathf.Clamp(safe[sd] + r.Next(3) - 1, 0, lanes - 1); safe[sd] = to; next[sd] = s + Mathf.Max(13, v * .66f) * R(1, 1.28f); float w = Course.Wrap(s); var c = Course.River(w);
            if (w > c.a + 9 && w < c.b - 9)
            {
                var need = new Need[lanes]; need[to] = R(0, 1) < .3f + hd * .3f ? Need.Jump : Need.Free; for (int l = 0; l < lanes; l++) if (l != to) need[l] = R(0, 1) < .55f ? Need.Block : Need.Free; for (int l = 0; l < lanes; l++) if (Shut(need, l)) need[l] = Need.Free; rows[sd].Add(new Row { s = s, safe = to, need = need[to] });
                for (int l = 0; l < lanes; l++) { var n = need[l]; if (n == Need.Free) continue; var o = n == Need.Jump ? Make("Ob_Log", b, sd, l, s, n, 1, .45f) : Make(b == Biome.Alpine ? "Ob_Ice" : "Boulder", b, sd, l, s, n, b == Biome.Alpine ? .8f : 1.7f, .6f); o.y = n == Need.Jump ? -.62f : -.75f; o.lo += o.y; o.hi += o.y; }
            }
            for (float q = s + 3; q < s + 10; q += 1.6f) if (Course.InRiver(q)) Coin(sd, q, LaneU(sd, to), -.05f);
        }
        /// <summary>In the air: hot-air balloons to steer around and gold rings to fly through.</summary>
        void Sky(int sd, float s, float hd, float v)
        {
            float w = Course.Wrap(s); var c = Course.Flight(w); var b = Side(sd, s); if (w < c.a + 20) { next[sd] = s - w + c.a + 20.5f; return; } next[sd] = s + Mathf.Max(17, v * .98f) * R(1, 1.2f); if (w > c.b - 9) return;
            int to = Mathf.Clamp(safe[sd] + r.Next(3) - 1, 0, lanes - 1); safe[sd] = to; var need = new Need[lanes]; for (int l = 0; l < lanes; l++) if (l != to && R(0, 1) < .42f + hd * .28f) need[l] = Need.Block; for (int l = 0; l < lanes; l++) if (Shut(need, l)) need[l] = Need.Free; rows[sd].Add(new Row { s = s, safe = to, need = Need.Free });
            for (int l = 0; l < lanes; l++) if (need[l] == Need.Block) { var o = Make("Balloon", b, sd, l, s, Need.Block, 1.12f, .55f); o.y = R(.7f, 1.5f); o.lo = -1; o.hi = 6; }
            float p = R(0, 1), h = (p < .5f ? Runner.GlideMid : p < .75f ? Runner.GlideHigh : Runner.GlideLow) + .55f; picks.Add(new Pick { kind = Pick.Ring, side = sd, s = s, u = LaneU(sd, to), h = h }); for (int i = 1; i <= 4; i++) Coin(sd, s - 1 - i * 1.7f, LaneU(sd, to), h);
        }
        Ob Make(string kit, Biome b, int sd, int lane, float s, Need n, float scale, float half)
        {
            var o = new Ob { go = Take(kit, b), kit = kit, b = b, side = sd, lane = lane, s = s, need = n, half = half, wide = .62f, uA = LaneU(sd, lane) }; var bd = Kit.I.Get(kit).near.bounds; o.lo = 0; o.hi = bd.max.y * scale; o.go.transform.localScale = Vector3.one * scale; o.spin = R(0, 360); obs.Add(o); return o;
        }
        /// <summary>A sled or a barrel that slides from lane to lane.</summary>
        void Sway(int sd, int l, int other, float s, Biome b, float v) { bool al = b == Biome.Alpine; var o = Make(al ? "Ob_Sled" : "Ob_Barrel", b, sd, l, s, Need.Block, al ? .95f : 1.22f, .5f); o.uB = LaneU(sd, other); o.sway = 2.7f / Mathf.Max(8, v); o.y = al ? 0 : .64f; o.lo = 0; o.hi = 1.35f; }
        void Put(int sd, int l, float s, Need n, Biome b, float hd, float v)
        {
            bool al = b == Biome.Alpine; Ob o;
            if (n == Need.Slide) { o = Make(al ? "Ob_GateSnow" : "Ob_GateJungle", b, sd, l, s, n, .92f, .18f); o.lo = .70f; o.hi = 2.4f; o.spin = 180 + R(-4, 4); }
            else if (n == Need.Jump) { bool crate = R(0, 1) < .35f; o = Make(crate ? "Ob_Crate" : "Ob_Log", b, sd, l, s, n, crate ? 1.36f : .95f, crate ? .36f : .26f); if (!crate) { o.go.transform.localScale = new Vector3(.93f, 1.25f, 1.25f); o.hi = .52f; } o.spin = R(-7, 7); }
            else
            {
                if (hd > .22f && R(0, 1) < .18f + hd * .13f) { o = Make(al ? "Snowball" : "Boulder", b, sd, l, s, n, al ? .92f : 1.65f, .62f); o.ball = true; o.row = s; o.pace = Mathf.Lerp(3, 6, hd) / Mathf.Max(8, v); o.hi = 1.45f; o.y = al ? .72f : 0; return; }
                float p = R(0, 1); if (al) o = p < .42f ? Make("Ob_Ice", b, sd, l, s, n, .86f, .42f) : p < .62f ? Make("Boulder", b, sd, l, s, n, 1.75f, .62f) : p < .82f ? Make("Ob_Snowman", b, sd, l, s, n, .95f, .45f) : Make("Statue", b, sd, l, s, n, 1.0f, .5f); else o = p < .32f ? Make("Statue", b, sd, l, s, n, 1.02f, .5f) : p < .58f ? Make("Boulder", b, sd, l, s, n, 1.85f, .65f) : p < .80f ? Make("Ob_Totem", b, sd, l, s, n, .90f, .5f) : Make("Stump", b, sd, l, s, n, 1.25f, .6f);
                if (o.kit == "Stump") { o.go.transform.localScale = new Vector3(1.1f, 2.6f, 1.1f); o.hi = 1.25f; } if (o.kit == "Statue" || o.kit == "Ob_Snowman" || o.kit == "Ob_Totem") o.spin = 180 + R(-14, 14); else o.hi = Mathf.Max(o.hi, 1.25f); if (o.kit == "Boulder") { o.go.transform.localScale = new Vector3(1.7f, 2.3f, 1.5f); }
            }
        }
        /// <summary>A rolling ball from behind during an avalanche.</summary>
        public Ob Chaser(int sd, int lane, float s, float vel) { var b = Side(sd, s); bool al = b == Biome.Alpine; var o = Make(al ? "Snowball" : "Boulder", b, sd, lane, s, Need.Block, al ? .98f : 1.8f, .6f); o.ball = o.chase = true; o.vel = vel; o.hi = 1.5f; o.y = al ? .74f : 0; return o; }
        /// <summary>For the picture after a run: nothing floats or stands between the penguin and the camera.</summary>
        public void Front(float s, bool all) { picks.RemoveAll(p => Mathf.Abs(p.s - s) < 10); for (int i = obs.Count - 1; i >= 0; i--) if (obs[i].s > s + (all ? -2.5f : 1.4f) && obs[i].s < s + 9) { Free(obs[i]); obs.RemoveAt(i); } }
        public void ClearAhead(float s, float len) { for (int i = obs.Count - 1; i >= 0; i--) if (obs[i].s > s - 6 && obs[i].s < s + len) { Free(obs[i]); obs.RemoveAt(i); } }
        public void Remove(Ob o) { Free(o); obs.Remove(o); }
        /// <summary>Rolling balls move in the same small steps as the penguins, so hits are exact on slow phones too. A ball that comes towards the penguin always meets it at its own row.</summary>
        public void Roll(float dt, float s) { foreach (var o in obs) if (o.pace > 0) { float to = o.row + (o.row - s) * o.pace; o.vel = dt > 0 ? (to - o.s) / dt : 0; if (Mathf.Abs(o.vel) > 60) o.vel = 0; o.s = to; } else if (o.vel != 0) o.s += o.vel * dt; }
        public void Tick(float dt, float s, float v, Vector3 cam)
        {
            for (int i = obs.Count - 1; i >= 0; i--)
            {
                var o = obs[i]; if (o.s < s - 16 && !o.chase || o.s < s - 60 || o.chase && o.s > s + 75) { Free(o); obs.RemoveAt(i); continue; }
                float u = o.U(s), y = o.y; if (o.y < 0) y += Mathf.Sin(Time.time * 1.6f + o.s) * .05f; var t = o.go.transform;
                if (o.ball) { float roll = o.vel * dt / .74f * Mathf.Rad2Deg; o.spin += roll; bool snow = o.kit == "Snowball"; t.rotation = Course.Face(o.s) * Quaternion.Euler(o.spin, 0, 0); t.position = Course.Pos(o.s, u, .74f) - (snow ? Vector3.zero : t.rotation * new Vector3(0, .5f, 0)); }
                else if (o.sway > 0) { t.position = Course.Pos(o.s, u, y); float way = Mathf.Sin((o.s - s) * o.sway) * Mathf.Sign(o.uA - o.uB); /* which way it is sliding, -1 to 1 */ t.rotation = Course.Face(o.s) * (o.kit == "Ob_Barrel" ? Quaternion.Euler(0, 0, -u / .64f * Mathf.Rad2Deg) : Quaternion.Euler(0, 90 - 90 * Mathf.Clamp(way * 2.2f, -1, 1), 0)); }
                else { t.position = Course.Pos(o.s, u, y); t.rotation = Course.Face(o.s) * Quaternion.Euler(0, o.spin, 0); if (o.kit == "Balloon") t.position += Vector3.up * Mathf.Sin(Time.time * 1.1f + o.row + o.s) * .12f; }
            }
            for (int q = 0; q < 2; q++) while (rows[q].Count > 0 && rows[q][0].s < s - 30) rows[q].RemoveAt(0); picks.RemoveAll(p => p.dead || p.s < s - 7); Draw(s);
        }
        void Draw(float s)
        {
            System.Array.Clear(pn, 0, pn.Length); float t = Time.time; foreach (var p in picks)
            {
                if (p.dead || p.s > s + 130 || pn[p.kind] >= PickMax[p.kind]) continue; float gone = Mathf.Clamp01((p.s - s + 3.6f) / 2); /* what was missed shrinks away before it fills the camera */ if (gone <= 0) continue; bool coin = p.kind == 0, ring = p.kind == Pick.Ring; float bob = coin || ring ? 0 : Mathf.Sin(t * 2.6f + p.s) * .08f, turn = coin ? t * 170 + p.s * 24 : ring ? 0 : p.kind == Pick.Fish ? 90 + Mathf.Sin(t * 2.2f) * 50 : p.kind == Pick.Double ? Mathf.Sin(t * 2) * 40 : t * 110;
                pm[p.kind][pn[p.kind]++] = Matrix4x4.TRS(Course.Pos(p.s, p.u, p.h + bob), Course.Face(p.s) * Quaternion.Euler(0, turn, ring ? t * 60 : 0), Vector3.one * (PickSize[p.kind] * gone * (ring ? 1 + Mathf.Sin(t * 4 + p.s) * .04f : 1)));
            }
            for (int k = 0; k < Pick.Kinds; k++) if (pn[k] > 0) { var it = Kit.I.Get(PickKit[k]); for (int m = 0; m < it.near.subMeshCount; m++) Graphics.RenderMeshInstanced(new RenderParams(it.nearJungle[m]) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000), receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On }, it.near, m, pm[k], pn[k]); }
        }
    }
}
