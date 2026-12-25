using UnityEngine;
namespace TwinPenguin
{
    /// <summary>A penguin that can go anywhere on the island: walk, jump, flap, slide on its belly, swim and glide. All rules of movement are here, without any screen or story.</summary>
    public class Walker
    {
        public enum St { Walk, Air, Slide, Swim, Glide }
        public const float G = -26, V0 = 9.8f, Run = 7.6f, R = .34f, Tall = 1.35f, Float = -.22f, Deep = -.80f;
        public Vector3 p, v; public float yaw, wet; public St st; public readonly Penguin view; public bool canGlide, ground = true, onSolid; public float airT, slideT, glideT, fast; float jumpBuf, coyote, diveT, hopT, seen, tilt, lean, turnV; bool flapped, belly; Quaternion lie = Quaternion.identity; readonly Fx fx;
        /// <summary>Wish of the player: direction in the world, 0 to 1 long.</summary>
        public Vector2 want; public Vector3 Fwd => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad)); public float Speed => new Vector2(v.x, v.z).magnitude; public float Above => p.y - Land.Floor(p.x, p.z, p.y, out _);
        public System.Action<string> Did; public Walker(Penguin view, Fx fx) { this.view = view; this.fx = fx; }
        public void Place(Vector3 at, float y) { p = at; v = Vector3.zero; yaw = y; st = St.Walk; p.y = Land.Floor(p.x, p.z, at.y + 1, out onSolid); if (Land.Height(p.x, p.z) < Deep && !onSolid) { st = St.Swim; p.y = Float; } seen = p.y; airT = slideT = glideT = jumpBuf = diveT = tilt = lean = turnV = 0; flapped = belly = false; view.Play(st == St.Swim ? "Swim" : "Idle", .05f); Show(0); view.ResetSprings(); }
        public void Jump() => jumpBuf = .16f;
        public void Slide()
        {
            if (st == St.Slide) { Up(); return; } if (st == St.Swim) { diveT = .7f; Sfx.Play("dive", .6f); fx.SplashAt(p, .5f); return; } if (st == St.Glide) { Close(); return; } if (st == St.Air) { belly = true; return; }
            float s = Speed; var d = s > .6f ? new Vector2(v.x, v.z) / s : new Vector2(Fwd.x, Fwd.z); s = Mathf.Max(s + 2.5f, 8.2f); v.x = d.x * s; v.z = d.y * s; Belly();
        }
        void Belly() { st = St.Slide; slideT = 0; belly = false; view.Play("SlideIn", .05f); Sfx.Play("slide", .7f); } void Up() { st = St.Walk; view.Play("Run", .14f); } void Close() { st = St.Air; airT = .3f; view.Play("Fall", .15f); Sfx.Play("swish", .6f); }
        /// <summary>One small step. dt must be .0167 or less.</summary>
        public void Step(float dt)
        {
            jumpBuf -= dt; coyote -= dt; diveT -= dt; hopT -= dt; float s = Speed; var w = new Vector3(want.x, 0, want.y); float amount = Mathf.Min(1, w.magnitude); var g = Land.Slope(p.x, p.z); float steep = g.magnitude, snow = Land.Snow(p.x, p.z); if (onSolid) { g = Vector2.zero; steep = 0; }
            switch (st)
            {
                case St.Walk:
                    {
                        float up = amount > .05f ? (w.x * g.x + w.z * g.y) / amount : 0, k = up > 0 ? 1 - Mathf.Min(.62f, up * .52f) : 1 + Mathf.Min(.16f, -up * .22f); var aim = w * (Run * k); var h = Vector3.MoveTowards(new Vector3(v.x, 0, v.z), aim, (amount > .05f ? 44 : 34) * dt); v.x = h.x; v.z = h.z; v.y = 0;
                        if (steep > 1.18f) { var dn = -g / steep; float into = -(v.x * dn.x + v.z * dn.y); if (into > 0) { v.x += dn.x * into; v.z += dn.y * into; } v.x += dn.x * (steep - 1) * 34 * dt; v.z += dn.y * (steep - 1) * 34 * dt; } // too steep to climb: the feet slip
                        if (amount > .05f) Turn(Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 720, dt); if (jumpBuf > 0) { Leap(V0); break; } break;
                    }
                case St.Slide:
                    {
                        slideT += dt; float mu = onSolid ? 2.6f : Mathf.Lerp(4.4f, .85f, snow) + (p.y < 1.2f ? 3.2f * (1 - snow) : 0); v.x -= g.x * 12.5f * dt; v.z -= g.y * 12.5f * dt; s = Speed; float to = Mathf.Max(0, s - (mu + s * s * .014f) * dt); if (s > .01f) { float a = Mathf.Atan2(v.x, v.z), b = a; if (amount > .1f) { float d = Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg); if (Mathf.Abs(d) > 125 && s < 9) to = Mathf.Max(0, to - 9 * dt); b = a + Mathf.Clamp(d, -1, 1) * Mathf.Min(Mathf.Abs(d), 105 * dt) * Mathf.Deg2Rad * amount; if (Mathf.Abs(d) < 60) to += 1.1f * amount * dt; } to = Mathf.Min(to, 25); v.x = Mathf.Sin(b) * to; v.z = Mathf.Cos(b) * to; Turn(b * Mathf.Rad2Deg, 900, dt); }
                        v.y = 0; fast = Mathf.Max(fast, to); fx.SlideAt(p, Fwd, to, snow, dt); if (jumpBuf > 0) { Leap(V0 * .92f); belly = false; break; } if (to < 2.4f && slideT > .45f) { Up(); break; } break;
                    }
                case St.Air:
                    {
                        airT += dt; float top = Mathf.Max(Run, s); var h = Vector3.MoveTowards(new Vector3(v.x, 0, v.z), amount > .05f ? w * top : new Vector3(v.x, 0, v.z) * .4f, (amount > .05f ? 19 : 5) * dt); v.x = h.x; v.z = h.z; v.y = Mathf.Max(-32, v.y + G * dt); if (amount > .05f && !belly) Turn(Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 420, dt);
                        if (jumpBuf > 0 && coyote > 0) { Leap(V0); break; } if (jumpBuf > 0 && airT > .12f) { if (canGlide && Above > 2.4f) { jumpBuf = 0; st = St.Glide; glideT = 0; belly = false; v.y = Mathf.Max(v.y, -2); view.Play("Hang", .14f); Sfx.Play("glide", .9f); Did?.Invoke("glide"); break; } if (!flapped && v.y < 5) { jumpBuf = 0; flapped = true; v.y = Mathf.Max(v.y, 7.2f); hopT = .3f; view.Play("Jump", .05f); Sfx.Play("swish", .8f, -1, 1.25f); fx.DustAt(p + Vector3.up * .3f, .5f, 4); } }
                        if (v.y < -1.5f && view.Now == "Jump") view.Play("Fall", .16f); break;
                    }
                case St.Swim:
                    {
                        float top = diveT > 0 ? 9.5f : 5.4f; var h = Vector3.MoveTowards(new Vector3(v.x, 0, v.z), w * top + (amount < .05f && diveT > 0 ? Fwd * top : Vector3.zero), (diveT > 0 ? 34 : 13) * dt); v.x = h.x; v.z = h.z; v.y = 0; if (amount > .05f) Turn(Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 300, dt); p.y = Mathf.Lerp(p.y, Float + (diveT > 0 ? -.55f : Mathf.Sin(Time.time * 3) * .04f), 1 - Mathf.Exp(-9 * dt)); wet = 1; if (s > 1.5f) fx.WakeAt(p, Fwd, s, dt); if (jumpBuf > 0) { fx.SplashAt(p, .7f); Sfx.Play("splash", .5f); Leap(8.6f); break; } break;
                    }
                case St.Glide:
                    {
                        glideT += dt; if (amount > .1f) Turn(Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 78 * amount, dt); float sp = Mathf.MoveTowards(s, 12.2f, 9 * dt); v.x = Fwd.x * sp; v.z = Fwd.z * sp; v.y = Mathf.MoveTowards(v.y, -1.55f, 14 * dt); fx.WindAt(p, Fwd, dt); if (jumpBuf > 0 && glideT > .25f) { jumpBuf = 0; Close(); } break;
                    }
            }
            Move(dt, s); if (st != St.Swim) wet = Mathf.Max(0, wet - dt * .12f);
        }
        void Leap(float v0) { jumpBuf = coyote = 0; v.y = v0; st = St.Air; airT = 0; flapped = false; view.Play("Jump", .06f); fx.DustAt(p, Land.Snow(p.x, p.z), 5); Sfx.Play("jump", .7f); }
        void Turn(float to, float rate, float dt) { float o = yaw; yaw = Mathf.MoveTowardsAngle(yaw, to, rate * dt); turnV = Mathf.Lerp(turnV, Mathf.DeltaAngle(o, yaw) / Mathf.Max(dt, .001f), 1 - Mathf.Exp(-12 * dt)); }
        void Move(float dt, float speed)
        {
            float x = p.x + v.x * dt, z = p.z + v.z * dt, y = p.y + (st == St.Air || st == St.Glide ? v.y * dt : 0); bool air = st == St.Air || st == St.Glide;
            float e = Mathf.Sqrt(x / Land.SeaX * (x / Land.SeaX) + z * z); if (e > Land.SeaR) { float k = Land.SeaR / e; x *= k; z *= k; v.x *= .6f; v.z *= .6f; Did?.Invoke("sea"); } // the open sea
            if (air && v.y > 0) { float c = Land.Ceil(x, z, p.y, Tall); if (y + Tall > c) { y = Mathf.Min(y, c - Tall); v.y = 0; } } bool hit = Land.Push(ref x, ref z, y, R, st == St.Slide ? .7f : Tall, ref v, air ? .30f : .42f); if (hit && speed > 9 && Speed < speed * .45f) { Sfx.Play("bump", .8f); fx.DustAt(p, Land.Snow(p.x, p.z), 8); if (st == St.Glide) Close(); else if (st == St.Slide) { st = St.Walk; view.Play("Stumble", .06f); hopT = .5f; } Did?.Invoke("bump"); }
            float fl = Land.Floor(x, z, Mathf.Max(y, p.y - .01f), out bool solid, air ? .30f : .42f), gr = Land.Height(x, z); bool water = fl < Deep;
            if (air)
            {
                if (water && y < Float && v.y <= 0) { y = Float; float hard = -v.y; v.y = 0; st = St.Swim; belly = false; fx.SplashAt(new Vector3(x, 0, z), Mathf.Clamp(hard / 12, .4f, 1.4f)); Sfx.Play("splash", .9f); view.Play("Swim", .12f); Did?.Invoke("swim"); }
                else if (y <= fl && v.y <= 0) { y = fl; float hard = -v.y; bool g0 = st == St.Glide; v.y = 0; st = St.Walk; flapped = false; if (hard > 3) { fx.DustAt(new Vector3(x, fl, z), Land.Snow(x, z), Mathf.Clamp((int)(hard * .8f), 3, 14)); Sfx.Play("land", Mathf.Clamp01(hard / 14) * .6f); } if (belly || hard > 20 && speed > 3) { belly = false; if (Speed < 8.2f) { v.x = Fwd.x * 8.2f; v.z = Fwd.z * 8.2f; } Belly(); } else view.Play(Speed > .5f ? "Run" : "Idle", .1f); Did?.Invoke(g0 ? "touch" : "land"); }
            }
            else if (st == St.Swim) { if (!water) { st = St.Walk; y = fl; view.Play("Run", .15f); Sfx.Play("splash", .4f); } }
            else if (water && fl < p.y - .1f && fl < Deep) { if (p.y < .3f) { st = St.Swim; Sfx.Play("splash", .6f); fx.SplashAt(new Vector3(x, 0, z), .6f); view.Play("Swim", .14f); } else Off(ref y); }
            else if (p.y - fl > (onSolid && !solid ? .30f : .30f + speed * dt * 1.4f)) Off(ref y); else y = fl;
            onSolid = solid; ground = !air && st != St.Swim; p = new Vector3(x, y, z);
        }
        void Off(ref float y) { belly = st == St.Slide; st = St.Air; airT = 0; coyote = .12f; flapped = false; v.y = 0; if (!belly) view.Play("Fall", .2f); }
        /// <summary>Places the model and picks the movement of the body.</summary>
        public void Show(float dt)
        {
            seen = st == St.Air || st == St.Glide || dt == 0 || Mathf.Abs(seen - p.y) > 1.2f ? p.y : Mathf.Lerp(seen, p.y, 1 - Mathf.Exp(-20 * dt)); if (st == St.Air) seen = p.y; float s = Speed;
            if (st == St.Walk && (hopT <= 0 || view.Now != "Stumble")) { if (s < .45f) view.Play("Idle", .18f); else view.Play("Run", .14f, Mathf.Clamp(s / 7.2f, .55f, 1.35f)); } if (st == St.Slide && slideT > .2f) view.Play("Slide", .1f);
            float k = 1 - Mathf.Exp(-10 * dt), aim = st == St.Air ? Mathf.Clamp(-v.y * 1.0f, -12, 16) : st == St.Swim && diveT > 0 ? 14 : st == St.Glide ? 10 : 0; tilt = Mathf.Lerp(tilt, aim, k); lean = Mathf.Lerp(lean, Mathf.Clamp(-turnV * (st == St.Glide ? .30f : st == St.Slide ? .16f : .035f), -24, 24), k); turnV *= Mathf.Exp(-6 * dt);
            var n = Vector3.up; if (st == St.Slide && !onSolid) { var g = Land.Slope(p.x, p.z); n = new Vector3(-g.x, 1, -g.y).normalized; } var f = Vector3.ProjectOnPlane(Fwd, n).normalized; var to = Quaternion.LookRotation(f, n); lie = dt == 0 ? to : Quaternion.Slerp(lie, to, st == St.Slide ? k : 1); view.transform.SetPositionAndRotation(new Vector3(p.x, seen, p.z), (st == St.Slide ? lie : to) * Quaternion.Euler(tilt, 0, lean)); view.Wet(wet);
        }
        public Vector3 Seen => new Vector3(p.x, seen, p.z);
    }
    /// <summary>The camera of the island: behind the penguin, turned with the right thumb, never inside a wall or under the ground.</summary>
    public class IsleCam
    {
        public float yaw, pitch = 15, hand; float dist = 5.5f, want = 5.5f, fov = 57; Vector3 look; bool fresh = true; float low, lift, hidden;
        public string Why => $"lift {lift:0} dist {dist:0.0} low {low:0.0}"; public void Reset(float y) { yaw = y; pitch = 14; fresh = true; hand = 0; }
        public void Turn(Vector2 d) { yaw += d.x; pitch = Mathf.Clamp(pitch - d.y, -12, 62); hand = 1.3f; }
        public void Turn2(ref Vector2 t) { if (t != Vector2.zero) Turn(t); t = Vector2.zero; }
        /// <summary>How far the camera can go back before a wall, a roof or the ground.</summary>
        static float Room(Vector3 look, Vector3 back, float want) { float free = want; for (int i = 1; i <= 14; i++) { float d = want * i / 14, m = Mathf.Min(.3f, .05f + d * .1f); /* the penguin may stand closer to a wall than the camera likes to be */ var c = look + back * d; if (Land.Inside(c, m) || c.y < .35f || Land.Skin(c, look, true, m)) { free = d - want / 14; break; } } for (int i = 0; i < 12 && free > 1.4f; i++) { var c = look + back * free; if (!Land.Touch(c, .3f) && !Land.Skin(c, look, false)) break; free -= .3f; } return free; }
        /// <summary>Little room behind the penguin: how many degrees higher must the camera go to have enough?</summary>
        float Up(Vector3 look, float want, out float best) { float need = Mathf.Min(want, 3.4f); best = Room(look, Quaternion.Euler(pitch, yaw, 0) * Vector3.back, want); float up = 0; for (float a = 12; best < need && pitch < 77 && pitch + a < 89; a += 11) { float b = Mathf.Min(a, 78 - pitch), f = Room(look, Quaternion.Euler(pitch + b, yaw, 0) * Vector3.back, want); if (f > best + .2f) { best = f; up = b; } } return up; }
        /// <summary>The back against a wall and a roof above: which way, left or right, is the nearest direction with free room?</summary>
        float Along(Vector3 look, float want) { for (float a = 24; a < 115; a += 18) { float got = 1.5f, to = 0; for (int s = -1; s < 2; s += 2) for (int k = 0; k < 2; k++) { float f = Room(look, Quaternion.Euler(Mathf.Min(78, pitch + k * 30), yaw + a * s, 0) * Vector3.back, want); if (f > got) { got = f; to = a * s; } } if (to != 0) return to; } return 0; }
        public void Tick(Camera cam, Walker w, float dt, bool talk = false, Vector3 face = default)
        {
            hand -= dt; float s = w.Speed; bool slide = w.st == Walker.St.Slide, fly = w.st == Walker.St.Glide;
            if (hand <= 0 && s > 2) { float d = Mathf.DeltaAngle(yaw, w.yaw), rate = (slide || fly ? 135 : 62) * Mathf.Sin(Mathf.Min(180, Mathf.Abs(d)) * Mathf.Deg2Rad); yaw = Mathf.MoveTowardsAngle(yaw, w.yaw, rate * Mathf.Clamp01(s / 5) * dt); float g = 0; if (w.ground) { var q = Land.Slope(w.p.x, w.p.z); g = q.x * w.Fwd.x + q.y * w.Fwd.z; } pitch = Mathf.Lerp(pitch, Mathf.Clamp((slide ? 13 : fly ? 17 : 15) - g * 17, 3, 34), 1 - Mathf.Exp(-1.3f * dt)); }
            var aim = w.Seen + Vector3.up * (w.st == Walker.St.Swim ? .75f : 1.18f); if (talk) aim = Vector3.Lerp(aim, face + Vector3.up * 1.0f, .5f); look = fresh ? aim : new Vector3(Mathf.Lerp(look.x, aim.x, 1 - Mathf.Exp(-22 * dt)), Mathf.Lerp(look.y, aim.y, 1 - Mathf.Exp(-9 * dt)), Mathf.Lerp(look.z, aim.z, 1 - Mathf.Exp(-22 * dt)));
            want = talk ? 4.0f : fly ? 7.4f : slide ? 6.3f : 5.5f; float up = Up(look, want, out float best); if (best < 1) { float to = Along(look, want); if (to != 0) { yaw += fresh ? to : Mathf.MoveTowards(0, to, 160 * dt); up = Up(look, want, out best); } } lift = fresh ? up : Mathf.MoveTowards(lift, Mathf.Lerp(lift, up, 1 - Mathf.Exp((up > lift ? -6 : -2.5f) * dt)), 90 * dt); var rot = Quaternion.Euler(pitch + lift, yaw, 0); var back = rot * Vector3.back; float free = Mathf.Max(1, Room(look, back, want)), pull = 24; /* a trunk in between for longer than a blink: go in front of it */ float thin = Land.Thin(look, back, free); hidden = thin > 0 ? Mathf.Min(.6f, hidden + dt) : Mathf.Max(0, hidden - dt * 2); if (thin > 1.7f && (hidden > .22f || fresh)) { free = Mathf.Max(1.5f, thin - .5f); pull = 9; }
            dist = fresh ? free : free < dist ? Mathf.Lerp(dist, free, 1 - Mathf.Exp(-pull * dt)) : Mathf.Lerp(dist, free, 1 - Mathf.Exp(-3 * dt)); fresh = false; var at = look + back * dist; at.y = Mathf.Max(at.y, Mathf.Max(.35f, Land.Height(at.x, at.z) + .30f)); fov = Mathf.Lerp(fov, 57 + Mathf.InverseLerp(8, 22, s) * 13, 1 - Mathf.Exp(-4 * dt)); cam.fieldOfView = fov * Mathf.Lerp(1, 1.12f, Mathf.InverseLerp(1.95f, 1.45f, cam.aspect)); cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look + rot * Vector3.forward * 1.5f + Vector3.up * (.12f - .6f * Mathf.InverseLerp(3.2f, 1.2f, dist) - (low = Mathf.Lerp(low, talk ? 1.15f : 0, 1 - Mathf.Exp(-6 * dt)))) - at));
        }
    }
}
