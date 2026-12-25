using System.Collections.Generic; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>The penguins of the friends in the room, in a race and on the island. They move with what the other phones send, made smooth here.</summary>
    public class Friends : MonoBehaviour
    {
        public static Friends I; Game g; public class Body { public Mate m; public Penguin p; public Runner r; public GameObject wing; public int fit = -1, st = -1; public float yaw, side, wet; public Vector3 at; public bool shown; public Quaternion lie = Quaternion.identity; } public readonly List<Body> all = new List<Body>();
        public static Friends Get(Game g) { if (!I) { I = new GameObject("Friends").AddComponent<Friends>(); I.g = g; } return I; } public Body Of(Mate m) => all.Find(b => b.m == m);
        /// <summary>One penguin for everybody in the room, made while nothing moves yet.</summary>
        public void Sync()
        {
            var list = Net.I ? Net.I.mates : null; for (int i = all.Count - 1; i >= 0; i--) if (list == null || !list.Contains(all[i].m) && !g.racers.Contains(all[i].m)) { Destroy(all[i].p.gameObject); if (all[i].wing) Destroy(all[i].wing); all.RemoveAt(i); } if (list == null) return;
            foreach (var m in list) { var b = Of(m); if (b == null) { b = new Body { m = m, p = Penguin.Create(m.id % 2, m.fit, transform) }; b.p.name = "Friend " + m.id; b.p.Scarf(Net.Wool[m.id], true); b.p.Quality(Mathf.Min(Perf.Level, 1)); b.p.gameObject.SetActive(false); b.fit = m.fit; all.Add(b); } if (b.fit != m.fit) { b.fit = m.fit; b.p.Wear(m.fit); } }
        }
        public void Quality(int q) { foreach (var b in all) b.p.Quality(Mathf.Min(q, 1)); } public void Shift(Vector3 o) { foreach (var b in all) { b.p.transform.position += o; b.p.ShiftSprings(o); } }
        public void Hide() { foreach (var b in all) Off(b); } static void Off(Body b) { b.shown = false; b.st = -1; if (b.p.gameObject.activeSelf) b.p.gameObject.SetActive(false); if (b.wing && b.wing.activeSelf) b.wing.SetActive(false); }
        /// <summary>Where the friend stands, for signs and maps. False when they are not here.</summary>
        public bool Where(Mate m, out Vector3 at) { var b = Of(m); at = b != null ? b.p.transform.position : default; return b != null && b.shown; }

        // ------------------------------------------------------------ race
        public void Line() { Sync(); foreach (var b in all) { Off(b); if (!b.m.racing) continue; b.p.gameObject.SetActive(true); b.shown = true; b.p.transform.localScale = Vector3.one; b.r = new Runner(0, b.p, g); b.p.Play("Idle", 0); b.r.u = Course.LaneU(true, 0, g.StartLane(b.m.id)); b.side = 0; b.p.Flash(Color.white, 0); b.p.ResetSprings(); } }
        public void Race(float dt, float here)
        {
            foreach (var b in all)
            {
                var m = b.m; var r = b.r; if (!b.shown || r == null) continue; if (m.done) { if (r.happy) { r.off = m.dist - here; r.Show(dt, g.S, 0); continue; } if (r.st != Runner.St.Down) { r.Knock(false); if (Course.InRiver(g.S + m.dist - here)) r.h = -.6f; r.vy = 0; } r.h = Mathf.MoveTowards(r.h, 0, dt * 6); r.off = m.dist - here; if (r.off < -30) { Off(b); continue; } r.Show(dt, g.S, 0); continue; }
                if (m.at < 0) { r.off = 0; r.Show(dt, g.S, 0); r.view.Play("Idle", .1f); continue; }
                float off = Mathf.Clamp(m.Now - here, -25, 70); r.off = Mathf.Abs(off - r.off) > 12 ? off : Mathf.Lerp(r.off, off, 1 - Mathf.Exp(-6 * dt)); float u = Mathf.Lerp(r.u - b.side, m.u, 1 - Mathf.Exp(-16 * dt)); var st = (Runner.St)Mathf.Clamp(m.st, 0, 6); if (st == Runner.St.Down) st = Runner.St.Run;
                // two penguins on one spot would melt together: the friend makes room on this screen
                var mine = g.act.Length > 0 ? g.act[0] : null; float push = 0; if (mine != null && mine != r) { float du = u - mine.u; if (Mathf.Abs(r.off) < 1.3f && Mathf.Abs(du) < .72f) push = (du >= 0 ? .72f : -.72f) - du; } b.side = Mathf.Lerp(b.side, push, 1 - Mathf.Exp(-9 * dt)); u += b.side; r.uv = (u - r.u) / Mathf.Max(dt, .001f); r.u = u; r.h = Mathf.Lerp(r.h, m.h, 1 - Mathf.Exp(-22 * dt));
                if (st != r.st) { r.st = st; r.view.Play(st == Runner.St.Jump ? "Jump" : st == Runner.St.Slide ? "Slide" : st == Runner.St.Swim ? "Swim" : st == Runner.St.Hang || st == Runner.St.Glide ? "Hang" : "Run", .1f); } r.Show(dt, g.S, m.v);
            }
        }

        // ------------------------------------------------------------ island
        public void Isle(float dt)
        {
            double now = Time.unscaledTimeAsDouble; foreach (var b in all)
            {
                var m = b.m; if (!m.on || !m.isle || m.snaps.Count == 0) { if (b.shown) Off(b); continue; } var q = m.snaps; double t = now - m.ahead - .16; Mate.Snap s; int k = q.Count - 1; while (k > 0 && q[k].t > t) k--; if (k == q.Count - 1) { s = q[k]; float go = Mathf.Min(.25f, (float)(t - s.t)); if (go > 0 && s.s > .5f) { float a = s.yaw * Mathf.Deg2Rad; s.p += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (s.s * go); } }
                else { var x = q[k]; var y = q[k + 1]; float f = Mathf.Clamp01((float)((t - x.t) / System.Math.Max(.001, y.t - x.t))); s = new Mate.Snap { p = Vector3.Lerp(x.p, y.p, f), yaw = Mathf.LerpAngle(x.yaw, y.yaw, f), s = Mathf.Lerp(x.s, y.s, f), vy = Mathf.Lerp(x.vy, y.vy, f), st = f < .5f ? x.st : y.st }; }
                bool jump = !b.shown || (s.p - b.at).sqrMagnitude > 36; if (!b.shown) { b.shown = true; b.p.gameObject.SetActive(true); b.p.transform.localScale = Vector3.one; b.p.Flash(Color.white, 0); } b.at = jump ? s.p : Vector3.Lerp(b.at, s.p, 1 - Mathf.Exp(-22 * dt)); b.yaw = jump ? s.yaw : Mathf.LerpAngle(b.yaw, s.yaw, 1 - Mathf.Exp(-16 * dt)); bool cheer = (s.st & 16) != 0; var st = (Walker.St)Mathf.Clamp(s.st & 15, 0, 4); var p = b.p; bool far = (b.at - g.cam.transform.position).sqrMagnitude > 90 * 90; if (p.gameObject.activeSelf == far) { p.gameObject.SetActive(!far); jump = true; } if (far) { if (b.wing) b.wing.SetActive(false); p.transform.position = b.at; continue; }
                if ((int)st != b.st) { if (b.st >= 0 && st == Walker.St.Swim) { g.fx.SplashAt(new Vector3(b.at.x, 0, b.at.z), .8f); Near("splash", b.at, .7f); } b.st = (int)st; } string c = st == Walker.St.Swim ? "Swim" : st == Walker.St.Glide ? "Hang" : st == Walker.St.Slide ? "Slide" : st == Walker.St.Air ? s.vy > -1.5f ? "Jump" : "Fall" : cheer ? "Cheer" : s.s < .45f ? "Idle" : "Run"; p.Play(c, .15f, c == "Run" ? Mathf.Clamp(s.s / 7.2f, .55f, 1.35f) : 1);
                var fwd = Quaternion.Euler(0, b.yaw, 0) * Vector3.forward; var n = Vector3.up; if (st == Walker.St.Slide && Mathf.Abs(b.at.y - Land.Height(b.at.x, b.at.z)) < .5f) { var gr = Land.Slope(b.at.x, b.at.z); n = new Vector3(-gr.x, 1, -gr.y).normalized; if (s.s > 4) g.fx.SlideAt(b.at, fwd, s.s, Land.Snow(b.at.x, b.at.z), dt); } else if (st == Walker.St.Swim && s.s > 1.5f) g.fx.WakeAt(b.at, fwd, s.s, dt);
                var to = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, n).normalized, n) * Quaternion.Euler(st == Walker.St.Air ? Mathf.Clamp(-s.vy, -12, 16) : st == Walker.St.Glide ? 10 : 0, 0, 0); b.lie = jump ? to : Quaternion.Slerp(b.lie, to, 1 - Mathf.Exp(-14 * dt)); p.transform.SetPositionAndRotation(b.at, b.lie); if (jump) p.ResetSprings(); b.wet = st == Walker.St.Swim ? 1 : Mathf.Max(0, b.wet - dt * .12f); p.Wet(b.wet);
                bool fly = st == Walker.St.Glide; if (fly && !b.wing) b.wing = g.isle.NewWing(); if (b.wing) { if (b.wing.activeSelf != fly) b.wing.SetActive(fly); if (fly) TwinPenguin.Isle.Hold(b.wing, p.transform); }
            }
        }
        void Near(string s, Vector3 at, float v) { float d = (at - g.cam.transform.position).magnitude; if (d < 30) Sfx.Play(s, v * (1 - d / 30)); }
    }

    /// <summary>The race of two to four friends: everybody runs the same track at the same time, and whoever runs farthest wins. Whoever crashed watches the others.</summary>
    public partial class Game
    {
        public readonly List<Mate> racers = new List<Mate>(); public Mate watch; public bool Out => over; bool over, close; float overT; public Friends friends => Friends.Get(this); /// <summary>Metres that belong to the picture: the own ones, or those of the friend who is watched.</summary>
        public float Shown => watch != null && close ? S - s0 : Dist; public string RaceNote = ""; public float Start0 => s0;
        /// <summary>Where a player stands at the start: next to each other, in the order of the seats.</summary>
        public int StartLane(int id) { int n = 1, k = 0; foreach (var m in racers) { n++; if (m.id < id) k++; } if (id != Net.I.me && Net.I.me < id) k++; return n == 2 ? 1 + k * 2 : n == 3 ? 1 + k : k < 2 ? k : k + 1; }
        public void BeginRace(MapId m, int seed)
        {
            CancelInvoke(); racers.Clear(); foreach (var x in Net.I.mates) if (x.racing) racers.Add(x); over = close = cut = false; Winner = null; watch = null; RaceNote = ""; Begin(m, -1, Mathf.Max(1, seed), true); Dress(); var r = run[0]; r.lane = r.from = StartLane(Net.I.me); r.u = r.LaneU(r.lane); friends.Line(); RaceStarted?.Invoke();
        }
        public event System.Action RaceStarted;
        /// <summary>The own outfit and scarf colour; in a room everybody has the colour of their seat.</summary>
        void Dress() { for (int i = 0; i < 2; i++) { pen[i].Wear(Rpg.D.outfit[i]); pen[i].Scarf(Penguin.Team[i]); } if (!Net.In) return; /* a room: seat colours */ int k = online ? 0 : one; pen[k].Wear(Rpg.D.outfit[Rpg.D.solo ? Rpg.D.one : 0]); pen[k].Scarf(Net.Wool[Net.I.me], true); }
        /// <summary>The room was made, joined or left while walking on the island.</summary>
        public void IsleRoom() { if (phase != Phase.Island) return; Mode(Rpg.D.solo || Net.In, Rpg.D.solo ? Rpg.D.one : 0); Dress(); isle.Pal(solo ? null : pen[1 - one]); friends.Sync(); if (!Net.In) friends.Hide(); }
        bool Waiting { get { foreach (var m in racers) if (m.on && !m.done && m.at < 0) return true; return false; } }
        float Mean { get { float a = Dist; int n = 1; foreach (var m in racers) if (!m.done && m.at > 0) { a += m.Now; n++; } return a / n; } }
        /// <summary>1 for the leader. Friends that are still running count with the metres they have now.</summary>
        public int Rank(float dist, int id) { int k = 1; foreach (var m in racers) if (m.id != id) { float d = m.done ? m.dist : m.Now; if (d > dist || d == dist && m.id < id) k++; } if (id != Net.I.me && (Dist > dist || Dist == dist && Net.I.me < id)) k++; return k; }
        void RaceTick(float dt)
        {
            if (phase == Phase.Over) { friends.Race(dt, S - s0); return; } bool others = false; float far = 0; foreach (var m in racers) { if (!m.done && (!m.on && m.awayT > 9 || m.on && m.at > 0 && Time.unscaledTime - m.at > 12 || m.at < 0 && hold >= 8)) { m.done = true; if (m.at < 0) m.dist = 0; } others |= !m.done; far = Mathf.Max(far, m.dist); }
            if (!over && phase != Phase.Fallen && Net.I.LostFor > 8.5f) GiveUp(); /* the friends see this penguin as out by now */
            if (!over) { if (!others && phase == Phase.Play && Dist > far + .5f) { over = true; Net.I.Say("out", Net.I.state.no, Dist, 1); fx.Party(S + 3); Pop?.Invoke(0, "You won!", 1); Finish(); } }
            else { overT += dt; if (!others) { if (overT > 1.5f) Finish(); } else if ((watch == null || watch.done) && overT > 1.5f) { Mate best = null; foreach (var m in racers) if (!m.done && (best == null || m.Now > best.Now)) best = m; if (best != watch) { watch = best; close = false; } } }
            friends.Race(dt, S - s0);
        }
        void Lose() { over = true; overT = 0; Net.I.Say("out", Net.I.state.no, Dist); }
        /// <summary>The connection to the room is gone for good.</summary>
        public void RaceLost() { if (!online || phase == Phase.Over) return; over = cut = true; Finish(); } bool cut;
        /// <summary>The own run ends without a crash: the phone was away too long.</summary>
        void GiveUp() { phase = Phase.Fallen; run[0].Knock(false); Lose(); }
        /// <summary>The game was in the background: after more than some seconds the friends have stopped waiting for this penguin.</summary>
        public void WasAway(float seconds) { if (online && !over && seconds > 8 && (phase == Phase.Play || phase == Phase.Intro)) GiveUp(); }
        /// <summary>The runner in the picture of the result.</summary>
        public Runner Winner; void Judge() { if (cut) { raceWon = false; Winner = run[0]; return; } var b = Board()[0]; raceWon = b.me; Winner = b.me ? run[0] : friends.Of(Net.I.Find(b.id) ?? racers.Find(m => m.id == b.id))?.r ?? run[0]; if (Winner.st == Runner.St.Down && !Course.InRiver(S + Winner.off)) Winner.Stand(); if (Winner.st != Runner.St.Down) Winner.happy = true; if (raceWon) Sfx.Play("win"); }
        void Watch(float dt)
        {
            var b = friends.Of(watch); float at = s0 + watch.Now; if (b == null || b.r == null) return; if (!close) { V = Mathf.MoveTowards(V, 0, dt * 26); S += V * dt; if (at < S - 1.5f) return; close = true; act = new[] { b.r }; cam.Follow(); }
            V = Mathf.Clamp(watch.v + (at - S) * 2.5f, 0, 60); float ds = V * dt; S += ds; spawner.Roll(dt, S); spawner.Fill(S, V, S - s0); int z = Course.ZoneAt(S); if (z != zone) { zone = z; Entered?.Invoke(Course.Name(S, atmos.Map == MapId.Alpine)); }
        }
        public struct Row { public int id, fit, rank; public string name; public float dist; public bool me, run, left; }
        public List<Row> Board() { var l = new List<Row> { new Row { id = Net.I.me, fit = pen[0].outfit, name = Net.MyName, dist = Dist, me = true } }; foreach (var m in racers) l.Add(new Row { id = m.id, fit = m.fit, name = m.name, dist = m.done ? m.dist : m.Now, run = !m.done, left = !m.on }); l.Sort((a, b) => a.dist != b.dist ? b.dist.CompareTo(a.dist) : a.id - b.id); for (int i = 0; i < l.Count; i++) { var r = l[i]; r.rank = i + 1; l[i] = r; } return l; }
    }
}
