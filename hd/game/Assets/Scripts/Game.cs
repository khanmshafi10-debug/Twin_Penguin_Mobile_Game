using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace TwinPenguin
{
    /// <summary>One run from start to results: speed, collisions, score, power-ups, avalanche, revive.</summary>
    public class Game : MonoBehaviour
    {
        public enum Phase { Menu, Intro, Play, Fallen, Over }
        public static Game I; public World world; public Atmosphere atmos; public Spawner spawner; public CamRig cam; public Fx fx; public Runner[] run = new Runner[2]; public Penguin[] pen = new Penguin[2]; public Phase phase = Phase.Menu; public bool paused; public MapId map; public int stage = -1;
        public float S, V, Dist, Score, comboT, time; public int coins, gems, combo, bestCombo, revives, near, twins; public bool clean, newBest, won; public string fallWhy = ""; public Bot bot; float s0, t0, speedMul = 1, slow = 1; bool windUsed;
        public event Action<string, string, int> Toast; public event Action<int, string, int> Pop; public event Action Fell, Ended; public event Action<int, int, float> Warn; public event Action<string> Hint;
        public bool online, raceWon; public int me; public struct Prize { public int coins, gems, xp, levels, stars; public bool stageWon; } public Prize prize;

        public void Setup(int quality)
        {
            I = this; Course.Init(); world = new GameObject("World").AddComponent<World>(); atmos = new GameObject("Atmosphere").AddComponent<Atmosphere>(); fx = new GameObject("Fx").AddComponent<Fx>(); fx.Init(); cam = new GameObject("Camera").AddComponent<CamRig>(); cam.Init(this); var ob = new GameObject("Obstacles").transform; spawner = new Spawner(ob, world);
            for (int i = 0; i < 2; i++) { pen[i] = Penguin.Create(i, Rpg.D.outfit[i]); run[i] = new Runner(i, pen[i], this); } Quality(quality); LoadMap((MapId)Rpg.D.map); Home();
        }
        public void Quality(int q) { Perf.Apply(q); world.SetQuality(q); foreach (var p in pen) p.Quality(q); fx.SetQuality(q); cam.SetQuality(q); }
        public void LoadMap(MapId m) { if (built && map == m) return; map = m; world.Build(m); atmos.Apply(m); fx.Map(m); built = true; } bool built;
        public void Home() { phase = Phase.Menu; paused = false; Time.timeScale = 1; Course.Restart(Course.N - 2); S = Course.Len + 21; world.Moved(); V = 0; /* one lap in, so there is scenery behind the penguins too */ spawner.Reset(1, 100000); for (int i = 0; i < 2; i++) { run[i].Reset(); pen[i].Wear(Rpg.D.outfit[i]); pen[i].ResetSprings(); } Pose(); cam.Menu(); fx.Clear(); Sfx.Music(0); }
        /// <summary>Penguins wait side by side for the menu.</summary>
        void Pose() { for (int i = 0; i < 2; i++) { pen[i].Flash(Color.white, 0); pen[i].transform.SetPositionAndRotation(Course.Pos(S, i == 0 ? -.62f : .62f, 0), Course.Face(S) * Quaternion.Euler(0, i == 0 ? 12 : -12, 0)); pen[i].Play("Idle", .2f); } }
        public void Begin(MapId m, int stageNo = -1, int seed = 0)
        {
            LoadMap(m); stage = stageNo; paused = false; Time.timeScale = 1; Course.Restart(0); s0 = S = 6; Dist = Score = comboT = time = 0; coins = gems = combo = bestCombo = revives = near = twins = 0; clean = true; newBest = won = windUsed = false; slow = 1; speedMul = 1; V = StartSpeed; prize = new Prize(); phase = Phase.Intro; t0 = hold = 0; nextStorm = 420; storm = 0; hint = 0;
            online = false; raceWon = false; spawner.speedAt = SpeedFor; spawner.Reset(seed != 0 ? seed : UnityEngine.Random.Range(1, 1 << 30), S); fx.Clear(); for (int i = 0; i < 2; i++) { run[i].Reset(); pen[i].Wear(Rpg.D.outfit[i]); pen[i].ResetSprings(); if (Rpg.D.outfit[i] == 4) run[i].shieldT = 60; } cam.Intro(); Rpg.RunStarted(); Rpg.D.runs++; Sfx.Music(1); Sfx.Play("go", .8f);
        }
        float StartSpeed => stage >= 0 ? Rpg.GetStage(stage).speed : 11.2f; float SpeedFor(float d) => stage >= 0 ? StartSpeed + d * .0035f : 11.2f + 12.3f * (1 - Mathf.Exp(-d / 1700)); float Target => SpeedFor(Dist);
        public float Goal => stage >= 0 ? Rpg.GetStage(stage).metres : 0; public float ScoreMul => (1 + Rpg.D.level * .03f) * (1 + Mathf.Min(combo, 60) / 12f) * (Rpg.Wearing(2) ? 1.15f : 1);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); world.Look(phase == Phase.Menu || phase == Phase.Intro ? cam.transform.forward : Vector3.zero); if (phase == Phase.Menu) { Pose2(dt); world.Tick(S, cam.transform.position); spawner.Tick(0, S, 0, cam.transform.position); return; }
            if (paused || dt <= 0) { world.Tick(S, cam.transform.position); spawner.Tick(0, S, V, cam.transform.position); return; }
            int n = Mathf.CeilToInt(dt / .0125f); for (int i = 0; i < n && phase != Phase.Over; i++) Step(dt / n); if (phase == Phase.Over) V = Mathf.MoveTowards(V, 0, dt * 20); for (int i = 0; i < 2; i++) run[i].Show(dt, S, V); spawner.Tick(dt, S, V, cam.transform.position); world.Tick(S, cam.transform.position); fx.Tick(dt); if (S > Course.Base * Course.Chunk + 2200) Rebase();
        }
        void Pose2(float dt) { }
        void Rebase() { int n = Mathf.FloorToInt(S / Course.Chunk) - 1; var a = Course.Pos(S); Course.Rebase(n); var off = Course.Pos(S) - a; cam.transform.position += off; foreach (var p in pen) { p.transform.position += off; p.ShiftSprings(off); } fx.Shift(off); world.Moved(); }

        float hold; void Step(float dt)
        {
            // a race starts when both phones are running it: the quicker one waits at the line (at most 6 s)
            if (online && Net.On && Net.I.peer == null && hold < 6) { if (hold <= 0) { foreach (var p in pen) p.Play("Idle", .1f); Hint?.Invoke("Waiting for your friend"); } hold += dt; V = 0; return; }
            if (hold > 0 && hold < 99) { hold = 99; V = StartSpeed; foreach (var p in pen) p.Play("Run", .12f); cam.Intro(); Sfx.Play("go", .8f); Hint?.Invoke("Go!"); }
            time += dt; if (phase == Phase.Intro) { t0 += dt; if (t0 > 1.5f) phase = Phase.Play; }
            if (phase == Phase.Fallen) { V = Mathf.MoveTowards(V, 0, dt * 26); S += V * dt; foreach (var r in run) { if (online && r.side != me) Remote(r, dt); else r.Step(dt, V); } return; }
            if (bot != null) bot.Think(this); bool dash = run[0].dashT > 0 || run[1].dashT > 0; speedMul = Mathf.MoveTowards(speedMul, dash ? (online ? 1.12f : 1.45f) : 1, dt * 1.6f); float keep = 1; if (online && Net.On && Net.I.peer != null) keep = 1 + Mathf.Clamp((Net.I.PeerNow - Dist) * .022f, -.10f, .16f); V = Mathf.MoveTowards(V, Target * speedMul * keep, dt * 9); float ds = V * dt; S += ds; Dist += ds; Score += ds * 1.6f * ScoreMul; if ((comboT -= dt) <= 0 && combo > 0) combo = 0;
            spawner.extra = stage >= 0 ? 250 + stage % 10 * 130 : 0; spawner.Fill(S, V, Dist); foreach (var r in run) { if (online && r.side != me) { Remote(r, dt); continue; } r.Step(dt, V); if (phase != Phase.Play && phase != Phase.Intro) return; } Hits(); Take(dt); if (!online) Storm(dt); Hints();
            if (((int)Dist) / 100 != ((int)(Dist - ds)) / 100) { Rpg.Track(Rpg.Q.Run, 100); if (stage < 0 && (int)Dist % 500 < 3) { Toast?.Invoke($"{(int)Dist / 500 * 500} m", "Keep going", 0); Sfx.Play("mile", .7f); } }
            if (stage >= 0 && Dist >= Goal) { won = true; foreach (var p in pen) p.Play("Cheer", .2f); Sfx.Play("win"); Finish(); }
        }

        // ------------------------------------------------------------ hits
        void Hits()
        {
            for (int i = spawner.obs.Count - 1; i >= 0; i--)
            {
                if (i >= spawner.obs.Count) continue; var o = spawner.obs[i]; if (online && o.side != me) continue; var r = run[o.side]; float ds = o.s - S; if (ds > 3 || ds < -3) { if (ds < -3 && !o.passed) { o.passed = true; } continue; }
                float du = Mathf.Abs(r.u - r.LaneU(o.lane)); bool along = Mathf.Abs(ds) < o.half + .24f; float foot = r.h, head = r.h + r.Body; bool level = foot < o.hi - .10f && head > o.lo + .06f;
                if (along && level && du < o.wide + .24f)
                {
                    if (r.dashT > 0) { Smash(o, r); Rpg.Track(Rpg.Q.Dash, 1); continue; } if (r.safeT > 0) continue;
                    bool side = du > .52f && r.laneAge < .30f; if (side && r.stumbleT <= 0 && r.st == Runner.St.Run && !o.chase) { r.Stumble(); clean = false; combo = 0; cam.Shake(.35f); Sfx.Play("bump", .9f, r.side); Pop?.Invoke(r.side, "Careful!", 2); App.Buzz(30); continue; }
                    if (du < o.wide + .10f) { if (r.shieldT > 0) { r.shieldT = 0; r.safeT = 1.2f; Smash(o, r); Pop?.Invoke(r.side, "Shield saved you", 1); Sfx.Play("shield", 1, r.side); continue; } Crash(r, o, false); return; }
                }
                if (!o.passed && ds < -o.half - .3f) { o.passed = true; if (du < .6f) { combo++; comboT = 5.5f; bestCombo = Mathf.Max(bestCombo, combo); Rpg.Track(Rpg.Q.Combo, combo, true); Score += 25 * ScoreMul; if (o.need == Need.Jump) Rpg.Track(Rpg.Q.Jump, 1); if (o.need == Need.Slide) Rpg.Track(Rpg.Q.Slide, 1); } else if (r.from == o.lane && r.laneAge < .42f && du < 1.75f) { near++; Rpg.Track(Rpg.Q.Near, 1); Bonus(r, "Close call", 60); Sfx.Play("near", .5f, r.side); } }
            }
        }
        void Smash(Ob o, Runner r) { fx.Smash(o, V); spawner.Remove(o); cam.Shake(.45f); Score += 50 * ScoreMul; Sfx.Play(o.need == Need.Slide || o.kit == "Ob_Log" || o.kit == "Ob_Crate" ? "wood" : "ice", .9f, r.side); App.Buzz(20); }
        public void Bonus(Runner r, string t, int pts) { combo++; comboT = 5.5f; bestCombo = Mathf.Max(bestCombo, combo); Rpg.Track(Rpg.Q.Combo, combo, true); int p = Mathf.RoundToInt(pts * ScoreMul); Score += p; Pop?.Invoke(r.side, $"{t} +{p}", 0); }
        public void Did(Rpg.Q q) { Rpg.Track(q, 1); }
        public void Moved(Runner r, Dir d) { if (online) return; var o = run[1 - r.side]; if (phase == Phase.Play && Time.time - o.lastMoveAt < .14f && o.lastMove == d && Time.time - twinAt > .5f) { twinAt = Time.time; twins++; Rpg.Track(Rpg.Q.Twin, 1); Bonus(r, "Twin move", 45); Sfx.Play("twin", .5f); } } float twinAt;
        public void Input(int side, Dir d) { if (paused || phase == Phase.Menu || phase == Phase.Over || phase == Phase.Fallen) return; var r = run[online ? me : side]; r.Swipe(d); if (d == Dir.Up || d == Dir.Down) Moved(r, d); }
        void Take(float dt)
        {
            foreach (var p in spawner.picks)
            {
                if (p.dead || p.s > S + 14) continue; var r = run[p.side]; if (online && p.side != me) { if (p.s < S + r.off + .2f && Mathf.Abs(p.u - r.u) < .8f) p.dead = true; continue; } float ds = p.s - S; bool mag = r.magnetT > 0 && p.kind == 0 && ds < 12 && ds > -1.5f;
                if (mag) { p.pull += dt * 4.5f; float k = Mathf.Min(1, p.pull); p.u = Mathf.Lerp(p.u, r.u, k * .35f); p.h = Mathf.Lerp(p.h, r.h + .5f, k * .35f); p.s = Mathf.Lerp(p.s, S + .2f, k * .16f); ds = p.s - S; }
                if (Mathf.Abs(ds) < .75f && Mathf.Abs(p.u - r.u) < .80f && p.h > r.h - .55f && p.h < r.h + 1.75f) { p.dead = true; Got(p, r); }
            }
        }
        void Got(Pick p, Runner r)
        {
            var at = Course.Pos(p.s, p.u, p.h + .2f); fx.Sparkle(at, p.kind); if (p.kind == 0) { coins++; Score += 5 * ScoreMul; Rpg.Track(Rpg.Q.Coins, 1); Sfx.Coin(r.side); return; }
            if (p.kind == 1) { gems++; Rpg.Track(Rpg.Q.Gems, 1); Pop?.Invoke(r.side, "+1 gem", 1); Sfx.Play("gem", .9f, r.side); return; } var g = Rpg.D.gear; App.Buzz(15);
            if (p.kind == 2) { r.magnetT = Rpg.MagnetTime(g[1]) * (Rpg.Wearing(3) ? 1.25f : 1); Pop?.Invoke(r.side, "Fish magnet", 1); Sfx.Play("power", .9f, r.side); } if (p.kind == 3) { r.dashT = Rpg.DashTime(g[2]); r.stumbleT = 0; Pop?.Invoke(r.side, "Rocket dash", 1); Sfx.Play("dash", 1, r.side); cam.Shake(.3f); } if (p.kind == 4) { r.shieldT = Rpg.ShieldTime(g[0]); Pop?.Invoke(r.side, "Shield on", 1); Sfx.Play("power", .9f, r.side); }
        }

        // ------------------------------------------------------------ avalanche
        public float storm; float stormAll = 7.5f, nextStorm, ballT, stormS; readonly List<(int sd, int lane, float t)> warn = new List<(int, int, float)>(); public bool Lane(int sd, int lane) { foreach (var x in warn) if (x.sd == sd && x.lane == lane) return true; foreach (var o in spawner.obs) if (o.chase && o.side == sd && o.lane == lane && o.s < S + 1.2f) return true; return false; }
        void Storm(float dt)
        {
            float w = Course.Wrap(S); if (storm <= 0) { if (Dist > nextStorm && stage < 0 && w > 392 && w < 402 || Dist > nextStorm && w > 625 && w < 640 && (stage < 0 || stage % 10 >= 5)) { ballT = 26 / Mathf.Max(8, V) + .25f; storm = stormAll = 6.5f + ballT; stormS = S; /* the first marked lane comes only after the obstacles that were already close are passed */ spawner.ClearAhead(S + 26, 200); spawner.quietTo = S + V * (storm + 1.1f); bool j = map == MapId.Jungle; Toast?.Invoke(j ? "Rockfall!" : "Avalanche!", "Leave the marked lanes", 2); Sfx.Play("alarm", .9f); Sfx.Rumble(true); App.Buzz(80); } return; }
            storm -= dt; cam.Shake(.16f); fx.Avalanche(dt, Mathf.Clamp01(Mathf.Min(storm, stormAll - storm))); if ((ballT -= dt) <= 0 && storm > 1.6f) { ballT = Mathf.Lerp(1.25f, .85f, Spawner.Hard(Dist)); int first = UnityEngine.Random.Range(0, 2); for (int k = 0; k < (Dist > 900 ? 2 : 1); k++) { int sd = (first + k) % 2, l = UnityEngine.Random.value < .6f ? run[sd].lane : UnityEngine.Random.Range(0, 3); if (!Fair(sd, l)) continue; warn.Add((sd, l, 1.0f)); Warn?.Invoke(sd, l, 1.0f); fx.Mark(sd, l, 1.7f); } Sfx.Play("warn", .5f); }
            for (int i = warn.Count - 1; i >= 0; i--) { var x = warn[i]; x.t -= dt; if (x.t <= 0) { warn.RemoveAt(i); spawner.Chaser(x.sd, x.lane, S - 9, V + 15); Sfx.Play("roll", .8f, x.sd); } else warn[i] = x; }
            if (storm <= 0) { nextStorm = Dist + 750; warn.Clear(); Sfx.Rumble(false); Rpg.Track(Rpg.Q.Dodge, 1); foreach (var r in run) if (r.st != Runner.St.Down) { Bonus(r, "Survived", 150); } }
        }
        /// <summary>A second ball may only come when a free lane next to the penguin is left.</summary>
        bool Fair(int sd, int l) { int me = run[sd].lane; for (int k = 0; k < 3; k++) if (k != l && !Lane(sd, k) && Mathf.Abs(k - me) <= 1) return !Lane(sd, l); return false; }
        int hint; void Hints()
        {
            float w = Course.Wrap(S), a = Course.ChasmA; if (w > a - 34 && w < a - 32 && hint != 1) { hint = 1; Hint?.Invoke("Swipe up with both thumbs to grab the ropes"); } else if (w > Course.RiverA - 26 && w < Course.RiverA - 24 && hint != 2) { hint = 2; Hint?.Invoke("River: swipe up to leap, down to dive"); } else if (w > 420 && w < 430) hint = 0;
            if (Rpg.D.tips < 1 && Dist > 4) { Rpg.D.tips = 1; Hint?.Invoke("Left thumb moves the left penguin, right thumb moves the right one"); }
        }

        // ------------------------------------------------------------ crash, revive, results
        public void Crash(Runner r, Ob o, bool fall)
        {
            if (phase != Phase.Play && phase != Phase.Intro) return; if (!online && !fall && !windUsed && UnityEngine.Random.value < Rpg.WindChance(Rpg.D.gear[5])) { windUsed = true; r.safeT = 2; if (o != null) Smash(o, r); Pop?.Invoke(r.side, "Second wind!", 1); Sfx.Play("shield", 1, r.side); return; }
            phase = Phase.Fallen; clean = false; combo = 0; fallWhy = fall ? "Missed the rope" : o == null ? "Crashed" : o.chase ? "Hit from behind" : o.need == Need.Slide ? "Slide under the gates" : o.need == Need.Jump ? "Jump over the logs" : "Change lane sooner"; r.Knock(fall); if (!fall && o != null) V *= .25f; run[1 - r.side].view.Play("Stumble", .1f); cam.Fall(r); cam.Shake(1); fx.Hit(r); Sfx.Play(fall ? "fall" : "crash"); Sfx.Rumble(false); storm = 0; warn.Clear(); App.Buzz(120); if (online) { Net.I.Crashed(Dist); Invoke(nameof(Finish), 1.7f); } else Invoke(nameof(TellFell), 1.15f);
        }
        void TellFell() { if (phase == Phase.Fallen) Fell?.Invoke(); }
        // ------------------------------------------------------------ race with a friend
        public void BeginRace(MapId m, int seed, int side) { CancelInvoke(); Begin(m, -1, Mathf.Max(1, seed)); online = true; me = side; pen[me].Wear(Rpg.D.outfit[0]); pen[1 - me].Wear(Net.I.peerFit); RaceStarted?.Invoke(); } public event Action RaceStarted;
        public void PeerDown() { if (phase == Phase.Over) return; raceWon = true; Pop?.Invoke(me, "Your friend crashed", 1); run[1 - me].Knock(false); Sfx.Play("win"); CancelInvoke(nameof(Finish)); Invoke(nameof(Finish), 1.8f); }
        public void PeerGone() { if (phase == Phase.Over) return; raceWon = false; Invoke(nameof(Finish), .6f); }
        void Remote(Runner r, float dt)
        {
            var p = Net.I ? Net.I.peer : null; if (p == null || r.st == Runner.St.Down) return; r.off = Mathf.Lerp(r.off, Mathf.Clamp(Net.I.PeerNow - Dist, -16, 24), 1 - Mathf.Exp(-6 * dt)); float u = Mathf.Lerp(r.u, Mathf.Clamp(p.u, -5, 5), 1 - Mathf.Exp(-16 * dt)); r.uv = (u - r.u) / Mathf.Max(dt, .001f); r.u = u; r.h = Mathf.Lerp(r.h, Mathf.Clamp(p.h, -3, 6), 1 - Mathf.Exp(-22 * dt)); var st = (Runner.St)Mathf.Clamp(p.st, 0, 4); if (st == r.st) return; r.st = st; r.view.Play(st == Runner.St.Jump ? "Jump" : st == Runner.St.Slide ? "Slide" : st == Runner.St.Swim ? "Swim" : st == Runner.St.Hang ? "Hang" : "Run", .1f);
        }
        public bool Revive() { int c = Rpg.ReviveCost(revives); if (phase != Phase.Fallen || Rpg.D.gems < c) return false; Rpg.D.gems -= c; Rpg.Save(); DoRevive(); return true; }
        public void DoRevive() { revives++; float w = Course.Wrap(S); if (w > Course.ChasmA - 1 && w < Course.ChasmB + 1) S += Course.ChasmB + 2 - w; spawner.ClearAhead(S - 8, 46); foreach (var r in run) r.Stand(); V = StartSpeed * .8f; phase = Phase.Play; cam.Follow(); Sfx.Play("revive"); }
        public void Finish()
        {
            if (phase == Phase.Over) return; phase = Phase.Over; CancelInvoke(nameof(TellFell)); Sfx.Rumble(false); storm = 0; var d = Rpg.D; float cm = Rpg.CoinMul(d.gear[3]) * (Rpg.Wearing(1) ? 1.1f : 1), xm = Rpg.XpMul(d.gear[4]) * (Rpg.Wearing(5) ? 1.2f : 1); prize = new Prize { coins = Mathf.RoundToInt(coins * cm), gems = gems, xp = Mathf.RoundToInt((Dist * .32f + coins * .8f + bestCombo * 4) * xm) };
            if (stage >= 0 && won) { var st = Rpg.GetStage(stage); int stars = Rpg.StageStars(st, coins, clean); prize.stars = stars; prize.stageWon = true; if (stars > d.stars[stage]) { prize.gems += (stars - d.stars[stage]) * 2; d.stars[stage] = stars; } prize.coins += 60 + stage * 12; }
            d.coins += prize.coins; d.gems += prize.gems; d.totalM += Dist; prize.levels = Rpg.AddXp(prize.xp); if (stage < 0) { if (Dist > d.best) { newBest = d.best > 0; d.best = Dist; } d.bestScore = Mathf.Max(d.bestScore, (int)Score); } d.bestCombo = Mathf.Max(d.bestCombo, bestCombo); Rpg.Save(); Cloud.Run((int)Dist, (int)d.best, coins, bestCombo, (int)map, online); cam.Result(); Sfx.Music(0); Ended?.Invoke();
        }
    }
    /// <summary>Plays by itself, for tests: proves that every row can be passed.</summary>
    public class Bot
    {
        readonly float[] acted = { -1, -1 }; float ropeAt = -1; public int only = -1;
        public void Think(Game g)
        {
            float w = Course.Wrap(g.S); if (w > Course.ChasmA - 5 && w < Course.ChasmA - 1 && g.S - ropeAt > 50) { ropeAt = g.S; g.Input(0, Dir.Up); g.Input(1, Dir.Up); return; }
            for (int sd = 0; sd < 2; sd++)
            {
                if (only >= 0 && sd != only) continue; var r = g.run[sd]; if (g.storm > 0) { if (g.Lane(sd, r.lane) && r.laneAge > .12f) { int a = r.lane - 1, b = r.lane + 1; if (a >= 0 && !g.Lane(sd, a)) g.Input(sd, Dir.Left); else if (b <= 2 && !g.Lane(sd, b)) g.Input(sd, Dir.Right); } }
                var rows = g.spawner.rows[sd]; for (int i = 0; i < rows.Count; i++) { var q = rows[i]; if (q.s < g.S + .3f) continue; float d = q.s - g.S; if (q.safe != r.lane && r.laneAge > .10f && (g.storm <= 0 || d < g.V * 1.1f && !g.Lane(sd, r.lane + System.Math.Sign(q.safe - r.lane))) && (i == 0 || rows[i - 1].s < g.S - .9f)) g.Input(sd, q.safe < r.lane ? Dir.Left : Dir.Right); else if (d < g.V * .30f && acted[sd] != q.s && q.safe == r.lane) { if (q.need == Need.Jump) { g.Input(sd, Dir.Up); acted[sd] = q.s; } else if (q.need == Need.Slide && d < g.V * .24f) { g.Input(sd, Dir.Down); acted[sd] = q.s; } } break; }
            }
        }
    }
}
