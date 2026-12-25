using System; using System.Collections.Concurrent; using System.Collections.Generic; using System.Net.WebSockets; using System.Text; using System.Threading; using System.Threading.Tasks; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>One connection to the room server. It works on its own threads, so nothing in the game ever waits for the internet.</summary>
    public class Link
    {
        public enum St { Opening, Open, Dead } public volatile St state = St.Opening; public readonly ConcurrentQueue<string> texts = new ConcurrentQueue<string>(); public readonly ConcurrentQueue<byte[]> moves = new ConcurrentQueue<byte[]>(); public static volatile Action<byte[]> Voice; readonly ConcurrentQueue<(byte[] b, bool text)> outbox = new ConcurrentQueue<(byte[], bool)>(); readonly SemaphoreSlim wake = new SemaphoreSlim(0); readonly CancellationTokenSource stop = new CancellationTokenSource(); long heard; volatile bool closing;
        /// <summary>Why the connection ended, for the log.</summary>
        public string Why = "";
        /// <summary>Milliseconds since the server was heard last.</summary>
        public long Silent => Clock64.Ms - Interlocked.Read(ref heard);
        public Link(string url, int wait) { Interlocked.Exchange(ref heard, Clock64.Ms); Task.Run(() => Life(url, wait)); }
        async Task Life(string url, int wait)
        {
            var w = new ClientWebSocket(); try
            {
                using (var limit = CancellationTokenSource.CreateLinkedTokenSource(stop.Token)) { limit.CancelAfter(wait); await w.ConnectAsync(new Uri(url), limit.Token).ConfigureAwait(false); } Interlocked.Exchange(ref heard, Clock64.Ms); state = St.Open; var pump = Task.Run(() => Pump(w)); var b = new byte[16384]; int n = 0;
                while (w.State == WebSocketState.Open) { var r = await w.ReceiveAsync(new ArraySegment<byte>(b, n, b.Length - n), stop.Token).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) break; Interlocked.Exchange(ref heard, Clock64.Ms); n += r.Count; if (!r.EndOfMessage) { if (n >= b.Length) break; continue; } if (r.MessageType == WebSocketMessageType.Text) texts.Enqueue(Encoding.UTF8.GetString(b, 0, n)); else if (n > 2) { var p = new byte[n]; Buffer.BlockCopy(b, 0, p, 0, n); if (p[1] == 3) Voice?.Invoke(p); else if (moves.Count < 400) moves.Enqueue(p); } n = 0; }
            }
            catch (Exception e) { for (var x = e; x != null; x = x.InnerException) Why += x.GetType().Name + " " + x.Message + " | "; }
            state = St.Dead; try { stop.Cancel(); w.Dispose(); } catch (Exception) { }
        }
        async Task Pump(ClientWebSocket w)
        {
            try { while (w.State == WebSocketState.Open) { while (outbox.TryDequeue(out var m)) await w.SendAsync(new ArraySegment<byte>(m.b), m.text ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, stop.Token).ConfigureAwait(false); if (closing) { stop.CancelAfter(600); await w.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", stop.Token).ConfigureAwait(false); stop.Cancel(); return; } await wake.WaitAsync(stop.Token).ConfigureAwait(false); } } catch (Exception) { try { stop.Cancel(); } catch (Exception) { } }
        }
        public void Send(string s) { outbox.Enqueue((Encoding.UTF8.GetBytes(s), true)); Wake(); } /* live data is worthless when it is late: drop it on a blocked connection */ public void Send(byte[] b) { if (state != St.Open || outbox.Count > 40) return; outbox.Enqueue((b, false)); Wake(); } void Wake() { try { wake.Release(); } catch (Exception) { } }
        /// <summary>Says goodbye (last message) and closes. Without a message it just hangs up.</summary>
        public void Close(string last) { if (last == null || state != St.Open) { try { stop.Cancel(); } catch (Exception) { } return; } Send(last); closing = true; Wake(); }
    }
    static class Clock64 { static readonly System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); public static long Ms => w.ElapsedMilliseconds; }

    /// <summary>A friend in the room and the last things that were heard from them.</summary>
    public class Mate
    {
        public int id, fit; public string name = ""; public bool on = true, muted; public float awayT;
        /// <summary>In a race: metres run, speed, place across the track, height, movement; at: when that arrived; lag: how old it was then.</summary>
        public float d, v, u, h, at = -99, lag = .1f; public int st, round = -1; public bool racing, done; public float dist;
        /// <summary>On the island: the last places with their times.</summary>
        public struct Snap { public double t; public Vector3 p; public float yaw, s, vy; public int st; } public readonly List<Snap> snaps = new List<Snap>(); public double ahead; public int clock = -1; public double sent; public bool isle; public int sign; public float signT = -9;
        /// <summary>Where the friend is in the race right now: the last place plus what they ran while the message travelled.</summary>
        public float Now => done ? dist : d + v * Mathf.Min(.8f, lag + Time.unscaledTime - at); public bool Fresh => Time.unscaledTime - at < 6;
    }

    /// <summary>A room with up to four friends. Every phone runs its own penguin and tells the others where it is. The host decides what everybody does: a race or the island. A phone that loses the connection comes back to its place by itself.</summary>
    public class Net : MonoBehaviour
    {
        public enum Stage { Off, Connecting, Room } public static string Url = "wss://khanmshafi-twin-penguin-relay.hf.space/relay"; public const string Version = "hd3"; public const int Most = 4;
        [Serializable] public class State { public string at = "room"; public int map, seed, no, hour; } [Serializable] class Card { public int id; public string name = "", skin = ""; public bool on = true; } [Serializable] class Msg { public string t = "", code = "", msg = "", why = "", name = "", skin = "", key = "", k = ""; public int id, host, a, b, c, w; public bool on = true; public float x; } [Serializable] class All { public Card[] all; public State state = new State(); } [Serializable] class Now { public State s = new State(); }
        [Serializable] class Hello { public string t, name, skin, code, key; public int id; } [Serializable] class Talk { public string t = "say", k; public int a, b, w; public float x; } [Serializable] class Tell { public string t = "state"; public State s; } [Serializable] class Ping { public string t = "ping"; public int c; }
        public static Net I; public Stage stage; public int me, hostId; public bool host => stage == Stage.Room && hostId == me; public string code = "", error = ""; public State state = new State(); public readonly List<Mate> mates = new List<Mate>(); string key = "";
        /// <summary>The connection is away for a moment and the game tries to get it back.</summary>
        public bool lost; float lostT, tryT, wokeT = -99, slept; bool reenter; double sleepAt; public float LostFor => lost ? Time.realtimeSinceStartup - lostT : 0; float opened, pingT, moveT, stillT; Link link; Hello first; float half = .06f; Vector3 lastP; float lastYaw; int lastSt;
        public event Action Changed; /// <summary>The host sent everybody somewhere: "room", "race" or "isle".</summary>
        public event Action<string> Go; /// <summary>Small news: friend, what, number.</summary>
        public event Action<Mate, string, int> News;
        public static Net Get() { if (!I) { I = new GameObject("Net").AddComponent<Net>(); DontDestroyOnLoad(I.gameObject); } return I; } public static bool In => I && I.stage == Stage.Room; public static bool Racing => In && I.state.at == "race"; public static bool OnIsle => In && I.state.at == "isle"; public int Here { get { int n = 1; foreach (var m in mates) if (m.on) n++; return n; } } public Mate Find(int id) => mates.Find(m => m.id == id);
        public static readonly Color[] Colors = { new Color(.18f, .77f, .95f), new Color(1, .49f, .19f), new Color(.45f, .86f, .36f), new Color(1, .45f, .76f) }, Wool = { Penguin.Team[0], Penguin.Team[1], new Color(.12f, .52f, .10f), new Color(.86f, .12f, .42f) };
        public static string Clean(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if ((char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.') && b.Length < 12) b.Append(c); return b.ToString().Trim(); } public string NameOf(int id) => id == me ? MyName : Find(id)?.name ?? ""; public static string MyName { get { var s = Clean(Rpg.D.nick); return s.Length > 0 ? s : "Player"; } }
        static int MyFit => Rpg.D.outfit[Rpg.D.solo ? Rpg.D.one : 0]; static string Skin => Version + ":" + MyFit; static int Fit(string skin) { var a = skin.Split(':'); return a.Length > 1 && int.TryParse(a[1], out int f) ? Mathf.Clamp(f, 0, Penguin.Outfits.Length - 1) : 0; }

        // ------------------------------------------------------------ into the room and out of it
        const string NoServer = "Could not reach the room server. Check the internet and try again.", Other = "Your friend has another version of the game. Both phones need the newest one.";
        public void Create() => Open(new Hello { t = "open" }); public void Join(string c) => Open(new Hello { t = "enter", code = c });
        void Open(Hello h) { Leave(); error = ""; reenter = false; h.name = MyName; h.skin = Skin; first = h; opened = Time.realtimeSinceStartup; stage = Stage.Connecting; Dial(20000); Changed?.Invoke(); }
        void Dial(int wait) { if (link != null && link.state == Link.St.Dead && link.Why.Length > 0) Debug.Log("room server: " + link.Why); link?.Close(null); link = new Link(Url, wait); said = false; tryT = 0; } bool said;
        public void Leave() { link?.Close(stage == Stage.Room ? "{\"t\":\"leave\"}" : null); link = null; lost = false; key = ""; bool was = stage != Stage.Off; if (stage == Stage.Room) Voice.I?.End(); stage = Stage.Off; mates.Clear(); state = new State(); if (was) Changed?.Invoke(); }
        void Fail(string why) { bool inside = stage == Stage.Room; string at = state.at; Leave(); error = why; if (inside) Go?.Invoke("off:" + at); Changed?.Invoke(); } void OnDestroy() { Changed = null; Go = null; News = null; Leave(); }
        /// <summary>The host sends everybody to a race, the island or back to the room.</summary>
        public void Send(string at, int map = 0) { if (!host) return; var s = new State { at = at, map = map, seed = UnityEngine.Random.Range(1, 1 << 29), no = state.no + 1, hour = Rpg.D.isle.hour }; Out(new Tell { s = s }); Follow(s, false); }
        /// <summary>The fire on the island was used: the same time of the day for everybody.</summary>
        public void Hour(int h) { if (stage != Stage.Room) return; Say("hour", h); if (host) { state.hour = h; Out(new Tell { s = state }); } }
        public void Say(string k, int a = 0, float x = 0, int w = 0) { if (stage == Stage.Room) Out(new Talk { k = k, a = a, x = x, w = w }); } public void Rename() { if (stage == Stage.Room) Out(new Hello { t = "me", name = MyName, skin = Skin }); } void Out(object o) => link?.Send(JsonUtility.ToJson(o)); public void Live(byte[] b) { if (stage == Stage.Room && !lost) link?.Send(b); }
        void Follow(State s, bool entering) { bool fresh = s.no != state.no; state = s; if (s.at == "race" && fresh) foreach (var m in mates) { m.racing = m.on; m.done = false; m.dist = m.d = 0; m.at = -99; m.round = -1; } if (s.at == "isle") { if (Rpg.D.isle.hour != s.hour) News?.Invoke(null, "hour", s.hour); if (fresh || entering) Go?.Invoke("isle"); } else if (fresh) Go?.Invoke(entering && s.at == "race" ? "room" : s.at); Changed?.Invoke(); }

        // ------------------------------------------------------------ every frame
        void Update()
        {
            if (link == null) return; var l = link; float now = Time.realtimeSinceStartup; while (link == l && l.texts.TryDequeue(out var j)) { Msg m = null; try { m = JsonUtility.FromJson<Msg>(j); } catch (Exception) { } if (m != null) try { Handle(m, j); } catch (ArgumentException) { } } while (link == l && l.moves.TryDequeue(out var b)) Moved(b); if (link != l) return;
            if (l.state == Link.St.Open && !said) { said = true; Out(reenter ? new Hello { t = "enter", code = code, name = MyName, skin = Skin } : lost || stage == Stage.Room ? new Hello { t = "again", code = code, id = me, key = key, name = MyName, skin = Skin } : first); }
            if (stage == Stage.Connecting) { if (now - opened > 75) { Fail(NoServer); return; } if (l.state == Link.St.Dead && (tryT += Time.unscaledDeltaTime) > 2.5f) { if (now - opened > 45 || Application.internetReachability == NetworkReachability.NotReachable) Fail(NoServer); else Dial(20000); } return; }
            if (!lost && (l.state == Link.St.Dead || l.Silent > 9000)) { lost = true; lostT = now; Dial(8000); Changed?.Invoke(); return; }
            if (lost) { if (now - lostT > 88) { Fail("The connection was lost."); return; } if (l.state == Link.St.Dead && (tryT += Time.unscaledDeltaTime) > 1.2f) Dial(8000); else if (said && l.Silent > 7000) Dial(8000); return; }
            if ((pingT -= Time.unscaledDeltaTime) <= 0) { pingT = 2.5f; Out(new Ping { c = (int)(Clock64.Ms & 0x3fffffff) }); } foreach (var m in mates) if (!m.on) m.awayT += Time.unscaledDeltaTime; if ((moveT -= Time.unscaledDeltaTime) <= 0) Tell1();
        }
        /// <summary>For tests: cuts the connection as if the phone had lost it.</summary>
        public void TestBreak() => link?.Close(null);
        void OnApplicationPause(bool p) { if (p) { sleepAt = Clock64.Ms; return; } if (sleepAt <= 0) return; slept = (float)(Clock64.Ms - sleepAt) / 1000; wokeT = Time.realtimeSinceStartup; pingT = 0; if (Game.I) Game.I.WasAway(slept); }
        /// <summary>A race that began while this phone was away is not joined in the middle.</summary>
        bool Late => Time.realtimeSinceStartup - wokeT < 2.5f && slept > 5;
        void Handle(Msg m, string j)
        {
            switch (m.t)
            {
                case "pong": { float trip = ((int)(Clock64.Ms & 0x3fffffff) - m.c) * .0005f; if (trip >= 0 && trip < 2) half = Mathf.Lerp(half, Mathf.Min(trip, .6f), trip < half ? .5f : .15f); break; }
                case "room":
                    {
                        var a = JsonUtility.FromJson<All>(j); bool back = stage == Stage.Room; float away = LostFor; code = m.code; me = m.id; key = m.key; hostId = m.host; foreach (var c in a.all) if (c.id != me && !c.skin.StartsWith(Version + ":")) { Fail(Other); return; } var old = new List<Mate>(mates); mates.Clear(); foreach (var c in a.all) if (c.id != me) { var x = old.Find(q => q.id == c.id) ?? new Mate { id = c.id }; Card2(x, c.name, c.skin, c.on); mates.Add(x); }
                        stage = Stage.Room; lost = false; pingT = 0; Voice.Get().Begin(); if (!back) state = new State { no = -1 }; reenter = false; Follow(a.state, !back || away > 5); break;
                    }
                case "new": case "back": case "me": { var x = Find(m.id); bool fresh = x == null; if (fresh) { x = new Mate { id = m.id }; mates.Add(x); mates.Sort((p, q) => p.id - q.id); } bool was = x.on; Card2(x, m.name, m.skin, m.on); if (m.t != "me") { Voice.I?.Fresh(m.id); x.snaps.Clear(); if (fresh || !was) News?.Invoke(x, m.t, 0); } Changed?.Invoke(); break; }
                case "away": { var x = Find(m.id); if (x == null) break; x.on = false; x.awayT = 0; x.isle = false; News?.Invoke(x, "away", 0); Changed?.Invoke(); break; }
                case "gone": { var x = Find(m.id); if (x == null) break; x.on = false; x.awayT = 999; mates.Remove(x); News?.Invoke(x, "gone", 0); Changed?.Invoke(); break; }
                case "host": hostId = m.id; if (hostId == me) News?.Invoke(null, "host", 0); Changed?.Invoke(); break; case "state": Follow(JsonUtility.FromJson<Now>(j).s, Late); break;
                case "say": { var x = Find(m.id); if (x == null) break; if (m.k == "out") { if (m.a == state.no && !float.IsNaN(m.x)) { x.done = true; x.dist = Mathf.Clamp(m.x, 0, 1e6f); News?.Invoke(x, "out", m.w); } } else if (m.k == "sign") { x.sign = Mathf.Clamp(m.a, 0, 3); x.signT = Time.unscaledTime; News?.Invoke(x, "sign", x.sign); } else News?.Invoke(x, m.k, m.a); break; }
                case "error": if (m.why == "lost" && stage == Stage.Room && !reenter) { reenter = true; if (!lost) { lost = true; lostT = Time.realtimeSinceStartup; } Dial(8000); break; } /* the seat was given away: take a new one in the same room */ Fail(m.why == "lost" ? "The room is closed." : m.msg.Length > 0 ? m.msg : "Something went wrong."); break;
            }
        }
        static void Card2(Mate x, string name, string skin, bool on) { x.name = Clean(name); if (x.name.Length == 0) x.name = "Friend"; x.fit = Fit(skin ?? ""); x.on = on; if (on) x.awayT = 0; }

        // ------------------------------------------------------------ where everybody is
        readonly byte[] buf = new byte[32]; int n; void B(int x) => buf[n++] = (byte)x; void W(int x) { B(x); B(x >> 8); } void F(float x) { int i = BitConverter.SingleToInt32Bits(x); W(i); W(i >> 16); }
        void Tell1()
        {
            var g = Game.I; if (!g || Here < 2) { moveT = .2f; return; } n = 0; if (g.online && state.at == "race" && !g.Out) { moveT = .05f; var r = g.run[0]; B(1); B(state.no & 127); B((int)r.st); F(g.Dist); W((int)(g.V * 100)); W(Mathf.RoundToInt(r.u * 1000)); W(Mathf.RoundToInt(r.h * 1000)); W((int)(half * 1000)); }
            else if (g.phase == Game.Phase.Island && g.isle.me != null) { var w = g.isle.me; bool still = (w.p - lastP).sqrMagnitude < .0004f && Mathf.Abs(Mathf.DeltaAngle(w.yaw, lastYaw)) < 1 && (int)w.st == lastSt; moveT = .066f; if (still && (stillT += moveT) < .4f) return; stillT = 0; lastP = w.p; lastYaw = w.yaw; lastSt = (int)w.st; B(1); B(128); B((int)w.st | (g.isle.Cheering ? 16 : 0)); F(w.p.x); F(w.p.y); F(w.p.z); W((int)(Mathf.Repeat(w.yaw, 360) * 182)); B((int)Mathf.Min(255, w.Speed * 10)); B(Mathf.RoundToInt(Mathf.Clamp(w.v.y * 4, -127, 127))); W((int)(half * 1000)); W((int)(Time.unscaledTimeAsDouble * 1000 % 65536)); }
            else { moveT = .2f; return; } var c = new byte[n]; Buffer.BlockCopy(buf, 0, c, 0, n); Live(c);
        }
        void Moved(byte[] b)
        {
            var m = Find(b[0]); if (m == null || b.Length < 4 || b[1] != 1) return; int i = 3; int U() { int x = b[i] | b[i + 1] << 8; i += 2; return x; } int S() => (short)U(); float R() { float x = BitConverter.ToSingle(b, i); i += 4; return float.IsNaN(x) || float.IsInfinity(x) ? 0 : x; } float now = Time.unscaledTime;
            if (b[2] < 128) { if (b.Length < 16 || b[2] != (state.no & 127)) return; m.isle = false; m.st = b[i++]; m.d = Mathf.Clamp(R(), 0, 1e6f); m.v = U() * .01f; m.u = Mathf.Clamp(S() * .001f, -6, 6); m.h = Mathf.Clamp(S() * .001f, -30, 8); m.lag = Mathf.Lerp(m.lag, U() * .001f + half + .01f, m.round == state.no ? .2f : 1); m.at = now; m.round = state.no; if (!m.done) m.dist = m.d; return; }
            if (b.Length < 24) return; var s = new Mate.Snap { st = b[i++] }; s.p = new Vector3(Mathf.Clamp(R(), -500, 500), Mathf.Clamp(R(), -20, 200), Mathf.Clamp(R(), -500, 500)); s.yaw = U() / 182f; s.s = b[i++] * .1f; s.vy = (sbyte)b[i++] * .25f; m.lag = U() * .001f + half; int c = U(); m.sent = m.clock < 0 ? 0 : m.sent + (c - m.clock + 65536 & 65535) * .001; m.clock = c; s.t = m.sent;
            // the smallest delay seen shows how the two clocks fit together; it may drift slowly
            double off = Time.unscaledTimeAsDouble - s.t; if (m.snaps.Count == 0 || off < m.ahead || off > m.ahead + 3) m.ahead = off; else m.ahead += (off - m.ahead) * .01; m.snaps.Add(s); if (m.snaps.Count > 24) m.snaps.RemoveAt(0); m.at = now; m.isle = true;
        }

        /// <summary>Opens the phone's own list of apps to send the room code to a friend.</summary>
        public void Share()
        {
            string s = $"Play Twin Penguin Rush with me! Room code: {code}\nGet the game: https://twin-penguin-rush.vercel.app";
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var ic = new AndroidJavaClass("android.content.Intent"); using var it = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"); it.Call<AndroidJavaObject>("setType", "text/plain").Dispose(); it.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", s).Dispose(); using var ch = ic.CallStatic<AndroidJavaObject>("createChooser", it, "Send the room code"); using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var a = u.GetStatic<AndroidJavaObject>("currentActivity"); a.Call("startActivity", ch); return; } catch (Exception e) { Debug.LogWarning("share: " + e.Message); }
#endif
            GUIUtility.systemCopyBuffer = s; Game.I.Say("Copied", "Paste it in a message to your friend", 1);
        }
    }
}
