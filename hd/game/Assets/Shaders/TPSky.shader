Shader "TP/Sky" {
  Properties { [NoScaleOffset] _Cube ("Sky", Cube) = "grey" {} _Exp ("Exposure", Float) = 1 _Rot ("Rotation", Float) = 0 _Tint ("Tint", Color) = (1,1,1,1) _Hor ("Horizon haze", Range(0,1)) = .5 _Stars ("Stars", Range(0,1)) = 0 _Aurora ("Northern lights", Range(0,1)) = 0 }
  SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
    Pass { HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ TP_LOW
      #include "TP.hlsl"
      TEXTURECUBE(_Cube); SAMPLER(sampler_Cube); half4 _Cube_HDR, _Tint; half _Exp, _Hor, _Stars, _Aurora; float _Rot;
      half3 Night(float3 d) {
        float3 p = d * 88, f = frac(p) - .5; float h = hash31(floor(p) + 7.5); half3 o = step(.982, h) * smoothstep(.30, .05, length(f)) * frac(h * 713.7) * (.75 + .25 * sin(_Time.y * 3 + h * 9000)) * half3(1.5, 1.7, 2.1) * smoothstep(.02, .22, d.y);
        float2 q = d.xz / (max(d.y, 0) + .28); float t = _Time.y, a = q.x + sin(q.y * 1.3 + t * .11) * .45 + sin(q.y * 3.1 - t * .17) * .12, b = q.x - 1.5 + sin(q.y * 1.7 - t * .09) * .5; half fold = .62 + .38 * sin(q.y * 11 + a * 7 + t * .7); half w = (exp(-a * a * 5) + .6 * exp(-b * b * 7)) * fold * smoothstep(.03, .22, d.y) * smoothstep(1, .45, d.y);
        return o * _Stars + lerp(half3(.08, 1.05, .52), half3(.50, .28, 1.10), saturate(d.y * 1.5 - .12)) * (w * _Aurora * .75); }
#if defined(TP_LOW)
      // weak phones: turning and haze per corner, the pixel only reads the sky picture
      struct V { float4 cs : SV_POSITION; float3 q : TEXCOORD0; half4 haze : TEXCOORD1; half3 d : TEXCOORD2; };
      V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); float3 d = normalize(p.xyz); float s, c; sincos(_Rot * .0174533, s, c); o.q = float3(d.x * c - d.z * s, d.y, d.x * s + d.z * c); o.d = d; half sun = pow(saturate(dot(d, _MainLightPosition.xyz)), 6); o.haze = half4(lerp(_TPFogCol.rgb, _TPFogSun.rgb, sun), _Hor * exp(-max(0, d.y) * 7)); return o; }
      half4 frag(V i) : SV_Target { half3 k = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_Cube, sampler_Cube, float3(i.q.x, abs(i.q.y) + .004, i.q.z), 0), _Cube_HDR) * _Exp * _Tint.rgb; if (_Stars > 0) k += Night(normalize(i.d)); k = lerp(k, i.haze.rgb, i.haze.a); float b = saturate(dot(normalize((float3)i.d), (float3)_MainLightPosition.xyz) * 200 - 198.6); /* per pixel, or the sun gets corners */ return half4(TPTone(min(k, 12) + b * b * _MainLightColor.rgb * 2), 1); }
#else
      struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; }; V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
      half4 frag(V i) : SV_Target { float3 d = normalize(i.d); float s, c; sincos(_Rot * .0174533, s, c); float3 q = float3(d.x * c - d.z * s, abs(d.y) * .995 + .004, d.x * s + d.z * c); half3 k = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_Cube, sampler_Cube, q, 0), _Cube_HDR) * _Exp * _Tint.rgb; half sun = pow(saturate(dot(d, _MainLightPosition.xyz)), 6); if (_Stars > 0) k += Night(d); k = lerp(k, lerp(_TPFogCol.rgb, _TPFogSun.rgb, sun), _Hor * exp(-max(0, d.y) * 7)); k += pow(saturate(dot(d, _MainLightPosition.xyz)), 900) * _MainLightColor.rgb * 3;
        return half4(min(k, 12), 1); }
#endif
      ENDHLSL } } }
