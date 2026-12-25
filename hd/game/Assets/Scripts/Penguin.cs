using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace TwinPenguin
{
    /// <summary>One penguin: body with fur layers, outfit, animation blending and a scarf or cape that really swings.</summary>
    public class Penguin : MonoBehaviour
    {
        public static readonly string[] Outfits = { "Classic", "Cozy Scarf", "Cool Shades", "Arctic Explorer", "Glacier Monarch", "Aurora Glow" };
        public static readonly Color[] Team = { new Color(.02f, .46f, .62f), new Color(.95f, .27f, .03f) };
        public int who, outfit; Animation anim; string now; Transform model; readonly Dictionary<string, Transform> bone = new Dictionary<string, Transform>(); readonly Dictionary<string, SkinnedMeshRenderer> part = new Dictionary<string, SkinnedMeshRenderer>(); readonly List<Spring> springs = new List<Spring>(); Material body, skin, wool, gear; Material[] fur; int furLayers = 8; bool lod; float blink, wetness;
        class Spring { public Transform t; public Quaternion rest; public Vector3 tip, vel, axis; public float len, stiff; }
        public Transform Bone(string n) => bone.TryGetValue(n, out var t) ? t : null;

        public static Penguin Create(int who, int outfit, Transform parent = null)
        {
            var g = new GameObject(who == 0 ? "Penguin Blue" : "Penguin Orange"); g.transform.SetParent(parent, false); var p = g.AddComponent<Penguin>(); p.who = who; p.Make(); p.Wear(outfit); return p;
        }
        void Make()
        {
            var k = Kit.I; var m = Instantiate(k.penguin, transform, false); m.name = "Model"; model = m.transform; model.localScale *= 1.18f; foreach (var t in m.GetComponentsInChildren<Transform>(true)) bone[t.name] = t; anim = m.GetComponent<Animation>(); if (!anim) anim = m.GetComponentInChildren<Animation>(); anim.playAutomatically = false; anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (AnimationState s in anim) { s.wrapMode = Loops(s.name) ? WrapMode.Loop : WrapMode.ClampForever; }
            foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { part[r.name] = r; r.updateWhenOffscreen = false; r.localBounds = new Bounds(r.localBounds.center, r.localBounds.size * 1.8f); r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
            skin = new Material(k.penguinMats[0]); body = new Material(k.penguinMats[0]); fur = new Material[8]; for (int i = 0; i < 8; i++) fur[i] = new Material(k.penguinMats[i + 1]); wool = new Material(k.wool); wool.SetColor("_Color", Team[who]); gear = new Material(k.gear); foreach (var n in new[] { "scarf0_", "scarf1_", "cape_" }) for (int i = 0; i < 4; i++) if (bone.TryGetValue(n + i, out var t)) { var c = t.childCount > 0 ? t.GetChild(0).localPosition : bone.TryGetValue(n + (i - 1), out var pr) ? pr.InverseTransformPoint(t.position) : Vector3.up * .1f; springs.Add(new Spring { t = t, rest = t.localRotation, axis = c.normalized, len = Mathf.Max(.04f, t.TransformVector(c).magnitude), stiff = n == "cape_" ? 26 - i * 4 : 22 - i * 4 }); }
            ResetSprings(); blink = Random.Range(1f, 4f);
        }
        static bool Loops(string n) => n.EndsWith("Run") || n.EndsWith("Idle") || n.EndsWith("Slide") || n.EndsWith("Hang") || n.EndsWith("Swim") || n.EndsWith("Cheer") || n.EndsWith("Fall") || n.EndsWith("Dash");
        string Clip(string n) { if (anim.GetClip(n)) return n; foreach (AnimationState s in anim) if (s.name.EndsWith("|" + n) || s.name.EndsWith("_" + n)) return s.name; return null; }
        /// <summary>marked: wears the scarf with every outfit, so friends in a room are easy to tell apart.</summary>
        public void Scarf(Color c, bool mark = false) { wool.SetColor("_Color", c); if (mark == marked) return; marked = mark; Wear(outfit); } bool marked;
        public void Quality(int q) { furLayers = q == 0 ? 0 : q == 1 ? 4 : 8; lod = q == 0; Wear(outfit); }
        public void Wear(int o)
        {
            outfit = o; bool S(string n) => (n == "Scarf" && (o == 1 || o == 3 || marked && o != 4)) || (n == "Shades" && o == 2) || ((n == "Hat" || n == "Pack") && o == 3) || ((n == "Crown" || n == "Cape") && o == 4);
            foreach (var kv in part) { bool l1 = kv.Key.EndsWith("_LOD1"); string n = l1 ? kv.Key.Substring(0, kv.Key.Length - 5) : kv.Key; bool on = l1 == lod && (n == "Penguin" || S(n)); kv.Value.gameObject.SetActive(on); if (!on) continue; if (n == "Penguin") { var l = new List<Material> { skin, body }; int step = furLayers > 0 ? 8 / furLayers : 0; for (int i = 0; i < furLayers; i++) l.Add(fur[(i + 1) * step - 1]); kv.Value.sharedMaterials = l.ToArray(); } else { var ms = new Material[kv.Value.sharedMesh.subMeshCount]; for (int i = 0; i < ms.Length; i++) ms[i] = n == "Scarf" ? wool : gear; kv.Value.sharedMaterials = ms; } }
            foreach (var m in All()) m.SetFloat("_Aurora", o == 5 ? 1 : 0);
        }
        IEnumerable<Material> All() { yield return skin; yield return body; foreach (var f in fur) yield return f; }
        public void Flash(Color c, float a) { c.a = a; foreach (var m in All()) m.SetColor("_Flash", c); wool.SetColor("_Flash", c); gear.SetColor("_Flash", c); }
        public void Wet(float w) { if (Mathf.Abs(w - wetness) < .01f) return; wetness = w; foreach (var m in All()) m.SetFloat("_Wet", w); }
        public void Play(string n, float fade = .12f, float speed = 1) { string c = Clip(n); if (c == null) return; anim[c].speed = speed; if (now == n) return; now = n; if (!Loops(n)) anim[c].time = 0; anim.CrossFade(c, fade); }
        public string Now => now; public float Length(string n) { var c = Clip(n); return c == null ? .5f : anim[c].length; }
        public void Sample(string n, float t) { string c = Clip(n); if (c == null) { Debug.LogWarning("no clip " + n); return; } anim[c].clip.SampleAnimation(anim.gameObject, t); }
        public void ShiftSprings(Vector3 o) { foreach (var s in springs) s.tip += o; }
        public void ResetSprings() { foreach (var s in springs) { s.t.localRotation = s.rest; s.tip = s.t.TransformPoint(s.axis * s.len / Mathf.Max(.0001f, s.t.lossyScale.x)); s.vel = Vector3.zero; } }
        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .033f); if (dt <= 0) return; if ((blink -= dt) < -.13f) blink = Random.Range(1.6f, 5); if (outfit == 1 || outfit == 3 || outfit == 4) Swing(dt);
        }
        void OnEnable() => now = null; /* a penguin that was hidden forgets its movement, so the next Play really starts it */
        public bool Blinking => blink < 0;
        void Swing(float dt)
        {
            var wind = new Vector3(Mathf.Sin(Time.time * 7.3f) * .8f, Mathf.Sin(Time.time * 5.1f) * .6f, 0);
            foreach (var s in springs)
            {
                s.t.localRotation = s.rest; var o = s.t.position; var dir = s.t.TransformDirection(s.axis); var want = o + dir * s.len; s.vel += ((want - s.tip) * s.stiff * 6 + Vector3.down * 7 + wind) * dt; s.vel *= Mathf.Exp(-7f * dt); s.tip += s.vel * dt; var d = (s.tip - o); if (d.sqrMagnitude < 1e-6f) d = dir; d = Vector3.RotateTowards(dir, d.normalized, 1.0f, 0); s.tip = o + d * s.len; s.t.rotation = Quaternion.FromToRotation(dir, d) * s.t.rotation;
            }
        }
    }
}
