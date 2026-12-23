Shader "TP/Ice" {
  Properties { _MainTex ("Cracks", 2D) = "white" {} _Deep ("Deep", Color) = (.03,.18,.30,1) _Lit ("Lit", Color) = (.55,.85,1,1) _Glow ("Glow", Range(0,3)) = .4 _Tile ("Tile", Float) = .5 }
  SubShader { Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
    HLSLINCLUDE
    #pragma target 3.0
    #pragma multi_compile_instancing
    #include "TP.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); CBUFFER_START(UnityPerMaterial) half4 _Deep, _Lit; half _Glow; float _Tile; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
    ENDHLSL
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ TP_LOW
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
      struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; half3 n : TEXCOORD1; float3 op : TEXCOORD2; };
      V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.wp = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.wp);
#if defined(TP_LOW)
        o.cs = TransformWorldToHClip(TPSink(o.wp));
#endif
        o.n = TransformObjectToWorldNormal(i.n); o.op = i.p.xyz; return o; }
      half4 frag(V i) : SV_Target { half3 N = normalize(i.n), V_ = normalize(_WorldSpaceCameraPos - i.wp); float2 b = float2(i.op.x + i.op.z * .7, i.op.y) * _Tile; float2 par = V_.xz * .16; half c0 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, b).g, c1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, b * 1.6 + par).g, c2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, b * .7 + par * 2).g;
        half cr = smoothstep(.45, .75, c1) * .6 + smoothstep(.5, .8, c2) * .4; half fr = pow(1 - saturate(dot(N, V_)), 2.5); half3 alb = lerp(_Deep.rgb, _Lit.rgb, saturate(cr * .55 + fr * .55 + (c0 - .4) * .35)); TPSurf s; s.alb = alb; s.N = normalize(N + (c0 - .45) * .18); s.V = V_; s.wp = i.wp; s.smooth = .90; s.metal = 0; s.ao = 1; s.wrap = .6; s.trans = _Lit.rgb * .55; s.emit = _Lit.rgb * _Glow * (.05 + .14 * cr); return half4(TPFogMix(TPShade(s), i.wp), 1); }
      ENDHLSL }
    Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
      HLSLPROGRAM
      #pragma vertex vs
      #pragma fragment fs
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
      float3 _LightDirection;
      float4 vs(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection))); } half4 fs() : SV_Target { return 0; }
      ENDHLSL }
  } }
