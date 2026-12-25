using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace TwinPenguin
{
    public enum Hour { Day, Sunset, Night }
    /// <summary>Sun, sky, fog, wind and colour grade for each map and time of day, and the dark inside caves.</summary>
    public class Atmosphere : MonoBehaviour
    {
        /// <summary>Everything that makes up the light of one place.</summary>
        class Look { public Vector3 sun; public Color sunCol, sky, side, ground, fog, fogSun, tint; public float power, exp, rot, haze, shine, post, sat, warm, stars, aurora; public Vector4 mist, grade; public bool dusk; }
        public Light sun; Volume vol; public Vector3 wind = new Vector3(.5f, 0, -.35f); Look now; bool snow; float cave = -1; public Hour Hour { get; private set; } public MapId Map { get; private set; }
        static Color C(float r, float g, float b) => new Color(r, g, b, 1);
        static Look Make(MapId m, Hour h)
        {
            bool al = m == MapId.Alpine, jg = m == MapId.Jungle;
            if (h == Hour.Day) return new Look
            {
                sun = al ? new Vector3(27, 148, 0) : jg ? new Vector3(44, 142, 0) : new Vector3(33, 146, 0), sunCol = al ? C(1, .83f, .62f) : jg ? C(1, .90f, .68f) : C(1, .87f, .67f), power = al ? 2.35f : jg ? 3.4f : 3.1f, sky = al ? C(.80f, .98f, 1.32f) : jg ? C(.70f, .80f, .82f) : C(.70f, .86f, 1.05f), side = al ? C(.72f, .82f, 1.02f) : jg ? C(.50f, .55f, .46f) : C(.56f, .66f, .70f), ground = al ? C(.62f, .68f, .80f) : jg ? C(.24f, .22f, .13f) : C(.38f, .42f, .40f),
                exp = jg ? .85f : .95f, rot = jg ? 40 : 200, haze = jg ? .95f : .80f, tint = jg ? C(1, 1, .92f) : C(.92f, .98f, 1.08f), shine = jg ? .55f : .75f, fog = al ? C(.62f, .76f, .95f) : jg ? C(.42f, .56f, .47f) : C(.49f, .62f, .70f), fogSun = al ? C(1.25f, .98f, .74f) : jg ? C(1.15f, 1.02f, .62f) : C(1.2f, 1.0f, .70f), mist = al ? new Vector4(.0068f, .035f, 16, .90f) : jg ? new Vector4(.0125f, .05f, 12, .95f) : new Vector4(.0090f, .04f, 14, .92f),
                grade = jg ? new Vector4(.71f, .92f, .20f, 0) : al ? new Vector4(.52f, 1.16f, .22f, 0) : new Vector4(.57f, 1.0f, .16f, 0), post = jg ? .42f : .22f, sat = jg ? 6 : 10, warm = jg ? 6 : -2
            };
            if (h == Hour.Sunset) return new Look
            {
                sun = al ? new Vector3(15, 158, 0) : new Vector3(21, 154, 0), sunCol = al ? C(1, .60f, .34f) : C(1, .66f, .40f), power = al ? 2.7f : 3.3f, sky = al ? C(.72f, .68f, 1.02f) : jg ? C(.72f, .62f, .74f) : C(.70f, .66f, .90f), side = al ? C(.86f, .62f, .72f) : jg ? C(.60f, .46f, .40f) : C(.70f, .54f, .56f), ground = al ? C(.62f, .50f, .56f) : jg ? C(.27f, .23f, .18f) : C(.42f, .36f, .36f), dusk = true,
                exp = .80f, rot = jg ? 40 : 200, haze = .80f, tint = C(1.06f, .92f, .92f), shine = .6f, fog = al ? C(.74f, .56f, .66f) : jg ? C(.60f, .46f, .40f) : C(.66f, .50f, .52f), fogSun = C(1.7f, .86f, .38f), mist = al ? new Vector4(.0072f, .035f, 16, .92f) : new Vector4(.0110f, .045f, 13, .95f), grade = jg ? new Vector4(.66f, .98f, .18f, .13f) : new Vector4(.55f, 1.12f, .20f, 0), post = jg ? .34f : .22f, sat = 10, warm = 8
            };
            return new Look
            {
                sun = new Vector3(48, 150, 0), sunCol = C(.52f, .68f, 1), power = al ? 1.35f : 1.7f, sky = al ? C(.26f, .38f, .68f) : jg ? C(.26f, .40f, .52f) : C(.26f, .39f, .60f), side = al ? C(.20f, .30f, .54f) : jg ? C(.17f, .28f, .32f) : C(.19f, .29f, .44f), ground = al ? C(.17f, .23f, .40f) : jg ? C(.09f, .13f, .13f) : C(.13f, .18f, .26f),
                exp = .055f, rot = jg ? 40 : 200, haze = .85f, tint = C(.55f, .80f, 1.5f), shine = .25f, fog = al ? C(.075f, .13f, .25f) : jg ? C(.045f, .11f, .13f) : C(.06f, .12f, .20f), fogSun = C(.20f, .30f, .48f), mist = al ? new Vector4(.0085f, .035f, 18, .94f) : new Vector4(.0110f, .045f, 14, .95f), grade = jg ? new Vector4(1.25f, 1.0f, .10f, 0) : new Vector4(1.05f, 1.08f, .10f, 0), post = jg ? .95f : .80f, sat = 8, warm = -6, stars = 1, aurora = al ? 1 : m == MapId.Split ? .7f : .35f
            };
        }
        static void Isle(Look l, Hour h)
        {
            l.mist = h == Hour.Day ? new Vector4(.0021f, .010f, 45, .86f) : h == Hour.Sunset ? new Vector4(.0026f, .010f, 40, .88f) : new Vector4(.0034f, .012f, 35, .92f); if (h == Hour.Day) { l.fog = C(.52f, .70f, .92f); l.fogSun = C(1.05f, .95f, .82f); l.power = 2.45f; l.sky *= 1.12f; l.side *= 1.28f; l.ground *= 1.30f; } l.sun = new Vector3(h == Hour.Day ? 38 : h == Hour.Sunset ? 20 : 48, 32, 0); /* the sun stands in the south west: the village, the hill and the ruins are lit from where people arrive */
        }
        // inside a cave: hardly any sun, the crystals and mushrooms give the light
        static readonly Color CaveSkyS = C(.34f, .52f, .78f), CaveSideS = C(.26f, .42f, .66f), CaveLowS = C(.16f, .26f, .42f), CaveFogS = C(.030f, .075f, .135f), CaveSkyJ = C(.36f, .54f, .46f), CaveSideJ = C(.27f, .44f, .36f), CaveLowJ = C(.17f, .26f, .19f), CaveFogJ = C(.030f, .080f, .055f);
        /// <summary>isle: the open island. Clear air, so everything can be seen from the hilltop.</summary>
        public void Apply(MapId m, Hour h = Hour.Day, bool isle = false)
        {
            var k = Kit.I; if (!sun) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.SetParent(transform, false); } now = Make(m, h); if (isle) Isle(now, h); Map = m; Hour = h; snow = m != MapId.Jungle;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 1; sun.useColorTemperature = false; sun.transform.rotation = Quaternion.Euler(now.sun); sun.color = now.sunCol; RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = false;
            var cube = now.dusk && k.skySunset ? k.skySunset : k.skyDay; k.sky.SetTexture("_Cube", cube); k.sky.SetFloat("_Exp", now.exp); k.sky.SetFloat("_Rot", now.rot); k.sky.SetFloat("_Hor", now.haze); k.sky.SetColor("_Tint", now.tint); k.sky.SetFloat("_Stars", now.stars); k.sky.SetFloat("_Aurora", now.aurora); RenderSettings.skybox = k.sky; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube;
            Shader.SetGlobalVector("_TPWind", new Vector4(wind.x, wind.y, wind.z, .16f)); Shader.SetGlobalColor("_TPGlow", snow ? C(.30f, 1.15f, 1.75f) : C(.42f, 1.10f, .62f)); Shader.SetGlobalColor("_TPLampCol", C(1.25f, 1.0f, .68f));
            if (!vol) { vol = new GameObject("Grade").AddComponent<Volume>(); vol.transform.SetParent(transform, false); vol.isGlobal = true; vol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>(); vol.sharedProfile.Add<Tonemapping>(); vol.sharedProfile.Add<Bloom>(); vol.sharedProfile.Add<ColorAdjustments>(); vol.sharedProfile.Add<Vignette>(); vol.sharedProfile.Add<WhiteBalance>(); }
            var p = vol.sharedProfile; p.TryGet(out Tonemapping tm); tm.mode.Override(TonemappingMode.ACES); p.TryGet(out Bloom bl); bl.threshold.Override(1.05f); bl.intensity.Override(h == Hour.Night ? .55f : .42f); bl.scatter.Override(.62f); bl.highQualityFiltering.Override(false); bl.downscale.Override(BloomDownscaleMode.Quarter); p.TryGet(out ColorAdjustments ca); ca.contrast.Override(9); ca.saturation.Override(now.sat); p.TryGet(out Vignette vg); vg.intensity.Override(.23f); vg.smoothness.Override(.55f); p.TryGet(out WhiteBalance wb); wb.temperature.Override(now.warm);
            float c = Mathf.Max(0, cave); cave = -1; Cave(c);
        }
        /// <summary>The light above the penguins: only at night and in caves.</summary>
        public void Lamp(Vector3 at) { float w = Mathf.Lerp(Hour == Hour.Night ? 1 : Hour == Hour.Sunset ? .45f : 0, 1, Mathf.Max(0, cave)); Shader.SetGlobalVector("_TPLamp", new Vector4(at.x, at.y, at.z, w)); }
        /// <summary>Called every frame with 0 outside and 1 deep inside a cave.</summary>
        public void Cave(float c)
        {
            if (now == null || Mathf.Abs(c - cave) < .004f && (c > 0) == (cave > 0)) return; cave = c; Color L(Color a, Color b) => Color.Lerp(a, b, c); float F(float a, float b) => Mathf.Lerp(a, b, c);
            sun.intensity = now.power * (1 - .94f * c); RenderSettings.ambientSkyColor = L(now.sky, snow ? CaveSkyS : CaveSkyJ); RenderSettings.ambientEquatorColor = L(now.side, snow ? CaveSideS : CaveSideJ); RenderSettings.ambientGroundColor = L(now.ground, snow ? CaveLowS : CaveLowJ); RenderSettings.reflectionIntensity = F(now.shine, .10f);
            var fog = snow ? CaveFogS : CaveFogJ; Shader.SetGlobalColor("_TPFogCol", L(now.fog, fog)); Shader.SetGlobalColor("_TPFogSun", L(now.fogSun, fog)); Shader.SetGlobalVector("_TPFog", Vector4.Lerp(now.mist, new Vector4(.017f, .02f, 12, .97f), c)); Shader.SetGlobalVector("_TPGrade", Vector4.Lerp(now.grade, new Vector4(1.05f, 1.06f, .12f, 0), c));
            if (vol && vol.sharedProfile.TryGet(out ColorAdjustments ca)) ca.postExposure.Override(F(now.post, .85f));
        }
    }
}
