using System; using System.Collections; using System.Collections.Generic; using System.IO; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>Several copies of the game play together, each one steered by itself. -test host|join -room file -name x -count players -do room,race:0,isle:20,hour,drop,room (host only) -stop metres where the runner gives up (one per race, a:b:c)
    /// -say sound file instead of the microphone, -ear file for what was heard, -drop second on the island when the connection breaks, -trace file with all places.</summary>
    public class NetTest : MonoBehaviour
    {
        Game g; Ui ui; Net n; string who, dir; int shots, races; bool host, was; StreamWriter csv; string[] stops; readonly List<string> bad = new List<string>(); float walkT, dropAt; int frames; Vector2 way; float slow; readonly List<float> ft = new List<float>();
        void L(string s) => Debug.Log($"TEST {who}: {s}"); static double Ms => (DateTime.UtcNow - new DateTime(2026, 1, 1)).TotalMilliseconds;
        IEnumerator Shot(string s, float wait = .1f) { if (dir == null) yield break; yield return new WaitForSecondsRealtime(wait); ScreenCapture.CaptureScreenshot($"{dir}/{who}_{shots++:00}_{s}.png"); yield return null; yield return null; }
        IEnumerator Start()
        {
            g = Game.I; ui = FindAnyObjectByType<Ui>(); host = App.Arg("-test") == "host"; who = App.Arg("-name", host ? "Host" : "Guest"); dir = App.Arg("-grab"); Isle.bot = true; Rpg.Dry = true; Rpg.D = new SaveData { coins = 1200, gems = 20, level = 4, runs = 5, news = 999, nick = who, solo = App.Arg("-solo", "1") != "0", one = App.Arg("-solo") == "2" ? 1 : 0, owned = new List<int> { 0, 1, 2, 3, 4, 5 }, outfit = new[] { int.Parse(App.Arg("-fit", "0")), int.Parse(App.Arg("-fit", "0")) } }; Rpg.Fix(); if (App.Arg("-cap") != null) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = int.Parse(App.Arg("-cap")); }
            Voice.mute = App.Arg("-loud") == null; Voice.Get(); if (App.Arg("-ear") != null) Voice.ear = new Voice.Wav(); if (App.Arg("-trace") != null) csv = new StreamWriter(App.Arg("-trace")); stops = App.Arg("-stop", "99999").Split(':'); dropAt = float.Parse(App.Arg("-drop", "-1")); g.Toast += (a, b, c) => L($"message '{a}' / '{b}'"); n = Net.Get(); yield return new WaitForSecondsRealtime(1.2f); ui.Show("race"); yield return Shot("start", .8f); string f = App.Arg("-room"); float w = 0;
            if (host) { n.Create(); while (n.stage == Net.Stage.Connecting) yield return null; L($"room {n.code} error '{n.error}'"); File.WriteAllText(f, n.code); } else { while (!File.Exists(f)) yield return null; yield return new WaitForSecondsRealtime(.3f + float.Parse(App.Arg("-late", "0"))); n.Join(File.ReadAllText(f)); while (n.stage == Net.Stage.Connecting) yield return null; L($"joined '{n.code}' as {n.me} error '{n.error}' at {n.state.at}"); }
            if (App.Arg("-say") != null) Voice.I.Toggle(); was = n.stage == Net.Stage.Room; StartCoroutine(Play()); if (!host) { int first = n.hostId; while (n.stage == Net.Stage.Room && n.hostId == first && (w += Time.unscaledDeltaTime) < float.Parse(App.Arg("-max", "150"))) yield return null; yield return new WaitForSecondsRealtime(1.5f); yield return Shot("left"); yield return new WaitForSecondsRealtime(.5f); End(); yield break; }
            int count = int.Parse(App.Arg("-count", "2")); while (n.Here < count && (w += Time.unscaledDeltaTime) < 40) yield return null; L($"here {n.Here}"); yield return new WaitForSecondsRealtime(1.5f);
            foreach (var step in App.Arg("-do", "room,race:0,isle:20,room").Split(','))
            {
                var a = step.Split(':'); L("step " + step); if (a[0] == "room") { if (n.state.at != "room" || g.phase != Game.Phase.Menu) n.Send("room"); yield return Shot("room", 2); yield return new WaitForSecondsRealtime(.5f); }
                else if (a[0] == "race") { n.Send("race", int.Parse(a[1])); yield return new WaitForSecondsRealtime(1); w = 0; while (g.phase != Game.Phase.Over && n.stage == Net.Stage.Room && (w += Time.unscaledDeltaTime) < 120) yield return null; yield return new WaitForSecondsRealtime(4); }
                else if (a[0] == "isle") { n.Send("isle"); yield return new WaitForSecondsRealtime(float.Parse(a[1])); } else if (a[0] == "hour") { g.isle.Rest(); yield return Shot("hour", 1.5f); } else if (a[0] == "wait") yield return new WaitForSecondsRealtime(float.Parse(a[1]));
                else if (a[0] == "gate") { ui.Show("gate"); yield return Shot("gate", .6f); ui.Hide(); g.isle.talking = false; yield return new WaitForSecondsRealtime(.3f); } else if (a[0] == "pals") { ui.Show("pals"); yield return Shot("pals", .5f); ui.Hide(); } else if (a[0] == "map") { ui.Show("islemap"); yield return Shot("map", .7f); ui.Hide(); } else if (a[0] == "sign") { n.Say("sign", 1); yield return Shot("sign", .4f); } else if (a[0] == "near") { if (n.mates.Count > 0 && g.friends.Where(n.mates[0], out var at)) g.isle.GoNear(at); yield return Shot("near", .5f); } else if (a[0] == "leave") break;
            }
            L("leaves"); n.Leave(); yield return new WaitForSecondsRealtime(1); yield return Shot("alone"); yield return new WaitForSecondsRealtime(.5f); End();
        }
        /// <summary>Does what the room does: runs in a race, walks on the island.</summary>
        IEnumerator Play()
        {
            while (true)
            {
                yield return null; if (g.online && g.phase == Game.Phase.Play && g.bot == null && !g.Out) { int k = races++; float stop = float.Parse(stops[Mathf.Min(k, stops.Length - 1)]); g.bot = new Bot(); bool shot = false, look = false; float over = 0; while (g.online && g.phase != Game.Phase.Over && g.phase != Game.Phase.Menu) { if (g.Dist > stop) g.bot = null; if (!shot && g.Dist > 45) { shot = true; StartCoroutine(Shot("run")); } if (g.watch != null && !look && (over += Time.deltaTime) > 2.5f) { look = true; StartCoroutine(Shot("watch")); } yield return null; } g.bot = null; if (g.phase != Game.Phase.Over) continue; var b = ""; foreach (var r in g.Board()) b += $" {r.rank}. {r.name} {r.dist:0.0} m;"; L($"race over, won {g.raceWon}, own {g.Dist:0.0} m, coins {g.prize.coins}, list{b}"); foreach (var r in g.Board()) if (r.run) bad.Add("result shown while somebody runs"); yield return Shot("result", 1.6f); }
                else if (g.phase == Game.Phase.Island && ui.Open == "isle") { float t = 0; int c = 0; way = UnityEngine.Random.insideUnitCircle.normalized; while (g.phase == Game.Phase.Island) { t += Time.unscaledDeltaTime; if ((walkT -= Time.unscaledDeltaTime) < 0) { walkT = UnityEngine.Random.Range(.8f, 2.6f); way = UnityEngine.Random.value < .2f ? Vector2.zero : UnityEngine.Random.insideUnitCircle.normalized; if (UnityEngine.Random.value < .5f) g.isle.Jump(); else if (UnityEngine.Random.value < .4f) g.isle.Slide(); } if (g.isle.me.Speed < .6f && way != Vector2.zero && (slow += Time.unscaledDeltaTime) > .7f) { slow = 0; way = -way; } g.isle.stick = ui.OverOpen ? Vector2.zero : way; if (c == 0 && t > 5) { c = 1; StartCoroutine(Shot("isle")); } if (c == 1 && t > 11) { c = 2; StartCoroutine(Shot("isle")); } if (dropAt > 0 && t > dropAt) { dropAt = -1; L("connection breaks"); n.TestBreak(); StartCoroutine(Shot("lost", .5f)); } yield return null; } }
            }
        }
        bool lost; double lostAt; int host0 = -1;
        void LateUpdate()
        {
            if (n == null || !was) return; if (n.lost != lost) { lost = n.lost; if (lost) lostAt = Ms; L(lost ? "connection lost" : $"connection back after {(Ms - lostAt) / 1000:0.0} s, here {n.Here}"); } if (n.hostId != host0 && n.stage == Net.Stage.Room) { host0 = n.hostId; L($"host is {n.NameOf(host0)}"); } if (g.phase == Game.Phase.Play || g.phase == Game.Phase.Island) { frames++; ft.Add(Time.unscaledDeltaTime * 1000); } if (csv == null) return; double t = Ms; var ci = System.Globalization.CultureInfo.InvariantCulture; string F(double x) => x.ToString("0.###", ci);
            if (g.online && g.phase != Game.Phase.Over) { if (!g.Out) csv.WriteLine($"own,{F(t)},R{n.state.no},{n.me},{F(g.Dist)},{F(g.run[0].u)},{F(g.run[0].h)}"); foreach (var b in g.friends.all) if (b.shown && b.m.at > 0 && !b.m.done && b.r != null) csv.WriteLine($"see,{F(t)},R{n.state.no},{b.m.id},{F(g.S - g.Start0 + b.r.off)},{F(b.r.u)},{F(b.r.h)}"); }
            else if (g.phase == Game.Phase.Island) { var p = g.isle.me.p; csv.WriteLine($"own,{F(t)},I,{n.me},{F(p.x)},{F(p.y)},{F(p.z)}"); foreach (var b in g.friends.all) if (b.shown) csv.WriteLine($"see,{F(t)},I,{b.m.id},{F(b.at.x)},{F(b.at.y)},{F(b.at.z)}"); }
        }
        void End()
        {
            csv?.Close(); csv = null; n.Leave(); var v = Voice.I; L("voice " + v.LastInfo); if (Voice.ear != null) Voice.ear.Save(App.Arg("-ear")); ft.Sort(); float P(float q) => ft.Count == 0 ? 0 : ft[Mathf.Min(ft.Count - 1, (int)(ft.Count * q))]; L($"frames {frames}: median {P(.5f):0.0} ms, 99% under {P(.99f):0.0} ms, worst {P(1):0} ms"); foreach (var b in bad) L("BAD " + b); L("END"); Application.Quit();
        }
    }
}
