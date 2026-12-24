using System; using System.Collections.Concurrent; using System.Net.WebSockets; using System.Text; using System.Threading; using System.Threading.Tasks; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>Online race for two friends through the existing room relay. Each phone runs only its own penguin and sends where it is.</summary>
    public class Net : MonoBehaviour
    {
        [Serializable] public class Msg { public string t, code, msg, skin; public bool host; public int seed, map, st, coins, fit, lane, c, e, w; public float d, u, h, v; }
        public enum Stage { Off, Connecting, Waiting, Ready, Racing, Done } public static string Url = "wss://khanmshafi-twin-penguin-relay.hf.space/relay"; public const string Version = "hd2";
        public static Net I; public Stage stage; public bool host; public string code = "", error = ""; public int peerFit; public Msg peer; public float peerAt; public bool peerDown, iWon; public float peerDist, lag = .12f; int echo; static int Clock => (int)(Time.realtimeSinceStartupAsDouble * 1000 % 1e9);
        /// <summary>Where the friend is right now: the last position they sent plus what they ran while it travelled here.</summary>
        public float PeerNow => peer == null ? 0 : peer.d + peer.v * Mathf.Min(.7f, lag + Time.unscaledTime - peerAt);
        ClientWebSocket ws; CancellationTokenSource stop; readonly ConcurrentQueue<string> inbox = new ConcurrentQueue<string>(), outbox = new ConcurrentQueue<string>(); float sendT, opened; public event Action Changed; const string NoServer = "Could not reach the room server. Check the internet and try again.";
        public static Net Get() { if (!I) { I = new GameObject("Net").AddComponent<Net>(); DontDestroyOnLoad(I.gameObject); } return I; } public static bool On => I && I.stage == Stage.Racing; public int Me => host ? 0 : 1;
        void Set(Stage s) { stage = s; Changed?.Invoke(); }
        string Skin => Version + ":" + Rpg.D.outfit[0];
        public void Create() { host = true; Open(new Msg { t = "create", skin = Skin }); } public void Join(string c) { host = false; code = c; Open(new Msg { t = "join", code = c, skin = Skin }); }
        async void Open(Msg first)
        {
            Leave(); error = ""; peer = null; opened = Time.realtimeSinceStartup; Set(Stage.Connecting); var c = stop = new CancellationTokenSource(); while (inbox.TryDequeue(out _)) { } while (outbox.TryDequeue(out _)) { }
            ClientWebSocket w; while (true) // the free server sleeps when nobody plays and can need a minute to wake up, so keep trying that long
            {
                w = ws = new ClientWebSocket(); bool ok = false; try { using (var limit = CancellationTokenSource.CreateLinkedTokenSource(c.Token)) { limit.CancelAfter(20000); await w.ConnectAsync(new Uri(Url), limit.Token); ok = true; } } catch (Exception) { }
                if (c.IsCancellationRequested || ws != w) return; if (ok) break; if (Time.realtimeSinceStartup - opened > 45 || Application.internetReachability == NetworkReachability.NotReachable) { Fail(NoServer); return; }
                try { w.Dispose(); await Task.Delay(2500, c.Token); } catch (Exception) { return; }
            }
            try { Send(first); _ = Task.Run(() => Pump(w, c.Token)); await Read(w, c.Token); } catch (Exception) { }
            if (c.IsCancellationRequested || ws != w) return; if (stage == Stage.Connecting) Fail(NoServer); else if (stage != Stage.Done && stage != Stage.Off) Fail("The connection was lost.");
        }
        async Task Read(ClientWebSocket w, CancellationToken c) { var b = new byte[8192]; var s = new StringBuilder(); while (w.State == WebSocketState.Open) { var r = await w.ReceiveAsync(new ArraySegment<byte>(b), c); if (r.MessageType == WebSocketMessageType.Close) return; s.Append(Encoding.UTF8.GetString(b, 0, r.Count)); if (s.Length > 16384) return; if (r.EndOfMessage) { inbox.Enqueue(s.ToString()); s.Clear(); } } }
        async Task Pump(ClientWebSocket w, CancellationToken c) { try { while (!c.IsCancellationRequested && w.State == WebSocketState.Open) { while (outbox.TryDequeue(out var m)) await w.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(m)), WebSocketMessageType.Text, true, c); await Task.Delay(8, c); } } catch (Exception) { } }
        public void Send(Msg m) => outbox.Enqueue(JsonUtility.ToJson(m));
        void Fail(string e) { error = e; var racing = stage == Stage.Racing; Set(Stage.Off); if (racing) Game.I.PeerGone(); }
        public void Leave() { if (ws != null) { try { var w = ws; var c = stop; ws = null; if (w.State == WebSocketState.Open) { var b = Encoding.UTF8.GetBytes("{\"t\":\"leave\"}"); w.SendAsync(new ArraySegment<byte>(b), WebSocketMessageType.Text, true, CancellationToken.None).ContinueWith(_ => { c.Cancel(); w.Dispose(); }); } else { c.Cancel(); w.Dispose(); } } catch (Exception) { } } if (stage != Stage.Off) Set(Stage.Off); }
        void OnDestroy() { Changed = null; Leave(); }
        public void StartRace(int map) { if (!host || stage != Stage.Ready && stage != Stage.Done) return; var m = new Msg { t = "start", seed = UnityEngine.Random.Range(1, 1 << 29), map = map }; Send(m); Begin(m); }
        void Begin(Msg m) { peerDown = false; iWon = false; peer = null; peerDist = 0; echo = 0; lag = .12f; Set(Stage.Racing); Game.I.BeginRace((MapId)Mathf.Clamp(m.map, 0, 2), m.seed, Me); }
        public void Crashed(float dist) { Send(new Msg { t = "crash", d = dist }); Set(Stage.Done); }
        void Update()
        {
            while (inbox.TryDequeue(out var j)) { Msg m; try { m = JsonUtility.FromJson<Msg>(j); } catch { continue; } if (m != null) Handle(m); }
            if (stage == Stage.Connecting && Time.realtimeSinceStartup - opened > 75) { error = NoServer; Leave(); Changed?.Invoke(); return; } // never wait for ever
            if (stage != Stage.Racing) return; if ((sendT -= Time.unscaledDeltaTime) > 0) return; sendT = .05f; var g = Game.I; var r = g.run[Me]; Send(new Msg { t = "in", d = g.Dist, u = r.u, h = r.h, v = g.V, st = (int)r.st, lane = r.lane, coins = g.coins, c = Clock, e = echo, w = Mathf.RoundToInt((Time.unscaledTime - peerAt) * 1000) });
        }
        void Handle(Msg m)
        {
            switch (m.t)
            {
                case "created": code = m.code; Set(Stage.Waiting); break; case "joined": case "peer": if (m.skin == null || !m.skin.StartsWith(Version + ":")) { error = "Your friend has another version of the game. Both phones need the newest one."; Leave(); Changed?.Invoke(); break; } int.TryParse(m.skin.Substring(Version.Length + 1), out peerFit); peerFit = Mathf.Clamp(peerFit, 0, 5); Set(Stage.Ready); break;
                case "start": if (!host && (stage == Stage.Ready || stage == Stage.Done)) Begin(m); break; case "in": if (float.IsNaN(m.d) || float.IsNaN(m.u) || float.IsNaN(m.h)) break; peer = m; peerAt = Time.unscaledTime; echo = m.c; if (m.e > 0) { float trip = (Clock - m.e - m.w) * .0005f; if (trip >= 0 && trip < 1.5f) lag = Mathf.Lerp(lag, Mathf.Min(trip, .5f), trip < lag ? .25f : .06f); } peerDist = Mathf.Clamp(m.d, 0, 1e6f); break;
                case "crash": peerDown = true; peerDist = Mathf.Clamp(m.d, 0, 1e6f); if (stage == Stage.Racing) { iWon = true; Set(Stage.Done); Game.I.PeerDown(); } break; case "peerLeft": if (stage == Stage.Racing) { iWon = true; Set(Stage.Done); Game.I.PeerDown(); } else if (host && !m.host) Set(Stage.Waiting); else { error = "Your friend left the room."; Leave(); Changed?.Invoke(); } break; case "error": error = m.msg ?? "Something went wrong."; Leave(); Changed?.Invoke(); break;
            }
        }
    }
}
