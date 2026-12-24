using System.IO; using TwinPenguin; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering.Universal;
/// <summary>Photographs the real game models for the interface: coins, gems, power-ups, outfits, chests.</summary>
public static class Icons
{
    static int at, wait; static Camera cam; static GameObject cur; static readonly string[] jobs = { "Coin", "Gem", "P_Magnet", "P_Dash", "P_Shield", "P_Double", "GoldFish", "Ring", "Chest", "Pack", "Boots", "O0", "O1", "O2", "O3", "O4", "O5", "App" };
    public static void Run()
    {
        Directory.CreateDirectory("Assets/UI/icons"); Directory.CreateDirectory("../art/appicon"); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); QualitySettings.SetQualityLevel(2, true); Shader.DisableKeyword("TP_LOW"); Course.Init(); var a = new GameObject("A").AddComponent<Atmosphere>(); a.Apply(MapId.Alpine); a.sun.transform.rotation = Quaternion.Euler(36, 32, 0); a.sun.intensity = 2.9f; Shader.SetGlobalVector("_TPFog", new Vector4(0, 1, 1000, 0)); Shader.SetGlobalFloat("_TPFar", 5000); RenderSettings.skybox = null;
        cam = new GameObject("C").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.allowHDR = false; cam.enabled = false; var d = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = false; d.renderShadows = false; EditorApplication.update += Step;
    }
    static void Step()
    {
        try
        {
            if (wait-- > 0) { EditorApplication.QueuePlayerLoopUpdate(); return; } if (at >= jobs.Length) { EditorApplication.update -= Step; Debug.Log("BUILD OK icons"); EditorApplication.Exit(0); return; }
            string j = jobs[at++]; wait = 2; if (cur) Object.DestroyImmediate(cur); bool app = j == "App", pen = j[0] == 'O' || j == "Pack" || j == "Boots" || app; Bounds b; float turn = 200;
            if (pen) { var p = Penguin.Create(j == "O1" || j == "O3" ? 1 : 0, j[0] == 'O' ? j[1] - '0' : app ? 1 : 3); p.Sample("Idle", .6f); cur = p.gameObject; cur.transform.rotation = Quaternion.Euler(0, 160, 0); b = j[0] == 'O' ? new Bounds(new Vector3(0, .90f, 0), Vector3.one * 1.16f) : j == "Pack" ? new Bounds(new Vector3(0, .62f, 0), Vector3.one * .9f) : new Bounds(new Vector3(0, .62f, 0), Vector3.one * 1.3f); if (j == "Pack") cur.transform.rotation = Quaternion.Euler(0, 10, 0); if (app) { var root = new GameObject("two"); var p2 = Penguin.Create(1, 1); p2.Sample("Idle", .6f); p.transform.SetParent(root.transform, false); p2.transform.SetParent(root.transform, false); p.transform.localPosition = new Vector3(-.30f, 0, .16f); p2.transform.localPosition = new Vector3(.30f, 0, 0); p.transform.rotation = Quaternion.Euler(0, 166, 0); p2.transform.rotation = Quaternion.Euler(0, 194, 0); cur = root; b = new Bounds(new Vector3(0, .92f, 0), Vector3.one * 1.42f); } }
            else { cur = Kit.I.Spawn(j, Biome.Jungle, null); b = Kit.I.Get(j).near.bounds; cur.transform.rotation = Quaternion.Euler(0, j == "Coin" ? 28 : j == "Chest" ? 30 : j == "GoldFish" ? 24 : 22, 0); }
            var rot = Quaternion.Euler(j == "Chest" ? 18 : pen ? 3 : 8, 0, 0); float r = pen ? b.extents.x : b.extents.magnitude * .92f; cam.orthographic = false; cam.fieldOfView = 24; cam.nearClipPlane = .05f; float dist = r / Mathf.Tan(12 * Mathf.Deg2Rad); cam.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * dist, rot);
            int S = app ? 1024 : 256; var rt = new RenderTexture(S * 2, S * 2, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); if (at == 1) cam.Render(); RenderTexture.active = rt; var t = new Texture2D(S * 2, S * 2, TextureFormat.RGBAHalf, false, true); t.ReadPixels(new Rect(0, 0, S * 2, S * 2), 0, 0); t.Apply(); cam.targetTexture = null; var s = new Texture2D(S, S, TextureFormat.RGBA32, false); var px = t.GetPixels(); var o = new Color32[S * S];
            float Tn(float c) { c *= pen ? .72f : .95f; return Mathf.LinearToGammaSpace(Mathf.Clamp01(c * (2.51f * c + .03f) / (c * (2.43f * c + .59f) + .14f))); }
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float R = 0, G = 0, B = 0, A = 0; for (int k = 0; k < 4; k++) { var c = px[(y * 2 + k / 2) * S * 2 + x * 2 + k % 2]; float al = Mathf.Clamp01(c.a); if (al < .003f) continue; R += Tn(c.r / al) * al; G += Tn(c.g / al) * al; B += Tn(c.b / al) * al; A += al; } o[y * S + x] = A < .01f ? new Color32(0, 0, 0, 0) : (Color32)new Color(R / A, G / A, B / A, A / 4); }
            s.SetPixels32(o); s.Apply(); File.WriteAllBytes(app ? "../art/appicon/penguins.png" : $"Assets/UI/icons/i_{j}.png", s.EncodeToPNG());
        }
        catch (System.Exception e) { Debug.LogError("SHOTFAIL " + e); EditorApplication.Exit(3); }
    }
}
