using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
namespace TwinPenguin
{
    /// <summary>Sun, sky, fog, wind and colour grade for each map.</summary>
    public class Atmosphere : MonoBehaviour
    {
        public Light sun; Volume vol; public Vector3 wind = new Vector3(.5f, 0, -.35f);
        static Color C(float r, float g, float b) => new Color(r, g, b, 1);
        public void Apply(MapId m)
        {
            var k = Kit.I; if (!sun) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.SetParent(transform, false); }
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 1; bool jg = m == MapId.Jungle; sun.useColorTemperature = false;
            sun.transform.rotation = m == MapId.Alpine ? Quaternion.Euler(27, 148, 0) : jg ? Quaternion.Euler(44, 142, 0) : Quaternion.Euler(33, 146, 0); sun.color = m == MapId.Alpine ? C(1, .83f, .62f) : jg ? C(1, .90f, .68f) : C(1, .87f, .67f); sun.intensity = m == MapId.Alpine ? 2.35f : jg ? 3.4f : 3.1f;
            RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = m == MapId.Alpine ? C(.80f, .98f, 1.32f) : jg ? C(.70f, .80f, .82f) : C(.70f, .86f, 1.05f); RenderSettings.ambientEquatorColor = m == MapId.Alpine ? C(.72f, .82f, 1.02f) : jg ? C(.50f, .55f, .46f) : C(.56f, .66f, .70f); RenderSettings.ambientGroundColor = m == MapId.Alpine ? C(.62f, .68f, .80f) : jg ? C(.24f, .22f, .13f) : C(.38f, .42f, .40f);
            var cube = k.skyDay; k.sky.SetTexture("_Cube", cube); k.sky.SetFloat("_Exp", jg ? .85f : .95f); k.sky.SetFloat("_Rot", jg ? 40 : 200); k.sky.SetFloat("_Hor", jg ? .95f : .80f); k.sky.SetColor("_Tint", jg ? C(1, 1, .92f) : C(.92f, .98f, 1.08f)); RenderSettings.skybox = k.sky; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube; RenderSettings.reflectionIntensity = jg ? .55f : .75f; RenderSettings.fog = false;
            Shader.SetGlobalColor("_TPFogCol", m == MapId.Alpine ? C(.62f, .76f, .95f) : jg ? C(.42f, .56f, .47f) : C(.49f, .62f, .70f)); Shader.SetGlobalColor("_TPFogSun", m == MapId.Alpine ? C(1.25f, .98f, .74f) : jg ? C(1.15f, 1.02f, .62f) : C(1.2f, 1.0f, .70f)); Shader.SetGlobalVector("_TPFog", m == MapId.Alpine ? new Vector4(.0068f, .035f, 16, .90f) : jg ? new Vector4(.0125f, .05f, 12, .95f) : new Vector4(.0090f, .04f, 14, .92f)); Shader.SetGlobalVector("_TPWind", new Vector4(wind.x, wind.y, wind.z, .16f));
            Shader.SetGlobalVector("_TPGrade", m == MapId.Jungle ? new Vector4(.71f, .92f, .20f, 0) : m == MapId.Alpine ? new Vector4(.52f, 1.16f, .22f, 0) : new Vector4(.57f, 1.0f, .16f, 0));
            if (!vol) { vol = new GameObject("Grade").AddComponent<Volume>(); vol.transform.SetParent(transform, false); vol.isGlobal = true; vol.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>(); vol.sharedProfile.Add<Tonemapping>(); vol.sharedProfile.Add<Bloom>(); vol.sharedProfile.Add<ColorAdjustments>(); vol.sharedProfile.Add<Vignette>(); vol.sharedProfile.Add<WhiteBalance>(); }
            var p = vol.sharedProfile; p.TryGet(out Tonemapping tm); tm.mode.Override(TonemappingMode.ACES); p.TryGet(out Bloom bl); bl.threshold.Override(1.05f); bl.intensity.Override(.42f); bl.scatter.Override(.62f); bl.highQualityFiltering.Override(false); bl.downscale.Override(BloomDownscaleMode.Quarter); p.TryGet(out ColorAdjustments ca); ca.postExposure.Override(jg ? .42f : .22f); ca.contrast.Override(9); ca.saturation.Override(jg ? 6 : 10); p.TryGet(out Vignette vg); vg.intensity.Override(.23f); vg.smoothness.Override(.55f); p.TryGet(out WhiteBalance wb); wb.temperature.Override(jg ? 6 : -2);
        }
    }
}
