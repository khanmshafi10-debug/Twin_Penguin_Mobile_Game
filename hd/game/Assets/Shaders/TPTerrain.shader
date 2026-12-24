Shader "TP/Terrain" {
  Properties { _A0 ("Ground", 2D) = "white" {} [Normal] _N0 ("Ground N", 2D) = "bump" {} _A1 ("Path", 2D) = "white" {} [Normal] _N1 ("Path N", 2D) = "bump" {} _A2 ("Rock", 2D) = "white" {} [Normal] _N2 ("Rock N", 2D) = "bump" {}
    _T ("Tiling ground/path/rock", Vector) = (.3,.35,.14,0) _C0 ("Ground tint", Color) = (1,1,1,1) _C1 ("Path tint", Color) = (1,1,1,1) _C2 ("Rock tint", Color) = (1,1,1,1) _Snow ("Snow on rock", Range(0,1)) = 0 _Groom ("Groomed tracks", Range(0,1)) = 0 _Glint ("Glints", Range(0,2)) = 0 _Smooth ("Smoothness", Range(0,1)) = .5 }
  SubShader { Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
    HLSLINCLUDE
    #include "TP.hlsl"
    TEXTURE2D(_A0); SAMPLER(sampler_A0); TEXTURE2D(_N0); SAMPLER(sampler_N0); TEXTURE2D(_A1); TEXTURE2D(_N1); TEXTURE2D(_A2); TEXTURE2D(_N2);
    CBUFFER_START(UnityPerMaterial) float4 _T; half4 _C0, _C1, _C2; half _Snow, _Groom, _Glint, _Smooth; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
    ENDHLSL
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ TP_LOW
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
      #pragma multi_compile_fragment _ _SHADOWS_SOFT
      #if defined(TP_LOW)
      struct V { float4 cs : SV_POSITION; float2 u0 : TEXCOORD0; float2 u1 : TEXCOORD1; float2 u2 : TEXCOORD2; half4 c : TEXCOORD3; half4 lt : TEXCOORD4; half4 amb : TEXCOORD5; half4 fog : TEXCOORD6;
#if defined(TP_LOWSHADOW)
        float3 sc : TEXCOORD7;
#endif
      };
      V vert(A i) { V o; float3 wp = TransformObjectToWorld(i.p.xyz); half3 N = normalize(TransformObjectToWorldNormal(i.n)), L = _MainLightPosition.xyz; half wrap = _Glint > 0 ? .35 * (1 - i.c.g) : 0;
        o.u0 = i.uv * _T.x; o.u1 = i.uv * _T.y; o.u2 = (i.uv + float2(0, wp.y)) * _T.z; o.c = half4(i.c.rgb, (1 - i.c.b) * i.c.a * i.c.a); o.amb = half4((TPAmbient(N) + TPLamp(wp, N) * .30) * i.c.a, N.y); o.fog = TPFogCorner(wp);
        o.lt = half4(saturate((dot(N, L) + wrap) / (1 + wrap)), dot(L, TransformObjectToWorldDir(float3(1, 0, 0))), dot(L, TransformObjectToWorldDir(float3(0, 0, 1))), 0); // sun strength, and its slant across and along the path for the ground relief
#if defined(TP_LOWSHADOW)
        o.sc = TransformWorldToShadowCoord(wp).xyz; o.lt.a = TPShadowFar(wp);
#endif
        o.cs = TransformWorldToHClip(TPSink(wp)); return o; }
      half4 frag(V i) : SV_Target {
        half4 a0 = SAMPLE_TEXTURE2D(_A0, sampler_A0, i.u0), a1 = SAMPLE_TEXTURE2D(_A1, sampler_A0, i.u1), a2 = SAMPLE_TEXTURE2D(_A2, sampler_A0, i.u2); half mac = SAMPLE_TEXTURE2D(_A0, sampler_A0, i.u0 * .13).g; half2 nt = TPUnpack(SAMPLE_TEXTURE2D(_N1, sampler_A0, i.u1)).xy;
        a0.rgb *= _C0.rgb * (.72 + .56 * mac); a1.rgb *= _C1.rgb * (.85 + .3 * mac); a2.rgb *= _C2.rgb * (.58 + .95 * a2.g);
        half hp = dot(a1.rgb, .33), hr = dot(a2.rgb, .33), hg = dot(a0.rgb, .33), wp_ = saturate(i.c.r * 1.6 - .3 + (hp - hg) * .8), wr = saturate(i.c.g * 1.8 - .4 + (hr - .35) * .9), sn = _Snow * smoothstep(.55, .80, i.amb.a + (a2.g - .4) * .4);
        half3 c = lerp(lerp(a0.rgb, a1.rgb, wp_), lerp(a2.rgb, a0.rgb, sn), wr); half snowy = _Glint > 0 ? 1 - wr * (1 - sn) : 0; half gl = _Groom * wp_ * saturate(1 - i.cs.w / 26); half gc = gl > .01 ? cos(i.u0.x * (52.0 / _T.x)) * gl : 0;
        half3 dir = _MainLightColor.rgb * (max(i.lt.x + dot(nt + half2(gc * .42, 0), i.lt.yz) * (1 - wr), 0) * i.c.b), glow = _TPGlow.rgb * i.c.a;
#if defined(TP_LOWSHADOW)
        dir *= TPShadow(i.sc, i.lt.a); half3 o = c * (dir + i.amb.rgb + glow);
#else
        // without real shadows: soft blue drifts and groomed lines are painted instead
        half3 o = c * (dir + i.amb.rgb + glow); o *= lerp(half3(1, 1, 1), half3(.54, .60, .68) * lerp(half3(.44, .58, .82), half3(1, 1, 1), smoothstep(.34, .58, mac)) * (1 - .12 * gl - .12 * gc), snowy);
#endif
        return half4(TPFogPixel(o, i.fog), 1); }
#else
      struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : COLOR; };
      V vert(A i) { V o; o.wp = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; return o; }
      half4 frag(V i) : SV_Target {
        half3 N = normalize(i.n); float2 u0 = i.uv * _T.x, u1 = i.uv * _T.y, u2 = (i.uv + float2(0, i.wp.y)) * _T.z; TPFade(i.cs, i.wp); float dist = distance(i.wp, _WorldSpaceCameraPos);
        half4 a0 = SAMPLE_TEXTURE2D(_A0, sampler_A0, u0), a1 = SAMPLE_TEXTURE2D(_A1, sampler_A0, u1), a2 = SAMPLE_TEXTURE2D(_A2, sampler_A0, u2);
        half mac = SAMPLE_TEXTURE2D(_A0, sampler_A0, i.uv * _T.x * .13).g; a0.rgb *= _C0.rgb * (.72 + .56 * mac); a1.rgb *= _C1.rgb * (.85 + .3 * mac); a2.rgb *= _C2.rgb * (.6 + .8 * SAMPLE_TEXTURE2D(_A2, sampler_A0, u2 * .23).g);
        half hp = dot(a1.rgb, .33), hr = dot(a2.rgb, .33), hg = dot(a0.rgb, .33); a2.rgb *= .78 + .44 * SAMPLE_TEXTURE2D(_A2, sampler_A0, u2 * .061).g / .5; half wp_ = saturate((i.c.r * 1.6 - .3 + (hp - hg) * .8)), wr = saturate((i.c.g * 1.8 - .4 + (hr - .35) * .9));
        half3 nt = half3(0, 0, 1);
        half3 n0 = TPUnpack(SAMPLE_TEXTURE2D(_N0, sampler_A0, u0)), n1 = TPUnpack(SAMPLE_TEXTURE2D(_N1, sampler_A0, u1)), n2 = TPUnpack(SAMPLE_TEXTURE2D(_N2, sampler_A0, u2)); half3 nr = TPNormal(N, i.wp, u2, half3(n2.xy * 1.5, n2.z));
        half sn = _Snow * smoothstep(.56, .86, nr.y + (a2.g - .4) * .35 + (mac - .5) * .3); nt = lerp(n0, n1, wp_);
        float gx = i.uv.x * 52.0; half gr = _Groom * wp_ * saturate(1 - dist / 26) ; nt.x += cos(gx) * .42 * gr; nt = normalize(nt); half3 Nw = TPNormal(N, i.wp, i.uv, nt); Nw = normalize(lerp(Nw, nr, wr * (1 - sn * .8)));
        half4 c = lerp(a0, a1, wp_); half4 rk = lerp(a2, half4(a0.rgb, a0.a), sn); c = lerp(c, rk, wr); half snowy = _Glint > 0 ? 1 - wr * (1 - sn) : 0;
        TPSurf s; s.alb = c.rgb; s.N = Nw; s.V = normalize(_WorldSpaceCameraPos - i.wp); s.wp = i.wp; s.smooth = saturate(c.a * _Smooth); s.metal = 0; s.ao = i.c.a; s.wrap = snowy * .35; s.trans = snowy * half3(.05, .10, .16) * .6; s.emit = c.rgb * _TPGlow.rgb * ((1 - i.c.b) * i.c.a * i.c.a); tp_sun = i.c.b; tp_lamp = .30; half3 o = TPShade(s);
        if (_Glint > 0) { float3 gp = floor(i.wp * 95); float h = hash31(gp); half3 gn = normalize(half3(frac(h * 91.7), frac(h * 47.3), frac(h * 13.1)) * 2 - 1); half g = pow(saturate(dot(gn, normalize(s.V + _MainLightPosition.xyz))), 220) * step(.72, h) * saturate(1 - dist / 22); o += g * 9 * _Glint * snowy * _MainLightColor.rgb * i.c.a * i.c.b; }
        return half4(TPFogMix(o, i.wp), 1); }
#endif
      ENDHLSL }
    Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
      HLSLPROGRAM
      #pragma vertex vd
      #pragma fragment fd
      float4 vd(A i) : SV_POSITION { return TransformObjectToHClip(i.p.xyz); } half4 fd() : SV_Target { return 0; }
      ENDHLSL }
    Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
      HLSLPROGRAM
      #pragma vertex vs
      #pragma fragment fs
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
      float3 _LightDirection;
      float4 vs(A i) : SV_POSITION { float3 w = TransformObjectToWorld(i.p.xyz); float4 c = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection)); return ApplyShadowClamping(c); } half4 fs() : SV_Target { return 0; }
      ENDHLSL }
  } }
