using System; using UnityEngine; using UnityEngine.UI; using static TwinPenguin.U;
namespace TwinPenguin
{
    /// <summary>A loading screen: one full picture, a thin line that follows the real work, then a soft cut into the game. The pictures are made with art/key (Blender), from the game's own penguins, houses and island.</summary>
    public class Cover : MonoBehaviour
    {
        const float Rise = .55f, Cut = .65f; CanvasGroup all, info, ui; RectTransform pic; Image fill; float want, at, age, gone = -1, least; Action then; public bool Busy => gone < 0;
        /// <summary>least: shorter than this many seconds would only be a flash.</summary>
        public static Cover Make(Transform root, string art, float least, RectTransform page)
        {
            var r = Box(root, "Cover", 0, 0, 1, 1); var c = r.gameObject.AddComponent<Cover>(); c.least = least; c.all = r.gameObject.AddComponent<CanvasGroup>(); var bg = Img(r, "panel", Ink, false, true); bg.sprite = null; c.ui = page.GetComponent<CanvasGroup>(); if (!c.ui) c.ui = page.gameObject.AddComponent<CanvasGroup>(); c.ui.alpha = 0;
            c.pic = At(r, "pic", .5f, .5f, .5f, .5f, 0, 0, 100, 100); Img(c.pic, art, Color.white, false); var fit = c.pic.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectRatio = 2; fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; return c;
        }
        /// <summary>Everything that is written on the picture. It appears a moment later than the picture and leaves a moment earlier.</summary>
        CanvasGroup Info(RectTransform r) { info = r.gameObject.AddComponent<CanvasGroup>(); info.alpha = 0; info.blocksRaycasts = false; return info; }
        static Image Thread(RectTransform r, Color c, float back) { var b = Img(r, "panel", new Color(c.r, c.g, c.b, back), false); b.sprite = null; var f = Img(Box(r, "fill", 0, 0, 0, 1), "panel", c, false); f.sprite = null; return f; }
        /// <summary>The start of the game: the line lies on the snow under the name, at the same place of the picture on every screen shape.</summary>
        public Cover OnSnow(float x0, float x1, float y) { var r = Box(pic, "info", 0, 0, 1, 1); Info(r); var l = Box(r, "line", x0, y, x1, y); l.sizeDelta = new Vector2(0, 5); fill = Thread(l, H("14233C", .90f), .18f); return this; }
        /// <summary>A journey: name of the place, one useful line and the thread, at the lower left inside the safe area.</summary>
        public Cover Place(RectTransform safe, string name, string hint)
        {
            var r = Box(transform, "info", 0, 0, 1, 1); r.anchorMin = new Vector2(safe.anchorMin.x, 0); r.anchorMax = new Vector2(safe.anchorMax.x, 1); Info(r); Txt(At(r, "name", 0, 0, 0, 0, 56, 98, 800, 70), name, 60, White, TextAnchor.LowerLeft);
            Txt(At(r, "hint", 0, 0, 0, 0, 58, 62, 900, 34), hint, 23, new Color(1, 1, 1, .86f), TextAnchor.LowerLeft, false); fill = Thread(At(r, "line", 0, 0, 0, 0, 58, 44, 300, 4), Color.white, .26f); return this;
        }
        public void To(float part) => want = Mathf.Max(want, Mathf.Clamp01(part));
        /// <summary>The work is done: fill the line, then show the game.</summary>
        public void Lift(Action after = null) { To(1); then = after; if (gone < 0) gone = 0; }
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); age += dt; at = Mathf.MoveTowards(at, want, dt * Mathf.Max(.8f, (want - at) * 8)); if (fill) ((RectTransform)fill.transform).anchorMax = new Vector2(at, 1);
            bool leave = gone >= 0 && at > .999f && age > least; if (leave) gone += dt / Cut; float k = Mathf.Clamp01(gone), s = k * k * (3 - 2 * k); pic.localScale = Vector3.one * (1 + .010f * age * age / (age + 1.5f) + .035f * s); /* a very slow move towards the picture, from standing still */
            if (info) info.alpha = Mathf.Clamp01((age - .20f) / Rise) * Mathf.Clamp01(1 - k * 2.2f); all.alpha = 1 - Mathf.Clamp01(s * 1.45f); /* first the world, then the buttons */ ui.alpha = Mathf.Clamp01((k - .58f) / .42f); if (k > .5f) all.blocksRaycasts = false; if (k < 1) return; var a = then; then = null; Destroy(gameObject); a?.Invoke();
        }
        void OnDestroy() { if (ui) ui.alpha = 1; }
    }
    /// <summary>-test cover: pictures of both loading screens (with -grab folder), or their frame times (without).</summary>
    public class CoverTest : MonoBehaviour
    {
        string dir; int shots; float worst, last; int frames, slow; bool on;
        void Update() { float d = Time.realtimeSinceStartup - last; last = Time.realtimeSinceStartup; if (!on) return; frames++; worst = Mathf.Max(worst, d); if (d > .034f) slow++; }
        void Say(string n) { Debug.Log($"TEST cover {n}: {frames} frames, slower than 34 ms: {slow}, longest {worst * 1000:0} ms"); frames = slow = 0; worst = 0; }
        System.Collections.IEnumerator Film(string n, float every, Func<bool> more) { float t0 = Time.realtimeSinceStartup, next = 0; while (more()) { float t = Time.realtimeSinceStartup - t0; if (dir != null && t >= next) { next = t + every; ScreenCapture.CaptureScreenshot($"{dir}/{n}{shots++:00}_{t * 1000:0000}.png"); } yield return null; } }
        System.Collections.IEnumerator Start()
        {
            dir = App.Arg("-grab"); var g = Game.I; var ui = FindAnyObjectByType<Ui>(); Rpg.Dry = true; Rpg.D.news = 999; Rpg.D.runs = 0; Rpg.D.isle.seen = App.Arg("-first") == null; bool Up() => FindAnyObjectByType<Cover>(); on = true; last = Time.realtimeSinceStartup; float a = last;
            yield return Film("start", .28f, Up); Say("start"); Debug.Log($"TEST cover start stayed {Time.realtimeSinceStartup - a:0.00} s, course ready {g.world.Part:0.00}"); on = false; yield return new WaitForSecondsRealtime(.6f); if (dir != null) { ScreenCapture.CaptureScreenshot($"{dir}/menu.png"); yield return new WaitForSecondsRealtime(.4f); }
            for (int i = 0; i < 2; i++) { a = Time.realtimeSinceStartup; ui.Show("isle"); yield return null; frames = slow = 0; worst = 0; on = true; yield return Film("isle" + i + "_", .28f, Up); Say(i == 0 ? "island, first time" : "island, again"); on = false; Debug.Log($"TEST cover island stayed {Time.realtimeSinceStartup - a:0.00} s, phase {g.phase}"); yield return new WaitForSecondsRealtime(.8f); if (dir != null) { ScreenCapture.CaptureScreenshot($"{dir}/isle{i}.png"); yield return new WaitForSecondsRealtime(.4f); } ui.Show("home"); yield return new WaitForSecondsRealtime(1); }
            Debug.Log("TEST cover done"); yield return new WaitForSecondsRealtime(.3f); Application.Quit();
        }
    }
}
