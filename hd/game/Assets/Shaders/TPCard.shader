// A far tree: one picture that always looks at the camera. The picture was taken in daylight, _Base is that light, so evening and night only need a factor.
Shader "TP/Card" {
  Properties { _MainTex ("Pictures", 2D) = "white" {} _Base ("Light in the picture", Color) = (1,1,1,1) _Scale ("Brightness", Float) = 2.5 }
  SubShader { Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" } Cull Off
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile_instancing
      #pragma multi_compile _ TP_LOW
      #include "TP.hlsl"
      TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); CBUFFER_START(UnityPerMaterial) float4 _Base; float _Scale; CBUFFER_END
      struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 l : TEXCOORD1;
#if defined(TP_LOW)
        half4 fog : TEXCOORD2;
#else
        float3 wp : TEXCOORD2;
#endif
      };
      V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); float4x4 M = UNITY_MATRIX_M; float3 org = float3(M._m03, M._m13, M._m23); float s = length(float3(M._m01, M._m11, M._m21)); float3 v = normalize(_WorldSpaceCameraPos - org), r = normalize(cross(float3(0, 1, 0), v) + float3(1e-4, 0, 0)), u = normalize(lerp(float3(0, 1, 0), cross(v, r), .45)); float3 wp = org + r * (i.p.x * s) + u * (i.p.y * s);
        half h = frac(dot(org, float3(.713, .317, .519))); half2 lv = normalize(v.xz + 1e-4), ls = normalize(_MainLightPosition.xz + 1e-4); o.l = (TPAmbient(half3(0, 1, 0)) * .7 + _MainLightColor.rgb * (.36 + .16 * dot(lv, ls))) / _Base.rgb * _Scale * (.86 + .28 * h); o.uv = i.uv; o.cs = TransformWorldToHClip(wp);
#if defined(TP_LOW)
        o.fog = TPFogCorner(wp);
#else
        o.wp = wp;
#endif
        return o; }
      half4 frag(V i) : SV_Target { half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(a.a - .42); half3 c = a.rgb * i.l;
#if defined(TP_LOW)
        return half4(TPFogPixel(c, i.fog), 1);
#else
        return half4(TPFogMix(c, i.wp), 1);
#endif
      }
      ENDHLSL } } }
