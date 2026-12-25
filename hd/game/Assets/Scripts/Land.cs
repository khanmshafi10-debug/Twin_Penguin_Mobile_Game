using System; using System.Collections.Generic; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>Penguin Island: where everything is. The shape of the ground, the scenery and the picture of the map are made once by the editor (IslandMaker)
    /// and stored in Resources/Island.bytes, so a phone only has to read them. x is east, z is north, the water is at height 0. 1 unit = 1 m.</summary>
    public static class Land
    {
        public const int W = 320, H = 256, X0 = -160, Z0 = -128; public const float Low = -16, High = 64, SeaX = 1.3f, SeaR = 121;
        public struct Put { public string item; public Biome b; public Vector3 p; public float yaw, size, tx, tz; public Quaternion Rot => Quaternion.Euler(tx, yaw, tz); }
        public static float[] h; public static Color32[] col; public static readonly List<Put> puts = new List<Put>(); public static bool Ready => h != null;

        // ------------------------------------------------------------ places, people and things. Change them here: the ground, the scenery, the map and the tests follow
        public class Place { public string name; public float x, z, r; public string icon; }
        static Place P(string n, float x, float z, float r, string icon) => new Place { name = n, x = x, z = z, r = r, icon = icon };
        public static readonly Place[] Places = { P("Penguin Village", -38, -20, 25, "home"), P("Slide Hill", -52, -2, 9, "flag"), P("Hilltop", -92, 50, 9, "up"), P("Pine Wood", -22, 66, 17, "tree"), P("Blue Lake", 14, -14, 13, "swipe"), P("Old Ruins", 92, 14, 19, "explore"), P("Explorer Camp", 52, 58, 13, "pack"), P("Palm Beach", 72, -76, 20, "star"), P("Lighthouse", 112, -48, 12, "bolt") };
        public enum Job { Chicks, Slide, Glider, Lake, Temple, Shells } public const int Jobs = 6;
        public class Folk { public string name, title, ask, busy, done; public float x, z, yaw; public int who, fit; public Color scarf; public Job job; public int coins, gems; }
        public static readonly Folk[] People = {
            new Folk { name = "Nilo", job = Job.Chicks, title = "Find the 3 chicks", x = -33.5f, z = -15.5f, yaw = 205, who = 0, fit = 1, scarf = new Color(.95f, .62f, .08f), coins = 200, gems = 3, ask = "Hello! Three little chicks ran away to play. Please find them and bring them home to me.", busy = "The chicks like the windmill, the pine wood and the lake. Walk close and they follow you.", done = "All three are home. Thank you! They still talk about you." },
            new Folk { name = "Bram", job = Job.Slide, title = "Belly slide race", x = -84.5f, z = 57.5f, yaw = 150, who = 1, fit = 2, scarf = new Color(.85f, .10f, .10f), coins = 200, gems = 3, ask = "Can you slide? Go down the hill through all the rings before the time is over!", busy = "Start at the first ring, just behind me. Press Slide and steer.", done = "What a ride! Do you want to try for a better time?" },
            new Folk { name = "Suli", job = Job.Glider, title = "Fly through the rings", x = -86.8f, z = 44.2f, yaw = 300, who = 0, fit = 4, scarf = new Color(.35f, .20f, .75f), coins = 250, gems = 4, ask = "Take this glider! Jump off the tower, press Jump again in the air and fly through 5 rings.", busy = "Jump off the front of the tower. In the air, press Jump once more to open the glider.", done = "You fly like a real bird. Want to fly the rings again?" },
            new Folk { name = "Tavi", job = Job.Lake, title = "Catch 5 lake fish", x = 3.5f, z = -13.5f, yaw = 60, who = 1, fit = 1, scarf = new Color(.10f, .45f, .85f), coins = 200, gems = 3, ask = "Golden fish swim in my lake, but I am too old to swim. Can you catch 5 of them?", busy = "Jump into the water and swim to the shining fish.", done = "The best fish on the island. The lake is always open for you." },
            new Folk { name = "Momo", job = Job.Temple, title = "Light the 4 fire bowls", x = 84, z = 9, yaw = 230, who = 0, fit = 3, scarf = new Color(.12f, .55f, .30f), coins = 300, gems = 5, ask = "This temple opens only when all 4 fire bowls burn together. They go out again after 30 seconds!", busy = "Touch the first bowl, then run to the others as fast as you can.", done = "The old temple is open at last. Run the bowls again if you like." },
            new Folk { name = "Luma", job = Job.Shells, title = "Collect 8 shells", x = 60.5f, z = -68.5f, yaw = 150, who = 1, fit = 1, scarf = new Color(.95f, .35f, .62f), coins = 200, gems = 3, ask = "I want to make a necklace. Can you find 8 pink shells here on the beach?", busy = "Look on the sand and in the shallow water between the river and the lighthouse.", done = "Look at my necklace! It is the prettiest one on the island." } };
        public static readonly Vector2[] Chicks = { new Vector2(-69, -37), new Vector2(-19, 77), new Vector2(7, 29) };
        public static readonly Vector2[] Shells = { new Vector2(52, -76), new Vector2(60, -82), new Vector2(68, -87), new Vector2(76, -80), new Vector2(82, -86), new Vector2(88, -72), new Vector2(96, -74), new Vector2(99, -62) };
        public static readonly Vector2[] Bowls = { new Vector2(79, 2), new Vector2(105, 0), new Vector2(110, 23), new Vector2(81, 28) };
        public static readonly Vector2 Lookout = new Vector2(-92, 50), Temple = new Vector2(104, 48), Tower = new Vector2(112, -48), Lake = new Vector2(22, 4), LakeR = new Vector2(27, 19), Start = new Vector2(-38, -31); public const float LookoutYaw = 112, BridgeY = 1.35f;
        /// <summary>Arches that lead to the runs. The map number is the one of the course.</summary>
        public class Gate { public string name; public float x, z, yaw; public MapId map; }
        public static readonly Gate[] Gates = { new Gate { name = "Snow Run", x = -60, z = -20, yaw = 90, map = MapId.Alpine }, new Gate { name = "Jungle Run", x = 108, z = 10, yaw = -90, map = MapId.Jungle }, new Gate { name = "Split Run", x = 9, z = -44, yaw = 0, map = MapId.Split } };
        public static readonly Vector2[] Chests = { new Vector2(-46.5f, -36), new Vector2(-98, 57), new Vector2(-30, 86), new Vector2(-122, 8), new Vector2(38, 26), new Vector2(60, 66), new Vector2(97, 28), new Vector2(117, -53), new Vector2(46, -91), new Vector2(128, 14), new Vector2(104, 51) }; public const int TempleChest = 10;
        /// <summary>Golden fish: place and height above the ground.</summary>
        public static readonly Vector3[] Fish = { new Vector3(-38, 2.6f, -20), new Vector3(-50, .9f, -45), new Vector3(-71, .9f, -30), new Vector3(-104, .9f, -26), new Vector3(-128, .9f, 34), new Vector3(-92, 1.0f, 40), new Vector3(-58, 1.6f, 60), new Vector3(-8, .9f, 58), new Vector3(-36, .9f, 74), new Vector3(20, .9f, 84), new Vector3(22, .4f, 4), new Vector3(31, 2.3f, -46), new Vector3(43, .9f, 44), new Vector3(74, .9f, 74), new Vector3(88.5f, .9f, 17.5f), new Vector3(120, .9f, 34), new Vector3(114, .9f, -24), new Vector3(105, .9f, -41), new Vector3(72, .9f, -52), new Vector3(28, .9f, -76) };
        /// <summary>Lines of fish coins: from, to, how many.</summary>
        public static readonly (Vector2 a, Vector2 b, int n)[] Coins = { (new Vector2(-38, -44), new Vector2(-22, -50), 7), (new Vector2(-4, -50), new Vector2(8, -48), 6), (new Vector2(23, -46), new Vector2(39, -46), 8), (new Vector2(56, -42), new Vector2(68, -32), 7), (new Vector2(76, -23), new Vector2(83, -13), 7), (new Vector2(94, 26), new Vector2(101, 36), 6), (new Vector2(88, 58), new Vector2(72, 61), 7), (new Vector2(40, 52), new Vector2(26, 47), 7), (new Vector2(4, 44), new Vector2(-8, 46), 6), (new Vector2(-22, 34), new Vector2(-28, 20), 7), (new Vector2(-70, -25), new Vector2(-86, -22), 8), (new Vector2(-112, -8), new Vector2(-119, 4), 7), (new Vector2(-126, 24), new Vector2(-123, 38), 7), (new Vector2(64, -62), new Vector2(72, -72), 7), (new Vector2(90, -40), new Vector2(102, -45), 6), (new Vector2(-60, 2), new Vector2(-54, 8), 4) };

        // ------------------------------------------------------------ paths
        public static readonly Vector2[] Piste = Curve(new[] { V(-88, 55), V(-72, 61), V(-52, 54), V(-43, 36), V(-46, 16), V(-58, 2), V(-52, -11) }), Trail = Curve(new[] { V(-60, -24), V(-90, -23), V(-116, -2), V(-126, 24), V(-123, 40) }), Climb = Curve(new[] { V(-90, -23), V(-100, -8), V(-86, 4), V(-101, 17), V(-85, 28), V(-93, 43) }),
            Loop = Curve(new[] { V(-38, -38), V(-22, -50), V(6, -47), V(31, -46), V(52, -45), V(68, -32), V(84, -12), V(92, 14), V(100, 32), V(98, 50), V(80, 61), V(52, 57), V(24, 46), V(-6, 46), V(-22, 34), V(-28, 18), V(-34, 2) }), ToBeach = Curve(new[] { V(58, -42), V(62, -56), V(70, -72) }), ToLight = Curve(new[] { V(76, -22), V(90, -38), V(108, -46) }), ToWood = Curve(new[] { V(-12, 46), V(-20, 58), V(-22, 72) }), River = Curve(new[] { V(22, 4), V(33, -26), V(31, -46), V(28, -64), V(38, -88), V(44, -126) });
        static Vector2 V(float x, float z) => new Vector2(x, z);
        /// <summary>A smooth line through the points, one step about every metre.</summary>
        static Vector2[] Curve(Vector2[] p)
        {
            var o = new List<Vector2>(); for (int i = 0; i < p.Length - 1; i++) { Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)]; int n = Mathf.Max(2, Mathf.RoundToInt((c - b).magnitude)); for (int k = 0; k < n; k++) { float t = k / (float)n; o.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); } } o.Add(p[p.Length - 1]); return o.ToArray();
        }
        public static float Near(Vector2[] line, float x, float z, out int at) { float best = 1e9f; at = 0; for (int i = 0; i < line.Length; i++) { float dx = line[i].x - x, dz = line[i].y - z, d = dx * dx + dz * dz; if (d < best) { best = d; at = i; } } return Mathf.Sqrt(best); }

        // ------------------------------------------------------------ the stored ground
        public static void Load()
        {
            if (Ready) return; var t = Resources.Load<TextAsset>("Island"); if (!t) throw new Exception("Island.bytes is missing: run IslandMaker"); var d = t.bytes; int n = (W + 1) * (H + 1), o = 0; var hh = new float[n]; col = new Color32[n];
            for (int i = 0; i < n; i++, o += 2) hh[i] = Low + (d[o] | d[o + 1] << 8) / 65535f * (High - Low); for (int i = 0; i < n; i++, o += 4) col[i] = new Color32(d[o], d[o + 1], d[o + 2], d[o + 3]);
            using var r = new System.IO.BinaryReader(new System.IO.MemoryStream(d, o, d.Length - o)); var names = new string[r.ReadInt32()]; for (int i = 0; i < names.Length; i++) names[i] = r.ReadString(); puts.Clear(); int k = r.ReadInt32(); for (int i = 0; i < k; i++) puts.Add(new Put { item = names[r.ReadByte()], b = (Biome)r.ReadByte(), p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), yaw = r.ReadSingle(), size = r.ReadSingle(), tx = r.ReadSingle(), tz = r.ReadSingle() });
            h = hh; Resources.UnloadAsset(t); Solids();
        }
        public static byte[] Store()
        {
            var m = new System.IO.MemoryStream(); var w = new System.IO.BinaryWriter(m); foreach (var x in h) w.Write((ushort)Mathf.RoundToInt(Mathf.InverseLerp(Low, High, x) * 65535)); foreach (var c in col) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
            var names = new List<string>(); foreach (var p in puts) if (!names.Contains(p.item)) names.Add(p.item); w.Write(names.Count); foreach (var s in names) w.Write(s); w.Write(puts.Count); foreach (var p in puts) { w.Write((byte)names.IndexOf(p.item)); w.Write((byte)p.b); w.Write(p.p.x); w.Write(p.p.y); w.Write(p.p.z); w.Write(p.yaw); w.Write(p.size); w.Write(p.tx); w.Write(p.tz); } w.Flush(); return m.ToArray();
        }
        public static float At(int i, int j) => h[Mathf.Clamp(j, 0, H) * (W + 1) + Mathf.Clamp(i, 0, W)];
        /// <summary>Height of the ground, exactly as the triangles of the close-up mesh are cut.</summary>
        public static float Height(float x, float z)
        {
            x = Mathf.Clamp(x - X0, 0, W - .001f); z = Mathf.Clamp(z - Z0, 0, H - .001f); int i = (int)x, j = (int)z; float u = x - i, v = z - j; int k = j * (W + 1) + i; float a = h[k], b = h[k + 1], c = h[k + W + 1], d = h[k + W + 2]; return u + v < 1 ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1 - u) + (b - d) * (1 - v);
        }
        /// <summary>How steep the ground is: rise per metre to the east and to the north, a little smoothed.</summary>
        public static Vector2 Slope(float x, float z) => new Vector2(Height(x + .7f, z) - Height(x - .7f, z), Height(x, z + .7f) - Height(x, z - .7f)) / 1.4f;
        public static float Snow(float x, float z) { int i = Mathf.Clamp(Mathf.RoundToInt(x - X0), 0, W), j = Mathf.Clamp(Mathf.RoundToInt(z - Z0), 0, H); return col[j * (W + 1) + i].b / 255f; }

        // ------------------------------------------------------------ things you cannot walk through, and can stand on
        public struct Solid { public float x, z, hx, hz, sin, cos, y0, y1, y2; public bool round; public Vector2 In(float px, float pz) { float dx = px - x, dz = pz - z; return new Vector2(dx * cos - dz * sin, dx * sin + dz * cos); } public Vector2 Out(Vector2 l) => new Vector2(l.x * cos + l.y * sin, -l.x * sin + l.y * cos); public float Top(Vector2 l) => y2 == y1 ? y1 : Mathf.Lerp(y1, y2, (l.y + hz) / (2 * hz)); }
        public static readonly List<Solid> solids = new List<Solid>(); const int CW = W / 8, CH = H / 8; static List<int>[] cell; static readonly List<int> none = new List<int>();
        static List<int> Cell(float x, float z) { int i = Mathf.FloorToInt((x - X0) / 8), j = Mathf.FloorToInt((z - Z0) / 8); return cell == null || i < 0 || j < 0 || i >= CW || j >= CH ? none : cell[j * CW + i] ?? none; }
        /// <summary>Adds a box (or a round post when hz is 0) in the space of an object. y2: height at its far end, for ramps.</summary>
        public static int Add(Vector3 at, float yaw, float size, float lx, float lz, float hx, float hz, float y0, float y1, float y2 = float.NaN)
        {
            float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); var q = new Solid { sin = s, cos = c, hx = hx * size, hz = (hz <= 0 ? hx : hz) * size, round = hz <= 0, y0 = at.y + y0 * size, y1 = at.y + y1 * size, y2 = at.y + (float.IsNaN(y2) ? y1 : y2) * size }; var o = q.Out(new Vector2(lx, lz) * size); q.x = at.x + o.x; q.z = at.z + o.y; return Keep(q, solids, cell ??= new List<int>[CW * CH]);
        }
        static int Keep(Solid q, List<Solid> list, List<int>[] cell)
        {
            int id = list.Count; list.Add(q);
            float r = (q.round ? q.hx : Mathf.Sqrt(q.hx * q.hx + q.hz * q.hz)) + .6f; for (int j = Mathf.FloorToInt((q.z - r - Z0) / 8); j <= Mathf.FloorToInt((q.z + r - Z0) / 8); j++) for (int i = Mathf.FloorToInt((q.x - r - X0) / 8); i <= Mathf.FloorToInt((q.x + r - X0) / 8); i++) if (i >= 0 && j >= 0 && i < CW && j < CH) (cell[j * CW + i] ??= new List<int>()).Add(id); return id;
        }
        /// <summary>Moves a solid thing out of the way or back (the temple door).</summary>
        public static void Lift(int id, float y0, float y1) { var s = solids[id]; s.y0 = y0; s.y1 = s.y2 = y1; solids[id] = s; }
        /// <summary>Shapes only the camera goes around: roofs, banners and tent cloth that hang over free ground, or are larger than what the penguin bumps into.</summary>
        static readonly List<Solid> skins = new List<Solid>(); static List<int>[] skinCell;
        static void Skins()
        {
            skins.Clear(); skinCell = new List<int>[CW * CH]; void At(float x, float z, float r, float top) { float y = Height(x, z); Keep(new Solid { x = x, z = z, cos = 1, hx = r, hz = r, round = true, y0 = y - .5f, y1 = y + top, y2 = y + top }, skins, skinCell); } foreach (var c in Chests) if ((c - Temple).sqrMagnitude > 25) At(c.x, c.y, .75f, 1.05f); foreach (var f in People) At(f.x, f.z, .42f, 1.45f); foreach (var q in puts)
            {
                void Box(float hx, float hz, float y0, float y1, float lx = 0) { float a = q.yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); Keep(new Solid { x = q.p.x + lx * q.size * c, z = q.p.z - lx * q.size * s, sin = s, cos = c, hx = hx * q.size, hz = (hz <= 0 ? hx : hz) * q.size, round = hz <= 0, y0 = q.p.y + y0 * q.size, y1 = q.p.y + y1 * q.size, y2 = q.p.y + y1 * q.size }, skins, skinCell); }
                if (q.item.StartsWith("Rock")) { if (q.size > .8f) Box(.50f, 0, -.5f, q.item == "RockC" ? .80f : .44f); }
                else switch (q.item)
                    {
                        case "Boulder": Box(.52f, 0, -.5f, .8f); break; case "Chalet": Box(4.1f, 3.75f, 2.4f, 4.3f); Box(2.6f, 3.75f, 4.2f, 5.3f); Box(1.4f, 3.75f, 5.2f, 6.1f); break; case "Arch": Box(6.9f, .5f, 4.0f, 7.5f); break; case "Parasol": Box(1.9f, 1.8f, 1.5f, 2.1f); Box(1.0f, 1.0f, 2.0f, 2.6f); break;
                        case "Tent": case "TentGreen": Box(1.35f, 2.0f, -.5f, .8f); Box(.70f, 2.0f, .7f, 2.2f); break; case "RuinWall": Box(2.6f, .45f, -.5f, 1.75f); break; case "RuinArch": Box(6.6f, .8f, 4.7f, 8.4f); Box(1.08f, .8f, -.5f, 4.9f, 5.62f); Box(1.08f, .8f, -.5f, 4.9f, -5.62f); break; case "Mushroom": Box(1.1f, .75f, -.5f, 1.65f); break; case "Crystals": Box(1.1f, .6f, -.5f, 2.2f); break; case "Roots": Box(1.4f, .9f, -.5f, 1.05f); break; case "Pillar": Box(.64f, 0, -.5f, .8f); break;
                    }
            }
        }
        /// <summary>Is this point in the skin of something? Not when the penguin itself is in it: then there is no better place. deep: only roofs and tents, not thin things the camera can step past.</summary>
        public static bool Skin(Vector3 p, Vector3 look, bool deep, float m = .3f)
        {
            int i0 = Mathf.FloorToInt((p.x - X0) / 8), j0 = Mathf.FloorToInt((p.z - Z0) / 8); if (skinCell == null || i0 < 0 || j0 < 0 || i0 >= CW || j0 >= CH) return false; var c = skinCell[j0 * CW + i0]; if (c == null) return false;
            foreach (int i in c) { var s = skins[i]; if ((!deep || Mathf.Min(s.hx, s.hz) > 1.2f) && In(s, p, m) && !In(s, look, .02f)) return true; } return false;
        }
        static bool In(in Solid s, Vector3 p, float m) { if (p.y < s.y0 - m || p.y > s.y1 + m) return false; var l = s.In(p.x, p.z); return s.round ? l.magnitude < s.hx + m : Mathf.Abs(l.x) < s.hx + m && Mathf.Abs(l.y) < s.hz + m; }
        static void Solids()
        {
            Skins();
            solids.Clear(); cell = new List<int>[CW * CH]; foreach (var q in puts)
            {
                void Post(float r, float top, float lx = 0, float lz = 0) => Add(q.p, q.yaw, q.size, lx, lz, r, 0, -1, top); void Box(float hx, float hz, float top, float lx = 0, float lz = 0, float bottom = -1, float top2 = float.NaN) => Add(q.p, q.yaw, q.size, lx, lz, hx, hz, bottom, top, top2); string n = q.item;
                if (n.StartsWith("Pine")) Post(.30f, 9); else if (n.StartsWith("JTree")) Post(.55f, 9); else if (n.StartsWith("Palm")) Post(.24f, 7); else if (n.StartsWith("Rock") || n == "Boulder") { if (q.size > 1.35f) Post(n == "Boulder" ? .40f : .38f, n == "RockC" ? .62f : n == "Boulder" ? .42f : .33f); }
                else switch (n)
                    {
                        case "Chalet": Box(3.32f, 2.82f, 5); foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Post(.30f, 3, s * 3.22f, k * 2.75f); /* the ends of the logs */ break; case "Igloo": Post(1.72f, 1.45f); Box(.82f, .75f, .85f, 0, 1.75f); break; case "Tent": case "TentGreen": Box(1.15f, 1.65f, 1.2f); break; case "Windmill": Post(1.72f, 7); break; case "Lighthouse": Post(3.3f, .7f); Post(2.7f, 14); break; case "Balloon": break;
                        case "LanternPost": Post(.14f, 2.8f); break; case "Pillar": Post(.55f, 4.6f); break; case "Statue": Post(.58f, 1.9f); break; case "Ob_Totem": Post(.55f, 2.4f); break; case "Campfire": Post(.72f, .35f); break; case "Ob_Snowman": Post(.52f, 1.9f); break; case "Crystals": Post(.62f, 1.6f); break; case "Mushroom": Post(.30f, 1.1f); break; case "Stump": Post(.52f, .46f); break; case "Sign": Post(.16f, 2); break; case "Bowl": Post(.60f, 1.1f); break; case "Parasol": Post(.10f, 2); break; case "Pylon": Post(.3f, 9); break; case "Roots": break;
                        case "Ob_Log": Box(.80f, .20f, .38f); break; case "Ob_Crate": Box(.50f, .26f, .42f); break; case "Ob_Barrel": Box(.50f, .60f, .5f, 0, 0, -.6f); break; case "Boat": Box(1.45f, .48f, .45f); break; case "Fence": Box(1.95f, .08f, .95f); break; case "RuinWall": Box(2.35f, .42f, 1.62f); break; case "Arch": Post(.55f, 5.5f, 6.3f); Post(.55f, 5.5f, -6.3f); break; case "Bunting": Post(.12f, 5, 6.4f); Post(.12f, 5, -6.4f); break; case "RuinArch": Post(1.0f, 8, 5.6f); Post(1.0f, 8, -5.6f); break;
                        case "Bridge": Box(1.56f, 2.02f, 0, 0, 0, -.32f); Box(.07f, 2.02f, 1.0f, 1.47f, 0, -.3f); Box(.07f, 2.02f, 1.0f, -1.47f, 0, -.3f); break;
                        case "Temple": Box(6.8f, 5.8f, 0, 0, 0, -1.4f); Box(2.7f, .75f, -.17f, 0, 5.95f, -1.4f); foreach (int s in new[] { -1, 1 }) { Box(2.25f, .6f, 5.2f, s * 3.75f, 4.4f); Box(.6f, 5, 5.2f, s * 5.4f, 0); Post(.60f, 5, s * 2.05f, 5.45f); Post(.60f, 5, s * 5.55f, 5.45f); Post(.40f, 1.5f, s * 4.2f, -3.2f); } Box(6, .6f, 5.2f, 0, -4.4f); Box(6.6f, 5.6f, 10, 0, 0, 5.1f); break;
                        case "Lookout": Box(2.5f, 2.5f, 2.4f, 0, 0, 2.05f); Box(.95f, 2.3f, 0, 0, -4.8f, -1, 2.4f); foreach (int s in new[] { -1, 1 }) { Box(.08f, 2.3f, 3.3f, s * 2.3f, 0, 2.3f); Box(.66f, .08f, 3.3f, s * 1.68f, -2.4f, 2.3f); foreach (int k in new[] { -1, 1 }) Post(.16f, 3.2f, s * 2.3f, k * 2.2f); } break;
                    }
            }
        }
        /// <summary>The highest thing under the feet: ground, or something solid whose top is not higher than a small step above them.</summary>
        public static float Floor(float x, float z, float y, out bool solid, float step = .42f) { float g = Height(x, z); solid = false; foreach (int i in Cell(x, z)) { var s = solids[i]; var l = s.In(x, z); if (s.round ? l.sqrMagnitude > s.hx * s.hx : Mathf.Abs(l.x) > s.hx || Mathf.Abs(l.y) > s.hz) continue; float t = s.Top(l); if (t > g && t <= y + step) { g = t; solid = true; } } return g; }
        /// <summary>The lowest thing above the head.</summary>
        public static float Ceil(float x, float z, float y, float tall) { float c = 1e6f; foreach (int i in Cell(x, z)) { var s = solids[i]; if (s.y0 < y + tall * .6f) continue; var l = s.In(x, z); if (s.round ? l.sqrMagnitude > s.hx * s.hx : Mathf.Abs(l.x) > s.hx + .2f || Mathf.Abs(l.y) > s.hz + .2f) continue; c = Mathf.Min(c, s.y0); } return c; }
        /// <summary>Pushes a penguin out of walls, trees and rocks. Returns true when it touched one.</summary>
        public static bool Push(ref float x, ref float z, float y, float r, float tall, ref Vector3 v, float step = .42f)
        {
            bool hit = false; for (int turn = 0; turn < 2; turn++) foreach (int i in Cell(x, z))
                {
                    var s = solids[i]; if (y + tall < s.y0 || y + step >= Mathf.Max(s.y1, s.y2)) continue; var l = s.In(x, z); Vector2 n; float deep;
                    if (s.round) { float d = l.magnitude; deep = s.hx + r - d; if (deep <= 0) continue; n = d > .001f ? l / d : Vector2.up; }
                    else { var c = new Vector2(Mathf.Clamp(l.x, -s.hx, s.hx), Mathf.Clamp(l.y, -s.hz, s.hz)); if (s.y1 != s.y2 && y + step >= s.Top(c)) continue; var o = l - c; float d = o.magnitude; if (d >= r) continue; if (d > .001f) { n = o / d; deep = r - d; } else { float ex = s.hx - Mathf.Abs(l.x), ez = s.hz - Mathf.Abs(l.y); if (ex < ez) { n = new Vector2(Mathf.Sign(l.x), 0); deep = ex + r; } else { n = new Vector2(0, Mathf.Sign(l.y)); deep = ez + r; } } }
                    var w = s.Out(n); x += w.x * deep; z += w.y * deep; float into = v.x * w.x + v.z * w.y; if (into < 0) { v.x -= w.x * into; v.z -= w.y * into; } hit = true;
                }
            return hit;
        }
        /// <summary>For the camera: is this point inside something big?</summary>
        /// <summary>How far behind the penguin stands the first thin thing (a trunk, a post) that would hide it? 0 = nothing.</summary>
        public static float Thin(Vector3 look, Vector3 back, float far) { for (float d = .8f; d < far; d += .3f) { var p = look + back * d; if (d > 1.7f && Skin(p, look, false, .12f)) return d; foreach (int i in Cell(p.x, p.z)) { var s = solids[i]; if (s.hx >= 1.2f || s.hz >= 1.2f || p.y < s.y0 || p.y > Mathf.Max(s.y1, s.y2)) continue; var l = s.In(p.x, p.z); if (s.round ? l.magnitude < s.hx + .12f : Mathf.Abs(l.x) < s.hx + .12f && Mathf.Abs(l.y) < s.hz + .12f) return d; } } return 0; }
        /// <summary>Is something solid, big or small, on the line between two points? For the tests.</summary>
        public static string Between(Vector3 a, Vector3 b) { for (int n = 0; n <= 30; n++) { var p = Vector3.Lerp(a, b, n / 30f); if (p.y < Height(p.x, p.z)) return "behind the ground"; foreach (int i in Cell(p.x, p.z)) { var s = solids[i]; var l = s.In(p.x, p.z); if ((s.round ? l.magnitude < s.hx : Mathf.Abs(l.x) < s.hx && Mathf.Abs(l.y) < s.hz) && p.y > s.y0 && p.y < s.Top(l)) return $"behind a thing of {s.hx * 2:0.0} x {(s.round ? s.hx : s.hz) * 2:0.0} m, {s.y1 - s.y0:0.0} high"; } } return null; }
        /// <summary>Is this point in or right next to a small thing: a post, a trunk, a lamp? The camera steps past those.</summary>
        public static bool Touch(Vector3 p, float m) { foreach (int i in Cell(p.x, p.z)) { var s = solids[i]; if (s.hx >= 1.2f || s.hz >= 1.2f || p.y < s.y0 - m || p.y > Mathf.Max(s.y1, s.y2) + m * 2) continue; var l = s.In(p.x, p.z); if (s.round ? l.magnitude < s.hx + m : Mathf.Abs(l.x) < s.hx + m && Mathf.Abs(l.y) < s.hz + m) return true; } return false; }
        public static bool Inside(Vector3 p, float m = .3f) { if (p.y < Height(p.x, p.z) + .25f) return true; foreach (int i in Cell(p.x, p.z)) { var s = solids[i]; if (s.hx < 1.2f && s.hz < 1.2f || p.y < s.y0 - Mathf.Min(.2f, m) || p.y > Mathf.Max(s.y1, s.y2) + Mathf.Min(.2f, m)) continue; var l = s.In(p.x, p.z); if (s.round ? l.magnitude < s.hx + m : Mathf.Abs(l.x) < s.hx + m && Mathf.Abs(l.y) < s.hz + m) return true; } return false; }
    }
}
