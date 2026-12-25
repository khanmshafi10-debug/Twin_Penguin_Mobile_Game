Shader "TP/Water" {
  Properties { [Normal] _Bump ("Ripples", 2D) = "bump" {} _Foam ("Foam noise", 2D) = "white" {} _Deep ("Deep", Color) = (.01,.10,.14,1) _Shal ("Shallow", Color) = (.10,.42,.46,1) _Flow ("Flow", Float) = .5 }
  SubShader { Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ TP_LOW
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
      #include "TP.hlsl"
      TEXTURE2D(_Bump); SAMPLER(sampler_Bump); TEXTURE2D(_Foam); CBUFFER_START(UnityPerMaterial) half4 _Deep, _Shal; float _Flow; CBUFFER_END
      struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float2 uv : TEXCOORD1; half4 c : COLOR; };
      V vert(A i) { V o; o.wp = TransformObjectToWorld(i.p.xyz); o.wp.y += (sin(_Time.y * 1.7 + i.uv.y * .8) + sin(_Time.y * 2.3 + i.uv.x * 1.1)) * .035; o.cs = TransformWorldToHClip(o.wp);
#if defined(TP_LOW)
        o.cs = TransformWorldToHClip(TPSink(o.wp));
#endif
        o.uv = i.uv; o.c = i.c; return o; }
      half4 frag(V i) : SV_Target { float t = _Time.y * _Flow; half3 n1 = TPUnpack(SAMPLE_TEXTURE2D(_Bump, sampler_Bump, i.uv * .075 + float2(t * .03, t * .09))), n2 = TPUnpack(SAMPLE_TEXTURE2D(_Bump, sampler_Bump, i.uv * .19 + float2(-t * .05, t * .07))); half rk = lerp(.32, .09, saturate((distance(_WorldSpaceCameraPos, i.wp) - 8) * .016)); /* calmer far away: small ripples would flicker */ half3 N = normalize(half3((n1.x + n2.x) * rk, 1, (n1.y + n2.y) * rk)); half3 V_ = normalize(_WorldSpaceCameraPos - i.wp);
        half fr = .04 + .80 * pow(1 - saturate(dot(N, V_)), 3.2); half d = i.c.r; half3 body = lerp(_Shal.rgb, _Deep.rgb, d); half sh = 1;
#if !defined(TP_LOW)
        sh = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.wp)); half3 rv = reflect(-V_, N); rv.y = abs(rv.y) + .06; half3 rf = lerp(GlossyEnvironmentReflection(normalize(rv), .10, 1), _TPFogCol.rgb, .35);
#else
        half3 rf = _TPFogCol.rgb;
#endif
        half3 c = body * (TPAmbient(half3(0, 1, 0)) + _MainLightColor.rgb * sh * .55); c = lerp(c, rf, fr); c += pow(saturate(dot(reflect(-V_, N), _MainLightPosition.xyz)), 260) * _MainLightColor.rgb * sh * 3; half f = SAMPLE_TEXTURE2D(_Foam, sampler_Bump, i.uv * .22 + float2(0, t * .13)).g * .6 + SAMPLE_TEXTURE2D(_Foam, sampler_Bump, i.uv * .51 + n1.xy * .05).g * .5; half fo = smoothstep(.70, .95, f + (1 - max(d, i.c.g)) * .62 - .12) * .85; c = lerp(c, half3(.86, .93, .96) * (TPAmbient(half3(0, 1, 0)) + _MainLightColor.rgb * sh * .6), fo);
        return half4(TPFogMix(c, i.wp), saturate(.72 + d * .26 + fo + fr) * i.c.a); }
      ENDHLSL }
  } }
