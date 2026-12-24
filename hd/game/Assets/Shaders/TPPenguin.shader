Shader "TP/Penguin" {
  Properties { _MainTex ("Colour", 2D) = "white" {} [Normal] _Bump ("Normal", 2D) = "bump" {} _Mask ("Metal, light, fur, smooth", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _VTint ("Use vertex tint", Range(0,1)) = 0 _BumpK ("Normal strength", Range(0,3)) = 1
    _Layer ("Fur layer 0-1", Range(0,1)) = 0 _FurLen ("Fur length", Range(0,.05)) = .014 _Dens ("Fur density", Float) = 150 _Rim ("Soft rim", Range(0,2)) = .5 _Aurora ("Aurora glow", Range(0,1)) = 0 _Wet ("Wet", Range(0,1)) = 0 _Flash ("Flash", Color) = (0,0,0,0) }
  SubShader { Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
    HLSLINCLUDE
    #pragma target 3.0
    #include "TP.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Bump); SAMPLER(sampler_Bump); TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
    CBUFFER_START(UnityPerMaterial) half4 _Color, _Flash; half _VTint, _BumpK, _Layer, _FurLen, _Rim, _Aurora, _Wet; float _Dens; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
    ENDHLSL
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ TP_LOW
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
      #pragma multi_compile_fragment _ _SHADOWS_SOFT
      struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : COLOR; };
      V vert(A i) { V o; o.wp = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c;
        if (_Layer > 0) { half m = SAMPLE_TEXTURE2D_LOD(_Mask, sampler_Mask, i.uv, 3).b * (1 - _Wet * .8); o.wp += (normalize(o.n) + float3(0, -.75, 0) * _Layer * _Layer + _TPWind.xyz * .5 * _Layer * _Layer) * (m * _FurLen * _Layer); }
        o.cs = TransformWorldToHClip(o.wp); return o; }
      half4 frag(V i) : SV_Target {
        half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv), m = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.uv); half3 N = normalize(i.n), V_ = normalize(_WorldSpaceCameraPos - i.wp);
        if (_Layer > 0) { float2 q = i.uv * _Dens * float2(2.4, 1.35), id = floor(q), f = frac(q) - .5; float h = frac(sin(dot(id, float2(12.9898, 78.233))) * 43758.5453); float r = length(f + (h - .5) * .3) * 2; clip(min((.55 + .45 * h) * 1.05 - _Layer - r * .55 * _Layer, m.b - .12)); }
#if !defined(TP_LOW)
        half3 nt = TPUnpack(SAMPLE_TEXTURE2D(_Bump, sampler_Bump, i.uv)); N = TPNormal(N, i.wp, i.uv, half3(nt.xy * _BumpK, nt.z));
#endif
        half3 alb = a.rgb * _Color.rgb * lerp(half3(1, 1, 1), i.c.rgb, _VTint); half dark = saturate(1 - dot(a.rgb, 1.1)) * (i.uv.x > .91 && i.uv.y < .10 ? 0 : 1); half3 em = 0;
        if (_Aurora > 0) { half w = sin(i.wp.y * 7 + _Time.y * 1.6 + i.wp.x * 3) * .5 + .5; half3 au = lerp(half3(.10, .95, .72), half3(.52, .22, 1), w); alb = lerp(alb, au * .12 + half3(.03, .02, .10), dark * _Aurora); em = au * dark * _Aurora * (.10 + .75 * pow(1 - saturate(dot(N, V_)), 2.2)); }
        TPSurf s; s.alb = alb * (_Layer > 0 ? .80 + .42 * _Layer : 1); s.N = N; s.V = V_; s.wp = i.wp; s.smooth = lerp(m.a * (_Layer > 0 ? .55 : 1), .86, _Wet * step(m.r, .5) * .8); s.metal = m.r; s.ao = m.g; s.wrap = .22; s.trans = 0; s.emit = em; half3 o = TPShade(s);
        half rim = pow(1 - saturate(dot(normalize(i.n), V_)), 3.2) * _Rim * (1 - m.r); o += rim * (TPAmbient(i.n) * .55 + _MainLightColor.rgb * .22 * saturate(dot(normalize(i.n), _MainLightPosition.xyz) + .35)) * (.25 + alb); o += (rim * .5 + .035) * (1 - m.r) * TPLamp(i.wp, i.n);
        o = lerp(o, _Flash.rgb, _Flash.a); return half4(TPFogMix(o, i.wp), 1); }
      ENDHLSL }
    Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
      HLSLPROGRAM
      #pragma vertex vs
      #pragma fragment fs
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
      float3 _LightDirection;
      float4 vs(A i) : SV_POSITION { if (_Layer > 0) return float4(2, 2, 2, 1); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection))); } half4 fs() : SV_Target { return 0; }
      ENDHLSL }
  } }
