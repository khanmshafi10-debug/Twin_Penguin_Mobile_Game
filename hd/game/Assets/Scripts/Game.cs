using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace TwinPenguin
{
    /// <summary>One run from start to results: speed, collisions, score, power-ups, checkpoints, avalanche, revive. Plays with two penguins or with one (solo).</summary>
    public class Game : MonoBehaviour
    {
        public enum Phase { Menu, Intro, Play, Fallen, Over, Island }
        public static Game I; public World world; public Atmosphere atmos; public Spawner spawner; public CamRig cam; public Fx fx; public Runner[] run = new Runner[2]; public Penguin[] pen = new Penguin[2]; public Phase phase = Phase.Menu; public bool paused; public MapId map; public int stage = -1;
        public float S, V, Dist, Score, comboT, time; public int coins, gems, combo, bestCombo, revives, near, twins, laps, fish, fishAll, rings, jumps; public bool clean, newBest, won; public string fallWhy = ""; public Bot bot; float s0, t0, speedMul = 1; bool windUsed; int zone = -1, hour0, k0;
        /// <summary>Playing with one penguin: which one (0 blue, 1 orange), and the penguins that take part in this run.</summary>
        public bool solo; public int one; public Runner[] act = new Runner[0]; public bool Active(int i) => !solo || i == one; public Runner Lead => solo ? run[one] : run[0];
        public event Action<string, string, int> Toast; public event Action<int, string, int> Pop; public event Action Fell, Ended; public event Action<string> Hint, Entered;
        public bool online, raceWon; public int me; public struct Prize { public int coins, gems, xp, levels, stars; public bool stageWon; } public Prize prize;
        /// <summary>For tests only: start a run at this metre of the course.</summary>
        public string crash = ""; public static float TestFrom = -1; public static int TestHour = -1;

        public void Setup(int quality)
        {
            I = this; Course.Init(); world = new GameObject("World").AddComponent<World>(); atmos = new GameObject("Atmosphere").AddComponent<Atmosphere>(); fx = new GameObject("Fx").AddComponent<Fx>(); fx.Init(); cam = new GameObject("Camera").AddComponent<CamRig>(); cam.Init(this); var ob = new GameObject("Obstacles").transform; spawner = new Spawner(ob, world);
            for (int i = 0; i < 2; i++) { pen[i] = Penguin.Create(i, Rpg.D.outfit[i]); run[i] = new Runner(i, pen[i], this); } Mode(Rpg.D.solo, Rpg.D.one); Quality(quality); LoadMap((MapId)Rpg.D.map); Home();
        }
        public void Quality(int q) { Perf.Apply(q); world.SetQuality(q); foreach (var p in pen) p.Quality(q); fx.SetQuality(q); cam.SetQuality(q); if (isle) { isle.Quality(q); if (isle.On) Shader.SetGlobalFloat("_TPFar", 5000); } }
        void Mode(bool alone, int who) { solo = alone; one = Mathf.Clamp(who, 0, 1); act = solo ? new[] { run[one] } : new[] { run[0], run[1] }; for (int i = 0; i < 2; i++) if (pen[i].gameObject.activeSelf != Active(i)) pen[i].gameObject.SetActive(Active(i)); }
        public void LoadMap(MapId m) { if (built && map == m && (m != MapId.Split || builtSolo == solo)) return; map = m; builtSolo = solo; world.Build(m, solo); fx.Clear(); built = true; Sky(true); } bool built, builtSolo;
        // ------------------------------------------------------------ the open island
        /// <summary>Penguin Island, made the first time somebody goes there. fromIsle: this run was started at a gate on the island.</summary>
        public Isle isle; public bool fromIsle; public void Say(string a, string b, int kind) => Toast?.Invoke(a, b, kind);
        public void Explore()
        {
            CancelInvoke(); if (!isle) { isle = new GameObject("Penguin Island").AddComponent<Isle>(); isle.Init(this); } paused = false; Time.timeScale = 1; V = 0; Mode(Rpg.D.solo, Rpg.D.one); spawner.Reset(1, 1e6f, solo, one); fx.Clear(); world.Show(false); phase = Phase.Island; fromIsle = false; for (int i = 0; i < 2; i++) { run[i].Reset(); pen[i].Wear(Rpg.D.outfit[i]); pen[i].Flash(Color.white, 0); } int lead = solo ? one : 0; isle.Enter(pen[lead], solo ? null : pen[1 - lead], Perf.Level); Sfx.Music(0);
        }
        void OffIsle() { if (!isle || !isle.On) return; isle.Leave(); world.Show(true); }
        public void Home()
        {
            OffIsle(); fromIsle = false; phase = Phase.Menu; paused = false; Time.timeScale = 1; Mode(Rpg.D.solo, Rpg.D.one); LoadMap(map); Course.Restart(Course.N - 2); S = Course.Len + 21; world.Moved(); V = 0; /* one lap in, so there is scenery behind the penguins too */ spawner.Reset(1, 1e6f, solo, one);
            for (int i = 0; i < 2; i++) { run[i].Reset(); pen[i].Wear(Rpg.D.outfit[i]); pen[i].ResetSprings(); } Pose(); Sky(true); cam.Menu(); fx.Clear(); Sfx.Music(0);
        }
        /// <summary>Penguins wait for the menu: side by side, or one alone.</summary>
        void Pose() { for (int i = 0; i < 2; i++) { if (!Active(i)) continue; pen[i].Flash(Color.white, 0); pen[i].transform.SetPositionAndRotation(Course.Pos(S, solo ? .1f : i == 0 ? -.62f : .62f, 0), Course.Face(S) * Quaternion.Euler(0, solo ? -6 : i == 0 ? 12 : -12, 0)); pen[i].Play("Idle", .2f); } }
        /// <summary>Lets the menu show another penguin while an outfit is chosen.</summary>
        public void Peek(int who) { for (int i = 0; i < 2; i++) pen[i].gameObject.SetActive(!solo || i == who); if (!solo) return; pen[who].transform.SetPositionAndRotation(Course.Pos(S, .1f, 0), Course.Face(S)); pen[who].ResetSprings(); pen[who].Play("Idle", .2f); }

        public void Begin(MapId m, int stageNo = -1, int seed = 0, bool race = false)
        {
            bool gate = phase == Phase.Island; OffIsle(); fromIsle = gate || fromIsle && phase == Phase.Over; stage = stageNo; Mode(!race && Rpg.D.solo, Rpg.D.one); LoadMap(m); float at = TestFrom >= 0 ? TestFrom : stage >= 0 ? Rpg.GetStage(stage).start : 0; int c = Course.N + Mathf.FloorToInt(at / Course.Chunk); Course.Restart(c - 2); world.Moved(); s0 = S = Course.Len + at + 6;
            paused = false; Time.timeScale = 1; Dist = Score = comboT = time = 0; coins = gems = combo = bestCombo = revives = near = twins = laps = fish = fishAll = rings = jumps = 0; clean = true; newBest = won = windUsed = false; speedMul = 1; V = StartSpeed; prize = new Prize(); phase = Phase.Intro; t0 = hold = 0; nextStorm = 420; storm = 0; warn.Clear(); hint = 0; zone = -1; k0 = Night(S); hour0 = TestHour >= 0 ? TestHour : race ? 0 : stage >= 0 ? stage % 3 : Rpg.D.runs % 3;
            online = race; raceWon = false; spawner.speedAt = SpeedFor; spawner.fish = stage < 0 && !race; spawner.Reset(seed != 0 ? seed : UnityEngine.Random.Range(1, 1 << 30), S, solo, one); fx.Clear(); for (int i = 0; i < 2; i++) { run[i].Reset(); pen[i].Wear(Rpg.D.outfit[i]); pen[i].ResetSprings(); if (Active(i) && Rpg.D.outfit[i] == 4) run[i].shieldT = 60; } Sky(true); cam.Intro(); Rpg.RunStarted(); Rpg.D.runs++; Sfx.Music(1); Sfx.Play("go", .8f);
        }
        float StartSpeed => stage >= 0 ? Rpg.GetStage(stage).speed : solo ? 12 : 11.2f; float SpeedFor(float d) => stage >= 0 ? Mathf.Min(StartSpeed + d * .0035f, 24.5f) : solo ? 12 + 14 * (1 - Mathf.Exp(-d / 2100)) : 11.2f + 12.3f * (1 - Mathf.Exp(-d / 1700)); float Target => SpeedFor(Dist); public float Plan => Target;
        public float Goal => stage >= 0 ? Rpg.GetStage(stage).metres : 0; public float ScoreMul => (1 + Rpg.D.level * .03f) * (1 + Mathf.Min(combo, 60) / 12f) * (Wears(2) ? 1.15f : 1); bool Wears(int fit) => solo ? Rpg.D.outfit[one] == fit : Rpg.Wearing(fit);

        // ------------------------------------------------------------ day, sunset, night: the light changes inside every cave, where nobody can see it happen
        static int Night(float s) => Mathf.FloorToInt((s - 1250) / Course.Len) + Mathf.FloorToInt((s - 2500) / Course.Len);
        void Sky(bool now) { var l = map == MapId.Split && solo ? world.Side(0, S) == Biome.Alpine ? MapId.Alpine : MapId.Jungle : map; var h = phase == Phase.Menu ? Hour.Day : (Hour)(((Night(S) - k0 + hour0) % 3 + 3) % 3); if (now || l != atmos.Map || h != atmos.Hour) atmos.Apply(l, h); atmos.Cave(Course.Dark(S)); atmos.Lamp(Course.Pos(S - 2.5f, solo ? run[one].u : 0, 4.2f)); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (phase == Phase.Island) { if (paused || dt <= 0) isle.Draw(); else { isle.Tick(dt); fx.Pieces(); } return; } world.Look(phase == Phase.Menu || phase == Phase.Intro ? cam.transform.forward : Vector3.zero); if (phase == Phase.Menu) { world.Tick(S, cam.transform.position); spawner.Tick(0, S, 0, cam.transform.position); return; }
            if (paused || dt <= 0) { world.Tick(S, cam.transform.position); spawner.Tick(0, S, V, cam.transform.position); return; }
            int n = Mathf.CeilToInt(dt / .0125f); for (int i = 0; i < n && phase != Phase.Over; i++) Step(dt / n); if (phase == Phase.Over) { V = Mathf.MoveTowards(V, 0, dt * 20); spawner.Roll(dt, S); } foreach (var r in act) r.Show(dt, S, V); Sky(false); spawner.Tick(dt, S, V, cam.transform.position); world.Tick(S, cam.transform.position); fx.Tick(dt); if (S > Course.Base * Course.Chunk + 2200) Rebase();
        }
        void Rebase() { int n = Mathf.FloorToInt(S / Course.Chunk) - 1; var a = Course.Pos(S); Course.Rebase(n); var off = Course.Pos(S) - a; cam.transform.position += off; foreach (var p in pen) { p.transform.position += off; p.ShiftSprings(off); } fx.Shift(off); world.Moved(); }

        float hold; void Step(float dt)
        {
            // a race starts when both phones are running it: the quicker one waits at the line (at most 6 s)
            if (online && Net.On && Net.I.peer == null && hold < 6) { if (hold <= 0) { foreach (var p in pen) p.Play("Idle", .1f); Hint?.Invoke("Waiting for your friend"); } hold += dt; V = 0; return; }
            if (hold > 0 && hold < 99) { hold = 99; V = StartSpeed; foreach (var p in pen) p.Play("Run", .12f); cam.Intro(); Sfx.Play("go", .8f); Hint?.Invoke("Go!"); }
            time += dt; if (phase == Phase.Intro) { t0 += dt; if (t0 > 1.5f) phase = Phase.Play; }
            if (phase == Phase.Fallen) { V = Mathf.MoveTowards(V, 0, dt * 26); S += V * dt; spawner.Roll(dt, S); foreach (var r in act) { if (online && r.side != me) Remote(r, dt); else r.Step(dt, V); } return; }
            if (bot != null) bot.Think(this); bool dash = false; foreach (var r in act) dash |= r.dashT > 0; speedMul = Mathf.MoveTowards(speedMul, dash ? (online ? 1.12f : 1.45f) : 1, dt * 1.6f); float keep = 1; if (online && Net.On && Net.I.peer != null) keep = 1 + Mathf.Clamp((Net.I.PeerNow - Dist) * .022f, -.10f, .16f); V = Mathf.MoveTowards(V, Target * speedMul * keep, dt * 9); float ds = V * dt; S += ds; spawner.Roll(dt, S); Dist += ds; Score += ds * 1.6f * ScoreMul; if ((comboT -= dt) <= 0 && combo > 0) combo = 0;
            spawner.extra = stage >= 0 ? Rpg.GetStage(stage).extra : 0; spawner.Fill(S, V, Dist); foreach (var r in act) { if (online && r.side != me) { Remote(r, dt); continue; } r.Step(dt, V); if (phase != Phase.Play && phase != Phase.Intro) return; } Hits(); if (phase == Phase.Fallen) return; Take(dt); if (!online) Storm(dt); Hints(); Road(ds);
            if (((int)Dist) / 100 != ((int)(Dist - ds)) / 100) Rpg.Track(Rpg.Q.Run, 100);
            if (stage >= 0 && Dist >= Goal) { won = true; foreach (var r in act) r.view.Play("Cheer", .2f); Sfx.Play("win"); Finish(); }
        }
        /// <summary>Checkpoint arches, laps and the names of the places.</summary>
        void Road(float ds)
        {
            foreach (float g in Course.Gates)
            {
                if (Mathf.FloorToInt((S - g) / Course.Len) == Mathf.FloorToInt((S - ds - g) / Course.Len)) continue; bool lap = g >= Course.Len; if (lap) { laps++; fish = 0; } int c = online ? 0 : lap ? 40 + 20 * laps : 10; coins += c; if (lap && !online) gems += 2; Score += (lap ? 1000 : 250) * ScoreMul; Rpg.Track(Rpg.Q.Gate, 1); fx.Party(S + 4); Sfx.Play(lap ? "lap" : "mile", .8f);
                if (stage < 0) Toast?.Invoke(lap ? $"Lap {laps} complete!" : "Checkpoint", online ? $"{(int)Dist} m" : lap ? $"+{c} coins and 2 gems" : $"{(int)Dist} m, +{c} coins", lap ? 1 : 0);
            }
            int z = Course.ZoneAt(S); if (z == zone) return; zone = z; if (Dist > 12) Entered?.Invoke(Course.Name(S, atmos.Map == MapId.Alpine));
        }

        // ------------------------------------------------------------ hits
        void Hits()
        {
            for (int i = spawner.obs.Count - 1; i >= 0; i--)
            {
                if (i >= spawner.obs.Count) continue; var o = spawner.obs[i]; if (online && o.side != me) continue; var r = run[o.side]; float ds = o.s - S; if (ds > 3 || ds < -3) { if (ds < -3 && !o.passed) { o.passed = true; } continue; }
                float du = Mathf.Abs(r.u - o.U(S)); if (o.need == Need.Ramp) { float k = .5f - ds / Runner.RampLen; if (k > 0 && k < 1 && du < .74f) r.Ride(k); continue; }
                bool along = Mathf.Abs(ds) < o.half + .24f; float foot = r.h, head = r.h + r.Body; bool level = foot < o.hi - .10f && head > o.lo + .06f;
                if (along && level && du < o.wide + .24f)
                {
                    if (r.dashT > 0) { Smash(o, r); Rpg.Track(Rpg.Q.Dash, 1); continue; } if (r.safeT > 0) continue;
                    bool side = du > .52f && r.laneAge < .30f; if (side && r.stumbleT <= 0 && (r.st == Runner.St.Run || r.st == Runner.St.Glide) && !o.chase) { r.Stumble(); clean = false; combo = 0; cam.Shake(.35f); Sfx.Play("bump", .9f, r.side); Pop?.Invoke(r.side, "Careful!", 2); App.Buzz(30); continue; }
                    if (du < o.wide + .10f) { if (r.shieldT > 0) { r.shieldT = 0; r.safeT = 1.2f; Smash(o, r); Pop?.Invoke(r.side, "Shield saved you", 1); Sfx.Play("shield", 1, r.side); continue; } Crash(r, o, false); return; }
                }
                if (!o.passed && ds < -o.half - .3f) { o.passed = true; if (du < .6f) { combo++; comboT = 5.5f; bestCombo = Mathf.Max(bestCombo, combo); Rpg.Track(Rpg.Q.Combo, combo, true); Score += 25 * ScoreMul; if (o.need == Need.Jump) Rpg.Track(Rpg.Q.Jump, 1); if (o.need == Need.Slide) Rpg.Track(Rpg.Q.Slide, 1); } else if (r.from == o.lane && r.laneAge < .42f && du < 1.75f) { near++; Rpg.Track(Rpg.Q.Near, 1); Bonus(r, "Close call", 60); Sfx.Play("near", .5f, r.side); } }
            }
        }
        void Smash(Ob o, Runner r) { fx.Smash(o, o.U(S), V); spawner.Remove(o); cam.Shake(.45f); Score += 50 * ScoreMul; Sfx.Play(o.need == Need.Slide || o.kit == "Ob_Log" || o.kit == "Ob_Crate" || o.kit == "Ob_Barrel" || o.kit == "Ob_Sled" ? "wood" : "ice", .9f, r.side); App.Buzz(20); }
        public void Bonus(Runner r, string t, int pts) { combo++; comboT = 5.5f; bestCombo = Mathf.Max(bestCombo, combo); Rpg.Track(Rpg.Q.Combo, combo, true); int p = Mathf.RoundToInt(pts * ScoreMul); Score += p; Pop?.Invoke(r.side, $"{t} +{p}", 0); }
        public void Did(Rpg.Q q) { if (q == Rpg.Q.Ramp) jumps++; Rpg.Track(q, 1); }
        public void Moved(Runner r, Dir d) { if (online || solo) return; var o = run[1 - r.side]; if (phase == Phase.Play && Time.time - o.lastMoveAt < .14f && o.lastMove == d && Time.time - twinAt > .5f) { twinAt = Time.time; twins++; Rpg.Track(Rpg.Q.Twin, 1); Bonus(r, "Twin move", 45); Sfx.Play("twin", .5f); } } float twinAt;
        /// <summary>One swipe. Playing alone, both halves of the screen move the same penguin.</summary>
        public void Input(int side, Dir d) { if (paused || phase == Phase.Menu || phase == Phase.Island || phase == Phase.Over || phase == Phase.Fallen) return; var r = run[solo ? one : online ? me : side]; r.Swipe(d); if (d == Dir.Up || d == Dir.Down) Moved(r, d); }
        void Take(float dt)
        {
            foreach (var p in spawner.picks)
            {
                if (p.dead || p.s > S + 14) continue; var r = run[p.side]; if (online && p.side != me) { if (p.s < S + r.off + .2f && Mathf.Abs(p.u - r.u) < .8f) p.dead = true; continue; } float ds = p.s - S; bool mag = r.magnetT > 0 && p.kind == 0 && ds < 12 && ds > -1.5f;
                if (mag) { p.pull += dt * 4.5f; float k = Mathf.Min(1, p.pull); p.u = Mathf.Lerp(p.u, r.u, k * .35f); p.h = Mathf.Lerp(p.h, r.h + .5f, k * .35f); p.s = Mathf.Lerp(p.s, S + .2f, k * .16f); ds = p.s - S; }
                bool ring = p.kind == Pick.Ring; if (Mathf.Abs(ds) < (ring ? .5f : .75f) && Mathf.Abs(p.u - r.u) < .80f && p.h > r.h - .55f && p.h < r.h + (ring ? 1.45f : 1.75f)) { p.dead = true; Got(p, r); }
            }
        }
        void Got(Pick p, Runner r)
        {
            var at = Course.Pos(p.s, p.u, p.h + .2f); fx.Sparkle(at, p.kind); if (p.kind == 0) { int n = r.doubleT > 0 ? 2 : 1; coins += n; Score += 5 * n * ScoreMul; Rpg.Track(Rpg.Q.Coins, n); Sfx.Coin(r.side); return; }
            if (p.kind == 1) { gems++; Rpg.Track(Rpg.Q.Gems, 1); Pop?.Invoke(r.side, "+1 gem", 1); Sfx.Play("gem", .9f, r.side); return; } var g = Rpg.D.gear;
            if (p.kind == Pick.Ring) { rings++; coins += 3; Rpg.Track(Rpg.Q.Ring, 1); Bonus(r, "Through the ring", 60); Sfx.Play("ring", .8f, r.side); return; } App.Buzz(15);
            if (p.kind == Pick.Fish) { fish++; fishAll++; coins += 25; Rpg.D.goldFish++; Rpg.Track(Rpg.Q.Fish, 1); Sfx.Play("gold", 1, r.side); bool all = fish == Course.Fish.Length; if (all) { Rpg.D.chests[1]++; Toast?.Invoke("All 5 golden fish!", "You won a silver chest", 1); } else Toast?.Invoke($"Golden fish {fish} of 5", "Find all five in one lap for a chest", 0); return; }
            if (p.kind == 2) { r.magnetT = Rpg.MagnetTime(g[1]) * (Wears(3) ? 1.25f : 1); Pop?.Invoke(r.side, "Fish magnet", 1); Sfx.Play("power", .9f, r.side); } if (p.kind == 3) { foreach (var a in act) if (!online || a == r) { a.dashT = Rpg.DashTime(g[2]); a.stumbleT = 0; } /* one speed for both, so both get the dash */ Pop?.Invoke(r.side, "Rocket dash", 1); Sfx.Play("dash", 1, r.side); cam.Shake(.3f); } if (p.kind == 4) { r.shieldT = Rpg.ShieldTime(g[0]); Pop?.Invoke(r.side, "Shield on", 1); Sfx.Play("power", .9f, r.side); } if (p.kind == Pick.Double) { r.doubleT = Rpg.DoubleTime; Pop?.Invoke(r.side, "Double coins", 1); Sfx.Play("power", .9f, r.side, 1.12f); }
        }

        // ------------------------------------------------------------ avalanche
        public float storm; float stormAll = 7.5f, nextStorm, ballT; readonly List<(int sd, int lane, float t)> warn = new List<(int, int, float)>(); public bool Lane(int sd, int lane) { foreach (var x in warn) if (x.sd == sd && x.lane == lane) return true; foreach (var o in spawner.obs) if (o.chase && o.side == sd && o.lane == lane && o.s < S + 1.2f) return true; return false; }
        void Storm(float dt)
        {
            if (storm <= 0) { if (Dist > nextStorm && Course.StormFits(S) && (stage < 0 || stage % 10 >= 5 || stage >= Rpg.PartTwo)) { ballT = 26 / Mathf.Max(8, V) + .25f; storm = stormAll = 6.5f + ballT; /* the first marked lane comes only after the obstacles that were already close are passed */ spawner.ClearAhead(S + 26, 200); spawner.quietTo = S + V * (storm + 1.1f); bool j = atmos.Map == MapId.Jungle; Toast?.Invoke(j ? "Rockfall!" : "Avalanche!", "Leave the marked lanes", 2); Sfx.Play("alarm", .9f); Sfx.Rumble(true); App.Buzz(80); } return; }
            storm -= dt; cam.Shake(.16f); fx.Avalanche(dt, Mathf.Clamp01(Mathf.Min(storm, stormAll - storm))); if ((ballT -= dt) <= 0 && storm > 2.3f) { ballT = Mathf.Lerp(1.25f, .85f, Spawner.Hard(Dist)); int first = UnityEngine.Random.Range(0, 2); for (int k = 0; k < (Dist > 900 ? 2 : 1); k++) { int sd = solo ? one : (first + k) % 2, all = run[sd].Lanes, l = UnityEngine.Random.value < .6f && !(solo && k > 0) ? run[sd].lane : UnityEngine.Random.Range(0, all); if (!Fair(sd, l)) continue; warn.Add((sd, l, 1.0f)); fx.Mark(sd, l, 1.7f); } Sfx.Play("warn", .5f); }
            for (int i = warn.Count - 1; i >= 0; i--) { var x = warn[i]; x.t -= dt; if (x.t <= 0) { warn.RemoveAt(i); spawner.Chaser(x.sd, x.lane, S - 9, V + 15); Sfx.Play("roll", .8f, x.sd); } else warn[i] = x; }
            if (storm <= 0) { nextStorm = Dist + 700; warn.Clear(); Sfx.Rumble(false); Rpg.Track(Rpg.Q.Dodge, 1); foreach (var r in act) if (r.st != Runner.St.Down) { Bonus(r, "Survived", 150); } }
        }
        /// <summary>A second ball may only come when a free lane next to the penguin is left.</summary>
        bool Fair(int sd, int l) { int me = run[sd].lane; for (int k = 0; k < run[sd].Lanes; k++) if (k != l && !Lane(sd, k) && Mathf.Abs(k - me) <= 1) return !Lane(sd, l); return false; }
        int hint; void Hints()
        {
            float w = Course.Wrap(S); void At(float m, int id, string t) { if (w > m && w < m + 2.5f && hint != id) { hint = id; if (Rpg.D.runs <= 25) Hint?.Invoke(t); } }
            At(Course.Chasm(w).a - 34, 1, solo ? "Swipe up to grab the rope" : "Swipe up with both thumbs to grab the ropes"); At(Course.River(w).a - 26, 2, "River: swipe up to leap, down to dive"); At(Course.Flight(w).a - 34, 3, "Glider: swipe up to climb, down to dive");
            if (Rpg.D.tips < 1 && Dist > 4) { Rpg.D.tips = 1; Hint?.Invoke(solo ? "Swipe anywhere: sideways, up to jump, down to slide" : "Left thumb moves the left penguin, right thumb moves the right one"); }
            if (Rpg.D.tips == 1 && Dist > 40) foreach (var o in spawner.obs) if (o.need == Need.Ramp && o.s > S + 14 && o.s < S + 40) { Rpg.D.tips = 2; Hint?.Invoke("Run up the ramp for a big jump"); break; }
        }

        // ------------------------------------------------------------ crash, revive, results
        public void Crash(Runner r, Ob o, bool fall)
        {
            if (phase != Phase.Play && phase != Phase.Intro) return; if (!online && !fall && !windUsed && UnityEngine.Random.value < Rpg.WindChance(Rpg.D.gear[5])) { windUsed = true; r.safeT = 2; if (o != null) Smash(o, r); Pop?.Invoke(r.side, "Second wind!", 1); Sfx.Play("shield", 1, r.side); return; }
            crash = $"{r.side} {r.st} h {r.h:0.00} vy {r.vy:0.0} V {V:0.0} plan {Target:0.0} dash {r.dashT:0.0} storm {storm:0.0} lane {r.lane} from {r.from} age {r.laneAge:0.00} u {r.u:0.0} hit {(o == null ? "-" : o.kit + " lane " + o.lane + " ds " + (o.s - S).ToString("0.00"))}"; phase = Phase.Fallen; clean = false; combo = 0; fallWhy = fall ? "Missed the rope" : o == null ? "Crashed" : o.chase ? "Hit from behind" : o.kit == "Balloon" ? "Steer around the balloons" : o.sway > 0 ? "Watch the moving obstacles" : o.need == Need.Slide ? "Slide under the gates" : o.need == Need.Jump ? "Jump over the logs" : "Change lane sooner"; r.Knock(fall || r.st == Runner.St.Glide); if (!fall && o != null) V *= .25f; if (!solo) run[1 - r.side].view.Play("Stumble", .1f); cam.Fall(r); cam.Shake(1); fx.Hit(r); Sfx.Play(fall ? "fall" : "crash"); Sfx.Rumble(false); storm = 0; warn.Clear(); App.Buzz(120); if (online) { Net.I.Crashed(Dist); Invoke(nameof(Finish), 1.7f); } else Invoke(nameof(TellFell), 1.15f);
        }
        void TellFell() { if (phase == Phase.Fallen) Fell?.Invoke(); }
        // ------------------------------------------------------------ race with a friend
        public void BeginRace(MapId m, int seed, int side) { CancelInvoke(); Begin(m, -1, Mathf.Max(1, seed), true); me = side; pen[me].Wear(Rpg.D.outfit[0]); pen[1 - me].Wear(Net.I.peerFit); RaceStarted?.Invoke(); } public event Action RaceStarted;
        public void PeerDown() { if (phase == Phase.Over) return; raceWon = true; Pop?.Invoke(me, "Your friend crashed", 1); run[1 - me].Knock(false); Sfx.Play("win"); CancelInvoke(nameof(Finish)); Invoke(nameof(Finish), 1.8f); }
        public void PeerGone() { if (phase == Phase.Over) return; raceWon = false; Invoke(nameof(Finish), .6f); }
        void Remote(Runner r, float dt)
        {
            var p = Net.I ? Net.I.peer : null; if (p == null || r.st == Runner.St.Down) return; r.off = Mathf.Lerp(r.off, Mathf.Clamp(Net.I.PeerNow - Dist, -16, 24), 1 - Mathf.Exp(-6 * dt)); float u = Mathf.Lerp(r.u, Mathf.Clamp(p.u, -5, 5), 1 - Mathf.Exp(-16 * dt)); r.uv = (u - r.u) / Mathf.Max(dt, .001f); r.u = u; r.h = Mathf.Lerp(r.h, Mathf.Clamp(p.h, -3, 6), 1 - Mathf.Exp(-22 * dt)); var st = p.st == (int)Runner.St.Glide ? Runner.St.Glide : (Runner.St)Mathf.Clamp(p.st, 0, 4); if (st == r.st) return; r.st = st; r.view.Play(st == Runner.St.Jump ? "Jump" : st == Runner.St.Slide ? "Slide" : st == Runner.St.Swim ? "Swim" : st == Runner.St.Hang || st == Runner.St.Glide ? "Hang" : "Run", .1f);
        }
        public bool Revive() { int c = Rpg.ReviveCost(revives); if (phase != Phase.Fallen || Rpg.D.gems < c) return false; Rpg.D.gems -= c; Rpg.Save(); DoRevive(); return true; }
        public void DoRevive() { revives++; float w = Course.Wrap(S); var c = Course.Chasm(w); if (w > c.a - 1 && w < c.b + 1) S += c.b + 2 - w; spawner.ClearAhead(S - 8, 46); foreach (var r in act) r.Stand(); V = StartSpeed * .8f; phase = Phase.Play; cam.Follow(); Sfx.Play("revive"); }
        public void Finish()
        {
            if (phase == Phase.Over) return; phase = Phase.Over; CancelInvoke(nameof(TellFell)); Sfx.Rumble(false); storm = 0; warn.Clear(); var d = Rpg.D; float cm = Rpg.CoinMul(d.gear[3]) * (Wears(1) ? 1.1f : 1), xm = Rpg.XpMul(d.gear[4]) * (Wears(5) ? 1.2f : 1); prize = new Prize { coins = Mathf.RoundToInt(coins * cm), gems = gems, xp = Mathf.RoundToInt((Dist * .32f + coins * .8f + bestCombo * 4 + rings * 5 + laps * 150) * xm) };
            if (stage >= 0 && won) { int stars = Rpg.StageStars(Rpg.StageCoins(stage, solo), coins, clean); prize.stars = stars; prize.stageWon = true; if (stars > d.stars[stage]) { prize.gems += (stars - d.stars[stage]) * 2; d.stars[stage] = stars; } prize.coins += Rpg.StagePay(stage); }
            d.coins += prize.coins; d.gems += prize.gems; d.totalM += Dist; prize.levels = Rpg.AddXp(prize.xp); if (stage < 0) { float old = solo ? d.bestSolo : d.best; if (Dist > old) { newBest = old > 0; if (solo) d.bestSolo = Dist; else d.best = Dist; } d.bestScore = Mathf.Max(d.bestScore, (int)Score); } d.bestCombo = Mathf.Max(d.bestCombo, bestCombo); Rpg.Save(); Cloud.Run((int)Dist, (int)Mathf.Max(d.best, d.bestSolo), coins, bestCombo, (int)map, online); cam.Result(); Sfx.Music(0); Ended?.Invoke();
        }
    }
    /// <summary>Plays by itself, for tests: proves that every row can be passed.</summary>
    public class Bot
    {
        readonly float[] acted = { -1, -1 }; float ropeAt = -1; public int only = -1;
        public void Think(Game g)
        {
            float w = Course.Wrap(g.S), a = Course.Chasm(w).a; if (w > a - 5 && w < a - 1 && g.S - ropeAt > 50) { ropeAt = g.S; foreach (var r in g.act) g.Input(r.side, Dir.Up); return; }
            foreach (var r in g.act)
            {
                int sd = r.side; if (only >= 0 && sd != only) continue; { if (g.Lane(sd, r.lane) && r.laneAge > .12f) { int x = r.lane - 1, b = r.lane + 1; if (x >= 0 && !g.Lane(sd, x)) g.Input(sd, Dir.Left); else if (b < r.Lanes && !g.Lane(sd, b)) g.Input(sd, Dir.Right); } }
                var rows = g.spawner.rows[sd]; for (int i = 0; i < rows.Count; i++) { var q = rows[i]; if (q.s < g.S + .3f) continue; float d = q.s - g.S; if (q.safe != r.lane && r.laneAge > .10f && (g.storm <= 0 || d < g.V * 1.1f) && !g.Lane(sd, r.lane + Math.Sign(q.safe - r.lane)) && (i == 0 || rows[i - 1].s < g.S - .9f)) g.Input(sd, q.safe < r.lane ? Dir.Left : Dir.Right); else if (d < g.V * .30f && acted[sd] != q.s && q.safe == r.lane) { if (q.need == Need.Jump) { g.Input(sd, Dir.Up); acted[sd] = q.s; } else if (q.need == Need.Slide && d < g.V * .24f) { g.Input(sd, Dir.Down); acted[sd] = q.s; } } break; }
            }
        }
    }
}
