#ifndef TP_INCLUDED
#define TP_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// set once per frame by Atmosphere.cs
half4 _TPFogCol, _TPFogSun; float4 _TPFog;   // x density, y height falloff, z start, w max
half4 _TPAmbSky, _TPAmbGround, _TPGlow; float4 _TPWind; // _TPGlow: light of the crystals and mushrooms on cave walls
static half tp_sun = 1; // the ground sets this to 0 where no sunlight can reach
float _TPFar; float4 _TPLamp; half4 _TPLampCol; // the lantern that goes along with the penguins at night and in caves: place, strength
static half tp_lamp = 1; // the ground takes less of it, so obstacles stand out
half3 TPLamp(float3 wp, half3 N) { float3 d = _TPLamp.xyz - wp; float q = dot(d, d); half f = saturate(1 - q * .00042); return _TPLampCol.rgb * (_TPLamp.w * f * f * saturate(dot(N, (half3)(d * rsqrt(max(q, .01)))) * .65 + .35)); }
half4 _TPGrade; // exposure, colour strength, contrast, red towards orange (as the film look does): weak phones get the same film look as strong ones, without the full-screen steps
half3 TPTone(half3 c) { c.g += c.r * _TPGrade.w; c *= _TPGrade.x; c = saturate((c * (2.51 * c + .03)) / (c * (2.43 * c + .59) + .14)); c = lerp(c, c * c * (3 - 2 * c), _TPGrade.z); return lerp(dot(c, half3(.2126, .7152, .0722)).xxx, c, _TPGrade.y); }
half3 TPFogMix(half3 c, float3 wp)
{
    float3 d = wp - _WorldSpaceCameraPos; float l = length(d); half3 v = d / max(l, .001);
    half f = 1 - exp(-max(0, l - _TPFog.z) * _TPFog.x * (.35 + .65 * exp(-max(0, wp.y - _WorldSpaceCameraPos.y + 6) * _TPFog.y)));
    half s = pow(saturate(dot(v, _MainLightPosition.xyz)), 6); c = lerp(c, lerp(_TPFogCol.rgb, _TPFogSun.rgb, s), max(min(f, _TPFog.w), l < 400 ? smoothstep(_TPFar - 110, _TPFar - 8, l) : 0));
#if defined(TP_LOW)
    c = TPTone(c);
#endif
    return c;
}
half3 TPNormal(half3 N, float3 wp, float2 uv, half3 n)
{
    float3 p1 = ddx(wp), p2 = ddy(wp); float2 u1 = ddx(uv), u2 = ddy(uv); float3 a = cross(p2, N), b = cross(N, p1); float3 T = a * u1.x + b * u2.x, B = a * u1.y + b * u2.y;
    float k = sign(dot(p1, a)) * rsqrt(max(max(dot(T, T), dot(B, B)), 1e-20)); return normalize(T * (n.x * k) + B * (n.y * k) + N * n.z);
}
half3 TPUnpack(half4 t) { half3 n = UnpackNormal(t); return n; }
struct TPSurf { half3 alb; half3 N; half3 V; float3 wp; half smooth; half metal; half ao; half wrap; half3 trans; half3 emit; };
half3 TPAmbient(half3 N) { return SampleSH(N); }
half3 TPShade(TPSurf s)
{
#if defined(TP_LOW) && !defined(_MAIN_LIGHT_SHADOWS)
    Light L = GetMainLight();
#else
    Light L = GetMainLight(TransformWorldToShadowCoord(s.wp), s.wp, half4(1, 1, 1, 1));
#endif
    half sh = L.shadowAttenuation, nl = dot(s.N, L.direction), d = saturate((nl + s.wrap) / (1 + s.wrap)); half3 dif = s.alb * (1 - s.metal), F0 = lerp(.04, s.alb, s.metal), rad = L.color * (sh * tp_sun);
    half3 c = dif * (rad * d + (TPAmbient(s.N) + TPLamp(s.wp, s.N) * tp_lamp) * s.ao); c += s.trans * rad * pow(saturate(dot(-s.V, normalize(L.direction + s.N * .35))), 3);
    half r = 1 - s.smooth, r2 = max(r * r, .004), nv = saturate(dot(s.N, s.V)); half3 H = normalize(L.direction + s.V); half nh = saturate(dot(s.N, H)), lh = saturate(dot(L.direction, H)), q = nh * nh * (r2 * r2 - 1) + 1.0001;
    c += min(r2 * r2 / (q * q * max(.1, lh * lh) * (r2 * 4 + 2)), 24) * F0 * rad * saturate(nl);
    half fr = pow(1 - nv, 5); half3 F = F0 + (max(s.smooth, F0) - F0) * fr;
#if defined(TP_LOW)
    c += _TPFogCol.rgb * F * s.ao * s.smooth * .6;
#else
    c += GlossyEnvironmentReflection(reflect(-s.V, s.N), r, 1) * F * s.ao;
#endif
    return c + s.emit;
}
float3 TPWindMove(float3 wp, half w) { float t = _Time.y; float g = sin(t * 1.1 + wp.x * .09 + wp.z * .07) * .6 + .4; return wp + (_TPWind.xyz * g + float3(sin(t * 3.1 + wp.z * 1.7), sin(t * 3.7 + wp.x * 1.3) * .6, cos(t * 2.9 + wp.x * 1.9)) * .07) * w * _TPWind.w; }
float4 _TPHero; // on the island the camera moves freely: leaves right in front of it, and leaves that would hide the penguin, get out of the way
half TPClose(float3 wp)
{
    if (_TPFar < 1000) return 1; float3 a = wp - _WorldSpaceCameraPos, h = _TPHero.xyz - _WorldSpaceCameraPos; float far = max(length(h), .01); h /= far; float t = dot(a, h);
    return min(smoothstep(.8, 3.4, length(a)), max(smoothstep(.40, 1.30, length(a - h * t)), smoothstep(far - 1.0, far - .3, t)));
}
// ferns are solid leaves without cut-out: a whole plant shrinks into the ground when the camera comes into it, or when it stands between camera and penguin. Per corner, so it costs no pixels
float3 TPAside(float3 w)
{
    if (_TPFar < 1000) return w; float3 o = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); float r = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
    float3 a = o + float3(0, .17 * r, 0) - _WorldSpaceCameraPos, h = _TPHero.xyz - _WorldSpaceCameraPos; float far = max(length(h), .01); h /= far; float t = dot(a, h);
    float side = max(smoothstep(.25 * r, .55 * r + .2, length(a - h * t)), max(smoothstep(far - .9, far - .3, t), step(t, 0)));
    return lerp(o, w, min(smoothstep(.40 * r + .15, .75 * r + .9, length(a)), side));
}
void TPFade(float4 cs, float3 wp) { float l = distance(wp, _WorldSpaceCameraPos); if (l < 400) clip(1 - smoothstep(_TPFar - 70, _TPFar - 4, l) - frac(52.9829189 * frac(dot(cs.xy, float2(.06711056, .00583715)))) - .002); }
#if defined(TP_LOW)
// Weak phones: light, fog and the far edge are worked out per corner, the pixel only mixes textures. No clip(), so hidden pixels are never shaded.
half4 TPFogCorner(float3 wp)
{
    float3 d = wp - _WorldSpaceCameraPos; float l = length(d); half3 v = d / max(l, .001);
    half f = 1 - exp(-max(0, l - _TPFog.z) * _TPFog.x * (.35 + .65 * exp(-max(0, wp.y - _WorldSpaceCameraPos.y + 6) * _TPFog.y)));
    half s = pow(saturate(dot(v, _MainLightPosition.xyz)), 6); return half4(lerp(_TPFogCol.rgb, _TPFogSun.rgb, s), max(min(f, _TPFog.w), l < 400 ? smoothstep(_TPFar - 110, _TPFar - 8, l) : 0));
}
half3 TPFogPixel(half3 c, half4 fog) { return TPTone(lerp(c, fog.rgb, fog.a)); }
// the far end sinks out of sight behind full fog instead of being dithered away
float3 TPSink(float3 wp) { float l = distance(wp, _WorldSpaceCameraPos), k = saturate((l - (_TPFar - 70)) / 64); wp.y -= l < 400 ? k * k * 34 : 0; return wp; }
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
#define TP_LOWSHADOW 1
half TPShadow(float3 sc, half far) { half s = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, sc); return max(s, far); }
half TPShadowFar(float3 wp) { return GetMainLightShadowFade(wp); }
#endif
#endif
float hash31(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
#endif
