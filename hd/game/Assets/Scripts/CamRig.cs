using UnityEngine; using UnityEngine.Rendering.Universal;
namespace TwinPenguin
{
    /// <summary>Follow camera with weight: speed widens the view, landings and crashes shake it.</summary>
    public class CamRig : MonoBehaviour
    {
        enum Mode { Menu, Intro, Follow, Fall, Result, Look } Mode mode; Game g; public Camera cam; float t, shake, bump, bumpV, x, y, fov = 56, look; Runner who; Vector3 from; Quaternion fromR; float blend = 1; public Vector3 orbit; public float spin; int focus = -1; UniversalAdditionalCameraData data;
        public void Init(Game g) { this.g = g; cam = gameObject.AddComponent<Camera>(); cam.nearClipPlane = .12f; cam.farClipPlane = 1300; cam.fieldOfView = 56; cam.tag = "MainCamera"; gameObject.AddComponent<AudioListener>(); data = gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; }
        public void SetQuality(int q) { data.renderPostProcessing = q > 0; data.renderShadows = q > 0 || Perf.LowShadows; cam.allowHDR = q > 0; cam.allowMSAA = q > 0; data.antialiasing = AntialiasingMode.None; }
        void Go(Mode m, float b) { mode = m; t = 0; from = transform.position; fromR = transform.rotation; blend = b; bl = 0; } float bl;
        public void Menu() { focus = -1; Go(Mode.Menu, .01f); } public void Look(int penguin) { if (mode != Mode.Look || focus != penguin) { focus = penguin; Go(Mode.Look, .55f); } spin = 0; } public void Back() { if (mode == Mode.Look) { focus = -1; Go(Mode.Menu, .55f); } }
        public void Intro() { Go(Mode.Intro, .01f); x = y = 0; } public void Follow() => Go(Mode.Follow, .5f); public void Fall(Runner r) { who = r; Go(Mode.Fall, .35f); } public void Result() => Go(Mode.Result, .9f);
        public void Shake(float a) => shake = Mathf.Max(shake, a); public void Bump(float a) => bumpV -= a * 9;
        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f), ut = Mathf.Min(Time.unscaledDeltaTime, .05f); if (!g || g.world == null || g.phase == Game.Phase.Island) return; /* the island moves the camera itself */ t += ut; float S = g.S; Vector3 p; Quaternion r; float f = 56; var face = Course.Face(S);
            float au = 0, ah = 0; bool dash = false; foreach (var a in g.act) { au += a.u / g.act.Length; ah += (a.h > 0 ? a.h : Mathf.Max(a.h, -1.1f) * 2.1f) / g.act.Length; /* swimming: the camera comes down too */ dash |= a.dashT > 0; } bool solo = g.solo; float ch = Course.Air(S); /* alone: closer, and the camera goes along with the penguin */ x = Mathf.Lerp(x, au * (solo ? .68f : .35f), 1 - Mathf.Exp(-6 * dt)); y = Mathf.Lerp(y, ah * .32f + ch * .9f, 1 - Mathf.Exp(-5 * dt)); bumpV += (-bump * 160 - bumpV * 17) * dt; bump += bumpV * dt;
            Vector3 fp = Course.Pos(S - (solo ? 4.5f : 4.9f) - ch * 1.6f, x, (solo ? 2.8f : 3.05f) + y + bump), ft = Course.Pos(S + 8.5f, x * (solo ? .74f : .55f), .95f + y * .75f + bump * .6f); float sp = Mathf.InverseLerp(11, 30, g.V);
            switch (mode)
            {
                case Mode.Menu: { var c = Course.Pos(S, g.solo ? 1.05f : .95f, .86f); float a = 176 + Mathf.Sin(t * .22f) * 9; var q = face * Quaternion.Euler(0, a, 0); p = c - q * Vector3.forward * 3.7f + Vector3.up * (.28f + Mathf.Sin(t * .3f) * .05f); r = Quaternion.LookRotation(c - p); f = 40; break; }
                case Mode.Look: { var c = g.pen[Mathf.Max(0, focus)].transform.position + Vector3.up * .66f; var q = face * Quaternion.Euler(0, 176 + spin, 0); var rt = q * Vector3.right; p = c - q * Vector3.forward * 2.9f + Vector3.up * .22f + rt * .78f; r = Quaternion.LookRotation(c + rt * .78f - p); f = 38; break; }
                case Mode.Intro: { float k = Mathf.SmoothStep(0, 1, t / 1.45f); var c = Course.Pos(S + .4f, 0, .8f); float a = Mathf.Lerp(150, 0, k), d = Mathf.Lerp(4.2f, 5.2f, k); p = Vector3.Lerp(c - face * Quaternion.Euler(0, a, 0) * Vector3.forward * d + Vector3.up * Mathf.Lerp(.5f, 2.2f, k), fp, k * k * k); r = Quaternion.Slerp(Quaternion.LookRotation(c - p), Quaternion.LookRotation(ft - p), k * k); f = Mathf.Lerp(44, 58, k); if (t > 1.45f) { mode = Mode.Follow; } break; }
                case Mode.Fall: { var c = Course.Pos(S, who.u * .8f, Mathf.Clamp(who.h, -6, 5) + .5f); p = c - face * Quaternion.Euler(0, who.side == 0 ? 26 + t * 9 : -26 - t * 9, 0) * Vector3.forward * 4.3f + Vector3.up * 1.9f; r = Quaternion.LookRotation(c - p); f = 46; break; }
                case Mode.Result: { if (solo || g.online) { /* the penguin stands to the right of the list */ var w = g.online && g.Winner != null ? g.Winner : g.Lead; var a = Course.Pos(S + w.off, w.u, Mathf.Clamp(w.h, -4, 4) + .75f); var q = Course.Face(S + w.off) * Quaternion.Euler(0, 158 + t * 3, 0); p = a - q * Vector3.forward * 5.4f + Vector3.up * 1.15f; r = Quaternion.LookRotation(a - p); p -= r * Vector3.right * 1.25f; f = 46; break; } var c = Course.Pos(S, 0, .9f); p = c - face * Quaternion.Euler(0, 150 + t * 4, 0) * Vector3.forward * 8.5f + Vector3.up * 2.2f; r = Quaternion.LookRotation(c - p); f = 48; break; }
                default: p = fp; r = Quaternion.LookRotation(ft - fp) * Quaternion.Euler(0, 0, Mathf.Clamp(-(Course.Yaw(S + 12) - Course.Yaw(S)) * 22, -4, 4)); f = Mathf.Lerp(57, 68, sp) + (dash ? 5 : 0); break;
            }
            if (bl < 1) { bl = Mathf.Min(1, bl + ut / Mathf.Max(.01f, blend)); float k = Mathf.SmoothStep(0, 1, bl); if (mode == Mode.Follow || mode == Mode.Fall || mode == Mode.Result) from += Course.Face(S) * Vector3.forward * (g.phase == Game.Phase.Play || g.watch != null && g.phase == Game.Phase.Fallen ? g.V * dt : 0); p = Vector3.Lerp(from, p, k); r = Quaternion.Slerp(fromR, r, k); }
            shake = Mathf.MoveTowards(shake, 0, dt * 2.4f); if (shake > 0) { float q = Time.time * 27, a = shake * shake * .16f + shake * .02f; p += r * new Vector3((Mathf.PerlinNoise(q, 0) - .5f) * a, (Mathf.PerlinNoise(0, q) - .5f) * a, 0) * 2; r *= Quaternion.Euler((Mathf.PerlinNoise(q, 5) - .5f) * a * 14, (Mathf.PerlinNoise(5, q) - .5f) * a * 14, 0); }
            fov = Mathf.Lerp(fov, f, 1 - Mathf.Exp(-7 * ut)); cam.fieldOfView = fov * Mathf.Lerp(1, 1.12f, Mathf.InverseLerp(1.95f, 1.45f, cam.aspect)); transform.SetPositionAndRotation(p, r);
        }
    }
}
