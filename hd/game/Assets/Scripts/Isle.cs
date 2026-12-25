using System; using System.Collections.Generic; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>Life on Penguin Island: people with jobs, chests, golden fish, coins, places to find, run gates, and the friends that walk behind you. The screen only shows what is here.</summary>
    public class Isle : MonoBehaviour
    {
        public enum UseKind { None, Talk, Chest, Gate, Rest } public UseKind use; public int useAt; public Land.Folk talkTo;
        public Island land; public Walker me; public readonly IsleCam eye = new IsleCam(); Game g; public static IsleSave D => Rpg.D.isle;
        /// <summary>What the thumbs want: walking direction on the screen, and turning of the camera in degrees.</summary>
        public Vector2 stick, turn; public bool talking, On; public int place = -1; public string placeName = "";
        /// <summary>Text above the penguin, first time in a place, a job that is finished, somebody to talk to, short tips.</summary>
        public event Action<string, int> Pop; public event Action<Land.Place, bool> Found; public event Action<Land.Folk> Won; public event Action<string> Tip; public event Action Changed;

        Penguin[] folk; readonly Penguin[] chick = new Penguin[3]; readonly GameObject[] chest = new GameObject[Land.Chests.Length], fish = new GameObject[Land.Fish.Length], shell = new GameObject[Land.Shells.Length], bowl = new GameObject[4], lakeFish = new GameObject[5]; GameObject door, wing, wing2; int doorId = -1; float doorK; readonly List<GameObject> rings = new List<GameObject>(); GameObject mark; readonly List<(Vector3 p, float back)> coin = new List<(Vector3, float)>(); readonly Matrix4x4[] cm = new Matrix4x4[250]; Penguin pal; float scan, saveT, cave; bool ready;
        struct Step { public Vector3 p; public float yaw, s; public Walker.St st; } readonly List<Step> path = new List<Step>(); float walked;

        // ------------------------------------------------------------ arriving and leaving
        /// <summary>Makes the ground, the scenery and everybody who lives here, step by step. Gives back how much is done, 0 to 1.</summary>
        public IEnumerable<float> Init(Game game) { g = game; land = new GameObject("Land").AddComponent<Island>(); land.transform.SetParent(transform, false); foreach (float p in land.Build()) yield return p * .80f; foreach (float p in Things()) yield return .80f + p * .20f; ready = true; }
        public void Enter(Penguin lead, Penguin second, int quality)
        {
            if (!ready) return; gameObject.SetActive(true); On = true; Shader.SetGlobalFloat("_TPFar", 5000); Quality(quality); me = new Walker(lead, g.fx) { canGlide = D.glider }; me.Did += Did; pal = second; lead.transform.SetParent(null, false); var at = D.seen && (D.x != 0 || D.z != 0) ? new Vector2(D.x, D.z) : Land.Start; float yaw = D.seen ? D.yaw : 0; if (Net.In) { at = Spot(Land.Start.x + (Net.I.me - 1.5f) * 1.8f, Land.Start.y); yaw = 0; } /* friends meet in the village */ Sky(); Go(at, yaw); talking = false; stick = turn = Vector2.zero; use = UseKind.None; place = -1; D.seen = true; saveT = 20; Stop(); Refresh();
        }
        public void Leave() { if (!On) return; Remember(); Stop(); On = false; if (wing) wing.SetActive(false); if (wing2) wing2.SetActive(false); me.view.Wet(0); gameObject.SetActive(false); Rpg.Save(); }
        public void Remember() { if (!On || me == null) return; var p = me.p; if (Land.Height(p.x, p.z) < -.3f && !me.onSolid) return; D.x = p.x; D.z = p.z; D.yaw = me.yaw; }
        public void Quality(int q) { if (!ready) return; land.SetQuality(q); foreach (var p in folk) p.Quality(Mathf.Min(q, 1)); foreach (var c in chick) c.Quality(0); }
        void Sky() { g.atmos.Apply(MapId.Split, (Hour)D.hour, true); g.atmos.Cave(0); cave = 0; }
        /// <summary>To any place on the island, on the ground.</summary>
        public void Go(Vector2 at, float yaw) { float up = Land.Height(at.x, at.y); if (up < 0) up = Mathf.Max(up, Land.Floor(at.x, at.y, 3, out _)); /* on the bridge, not in the river under it */ me.Place(new Vector3(at.x, up + .5f, at.y), yaw); eye.Reset(yaw); path.Clear(); walked = 0; for (int i = 40; i >= 0; i--) { var b = me.p - me.Fwd * (i * .16f); b.y = Land.Floor(b.x, b.z, me.p.y + .6f, out _); path.Add(new Step { p = b, yaw = yaw, s = walked = (40 - i) * .16f, st = Walker.St.Walk }); } eye.Tick(g.cam.cam, me, .02f); g.fx.Clear(); land.View(g.cam.cam, true); if (pal) pal.ResetSprings(); Sleep(); }
        /// <summary>Sit at a fire: day, sunset, night.</summary>
        public void Rest() { D.hour = (D.hour + 1) % 3; Sky(); Rpg.Save(); Sfx.Play("spring", .7f); if (Net.In) Net.I.Hour(D.hour); } public void SetHour(int h) { h = Mathf.Clamp(h, 0, 2); if (h == D.hour) return; D.hour = h; if (On) Sky(); }
        /// <summary>To a friend: free ground close to them.</summary>
        public void GoNear(Vector3 p) { var at = Spot(p.x + 1.4f, p.z + 1.4f); if ((at - new Vector2(p.x, p.z)).magnitude > 14) at = Spot(p.x, p.z); if (Track is Land.Job j && (j == Land.Job.Slide || j == Land.Job.Glider) && racing) MakeRings(j); Go(at, Mathf.Atan2(p.x - at.x, p.z - at.y) * Mathf.Rad2Deg); place = -1; Changed?.Invoke(); }
        /// <summary>Somebody came into the room or the room was left while walking here: only the own penguin stays, or the second one comes back.</summary>
        public void Pal(Penguin second) { pal = second; if (!second) { if (wing2) wing2.SetActive(false); return; } second.ResetSprings(); }

        // ------------------------------------------------------------ things
        GameObject Kit3(string n, Vector3 at, float yaw, float size, bool snow, bool shadow = true) { var o = Kit.I.Spawn(n, snow ? Biome.Alpine : Biome.Jungle, transform, true, shadow); o.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); o.transform.localScale = Vector3.one * size; return o; }
        static Vector3 Ground(Vector2 p, float up = 0) => new Vector3(p.x, Mathf.Max(Land.Height(p.x, p.y), -9) + up, p.y); static float Off(Vector3 a, float x, float z) => new Vector2(a.x - x, a.z - z).magnitude;
        IEnumerable<float> Things()
        {
            folk = new Penguin[Land.People.Length]; for (int i = 0; i < folk.Length; i++) { var f = Land.People[i]; var p = folk[i] = Penguin.Create(f.who, f.fit, transform); p.name = f.name; p.Scarf(f.scarf); p.transform.SetPositionAndRotation(Ground(new Vector2(f.x, f.z)), Quaternion.Euler(0, f.yaw, 0)); p.transform.localScale = Vector3.one * (i % 2 == 0 ? 1.06f : .96f); p.Play("Idle", 0); yield return .10f * (i + 1); }
            for (int i = 0; i < 3; i++) { chick[i] = Penguin.Create(i % 2, 1, transform); chick[i].name = "Chick" + i; chick[i].Scarf(Color.HSVToRGB(i * .3f + .12f, .8f, .95f)); chick[i].transform.localScale = Vector3.one * .52f; yield return .60f + .08f * (i + 1); }
            for (int i = 0; i < chest.Length; i++) { var c = Land.Chests[i]; bool t = i == Land.TempleChest; var at = t ? new Vector3(c.x, 10.58f, c.y) : Ground(c); chest[i] = Kit3("Chest", at, t ? 180 : i * 77, t ? 1.7f : 1.25f, false); } yield return .90f;
            for (int i = 0; i < fish.Length; i++) { var f = Land.Fish[i]; fish[i] = Kit3("GoldFish", new Vector3(f.x, Mathf.Max(Land.Height(f.x, f.z), 0) + f.y, f.z), i * 40, 1.15f, false, false); }
            for (int i = 0; i < shell.Length; i++) shell[i] = Kit3("Shell", Ground(Land.Shells[i], .34f), i * 50, 1.7f, false); for (int i = 0; i < 5; i++) lakeFish[i] = Kit3("GoldFish", Vector3.zero, 0, .95f, false, false);
            for (int i = 0; i < 4; i++) bowl[i] = Kit3("BowlFire", Ground(Land.Bowls[i], -.04f), i * 60, 1.05f, false, false); var tp = new Vector3(Land.Temple.x, 10.58f, Land.Temple.y); door = Kit3("TempleDoor", tp + new Vector3(0, 0, -4.4f), 180, 1, false); doorId = Land.Add(tp, 180, 1, 0, 4.4f, 1.52f, .34f, 0, 3.8f);
            foreach (var r in Land.Gates) { var o = g.fx.MakeRing(new Color(1.2f, .75f, .22f, .8f), 4.4f); o.transform.SetParent(transform, false); var a = Ground(new Vector2(r.x, r.z), .12f); var s = Land.Slope(r.x, r.z); o.transform.SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.up, new Vector3(-s.x, 1, -s.y).normalized) * Quaternion.Euler(90, 0, 0)); o.SetActive(true); }
            foreach (var (a, b, n) in Land.Coins) for (int i = 0; i < n; i++) { var p = Vector2.Lerp(a, b, n > 1 ? i / (n - 1f) : 0); float y = Land.Floor(p.x, p.y, 60, out _); if (y < 0) y = 0; coin.Add((new Vector3(p.x, y + .62f, p.y), 0)); } mark = g.fx.MakeRing(new Color(1.4f, .9f, .25f, .9f), 2.2f); mark.transform.SetParent(transform, false); wing = Kit3("Glider", Vector3.zero, 0, 1.12f, false); wing2 = Kit3("Glider", Vector3.zero, 0, 1.12f, false); wing.SetActive(false); wing2.SetActive(false);
        }
        /// <summary>Shows what is still there after loading or after a job starts.</summary>
        public void Refresh()
        {
            for (int i = 0; i < chest.Length; i++) chest[i].SetActive((D.chests >> i & 1) == 0); for (int i = 0; i < fish.Length; i++) fish[i].SetActive((D.fish >> i & 1) == 0); for (int i = 0; i < shell.Length; i++) shell[i].SetActive(Doing(Land.Job.Shells) && (D.shells >> i & 1) == 0); for (int i = 0; i < 5; i++) lakeFish[i].SetActive(Doing(Land.Job.Lake) && (D.lake >> i & 1) == 0);
            bool open = Done(Land.Job.Temple); doorK = open ? 1 : 0; Door(); for (int i = 0; i < 4; i++) bowl[i].SetActive(open || (lit >> i & 1) == 1); for (int i = 0; i < 3; i++) if ((D.chicks >> i & 1) == 0) { chickOn[i] = false; chick[i].transform.SetPositionAndRotation(Ground(Land.Chicks[i]), Quaternion.Euler(0, i * 120, 0)); } if (!D.glider && Doing(Land.Job.Glider)) D.glider = true; me.canGlide = D.glider; Changed?.Invoke();
        }
        void Door() { if (!door) return; door.transform.position = new Vector3(Land.Temple.x, 10.58f - 3.86f * doorK, Land.Temple.y - 4.4f); Land.Lift(doorId, 10.58f - 3.9f * doorK - (doorK > 0 ? .4f : 0), 10.58f + 3.8f - 4.0f * doorK); door.SetActive(doorK < 1); }

        // ------------------------------------------------------------ jobs
        public bool Doing(Land.Job j) => D.job[(int)j] == 1 || again == (int)j; public static bool Done(Land.Job j) => D.job[(int)j] == 2; int again = -1, lit, ring; public float clock, limit; float last; readonly bool[] chickOn = new bool[3]; bool racing;
        public const float SlideTime = 12, FireTime = 30;
        public static int Goal(Land.Job j) => j == Land.Job.Chicks ? 3 : j == Land.Job.Slide ? SlideRings : j == Land.Job.Glider ? 5 : j == Land.Job.Lake ? 5 : j == Land.Job.Temple ? 4 : Land.Shells.Length; const int SlideRings = 8; static int Bits(int m) { int n = 0; while (m != 0) { n += m & 1; m >>= 1; } return n; }
        public int Have(Land.Job j) { if (Done(j) && again != (int)j) return Goal(j); switch (j) { case Land.Job.Chicks: return Bits(D.chicks); case Land.Job.Lake: return Bits(D.lake); case Land.Job.Shells: return Bits(D.shells); case Land.Job.Temple: return Bits(lit); default: return racing && Track == j ? ring : 0; } }
        /// <summary>The job that is shown at the top of the screen, or null.</summary>
        public Land.Job? Track { get { if (again >= 0) return (Land.Job)again; if (D.track >= 0 && D.track < Land.Jobs && D.job[D.track] == 1) return (Land.Job)D.track; for (int i = 0; i < Land.Jobs; i++) if (D.job[i] == 1) return (Land.Job)i; return null; } }
        public static int DoneJobs { get { int n = 0; foreach (int j in D.job) if (j == 2) n++; return n; } } public static float Part => (Bits(D.places) + Bits(D.chests) + Bits(D.fish) + DoneJobs) / (float)(Land.Places.Length + Land.Chests.Length + Land.Fish.Length + Land.Jobs); public static int PlacesFound => Bits(D.places); public static int ChestsOpen => Bits(D.chests); public static int FishFound => Bits(D.fish);
        public void Accept(Land.Job j) { Stop(); if (Done(j)) again = (int)j; else { D.job[(int)j] = 1; D.track = (int)j; } if (j == Land.Job.Glider && !D.glider) { D.glider = me.canGlide = true; Tip?.Invoke("You have a glider: jump, then press Jump again in the air"); } Sfx.Play("go", .7f); if (j == Land.Job.Slide || j == Land.Job.Glider) MakeRings(j); Refresh(); Rpg.Save(); }
        public void Follow(Land.Job j) { if (D.job[(int)j] != 1) return; Stop(); D.track = (int)j; if (j == Land.Job.Slide || j == Land.Job.Glider) MakeRings(j); Refresh(); Rpg.Save(); }
        /// <summary>Ends a race or another try that is still running.</summary>
        void Stop() { again = -1; racing = false; ring = 0; clock = 0; if (!Done(Land.Job.Temple)) lit = 0; foreach (var r in rings) Destroy(r); rings.Clear(); for (int i = 0; i < 4; i++) if (bowl[i]) bowl[i].SetActive(Done(Land.Job.Temple)); }
        void Finish(Land.Job j)
        {
            var f = Land.People[(int)j]; bool first = D.job[(int)j] != 2; int c = first ? f.coins : 30; Stop(); D.job[(int)j] = 2; Rpg.D.coins += c; if (first) { Rpg.D.gems += f.gems; Rpg.AddXp(80); } Rpg.Track(Rpg.Q.Coins, c); if (D.track == (int)j) D.track = -1; g.fx.Cheer(me.Seen); Sfx.Play(first ? "win" : "mile"); App.Buzz(60); if (me.st == Walker.St.Walk) { me.view.Play("Cheer", .15f); cheer = 1.2f; } Refresh(); if (first) Won?.Invoke(f); else Pop?.Invoke($"Again! +{c} coins", 1);
            if (first && DoneJobs == Land.Jobs && !D.hero) { D.hero = true; Rpg.D.chests[2]++; g.Say("Island hero!", "You helped everybody. A golden chest is waiting in Chests", 1); Sfx.Play("lap"); } All(); Rpg.Save();
        }
        void All() { if (D.all || Part < .999f) return; D.all = true; Rpg.D.gems += 50; g.Say("Whole island explored!", "You found everything: 50 gems for you", 1); Sfx.Play("level"); } float cheer;
        void MakeRings(Land.Job j)
        {
            foreach (var r in rings) Destroy(r); rings.Clear(); int n = Goal(j); for (int i = 0; i < n; i++) { Vector3 p, d; if (j == Land.Job.Slide) { int k = Mathf.RoundToInt(Mathf.Lerp(3, Land.Piste.Length - 5, i / (n - 1f))); var a = Land.Piste[k - 1]; var b = Land.Piste[k + 1]; p = Ground(Land.Piste[k], 1.0f); d = (Ground(b) - Ground(a)).normalized; } else Flight(i, out p, out d); var o = Kit3("Ring", p, 0, j == Land.Job.Slide ? 2.5f : 2.3f, false, false); o.transform.rotation = Quaternion.LookRotation(d); rings.Add(o); } ring = 0; racing = false;
        }
        /// <summary>The five rings in the air, from the tower on the hill down to the lake.</summary>
        static void Flight(int i, out Vector3 p, out Vector3 d) { Vector3 P(float m) { float a = Land.LookoutYaw * Mathf.Deg2Rad; var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var r = new Vector3(f.z, 0, -f.x); return new Vector3(Land.Lookout.x, Land.Height(Land.Lookout.x, Land.Lookout.y) + 2.4f + 1.5f - m * .133f, Land.Lookout.y) + f * m + r * Mathf.Sin(m * .035f) * 7; } float at = 20 + i * 23; p = P(at); d = (P(at + 1) - P(at - 1)).normalized; }
        /// <summary>Where the tracked job goes on. False when there is nothing to show.</summary>
        public bool Target(out Vector3 at)
        {
            at = default; var t = Track; if (t == null) { float best = 1e9f; bool any = false; for (int i = 0; i < Land.Jobs; i++) if (D.job[i] == 0) { var f = Land.People[i]; float d = Off(me.p, f.x, f.z); if (d < best) { best = d; at = folk[i].transform.position + Vector3.up * 1.2f; any = true; } } return any; }
            float near = 1e9f; bool ok = false; void Try(Vector3 p) { float d = (p - me.p).sqrMagnitude; if (d < near) { near = d; tmp = p; ok = true; } }
            switch (t.Value)
            {
                case Land.Job.Chicks: for (int i = 0; i < 3; i++) if ((D.chicks >> i & 1) == 0 && !chickOn[i]) Try(chick[i].transform.position + Vector3.up * .6f); if (!ok) { var f = Land.People[0]; Try(Ground(new Vector2(f.x, f.z), 1.2f)); } break;
                case Land.Job.Slide: case Land.Job.Glider: if (rings.Count == 0) MakeRings(t.Value); if (t == Land.Job.Glider && ring == 0 && me.st != Walker.St.Glide && Off(me.p, Land.Lookout.x, Land.Lookout.y) > 4) Try(Ground(Land.Lookout, 3.4f)); else Try(rings[Mathf.Min(ring, rings.Count - 1)].transform.position); break;
                case Land.Job.Lake: for (int i = 0; i < 5; i++) if ((D.lake >> i & 1) == 0) Try(lakeFish[i].transform.position + Vector3.up * .5f); break; case Land.Job.Temple: for (int i = 0; i < 4; i++) if ((lit >> i & 1) == 0) Try(bowl[i].transform.position + Vector3.up * 1.4f); break; case Land.Job.Shells: for (int i = 0; i < shell.Length; i++) if ((D.shells >> i & 1) == 0) Try(shell[i].transform.position + Vector3.up * .4f); break;
            }
            at = tmp; return ok;
        }
        Vector3 tmp;
        void Work(float dt)
        {
            var p = me.p; if (Doing(Land.Job.Chicks))
                for (int i = 0; i < 3; i++)
                {
                    if ((D.chicks >> i & 1) == 1) continue; if (!chickOn[i]) { if ((chick[i].transform.position - p).sqrMagnitude < 12) { chickOn[i] = true; Sfx.Play("near", .9f, -1, 1.5f); g.fx.Glow(chick[i].transform.position + Vector3.up * .5f, new Color(1, .8f, .4f), 14); Pop?.Invoke("The chick follows you", 1); Changed?.Invoke(); } continue; }
                    if (Off(p, Land.People[0].x, Land.People[0].z) < 7) { D.chicks |= 1 << i; chickOn[i] = false; Sfx.Play("gem"); g.fx.Cheer(chick[i].transform.position); int n = Bits(D.chicks); if (n == 3) Finish(Land.Job.Chicks); else Pop?.Invoke($"Home! {n} of 3", 1); Rpg.Save(); Changed?.Invoke(); }
                }
            if (rings.Count > 0 && ring < rings.Count)
            {
                var j = Track; var r = rings[ring].transform; bool sl = j == Land.Job.Slide; float side = Vector3.Dot(p + Vector3.up * .5f - r.position, r.forward); var off = p + Vector3.up * (sl ? 1.0f : .5f) - r.position; off -= r.forward * Vector3.Dot(off, r.forward); r.localScale = Vector3.one * ((sl ? 2.5f : 2.3f) * (1 + Mathf.Sin(Time.time * 6) * .035f)); if (last < 0 && side >= 0 && off.magnitude < (sl ? 3.4f : 2.9f) && (sl || me.st != Walker.St.Walk)) { Through(j.Value); last = -99; } else last = side < -8 ? -99 : side;
                if (racing && sl && (clock -= dt) <= 0) { racing = false; ring = 0; MakeRings(Land.Job.Slide); g.Say("Too slow!", "Press Slide right after the first ring", 2); Sfx.Play("no"); Changed?.Invoke(); }
            }
            if (Doing(Land.Job.Lake)) for (int i = 0; i < 5; i++) { if ((D.lake >> i & 1) == 1) continue; var q = lakeFish[i].transform.position; if (Off(p, q.x, q.z) < 1.5f && p.y < 1) { D.lake |= 1 << i; lakeFish[i].SetActive(false); g.fx.Glow(q, new Color(1, .8f, .25f), 18, 4); g.fx.SplashAt(q, .5f); Sfx.Play("gold", .9f); int n = Bits(D.lake); if (n == 5) Finish(Land.Job.Lake); else Pop?.Invoke($"Fish {n} of 5", 0); Changed?.Invoke(); } }
            if (Doing(Land.Job.Shells)) for (int i = 0; i < shell.Length; i++) { if ((D.shells >> i & 1) == 1) continue; var q = shell[i].transform.position; if ((q - p).sqrMagnitude < 2.4f) { D.shells |= 1 << i; shell[i].SetActive(false); g.fx.Glow(q, new Color(1, .5f, .7f), 14); Sfx.Play("gem", .8f, -1, 1.2f); int n = Bits(D.shells); if (n == shell.Length) Finish(Land.Job.Shells); else Pop?.Invoke($"Shell {n} of {shell.Length}", 0); Changed?.Invoke(); } }
            if (Doing(Land.Job.Temple))
            {
                for (int i = 0; i < 4; i++) { if ((lit >> i & 1) == 1 || Off(p, Land.Bowls[i].x, Land.Bowls[i].y) > 1.75f || Mathf.Abs(p.y - bowl[i].transform.position.y) > 2.5f) continue; if (lit == 0) clock = limit = FireTime; lit |= 1 << i; bowl[i].SetActive(true); g.fx.Glow(bowl[i].transform.position + Vector3.up * 1.5f, new Color(1, .55f, .15f), 22, 4); Sfx.Play("power", .9f, -1, .9f + i * .08f); int n = Bits(lit); if (n == 4) { cam = again >= 0 ? 0 : Film; Sfx.Play("rumble", .5f); Finish(Land.Job.Temple); doorK = again >= 0 ? 1 : .001f; lit = 15; Door(); for (int k = 0; k < 4; k++) bowl[k].SetActive(true); } else Pop?.Invoke($"Fire {n} of 4", 1); Changed?.Invoke(); break; }
                if (lit != 0 && lit != 15 && (clock -= dt) <= 0) { lit = 0; clock = 0; for (int i = 0; i < 4; i++) bowl[i].SetActive(false); g.Say("The fires went out", $"Light all four within {FireTime:0} seconds", 2); Sfx.Play("no"); Changed?.Invoke(); }
            }
            if (doorK > 0 && doorK < 1) { doorK = Mathf.Min(1, doorK + dt / 2.6f); Door(); if (Mathf.FloorToInt(doorK * 14) != Mathf.FloorToInt((doorK - dt / 2.6f) * 14)) g.fx.DustAt(new Vector3(Land.Temple.x + UnityEngine.Random.Range(-1.4f, 1.4f), 10.7f, Land.Temple.y - 4.9f), 0, 4); if (doorK >= 1) { Tip?.Invoke("The old temple is open. Look inside!"); Sfx.Play("mile"); } }
        }
        public float cam; // the camera shows the temple door for a moment
        void Through(Land.Job j)
        {
            var o = rings[ring]; g.fx.Glow(o.transform.position, new Color(1, .8f, .3f), 26, 6); Sfx.Play("ring", .9f, -1, 1 + ring * .05f); o.SetActive(false); ring++; if (j == Land.Job.Slide && ring == 1) { racing = true; clock = limit = SlideTime; Pop?.Invoke("Go! Press Slide", 0); } else if (j == Land.Job.Glider) racing = true; if (ring >= rings.Count) { if (j == Land.Job.Slide) { float t = limit - clock; if (D.slideBest <= 0 || t < D.slideBest) D.slideBest = t; g.Say($"{t:0.0} seconds", $"Your best time: {D.slideBest:0.0} s", 1); } Finish(j); } else { if (ring > 1) Pop?.Invoke($"{ring} of {rings.Count}", 0); Changed?.Invoke(); }
        }
        void Did(string s)
        {
            if (s == "sea") { if (Time.time > seaT) { seaT = Time.time + 6; Tip?.Invoke("The open sea is too wide. Swim back to the island"); } } else if ((s == "touch" || s == "land" || s == "swim") && Track == Land.Job.Glider && racing && ring > 0 && ring < rings.Count) { MakeRings(Land.Job.Glider); Pop?.Invoke("Try again from the tower", 2); Sfx.Play("no", .7f); Changed?.Invoke(); }
        }
        float seaT;

        // ------------------------------------------------------------ every frame
        public void Tick(float dt)
        {
            if (!On) return; Keys(dt); if (talking) { stick = Vector2.zero; if (talkTo != null && me.st == Walker.St.Walk) { float y = Mathf.Atan2(talkTo.x - me.p.x, talkTo.z - me.p.z) * Mathf.Rad2Deg; me.yaw = Mathf.MoveTowardsAngle(me.yaw, y, 320 * dt); eye.yaw = Mathf.LerpAngle(eye.yaw, y + 38, 1 - Mathf.Exp(-4 * dt)); eye.pitch = Mathf.Lerp(eye.pitch, 10, 1 - Mathf.Exp(-4 * dt)); } } eye.Turn2(ref turn); float a = eye.yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); var w = Vector2.ClampMagnitude(stick, 1); me.want = new Vector2(w.x * c + w.y * s, -w.x * s + w.y * c); if (cheer > 0) { cheer -= dt; if (w.magnitude > .2f) cheer = 0; } int n = Mathf.CeilToInt(dt / .0125f); for (int i = 0; i < n; i++) { me.Step(dt / n); Work(dt / n); Trail(); } if (cheer <= 0 || me.st != Walker.St.Walk) me.Show(dt); Followers(dt); TwinPenguin.Friends.I?.Isle(dt); Take(dt);
            cam -= dt; if (cam > 0) { /* the door opens: from the free place between the old arch and the temple, slowly closer */ var v = g.cam.transform; float k = 1 - cam / Film; v.position = Vector3.Lerp(FilmFrom, FilmTo, k * k * (3 - 2 * k)); v.rotation = Quaternion.LookRotation(new Vector3(Land.Temple.x, 12.3f, Land.Temple.y - 4.4f) - v.position); } else eye.Tick(g.cam.cam, me, dt, talking && talkTo != null, talkTo != null ? Ground(new Vector2(talkTo.x, talkTo.z)) : default);
            if ((scan -= dt) <= 0) { scan = .12f; Look(); Sleep(); } bool room = Mathf.Abs(me.p.x - Land.Temple.x) < 4.9f && Mathf.Abs(me.p.z - Land.Temple.y) < 4 && me.p.y < 15 && me.p.y > 9; cave = Mathf.MoveTowards(cave, room ? .72f : 0, dt * 1.4f); g.atmos.Cave(cave); g.atmos.Lamp(me.p + Vector3.up * 3.4f - me.Fwd * 1.5f); Fires(dt); Shader.SetGlobalVector("_TPHero", me.p + Vector3.up * .65f); if (cave < .05f) g.fx.Air(g.cam.transform.position, g.cam.transform.forward, Land.Snow(me.p.x, me.p.z), dt); if ((saveT -= dt) <= 0) { saveT = 20; Remember(); Rpg.Save(); } Draw();
        }
        List<Vector3> fire; float fireT;
        /// <summary>Flames and sparks over every fire that is close.</summary>
        void Fires(float dt) { if (fire == null) { fire = new List<Vector3>(); foreach (var q in Land.puts) if (q.item == "Campfire") fire.Add(q.p + Vector3.up * .75f * q.size); } for (int i = 0; i < 4; i++) if (bowl[i].activeSelf) bowl[i].transform.localScale = new Vector3(.82f, .80f + .14f * Mathf.Sin(Time.time * 9 + i * 2) + .06f * Mathf.Sin(Time.time * 23 + i), .82f); if ((fireT -= dt) > 0) return; fireT = .05f; var c = g.cam.transform.position; foreach (var f in fire) if ((f - c).sqrMagnitude < 900) g.fx.Flame(f, 1); for (int i = 0; i < 4; i++) if (bowl[i].activeSelf && (bowl[i].transform.position - c).sqrMagnitude < 900) g.fx.Flame(bowl[i].transform.position + Vector3.up * 1.35f, 1.1f); }
        /// <summary>Also called while the game is paused: the props must be drawn anew for every picture.</summary>
        public void Draw() { if (!On) return; land.View(g.cam.cam); int n = 0; float t = Time.time; var p = g.cam.transform.position; float lim = Mathf.Min(4.2f, (me.p - p).magnitude * .75f); float Near(Vector3 q) => Mathf.Clamp01(((q - p).magnitude - lim * .4f) / (lim * .6f)); /* things right in front of the camera get small instead of filling the picture */ for (int i = 0; i < fish.Length; i++) if (fish[i].activeSelf) fish[i].transform.localScale = Vector3.one * (1.15f * Mathf.Max(.001f, Near(fish[i].transform.position))); for (int i = 0; i < coin.Count && n < cm.Length; i++) { var c = coin[i]; if (c.back > t || (c.p - p).sqrMagnitude > 3600) continue; cm[n++] = Matrix4x4.TRS(c.p + Vector3.up * Mathf.Sin(t * 2.4f + i) * .07f, Quaternion.Euler(0, t * 150 + i * 24, 0), Vector3.one * (1.05f * Mathf.Max(.001f, Near(c.p)))); } if (n == 0) return; var it = Kit.I.Get("Coin"); var mats = it.Mats(true, Biome.Jungle); for (int i = 0; i < mats.Length; i++) { var rp = new RenderParams(mats[i]) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000), receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }; Graphics.RenderMeshInstanced(rp, it.near, i, cm, n); } }
        void Keys(float dt)
        {
            var k = UnityEngine.InputSystem.Keyboard.current; if (k == null || !Application.isFocused || bot) return; Vector2 v = default; if (k.wKey.isPressed) v.y++; if (k.sKey.isPressed) v.y--; if (k.aKey.isPressed) v.x--; if (k.dKey.isPressed) v.x++; if (v != Vector2.zero || keyed) { stick = v.normalized; keyed = v != Vector2.zero; } float r = 110 * dt; if (k.leftArrowKey.isPressed) turn.x -= r; if (k.rightArrowKey.isPressed) turn.x += r; if (k.upArrowKey.isPressed) turn.y += r * .6f; if (k.downArrowKey.isPressed) turn.y -= r * .6f; if (k.spaceKey.wasPressedThisFrame) Jump(); if (k.leftShiftKey.wasPressedThisFrame || k.leftCtrlKey.wasPressedThisFrame) Slide(); if (k.eKey.wasPressedThisFrame) Act?.Invoke();
        }
        bool keyed; public static bool bot; public event Action Act; public void Jump() { if (!talking && cam <= 0) me.Jump(); } public void Slide() { if (!talking && cam <= 0) me.Slide(); }
        /// <summary>What can be done here: the button on the right shows it.</summary>
        void Look()
        {
            var p = me.p; var was = use; int wasAt = useAt; use = UseKind.None; float best = 1e9f; void Try(UseKind k, int i, Vector3 at, float r) { float d = Off(p, at.x, at.z); if (d < r && Mathf.Abs(p.y - at.y) < 2.6f && d / r < best) { best = d / r; use = k; useAt = i; } }
            if (me.st == Walker.St.Walk) { for (int i = 0; i < folk.Length; i++) Try(UseKind.Talk, i, folk[i].transform.position, 3.1f); for (int i = 0; i < chest.Length; i++) if (chest[i].activeSelf) Try(UseKind.Chest, i, chest[i].transform.position, 2.1f); for (int i = 0; i < Land.Gates.Length; i++) Try(UseKind.Gate, i, Ground(new Vector2(Land.Gates[i].x, Land.Gates[i].z)), 2.6f); if (best > 1) foreach (var q in Land.puts) if (q.item == "Campfire") Try(UseKind.Rest, 0, q.p, 2.6f); }
            if (use != was || useAt != wasAt) Changed?.Invoke();
            int now = -1; for (int i = 0; i < Land.Places.Length; i++) { var q = Land.Places[i]; if (Off(p, q.x, q.z) < q.r) now = i; } if (now != place) { place = now; if (now >= 0) { placeName = Land.Places[now].name; bool first = (D.places >> now & 1) == 0; if (first) { D.places |= 1 << now; Rpg.D.coins += 25; Rpg.AddXp(30); Sfx.Play("mile", .8f); Rpg.Save(); All(); } Found?.Invoke(Land.Places[now], first); } else placeName = p.y < .1f && Land.Height(p.x, p.z) < -.5f ? "In the water" : Land.Snow(p.x, p.z) > .5f ? "Snow land" : "Jungle"; Changed?.Invoke(); }
        }
        public void OpenChest(int i)
        {
            if ((D.chests >> i & 1) == 1) return; D.chests |= 1 << i; bool t = i == Land.TempleChest; int c = t ? 400 : 60 + i * 37 % 61, ge = t ? 10 : i % 3 == 0 ? 2 : 1; Rpg.D.coins += c; Rpg.D.gems += ge; Rpg.AddXp(t ? 150 : 25); chest[i].SetActive(false); var at = chest[i].transform.position + Vector3.up * .5f; g.fx.Glow(at, new Color(1, .8f, .3f), 40, 5); g.fx.Cheer(at); Sfx.Play("chest"); App.Buzz(40); me.view.Play("Cheer", .12f); cheer = 1; g.Say(t ? "The temple treasure!" : $"Chest {ChestsOpen} of {Land.Chests.Length}", $"+{c} coins and {ge} gem{(ge > 1 ? "s" : "")}", 1); use = UseKind.None; All(); Rpg.Save(); Changed?.Invoke();
        }
        float swimT; public const float Film = 3.4f; public static readonly Vector3 FilmFrom = new Vector3(Land.Temple.x - 4.5f, 13.4f, Land.Temple.y - 13.2f), FilmTo = new Vector3(Land.Temple.x - 2.2f, 12.8f, Land.Temple.y - 11.2f); public bool InFilm => cam > 0;
        void Take(float dt)
        {
            var p = me.p + Vector3.up * .55f; float t = Time.time; for (int i = 0; i < coin.Count; i++) { var c = coin[i]; if (c.back > t || (c.p - p).sqrMagnitude > 1.7f) continue; coin[i] = (c.p, t + 600); Rpg.D.coins++; got++; Rpg.Track(Rpg.Q.Coins, 1); g.fx.Glow(c.p, new Color(1, .78f, .3f), 5, 2); Sfx.Coin(-1); Changed?.Invoke(); }
            for (int i = 0; i < fish.Length; i++) { var f = fish[i]; if (!f.activeSelf) continue; f.transform.Rotate(0, 70 * dt, 0, Space.World); var q = f.transform.position; if ((q - p).sqrMagnitude > 2.9f) continue; D.fish |= 1 << i; f.SetActive(false); Rpg.D.coins += 25; Rpg.D.goldFish++; Rpg.AddXp(10); g.fx.Glow(q, new Color(1, .8f, .25f), 26, 4); Sfx.Play("gold"); g.Say($"Golden fish {FishFound} of {fish.Length}", FishFound == fish.Length ? "You found them all!" : "+25 coins", FishFound == fish.Length ? 1 : 0); All(); Rpg.Save(); Changed?.Invoke(); }
            /* the fish use the same clock as the penguin, so they are not too fast on a slow phone */ t = swimT += dt; if (Doing(Land.Job.Lake)) for (int i = 0; i < 5; i++) if (lakeFish[i].activeSelf) { float a = t * (.22f + i * .03f) * (i % 2 == 0 ? 1 : -1) + i * 1.9f, r = .34f + i * .09f; var q = new Vector3(Land.Lake.x + Mathf.Cos(a) * Land.LakeR.x * r, -.10f + Mathf.Sin(t * 2 + i) * .12f, Land.Lake.y + Mathf.Sin(a) * Land.LakeR.y * r); var d = q - lakeFish[i].transform.position; lakeFish[i].transform.position = q; if (d.sqrMagnitude > 1e-6f) lakeFish[i].transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z)); }
            if (Target(out var at) && Track != null && Off(me.p, at.x, at.z) < 60) { float y = Mathf.Max(Land.Height(at.x, at.z), 0) + .14f; bool on = at.y - y < 4 && Track != Land.Job.Slide; if (mark.activeSelf != on) mark.SetActive(on); mark.transform.position = new Vector3(at.x, y, at.z); mark.transform.localScale = Vector3.one * (2.0f + Mathf.Sin(t * 5) * .25f); } else if (mark.activeSelf) mark.SetActive(false);
        }
        public int got;
        /// <summary>Penguins far away do not move and are not drawn.</summary>
        void Sleep()
        {
            var c = g.cam.transform.position; float r = Perf.Level == 0 ? 32 : 55; for (int i = 0; i < folk.Length; i++) { bool on = (folk[i].transform.position - c).sqrMagnitude < r * r; if (folk[i].gameObject.activeSelf != on) { folk[i].gameObject.SetActive(on); if (on) { folk[i].ResetSprings(); folk[i].Play("Idle", .05f, .9f + i * .04f); } } if (!on) continue; var d = me.p - folk[i].transform.position; float y = new Vector2(d.x, d.z).magnitude < 7 ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : Land.People[i].yaw; want[i] = y; bool party = D.hero && place == 0 && i == 0; if (party) folk[i].Play("Cheer", .2f); }
            bool any = Doing(Land.Job.Chicks); for (int i = 0; i < 3; i++) { bool home = (D.chicks >> i & 1) == 1; if (home) chick[i].transform.position = Ground(new Vector2(Land.People[0].x - 1.2f + i * 1.1f, Land.People[0].z - 1.9f - i % 2 * .7f)); bool on = (chick[i].transform.position - c).sqrMagnitude < r * r * .6f || chickOn[i]; if (chick[i].gameObject.activeSelf != on) { chick[i].gameObject.SetActive(on); if (on) { chick[i].ResetSprings(); chick[i].Play(home || !any ? "Idle" : "Cheer", .05f); } } }
        }
        readonly float[] want = new float[Land.People.Length];
        // ------------------------------------------------------------ friends walk the same way behind the leader, so they can never get stuck
        void Trail() { float d = path.Count > 0 ? (path[path.Count - 1].p - me.p).magnitude : 1; if (d < .10f) return; walked += d; path.Add(new Step { p = me.p, yaw = me.yaw, s = walked, st = me.st }); if (path.Count > 260) path.RemoveRange(0, 80); }
        Step Behind(float d) { float s = walked - d; for (int i = path.Count - 1; i > 0; i--) if (path[i - 1].s <= s) { float k = Mathf.InverseLerp(path[i - 1].s, path[i].s, s); return new Step { p = Vector3.Lerp(path[i - 1].p, path[i].p, k), yaw = Mathf.LerpAngle(path[i - 1].yaw, path[i].yaw, k), st = path[i].st, s = s }; } return path[0]; }
        void Followers(float dt)
        {
            for (int i = 0; i < folk.Length; i++) if (folk[i].gameObject.activeSelf) { var t = folk[i].transform; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, want[i], 0), 1 - Mathf.Exp(-5 * dt)); }
            wing.SetActive(me.st == Walker.St.Glide); if (wing.activeSelf) Hold(wing, me.view.transform); float sp = me.Speed; int n = 0; if (pal) { var q = Behind(1.25f); bool fly = q.st == Walker.St.Glide; Put(pal, q, sp, 1.2f, dt); /* beside the first one, so that it does not hide it */ wing2.SetActive(fly); if (fly) Hold(wing2, pal.transform); n++; } else if (wing2.activeSelf) wing2.SetActive(false); for (int i = 0; i < 3; i++) if (chickOn[i]) { Put(chick[i], Behind(1.5f + n * 1.7f + (n > 0 ? -.2f : 0) + i * .05f), sp, i % 2 == 0 ? .3f : -.3f, dt); n++; }
        }
        public GameObject NewWing() => Kit3("Glider", Vector3.zero, 0, 1.12f, false); public bool Cheering => cheer > 0; public static void Hold(GameObject w, Transform t) => w.transform.SetPositionAndRotation(t.position + t.up * 1.30f + t.forward * .10f, t.rotation);
        void Put(Penguin b, Step q, float sp, float side, float dt)
        {
            var t = b.transform; var r = Quaternion.Euler(0, q.yaw, 0); var at = q.p; bool idle = sp < .4f && me.st != Walker.St.Air && me.st != Walker.St.Glide; bool feet = q.st == Walker.St.Walk || q.st == Walker.St.Slide; if (feet && Mathf.Abs(at.y - Land.Height(at.x, at.z)) < .3f) { at += r * Vector3.right * side; float x = at.x, z = at.z; var none = Vector3.zero; Land.Push(ref x, ref z, at.y, .30f, 1, ref none); at = new Vector3(x, Land.Height(x, z), z); } if (idle) { var d = me.p - at; r = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); } if (!feet && q.st != Walker.St.Swim) idle = false;
            t.SetPositionAndRotation((t.position - at).sqrMagnitude > 16 ? at : Vector3.Lerp(t.position, at, 1 - Mathf.Exp(-18 * dt)), Quaternion.Slerp(t.rotation, r, 1 - Mathf.Exp(-10 * dt))); string c = q.st == Walker.St.Swim ? "Swim" : q.st == Walker.St.Glide ? "Hang" : q.st == Walker.St.Air ? "Fall" : q.st == Walker.St.Slide && !idle ? "Slide" : idle ? "Idle" : "Run"; b.Play(c, .15f, c == "Run" ? Mathf.Clamp(sp / 7.2f, .6f, 1.4f) * (b.transform.localScale.x < .7f ? 1.4f : 1) : 1); b.Wet(q.st == Walker.St.Swim ? 1 : 0);
        }
        public int Following { get { int n = 0; foreach (bool b in chickOn) if (b) n++; return n; } }
        /// <summary>A place where a penguin can stand: nothing in the way, not steep, not in the water.</summary>
        public static Vector2 Spot(float x, float z) { for (int i = 0; i < 400; i++) { float a = i * 2.4f, r = .55f * Mathf.Sqrt(i); float px = x + Mathf.Sin(a) * r, pz = z + Mathf.Cos(a) * r, qx = px, qz = pz, y = Land.Height(px, pz); if (y < .5f || Land.Slope(px, pz).magnitude > .6f || Land.Floor(px, pz, y + 6, out bool on) > y + .05f || on) continue; var v = Vector3.zero; if (Land.Push(ref qx, ref qz, y, .7f, 1.4f, ref v, .1f)) continue; return new Vector2(px, pz); } return Land.Start; }
        /// <summary>From the map to a place that was found before.</summary>
        public void GoTo(int i) { var q = Land.Places[i]; var at = i == 0 ? Land.Start : Spot(q.x + 3, q.z - 4); var d = new Vector2(q.x, q.z) - at; if (Track is Land.Job j && (j == Land.Job.Slide || j == Land.Job.Glider) && racing) MakeRings(j); Go(at, i == 0 ? 0 : Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg); place = -1; Changed?.Invoke(); }
        public Transform Folk(int i) => folk[i].transform; public string Stats() => $"{land.Stats()}; solids {Land.solids.Count}, coins {coin.Count}";
    }
}
