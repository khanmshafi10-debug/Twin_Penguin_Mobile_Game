Shader "TP/Prop" {
  Properties { _MainTex ("Colour + smoothness/alpha", 2D) = "white" {} [Normal] _Bump ("Normal", 2D) = "bump" {} _Color ("Tint", Color) = (1,1,1,1) _Tile ("Tiling", Float) = 1 _Smooth ("Smoothness", Range(0,1.5)) = .8 _Metal ("Metal", Range(0,1)) = 0 _BumpK ("Normal strength", Range(0,3)) = 1
    _Snow ("Snow cover", Range(0,1.2)) = 0 _Wind ("Wind", Range(0,2)) = 0 _Trans ("Light through leaves", Range(0,3)) = 0 _Hue ("Colour variety", Range(0,1)) = 0 _Moss ("Moss", Range(0,1)) = 0 [HDR] _Emit ("Glow", Color) = (0,0,0,0) _Cut ("Cut-out", Range(0,1)) = 0 [Enum(Off,0,Back,2)] _Cull ("Cull", Float) = 2 [Toggle(TP_CUTOUT)] _UseCut ("Use cut-out", Float) = 0 }
  SubShader { Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" } Cull [_Cull]
    HLSLINCLUDE
    #pragma target 3.0
    #pragma multi_compile_instancing
    #pragma shader_feature_local TP_CUTOUT
    #include "TP.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Bump); SAMPLER(sampler_Bump);
    CBUFFER_START(UnityPerMaterial) half4 _Color, _Emit; float _Tile; half _Smooth, _Metal, _BumpK, _Snow, _Wind, _Trans, _Hue, _Moss, _Cut, _Cull, _UseCut; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
#if defined(TP_LOW)
    struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 k : TEXCOORD1; half4 lt : TEXCOORD2; half4 amb : TEXCOORD3; half4 fog : TEXCOORD4; // k: corner shade, leaf depth, colour variety, how flat
#if defined(TP_METAL)
      float3 wp : TEXCOORD5; half3 n : TEXCOORD6;
#endif
#if defined(TP_LOWSHADOW) && !defined(TP_CUTOUT)
      float3 sc : TEXCOORD7;
#endif
    };
#else
    struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : COLOR; half h : TEXCOORD3; };
#endif
    float3 Pos(A i) { float3 w = TransformObjectToWorld(i.p.xyz); if (_Trans > 0 && _Cut <= 0) w = TPAside(w); if (_Wind > 0) w = TPWindMove(w, i.c.r * _Wind); return w; }
    ENDHLSL
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ TP_LOW
      #pragma shader_feature_local TP_METAL
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
      #pragma multi_compile_fragment _ _SHADOWS_SOFT
#if defined(TP_LOW)
      V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); float3 wp = Pos(i); o.uv = i.uv * _Tile; float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
        half3 N = normalize(TransformObjectToWorldNormal(i.n)), L = _MainLightPosition.xyz, v = normalize(_WorldSpaceCameraPos - wp); half wrap = _Trans > 0 ? .45 : .12, all = 1 - (1 - i.c.g) * .35, fr = 1 - saturate(dot(N, v)); o.k = half4(i.c.g, i.c.b, frac(dot(org, float3(.713, .317, .519))), N.y);
        o.lt = half4(saturate((dot(N, L) + wrap) / (1 + wrap)) * all, _Trans * pow(saturate(dot(-v, normalize(L + N * .35))), 3) * i.c.g * all, 0, all); o.amb = half4((TPAmbient(N) + TPLamp(wp, N)) * i.c.g * all, fr * fr * fr * fr * fr * i.c.g * .30); o.fog = TPFogCorner(wp);
#if defined(TP_METAL)
        o.wp = wp; o.n = N;
#endif
#if defined(TP_LOWSHADOW)
        o.lt.z = TPShadowFar(wp);
#if !defined(TP_CUTOUT)
        o.sc = TransformWorldToShadowCoord(wp + N * .05).xyz;
#endif
#endif
#if defined(TP_CUTOUT)
        // leaves: light, tint and snow are worked out here, so a leaf pixel costs one texture read and a few sums
#if defined(TP_LOWSHADOW)
        o.lt.xy *= .82; // leaves shade each other
#endif
        half3 tint = _Color.rgb * lerp(half3(1, 1, 1), lerp(half3(.62, .78, .62), half3(1.35, 1.18, .72), o.k.z * .7 + o.k.y * .3), _Hue); half lo = .40 - max(0, _Snow - 1), sv = (N.y - .15 + (o.k.x - .6) * .25 - lo) / (.72 - lo); half3 li = _MainLightColor.rgb * o.lt.x + o.amb.rgb;
        half snowy = saturate(_Snow) * lerp(.55, 1, o.k.y); o.lt = half4(tint * (li + _MainLightColor.rgb * o.lt.y * half3(1.1, 1.25, .5)), sv); o.amb = half4(half3(.84, .88, .94) * li, snowy); o.k.x = TPClose(wp);
#endif
        o.cs = TransformWorldToHClip(TPSink(wp)); return o; }
      half4 frag(V i) : SV_Target {
        half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
#if defined(TP_CUTOUT)
        clip(a.a * i.k.x - _Cut); half sn = saturate(i.lt.w + a.g * 1.4) * i.amb.w * saturate(dot(a.rgb, half3(1.66, 2.77, 1.11)));
        return half4(TPFogPixel(lerp(a.rgb * i.lt.rgb, i.amb.rgb, sn), i.fog), 1); }
#else
        half ny = i.k.w; half3 alb = a.rgb * _Color.rgb; alb *= lerp(half3(1, 1, 1), lerp(half3(.62, .78, .62), half3(1.35, 1.18, .72), i.k.z * .7 + i.k.y * .3), _Hue);
        half ms = _Moss * smoothstep(.25, .85, ny + (a.g - .4) * .9); alb = lerp(alb, half3(.105, .165, .035) * (.55 + a.g * 1.6), ms);
        half sn = saturate(_Snow) * smoothstep(.66 - max(0, _Snow - 1), .93, ny + (a.g - .3) * .3 + (i.k.x - .7) * .55); // only truly flat tops: thin snow lines flicker on small screens
        alb = lerp(alb, half3(.84, .88, .94), sn); half sh = 1;
#if defined(TP_LOWSHADOW)
        sh = TPShadow(i.sc, i.lt.z);
#endif
#if defined(TP_METAL)
        TPSurf s; s.alb = alb; s.N = normalize(i.n); s.V = normalize(_WorldSpaceCameraPos - i.wp); s.wp = i.wp; s.smooth = lerp(saturate(a.a * _Smooth), .35, sn); s.metal = _Metal * (1 - sn); s.ao = i.k.x; s.wrap = 0; s.trans = 0; s.emit = 0; half3 o = TPShade(s) * i.lt.w;
#else
        half3 o = alb * (_MainLightColor.rgb * sh * (i.lt.x + i.lt.y * half3(1.1, 1.25, .5) * (1 - sn)) + i.amb.rgb) + _TPFogCol.rgb * (i.amb.a * saturate(a.a * _Smooth));
#endif
        return half4(TPFogPixel(o + _Emit.rgb * a.rgb, i.fog), 1); }
#endif
#else
      V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.wp = Pos(i); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv * _Tile; o.c = i.c; float3 org = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); o.h = frac(dot(org, float3(.713, .317, .519))); return o; }
      half4 frag(V i, FRONT_FACE_TYPE ff : FRONT_FACE_SEMANTIC) : SV_Target {
        TPFade(i.cs, i.wp); half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
#if defined(TP_CUTOUT)
        clip(a.a * TPClose(i.wp) - _Cut); a.a = .28;
#endif
        half3 N = normalize(i.n); half3 G = N; half3 V_ = normalize(_WorldSpaceCameraPos - i.wp);
#if !defined(TP_CUTOUT)
        N *= IS_FRONT_VFACE(ff, 1, -1);
#endif
        half4 bt = SAMPLE_TEXTURE2D(_Bump, sampler_Bump, i.uv); half3 nt = TPUnpack(bt); N = _BumpK > 0 ? TPNormal(N, i.wp, i.uv, half3(nt.xy * _BumpK, nt.z)) : N;
        half3 alb = a.rgb * _Color.rgb; alb = lerp(alb, alb * lerp(half3(.62, .78, .62), half3(1.35, 1.18, .72), i.h * .7 + i.c.b * .3), _Hue);
        half ms = _Moss * smoothstep(.25, .85, N.y + (a.g - .4) * .9); alb = lerp(alb, half3(.105, .165, .035) * (.55 + a.g * 1.6), ms); half sm = saturate(a.a * _Smooth) * (1 - ms * .7);
        half dt = 1;
#if defined(TP_CUTOUT)
        dt = lerp(.12, 1, smoothstep(.02, .20, dot(a.rgb, half3(.3, .5, .2)))) * lerp(.55, 1, i.c.b);
#endif
        half sn = dt * saturate(_Snow) * smoothstep(.40 - max(0, _Snow - 1), .72, G.y * .55 + N.y * .45 + (a.g - .3) * .5 + (i.c.g - .6) * .25);
        alb = lerp(alb, half3(.84, .88, .94), sn); sm = lerp(sm, .35, sn);
        TPSurf s; s.alb = alb; s.N = N; s.V = V_; s.wp = i.wp; s.smooth = sm; s.metal = _Metal * (1 - sn); s.ao = i.c.g; s.wrap = _Trans > 0 ? .45 : sn * .35; s.trans = _Trans * alb * half3(1.1, 1.25, .5) * i.c.g * (1 - sn); s.emit = _Emit.rgb * a.rgb; half3 o = TPShade(s) * (1 - (1 - i.c.g) * .35);
        return half4(TPFogMix(o, i.wp), 1); }
#endif
      ENDHLSL }
    Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
      HLSLPROGRAM
      #pragma vertex vs
      #pragma fragment fs
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
      float3 _LightDirection; struct S { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
      S vs(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); float3 w = Pos(i); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection))); o.uv = i.uv * _Tile; return o; }
      half4 fs(S i) : SV_Target {
#if defined(TP_CUTOUT)
        clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cut);
#endif
        return 0; }
      ENDHLSL }
    Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
      HLSLPROGRAM
      #pragma vertex vs
      #pragma fragment fs
      struct S { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; }; S vs(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); o.wp = Pos(i); o.cs = TransformWorldToHClip(o.wp); o.uv = i.uv * _Tile; return o; }
      half4 fs(S i) : SV_Target {
#if defined(TP_CUTOUT)
        clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * TPClose(i.wp) - _Cut);
#endif
        return 0; }
      ENDHLSL }
  } }
