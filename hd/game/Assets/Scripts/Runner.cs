using UnityEngine;
namespace TwinPenguin
{
    public enum Dir { Up, Down, Left, Right }
    /// <summary>Moves one penguin: lanes, jumps, belly slides, rope, river, glider. One per thumb, or one for both thumbs when playing alone.</summary>
    public class Runner
    {
        public enum St { Run, Jump, Slide, Hang, Swim, Down, Glide }
        public const float G = -31, V0 = 10.4f, SlideT = .74f, Tall = 1.0f, Low = .46f;
        /// <summary>Wooden ramps: how high they are, how long, and how fast they throw the penguin up.</summary>
        public const float RampH = .78f, RampLen = 2.3f, RampV = 15.2f;
        /// <summary>Flying height with the glider: middle, after a swipe up, after a swipe down.</summary>
        public const float GlideMid = 2.35f, GlideHigh = 4.1f, GlideLow = .85f;
        public readonly int side; public readonly Penguin view; public St st; public int lane = 1, from = 1; public string trail = ""; public float off, u, uv, h, vy, shieldT, magnetT, dashT, doubleT, safeT, stumbleT, laneAge = 9; float slideT, upBuf, downBuf, diveT, climbT, climb, lean, tilt; bool armed, release, boosted; public Dir lastMove; public float lastMoveAt = -9; readonly Game g;
        public bool InAir => st == St.Jump; public bool Ghost => dashT > 0 || safeT > 0; public float Body => st == St.Slide || diveT > 0 ? Low : Tall;
        public Runner(int side, Penguin view, Game g) { this.side = side; this.view = view; this.g = g; Reset(); }
        public int Lanes => g.solo ? Course.SoloLanes : 3; public float LaneU(int l) => Course.LaneU(g.solo, side, l);
        public bool happy; public void Reset() { lane = from = Lanes / 2; u = LaneU(lane); off = 0; uv = h = vy = shieldT = magnetT = dashT = doubleT = safeT = stumbleT = slideT = upBuf = downBuf = diveT = climbT = lean = tilt = 0; laneAge = 9; happy = false; st = St.Run; armed = release = boosted = false; view.Play("Run", 0); view.Wet(0); }
        public void Swipe(Dir d)
        {
            if (st == St.Down) return; lastMove = d; lastMoveAt = Time.time;
            if (d == Dir.Up) { upBuf = .16f; if (NearRope()) armed = true; if (st == St.Hang && Course.Wrap(g.S) > Course.Chasm(g.S).b - 6) release = true; }
            else if (d == Dir.Down) downBuf = .16f;
            else { int to = Mathf.Clamp(lane + (d == Dir.Left ? -1 : 1), 0, Lanes - 1); if (to == lane) { uv += (d == Dir.Left ? -1 : 1) * 2.2f; return; } from = lane; lane = to; laneAge = 0; trail = $"{trail} {g.Dist:0.0}:{from}>{to}"; if (trail.Length > 90) trail = trail.Substring(trail.Length - 90); g.fx.Kick(this, to > from ? 1 : -1); Sfx.Play("swish", .5f, side); }
            g.Moved(this, d);
        }
        bool NearRope() { float w = Course.Wrap(g.S); var c = Course.Chasm(w); return w > c.a - 13 && w < c.a + 1; }
        public static float RopeH(float w) { var c = Course.Chasm(w); float k = (w - c.Mid) / c.Half; return .75f + 1.5f * k * k; }
        static float Floor(float w) => Course.InRiver(w) ? -.62f : 0;
        public void Step(float dt, float v)
        {
            float w = Course.Wrap(g.S); upBuf -= dt; downBuf -= dt; shieldT -= dt; magnetT -= dt; dashT -= dt; doubleT -= dt; if (dashT <= 0 && dashT + dt > 0) safeT = Mathf.Max(safeT, .9f); /* until the speed is normal again */ safeT -= dt; stumbleT -= dt; diveT -= dt; climbT -= dt; laneAge += dt;
            float k = 260, c = 2 * Mathf.Sqrt(k) * .82f; uv += ((LaneU(lane) - u) * k - uv * c) * dt; u += uv * dt;          // springy lane change
            bool river = Course.InRiver(w), chasm = Course.OverChasm(w), sky = Course.InFlight(w); float fl = Floor(w);
            switch (st)
            {
                case St.Run: case St.Slide:
                    if (sky) { Fly(); break; }
                    if (chasm && !Ghost) { if (armed) { Grab(); break; } g.Crash(this, null, true); return; } if (chasm) { Grab(); break; }
                    if (river) { st = St.Jump; vy = 1.2f; break; }
                    if (upBuf > 0) { Jump(V0); break; }
                    if (st == St.Run && downBuf > 0) Slide(); if (st == St.Slide) { slideT -= dt; g.fx.Slide(this, v); if (slideT <= 0) { st = St.Run; view.Play("Run", .14f); } } h = Mathf.MoveTowards(h, 0, dt * 6);
                    float edge = Course.Flight(w).a - w; if (edge > 0 && edge < RampLen) h = Mathf.Max(h, (1 - edge / RampLen) * RampH); break;        // up the launch ramp
                case St.Jump:
                    if (sky) { Fly(); break; }
                    if (downBuf > 0 && vy > -14) { vy = -17; boosted = false; } vy += G * dt; h += vy * dt; if (chasm) { Grab(); break; } if (vy < -1 && view.Now == "Jump") view.Play("Fall", .16f);
                    if (h <= fl) { h = fl; float hit = -vy; vy = 0; if (river) { st = St.Swim; view.Play("Swim", .12f); view.Wet(1); g.fx.Splash(this, 1); Sfx.Play("splash", .9f, side); } else { st = St.Run; g.fx.Land(this, hit); Sfx.Play("land", Mathf.Clamp01(hit / 14) * .6f, side); if (downBuf > 0 || hit > 15.5f && !boosted) Slide(); else view.Play("Run", .10f); g.cam.Bump(hit * .006f); } boosted = false; }
                    break;
                case St.Swim:
                    if (!river) { vy = 6.2f; h = fl; st = St.Jump; view.Play("Jump", .08f); g.fx.Splash(this, .8f); Sfx.Play("splash", .6f, side); g.Did(Rpg.Q.Swim); break; }
                    if (upBuf > 0) { upBuf = 0; diveT = 0; st = St.Jump; vy = 8.9f; view.Play("Jump", .06f); g.fx.Splash(this, .7f); Sfx.Play("splash", .55f, side); break; } if (downBuf > 0) { downBuf = 0; diveT = .85f; Sfx.Play("dive", .6f, side); g.fx.Splash(this, .5f); }
                    h = Mathf.Lerp(h, fl + (diveT > 0 ? -.72f : Mathf.Sin(Time.time * 4 + side) * .05f), 1 - Mathf.Exp(-11 * dt)); g.fx.Wake(this, v); break;
                case St.Hang:
                    h = Mathf.Lerp(h, RopeH(w), 1 - Mathf.Exp(-16 * dt)); if (!chasm) { st = St.Jump; vy = release ? 8.6f : 4.2f; view.Play("Jump", .10f); if (release) g.Bonus(this, "Perfect release", 120); else g.Bonus(this, "Rope swing", 40); g.Did(Rpg.Q.Swing); armed = release = false; }
                    break;
                case St.Glide:
                    if (upBuf > 0) { upBuf = 0; climb = 1; climbT = 1.05f; Sfx.Play("swish", .7f, side, .8f); } if (downBuf > 0) { downBuf = 0; climb = -1; climbT = 1.05f; Sfx.Play("swish", .7f, side, 1.2f); }
                    h = Mathf.Lerp(h, GlideWant, 1 - Mathf.Exp(-6 * dt)); if (!sky) { st = St.Jump; vy = 2.4f; climbT = 0; boosted = true; view.Play("Jump", .10f); g.Bonus(this, "Smooth landing", 80); g.Did(Rpg.Q.Fly); }
                    break;
                case St.Down: h = Mathf.Max(h + (vy += G * dt) * dt, chasm || sky ? -26 : river ? -1.1f : 0); if (h <= 0 && !chasm && !river && !sky) vy = 0; break;
            }
            if (!river && st != St.Swim) wet = Mathf.Max(0, wet - dt * .22f); else wet = 1; view.Wet(wet);
        }
        float wet; float GlideWant => (climbT > 0 ? climb > 0 ? GlideHigh : GlideLow : GlideMid) + Mathf.Sin(Time.time * 2.1f + side) * .08f;
        void Jump(float v0) { upBuf = 0; vy = v0; st = St.Jump; view.Play("Jump", .06f); g.fx.Land(this, 4); Sfx.Play("jump", .7f, side); }
        void Slide() { downBuf = 0; slideT = SlideT; st = St.Slide; view.Play("SlideIn", .05f); slideAnim = .2f; Sfx.Play("slide", .7f, side); }
        float slideAnim;
        void Grab() { st = St.Hang; vy = 0; upBuf = 0; view.Play("Hang", .14f); Sfx.Play("rope", .8f, side); }
        void Fly() { st = St.Glide; vy = upBuf = downBuf = climbT = 0; view.Play("Hang", .14f); Sfx.Play("glide", .9f, side); }
        /// <summary>On a wooden ramp: k runs from 0 at the bottom to 1 at the top, where the penguin takes off.</summary>
        public void Ride(float k)
        {
            if (st != St.Run && st != St.Slide && !(st == St.Jump && vy <= 0) || h > k * RampH + .25f) return; if (st == St.Jump) { st = St.Run; vy = 0; view.Play("Run", .08f); } h = k * RampH; if (k < .82f) return;
            h = RampH; Jump(RampV * Mathf.Clamp(g.Plan / Mathf.Max(1, g.V), .66f, 1)); /* faster than planned: a flatter jump, so it ends at the same place */ boosted = true; Sfx.Play("spring", .9f, side); g.Bonus(this, "Big jump", 50); g.Did(Rpg.Q.Ramp);
        }
        public void Stumble() { stumbleT = 4; int t = lane; lane = from; from = t; laneAge = 9; uv = -uv * .4f; if (st == St.Run) { view.Play("Stumble", .05f); slideAnim = -.45f; } }
        public void Knock(bool fall) { st = St.Down; vy = fall ? 0 : 5.5f; view.Play(fall ? "Fall" : "Death", .06f); }
        public void Stand() { vy = climbT = 0; armed = true; boosted = false; safeT = 3; stumbleT = 0; if (Course.InFlight(g.S)) { st = St.Glide; h = GlideMid; view.Play("Hang", .1f); } else { st = St.Run; h = 0; view.Play("Run", .1f); } }
        /// <summary>Places the model. Kept apart from Step so pause and menus can call it too.</summary>
        public void Show(float dt, float s, float v)
        {
            s += off;
            if (slideAnim > 0 && (slideAnim -= dt) <= 0 && st == St.Slide) view.Play("Slide", .1f); if (slideAnim < 0 && (slideAnim += dt) >= 0) { slideAnim = 0; if (st == St.Run) view.Play("Run", .12f); }
            if (g.phase == Game.Phase.Over && st == St.Run && v < 2.5f && slideAnim == 0) view.Play(g.won || happy ? "Cheer" : "Idle", .2f); /* stands still after the run */ else if (st == St.Run && slideAnim == 0) view.Play(dashT > 0 ? "Dash" : "Run", .15f, Mathf.Clamp(v / 11.5f, .85f, 1.75f));
            float yaw = Mathf.Clamp(uv * 2.6f, -26, 26); lean = Mathf.Lerp(lean, Mathf.Clamp(-uv * 1.9f, -20, 20), 1 - Mathf.Exp(-14 * dt)); float pt = st == St.Jump ? Mathf.Clamp(-vy * 1.1f, -11, 14) : st == St.Swim && diveT > 0 ? Mathf.Lerp(16, -16, 1 - diveT / .85f) : st == St.Glide ? 12 + Mathf.Clamp((h - GlideWant) * 14, -24, 24) : 0; tilt = Mathf.Lerp(tilt, pt, 1 - Mathf.Exp(-10 * dt)); if (st == St.Hang) { var c = Course.Chasm(s); tilt = Mathf.Lerp(-26, 26, Mathf.InverseLerp(c.a, c.b, Course.Wrap(s))) * -1; }
            view.transform.SetPositionAndRotation(Course.Pos(s, u, h), Course.Face(s) * Quaternion.Euler(tilt, yaw, lean)); bool blink = safeT > 0 && Mathf.Repeat(safeT * 7, 1) > .5f; view.Flash(blink ? Color.white : dashT > 0 ? new Color(1.2f, .8f, .3f) : Color.white, blink ? .35f : dashT > 0 ? .10f : 0);
        }
    }
}
