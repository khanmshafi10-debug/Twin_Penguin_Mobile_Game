using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.EnhancedTouch; using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
namespace TwinPenguin
{
    /// <summary>Start of the game: loads the save, builds the world, reads both thumbs. Test switches are read from the command line.</summary>
    public class App : MonoBehaviour
    {
        class Finger { public int id, side; public Vector2 from; public double t; } readonly List<Finger> fingers = new List<Finger>(); Game g; static string[] args; static string[] Args { get { if (args != null) return args; args = Environment.GetCommandLineArgs();
#if TP_BENCH && UNITY_ANDROID && !UNITY_EDITOR
            /* speed-test build only: a finished build ignores start arguments, so read them here */ try { using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var c = u.GetStatic<AndroidJavaObject>("currentActivity"); using var n = c.Call<AndroidJavaObject>("getIntent"); var x = n.Call<string>("getStringExtra", "tp"); if (!string.IsNullOrEmpty(x)) args = x.Split(' '); } catch (Exception) { }
#endif
            return args; } }
        public static string Arg(string k, string d = null) { var a = Args; int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : i >= 0 ? "" : d; }
        void Awake()
        {
            ListenBack(); Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; UnityEngine.Input.multiTouchEnabled = true; EnhancedTouchSupport.Enable(); Rpg.Load(); gameObject.AddComponent<Perf>(); if (Arg("-relay") != null) Net.Url = Arg("-relay"); int q = Rpg.D.quality >= 0 ? Rpg.D.quality : Mathf.Min(PlayerPrefs.GetInt("tier.auto", 2), Perf.Detect()); if (Arg("-tier") != null) q = int.Parse(Arg("-tier")); if (Arg("-solo") != null && Arg("-solo") != "-1") { Rpg.D.solo = Arg("-solo") != "0"; Rpg.D.one = Arg("-solo") == "2" ? 1 : 0; } if (Arg("-from") != null) Game.TestFrom = float.Parse(Arg("-from")); if (Arg("-hour") != null) Game.TestHour = int.Parse(Arg("-hour")); Sfx.Boot(); g = new GameObject("Game").AddComponent<Game>(); g.Setup(q); new GameObject("Ui").AddComponent<Ui>(); if (Arg("-test") == null) Cloud.Boot(); if ((Arg("-test") ?? "").StartsWith("isle")) gameObject.AddComponent<IsleTest>(); else if (Arg("-test") != null) gameObject.AddComponent<Tester>();
        }
        void Update()
        {
            foreach (var t in Touch.activeTouches)
            {
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began) { fingers.RemoveAll(f => f.id == t.touchId); fingers.Add(new Finger { id = t.touchId, side = t.screenPosition.x < Screen.width * .5f ? 0 : 1, from = t.screenPosition, t = t.time }); continue; }
                var q = fingers.Find(f => f.id == t.touchId); if (q == null) continue; Swipe(q, t.screenPosition); if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) fingers.Remove(q);
            }
            var k = Keyboard.current; if (k != null) { K(k.wKey, 0, Dir.Up); K(k.sKey, 0, Dir.Down); K(k.aKey, 0, Dir.Left); K(k.dKey, 0, Dir.Right); K(k.upArrowKey, 1, Dir.Up); K(k.downArrowKey, 1, Dir.Down); K(k.leftArrowKey, 1, Dir.Left); K(k.rightArrowKey, 1, Dir.Right); }
        }
        void K(UnityEngine.InputSystem.Controls.KeyControl c, int s, Dir d) { if (c.wasPressedThisFrame) g.Input(s, d); }
        /// <summary>A swipe counts as soon as the thumb has moved about 5 mm; the thumb can stay down and swipe again.</summary>
        void Swipe(Finger f, Vector2 p) { var d = p - f.from; float min = Mathf.Clamp(Screen.dpi * Perf.Zoom * .19f, Screen.height * .035f, Screen.height * .075f); if (d.magnitude < min) return; f.from = p; g.Input(f.side, Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? Dir.Right : Dir.Left) : (d.y > 0 ? Dir.Up : Dir.Down)); }
        void OnApplicationPause(bool p) { if (p) { if (g && g.isle) g.isle.Remember(); Rpg.Save(); if (g && (g.phase == Game.Phase.Play || g.phase == Game.Phase.Island)) OnBack?.Invoke(); } } public static event Action OnBack;
        /// <summary>True once after the phone's Back button. Android 13 and newer do not send Back as a key any more, so the game listens for it itself.</summary>
        public static bool Back() { bool b = backHit; backHit = false; return b; } static volatile bool backHit;
#if UNITY_ANDROID && !UNITY_EDITOR
        static BackKey backKey;
        class BackKey : AndroidJavaProxy { public BackKey() : base("android.window.OnBackInvokedCallback") { } [UnityEngine.Scripting.Preserve] public void onBackInvoked() { backHit = true; } }
        static void ListenBack()
        {
            try
            {
                using var v = new AndroidJavaClass("android.os.Build$VERSION"); if (v.GetStatic<int>("SDK_INT") < 33 || backKey != null) return; backKey = new BackKey(); using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); var a = u.GetStatic<AndroidJavaObject>("currentActivity");
                a.Call("runOnUiThread", new AndroidJavaRunnable(() => { try { using var d = a.Call<AndroidJavaObject>("getOnBackInvokedDispatcher"); d.Call("registerOnBackInvokedCallback", 1000000, backKey); } catch (Exception e) { Debug.LogWarning("back button: " + e.Message); } finally { a.Dispose(); } }));
            }
            catch (Exception e) { Debug.LogWarning("back button: " + e.Message); }
        }
#else
        static void ListenBack() { }
#endif
        public static void Buzz(int ms)
        {
            if (!Rpg.D.vibrate) return; 
#if UNITY_ANDROID && !UNITY_EDITOR
            if (ms < 0) Handheld.Vibrate(); // never runs, it makes Unity ask for the vibration permission
            try { using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var a = u.GetStatic<AndroidJavaObject>("currentActivity"); using var v = a.Call<AndroidJavaObject>("getSystemService", "vibrator"); v?.Call("vibrate", (long)ms); } catch { }
#endif
        }
    }
    /// <summary>Automatic play for checks: -test metres, -map 0-2, -seed n, -grab folder, -every metres, -fast x, -solo 0 (two) 1 (blue) 2 (orange) -1 (mix), -from metre, -hour 0-2.</summary>
    public class Tester : MonoBehaviour
    {
        Game g; float goal, every, nextShot; string dir; int shots, falls; float t; readonly List<string> log = new List<string>(); int frames; float worst; string mode; readonly List<float> ft = new List<float>(8192);
        System.Collections.IEnumerator Start()
        {
            g = Game.I; mode = App.Arg("-test"); if (mode == "ui") { yield return Screens(); yield break; } if (mode == "many") { yield return Many(); yield break; } if (mode == "lab") { yield return Lab(); yield break; } if (mode == "pieces") { yield return World.Stress(float.Parse(App.Arg("-max", "12")), int.Parse(App.Arg("-runs", "4"))); yield break; } if (mode == "host" || mode == "join") { yield return Race(); yield break; } goal = float.TryParse(mode, out var m) ? m : 300; dir = App.Arg("-grab"); every = float.Parse(App.Arg("-every", "100")); nextShot = every * .3f; yield return new WaitForSeconds(.3f); if (App.Arg("-cap") != null) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = int.Parse(App.Arg("-cap")); } g.bot = new Bot(); g.Fell += () => { falls++; log.Add($"FALL at {g.Dist:0} m wrapped {Course.Wrap(g.S):0} why '{g.fallWhy}' speed {g.V:0.0}" + Near()); Rpg.D.gems = 9999; g.Revive(); FindAnyObjectByType<Ui>().Hide(); }; g.Begin((MapId)int.Parse(App.Arg("-map", "0")), int.Parse(App.Arg("-stage", "-1")), int.Parse(App.Arg("-seed", "11"))); Time.timeScale = float.Parse(App.Arg("-fast", "1"));
        }
        /// <summary>Two copies of the game race each other through a relay on this computer.</summary>
        System.Collections.IEnumerator Race()
        {
            var u = FindAnyObjectByType<Ui>(); var n = Net.Get(); bool h = mode == "host"; string f = App.Arg("-room"); dir = App.Arg("-grab"); u.Show("race"); yield return new WaitForSecondsRealtime(1.2f); if (h) n.Create(); else { while (!System.IO.File.Exists(f)) yield return null; yield return new WaitForSecondsRealtime(.3f); n.Join(System.IO.File.ReadAllText(f)); } float w = 0; while (n.stage != Net.Stage.Waiting && n.stage != Net.Stage.Ready && (w += Time.unscaledDeltaTime) < 10) yield return null; if (h) System.IO.File.WriteAllText(f, n.code); yield return new WaitForSecondsRealtime(.4f); ScreenCapture.CaptureScreenshot($"{dir}/{mode}_room.png");
            while (n.stage != Net.Stage.Ready && n.stage != Net.Stage.Racing && (w += Time.unscaledDeltaTime) < 30) yield return null; Debug.Log($"TEST {mode} stage {n.stage} error '{n.error}'"); if (h) { yield return new WaitForSecondsRealtime(1.2f); ScreenCapture.CaptureScreenshot($"{dir}/{mode}_ready.png"); n.StartRace(2); } while (n.stage != Net.Stage.Racing && (w += Time.unscaledDeltaTime) < 20) yield return null; g.bot = new Bot { only = g.me }; float worst = 0, far = 0; int k = 0; while (g.phase != Game.Phase.Over && (w += Time.unscaledDeltaTime) < 60) { if (g.Dist > 60 && n.peer != null) { if (!n.peerDown && g.phase == Game.Phase.Play) worst = Mathf.Max(worst, Mathf.Abs(g.run[1 - g.me].off)); far = g.run[1 - g.me].u; } if (g.Dist > 110 && k == 0) { k = 1; ScreenCapture.CaptureScreenshot($"{dir}/{mode}_run.png"); Debug.Log($"TEST {mode} me side {g.me} my u {g.run[g.me].u:0.0} friend u {far:0.0} rows {string.Join(" ", g.spawner.rows[0].ConvertAll(q => q.s.ToString("0") + q.safe))}"); } if (!h && g.Dist > 260) g.bot = null; yield return null; } yield return new WaitForSecondsRealtime(1.4f); ScreenCapture.CaptureScreenshot($"{dir}/{mode}_end.png"); yield return new WaitForSecondsRealtime(.4f); Debug.Log($"TEST {mode} won {g.raceWon} dist {g.Dist:0} friend {n.peerDist:0} biggest gap {worst:0.0} m delay {n.lag * 1000:0} ms stage {n.stage}"); Application.Quit();
        }
        /// <summary>Stops at one spot and switches parts of the picture off one at a time, to show what each costs on this phone.</summary>
        System.Collections.IEnumerator Lab()
        {
            yield return new WaitForSeconds(.3f); Perf.Auto = false; g.bot = new Bot(); g.Fell += () => { Rpg.D.gems = 9999; g.Revive(); FindAnyObjectByType<Ui>().Hide(); }; g.Begin((MapId)int.Parse(App.Arg("-map", "0")), -1, int.Parse(App.Arg("-seed", "11"))); var ui = FindAnyObjectByType<Ui>().GetComponent<Canvas>(); var cam = g.cam.cam; var cd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset; var ft = new FrameTiming[1];
            System.Collections.IEnumerator M(string name, float sec) { yield return new WaitForSecondsRealtime(.7f); int n = 0, f = 0; double c = 0, r = 0, p = 0, w = 0; float t = 0; while (t < sec) { yield return null; t += Time.unscaledDeltaTime; f++; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { n++; c += ft[0].cpuMainThreadFrameTime; r += ft[0].cpuRenderThreadFrameTime; p += ft[0].gpuFrameTime; w += ft[0].cpuMainThreadPresentWaitTime; } } n = Mathf.Max(1, n); Debug.Log($"TEST LAB {name,-22} fps {f / t:0}  gpu {p / n:0.0} ms  main {c / n:0.0} (waiting {w / n:0.0})  render thread {r / n:0.0}"); }
            void Pen(bool on) { foreach (var x in g.pen) foreach (var q in x.GetComponentsInChildren<Renderer>()) q.forceRenderingOff = !on; }
            Debug.Log($"TEST LAB {SystemInfo.graphicsDeviceName} {g.map} level {Perf.Level} surface {Screen.width}x{Screen.height} scale {Perf.Scale:0.00} safe {Screen.safeArea} dpi {Screen.dpi:0}");
            while (g.Dist < 60) yield return null; yield return M("running", 5); while (g.Dist < 175) yield return null; g.paused = true; bool sh = cd.renderShadows;
            yield return M("standing, all on", 2.2f); cd.renderShadows = !sh; yield return M(sh ? "shadows off" : "shadows on", 2.2f); cd.renderShadows = sh; ui.enabled = false; yield return M("no display", 2); ui.enabled = true; g.world.Ground(false); yield return M("no ground", 2); g.world.Ground(true); World.NoProps = true; yield return M("no objects", 2); World.NoProps = false; World.NoLeaves = true; yield return M("no leaves", 2); World.NoLeaves = false; int sm = rp.mainLightShadowmapResolution; rp.mainLightShadowmapResolution = 512; yield return M("shadow map 512", 2); rp.mainLightShadowmapResolution = sm; cam.clearFlags = CameraClearFlags.SolidColor; yield return M("no sky", 2); cam.clearFlags = CameraClearFlags.Skybox; Pen(false); yield return M("no penguins", 2); Pen(true);
            float old = rp.renderScale; rp.renderScale = .8f; yield return M("scale .8", 2); rp.renderScale = old; World.Ease = 1; g.world.Moved(); yield return M("simpler far things 1", 2); World.Ease = 2; g.world.Moved(); yield return M("simpler far things 2", 2); World.Ease = 0; g.world.Moved(); int W0 = Screen.width, H0 = Screen.height; Screen.SetResolution(W0 * 5 / 6 / 2 * 2, H0 * 5 / 6 / 2 * 2, true); yield return M($"picture {H0 * 5 / 6 / 2 * 2} high", 2); Screen.SetResolution(W0, H0, true); yield return new WaitForSecondsRealtime(.5f); bool am = cam.allowMSAA; int ms = rp.msaaSampleCount; cam.allowMSAA = true; rp.msaaSampleCount = 2; yield return M("smooth edges 2x", 2); cam.allowMSAA = am; rp.msaaSampleCount = ms; yield return M("standing again", 2);
            g.paused = false; yield return M("running again", 5); Debug.Log("TEST LAB done device"); Application.Quit();
        }
        /// <summary>Plays many short runs with different tracks, very fast and without pictures, to find spots a careful player cannot pass.</summary>
        System.Collections.IEnumerator Many()
        {
            int runs = int.Parse(App.Arg("-runs", "30")), from = int.Parse(App.Arg("-seed", "1")); float metres = float.Parse(App.Arg("-metres", "450")), total = 0, speed = float.Parse(App.Arg("-fast", "3")); int bad = 0; bool over = false; string why = ""; g.Fell += () => { over = true; why = $"{g.map} {(g.solo ? "solo" : "two")} stage {g.stage} at {g.Dist:0} m, course {Course.Wrap(g.S):0} '{g.fallWhy}' [{g.crash}]" + Near(); }; Rpg.D.gear[5] = 0; Rpg.D.gems = 0; int mode = int.Parse(App.Arg("-solo", "-1"));
            Perf.Auto = false; if (App.Arg("-blind") != null) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; g.cam.cam.enabled = false; } /* only the rules, no picture: many times faster */ int first = int.Parse(App.Arg("-first", "0")); for (int n = first; n < first + runs; n++) { over = false; int stage = n % 3 == 0 ? -1 : (from + n * 7) % Rpg.Stages; Rpg.D.solo = mode < 0 ? n % 2 == 0 : mode > 0; Rpg.D.one = n / 2 % 2; g.bot = new Bot(); g.Begin(stage >= 0 ? Rpg.GetStage(stage).map : (MapId)(n / 3 % 3), stage, from + n); Time.timeScale = speed; float lim = 0; while (!over && g.Dist < metres && g.phase != Game.Phase.Over && (lim += Time.unscaledDeltaTime) < 100) yield return null; total += g.Dist; if (over) { bad++; Debug.Log($"TEST MANY fell seed {from + n} " + why); } if (g.phase == Game.Phase.Over || over) yield return null; g.CancelInvoke(); FindAnyObjectByType<Ui>().Hide(); g.Home(); }
            Debug.Log($"TEST MANY runs {runs} metres {total:0} falls {bad} fps {Perf.Fps:0}"); Application.Quit();
        }
        /// <summary>What stood around both penguins at a crash: used to prove that a crash was avoidable.</summary>
        string Near() { var b = new System.Text.StringBuilder(); for (int sd = 0; sd < 2; sd++) { if (!g.Active(sd)) continue; var r = g.run[sd]; b.Append($"\nTEST side {sd} lane {r.lane} u {r.u:0.0} h {r.h:0.0} {r.st} age {r.laneAge:0.00} moves{r.trail} rows"); foreach (var q in g.spawner.rows[sd]) if (Mathf.Abs(q.s - g.S) < 26) b.Append($" [{q.s - g.S:0.0} safe {q.safe} {q.need}]"); b.Append(" obs"); foreach (var o in g.spawner.obs) if (o.side == sd && Mathf.Abs(o.s - g.S) < 14) b.Append($" ({o.s - g.S:0.0} lane {o.lane} {o.kit} u {o.U(g.S):0.0} {o.need} {o.lo:0.0}-{o.hi:0.0} deep {o.half:0.0})"); } return b.ToString(); }
        System.Collections.IEnumerator Screens()
        {
            var u = FindAnyObjectByType<Ui>(); var d = Rpg.D = new SaveData { coins = 6240, gems = 138, level = 9, xp = 700, best = 2316, runs = 40, dailyStreak = 3, dailyDay = DateTime.Now.AddDays(-1).ToString("yyyyMMdd"), gear = new[] { 4, 3, 5, 2, 1, 0 }, chests = new[] { 2, 1, 1 }, owned = new List<int> { 0, 1, 2, 3 }, outfit = new[] { 3, 1 }, tips = 9, news = 999, solo = Rpg.D.solo, one = Rpg.D.one, bestSolo = 3480 }; Rpg.Fix(); d.quests[0].have = d.quests[0].goal; d.quests[0].done = true; d.quests[1].have = d.quests[1].goal / 2; for (int i = 0; i < 7; i++) d.stars[i] = 1 + (i * 2) % 3; dir = App.Arg("-grab"); if (App.Arg("-map") != null && int.TryParse(App.Arg("-map"), out int mp)) { d.map = mp; FindAnyObjectByType<Ui>().Pick(mp); g.LoadMap((MapId)mp); } g.Home(); foreach (var s in App.Arg("-only", "home,solo,solo2,duo,journey,journey2,wardrobe,gear,quests,chests,daily,settings,loot,news").Split(',')) { u.Show(s); yield return new WaitForSecondsRealtime(1.9f); ScreenCapture.CaptureScreenshot($"{dir}/{shots++:00}_{s}.png"); yield return new WaitForSecondsRealtime(.25f); }
            u.Go(3); g.bot = new Bot(); yield return new WaitForSecondsRealtime(4.6f); ScreenCapture.CaptureScreenshot($"{dir}/{shots++:00}_hud.png"); yield return new WaitForSecondsRealtime(.3f); u.Show("pause"); yield return new WaitForSecondsRealtime(.7f); ScreenCapture.CaptureScreenshot($"{dir}/{shots++:00}_pause.png"); yield return new WaitForSecondsRealtime(.3f); g.paused = false; Time.timeScale = 1; u.Hide(); g.bot = null; Rpg.D.gear[5] = 0; float w = 0; while (g.phase == Game.Phase.Play && (w += Time.deltaTime) < 12) yield return null; yield return new WaitForSecondsRealtime(1.9f); ScreenCapture.CaptureScreenshot($"{dir}/{shots++:00}_revive.png"); yield return new WaitForSecondsRealtime(.3f); u.Hide(); g.Finish(); yield return new WaitForSecondsRealtime(2.2f); ScreenCapture.CaptureScreenshot($"{dir}/{shots++:00}_results.png"); yield return new WaitForSecondsRealtime(.4f); Debug.Log("TEST ui done " + shots); Application.Quit();
        }
        void Update()
        {
            if (mode == "ui" || mode == "host" || mode == "join" || mode == "many" || mode == "lab" || mode == "pieces") return; if (g == null || g.phase == Game.Phase.Menu) return; t += Time.unscaledDeltaTime; frames++; if (frames > 60) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); ft.Add(Time.unscaledDeltaTime * 1000); } if (dir != null && g.Dist > nextShot) { nextShot += every; ScreenCapture.CaptureScreenshot($"{dir}/g{shots++:00}.png"); }
            if (g.Dist > goal || t > float.Parse(App.Arg("-max", "170")) || g.phase == Game.Phase.Over) { Debug.Log($"TEST map {g.map} dist {g.Dist:0} time {t:0.0}s fps {frames / t:0} worst {worst * 1000:0} ms falls {falls} coins {g.coins} combo {g.bestCombo} near {g.near} twins {g.twins} rings {g.rings} jumps {g.jumps} fish {g.fishAll} laps {g.laps} speed {g.V:0.0} {g.world.Stats()}"); ft.Sort(); float P(float q) => ft.Count == 0 ? 0 : ft[Mathf.Min(ft.Count - 1, (int)(ft.Count * q))]; Debug.Log($"TEST frames median {P(.5f):0.0} ms, 95% under {P(.95f):0.0} ms, 99% under {P(.99f):0.0} ms, slower than 25 ms: {ft.FindAll(x => x > 25).Count * 100f / Mathf.Max(1, ft.Count):0.0}%, slower than 40 ms: {ft.FindAll(x => x > 40).Count}; level {Perf.Level} scale {Perf.Scale:0.00} msaa {Perf.Msaa} wantsLower {Perf.lower} vsync {QualitySettings.vSyncCount}"); Debug.Log($"TEST memory {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576} MB engine, {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576} MB scripts, {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB graphics; {g.world.Weight()}, made again {World.Remade}"); Debug.Log($"TEST device {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} ram {SystemInfo.systemMemorySize} cores {SystemInfo.processorCount} mhz {SystemInfo.processorFrequency} screen {Screen.width}x{Screen.height} {Screen.currentResolution.refreshRateRatio.value:0} Hz, own choice of level {Perf.Detect()}"); foreach (var l in log) Debug.Log("TEST " + l); Application.Quit(); enabled = false; }
        }
    }
}
