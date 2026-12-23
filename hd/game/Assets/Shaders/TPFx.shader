Shader "TP/Fx" {
  Properties { _MainTex ("Sprite", 2D) = "white" {} [HDR] _Color ("Tint", Color) = (1,1,1,1) [Enum(Alpha,10,Add,1)] _Dst ("Blend", Float) = 10 _Lit ("Lit", Range(0,1)) = 0 }
  SubShader { Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" } Blend SrcAlpha [_Dst] ZWrite Off Cull Off
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ TP_LOW
      #include "TP.hlsl"
      TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); CBUFFER_START(UnityPerMaterial) half4 _Color; half _Dst, _Lit; CBUFFER_END
      struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float3 wp : TEXCOORD1; };
      V vert(A i) { V o; o.wp = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.uv = i.uv; o.c = i.c; return o; }
      half4 frag(V i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color * i.c; t.rgb *= lerp(half3(1, 1, 1), TPAmbient(half3(0, 1, 0)) + _MainLightColor.rgb * .55, _Lit); half3 f = TPFogMix(t.rgb, i.wp); return half4(_Dst > 5 ? f : t.rgb, saturate(t.a)); }
      ENDHLSL } } }
