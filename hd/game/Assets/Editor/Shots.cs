using System.IO; using TwinPenguin; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering.Universal;
/// <summary>Renders still pictures of the world from the command line, to check the look without a phone.</summary>
public static class Shots
{
    static string Arg(string k, string d) { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
    static string[] jobs; static int at, wait, q; static World w; static Atmosphere atm; static Camera cam; static bool made; static MapId was;
    public static void Run()
    {
        try
        {
            Directory.CreateDirectory("C:/tmp/ph/u"); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); q = int.Parse(Arg("-q", "2")); QualitySettings.SetQualityLevel(q, true); if (q == 0) Shader.EnableKeyword("TP_LOW"); else Shader.DisableKeyword("TP_LOW");
            w = new GameObject("World").AddComponent<World>(); atm = new GameObject("Atmos").AddComponent<Atmosphere>(); cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = .15f; cam.farClipPlane = 1200; cam.allowHDR = q > 0; cam.enabled = false; var cd = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = q > 0; cd.renderShadows = q > 0; jobs = Arg("-shots", "A:20").Split(','); EditorApplication.update += Step;
        }
        catch (System.Exception e) { Debug.LogError("SHOTFAIL " + e); EditorApplication.Exit(3); }
    }
    /// <summary>map:metre[:back:up:side:fov]  or  P map:metre:dist:turn:height:outfit:clip:time for a portrait.</summary>
    static void Step()
    {
        try
        {
            if (wait-- > 0) { EditorApplication.QueuePlayerLoopUpdate(); return; } if (at >= jobs.Length) { EditorApplication.update -= Step; EditorApplication.Exit(0); return; }
            string job = jobs[at++]; wait = 3; bool pt = job[0] == 'P'; if (pt) job = job.Substring(1); var p = job.Split(':'); float F(int i, float d) => p.Length > i ? float.Parse(p[i]) : d; var id = p[0] == "A" ? MapId.Alpine : p[0] == "J" ? MapId.Jungle : MapId.Split; bool one = int.Parse(Arg("-solo", "0")) > 0; float s = F(1, 0) + Course.Len; if (!made || was != id) { w.SetQuality(q); w.Build(id, one); was = id; made = true; } Course.Restart(Course.N - 2 + Mathf.FloorToInt(F(1, 0) / 50)); w.Moved(); atm.Apply(one && id == MapId.Split ? w.Side(0, s) == Biome.Alpine ? MapId.Alpine : MapId.Jungle : id, (Hour)int.Parse(Arg("-hour", "0"))); atm.Cave(Course.Dark(s));
            if (pt) { int o = (int)F(5, 0); string clip = p.Length > 6 ? p[6] : "Idle"; Hero(s, -.75f, 0, o, clip, F(7, .4f)); Hero(s, .75f, 1, o, clip, F(7, .4f) + .1f); var c = Course.Pos(s, 0, .72f); var rot = Course.Face(s) * Quaternion.Euler(0, F(3, 160), 0); cam.transform.position = c - rot * Vector3.forward * F(2, 3) + Vector3.up * F(4, .35f); cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position); cam.fieldOfView = 38; }
            else { float up = F(3, 3.1f), side = F(4, 0); cam.transform.position = Course.Pos(s - F(2, 5), side, up); cam.transform.rotation = Quaternion.LookRotation(Course.Pos(s + 9, side * .3f, 1.1f) - cam.transform.position); cam.fieldOfView = F(5, 56); Hero(s, -Course.Track, 0, 0, "Run", 0); Hero(s, Course.Track, 1, 0, "Run", .23f); }
            w.Tick(s, cam.transform.position); var rt = new RenderTexture(1600, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = q == 2 ? 4 : 1 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(1600, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 720), 0, 0); t.Apply(); string fn = (pt ? "P" : "") + p[0] + p[1] + (pt ? "_" + F(5, 0) + (p.Length > 6 ? p[6] : "") : p.Length > 2 ? "c" : "") + "_q" + q; File.WriteAllBytes("C:/tmp/ph/u/" + fn + ".jpg", t.EncodeToJPG(90)); Debug.Log($"SHOT {fn} {w.Stats()}"); cam.targetTexture = null;
        }
        catch (System.Exception e) { Debug.LogError("SHOTFAIL " + e); EditorApplication.Exit(3); }
    }
    static GameObject[] heroes = new GameObject[2];
    static void Hero(float s, float u, int who, int outfit, string clip, float t)
    {
        if (heroes[who]) Object.DestroyImmediate(heroes[who]); var g = Penguin.Create(who, outfit); heroes[who] = g.gameObject; g.transform.SetPositionAndRotation(Course.Pos(s, u, 0), Course.Face(s)); g.Sample(clip, t);
    }
}
