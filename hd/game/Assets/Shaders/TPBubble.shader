Shader "TP/Bubble" {
  Properties { [HDR] _Color ("Glow", Color) = (.45,1.5,2.4,1) _Pow ("Edge", Float) = 2.6 }
  SubShader { Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" } Blend One One ZWrite Off Cull Back
    Pass { Tags { "LightMode"="UniversalForward" }
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "TP.hlsl"
      CBUFFER_START(UnityPerMaterial) half4 _Color; float _Pow; CBUFFER_END
      struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; float3 wp : TEXCOORD1; float3 op : TEXCOORD2; };
      V vert(float4 p : POSITION, float3 n : NORMAL) { V o; o.wp = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(n); o.op = p.xyz; return o; }
      half4 frag(V i) : SV_Target { half nv = saturate(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.wp))); half e = pow(1 - nv, _Pow); half w = sin(i.op.y * 26 - _Time.y * 5 + sin(i.op.x * 14 + _Time.y * 2) * 1.5) * .5 + .5; return half4(_Color.rgb * (e * (.7 + .3 * w) + .05 * w), 1); }
      ENDHLSL } } }
