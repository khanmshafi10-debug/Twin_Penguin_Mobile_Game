// The ground of Penguin Island. Corner colour: r path, g rock, b snow, a shade. Textures lie flat over the world, so no uv is needed.
Shader "TP/Island" {
  Properties { _S ("Snow", 2D) = "white" {} [Normal] _SN ("Snow N", 2D) = "bump" {} _G ("Grass", 2D) = "white" {} [Normal] _GN ("Grass N", 2D) = "bump" {} _P ("Path", 2D) = "white" {} [Normal] _PN ("Path N", 2D) = "bump" {} _R ("Rock", 2D) = "white" {} [Normal] _RN ("Rock N", 2D) = "bump" {}
    _T ("Tiling snow/grass/path/rock", Vector) = (.22,.30,.24,.12) _CS ("Snow tint", Color) = (1,1,1,1) _CG ("Grass tint", Color) = (1,1,1,1) _CP ("Path tint", Color) = (1,1,1,1) _CR ("Rock tint", Color) = (1,1,1,1) _CB ("Sand", Color) = (1,.9,.7,1) _CI ("Path in snow", Color) = (.8,.86,.95,1) }
  SubShader { Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
    HLSLINCLUDE
    #include "TP.hlsl"
    TEXTURE2D(_S); SAMPLER(sampler_S); TEXTURE2D(_SN); TEXTURE2D(_G); TEXTURE2D(_GN); TEXTURE2D(_P); TEXTURE2D(_PN); TEXTURE2D(_R); TEXTURE2D(_RN);
    CBUFFER_START(UnityPerMaterial) float4 _T; half4 _CS, _CG, _CP, _CR, _CB, _CI; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
    // mixes the five grounds. ny: how flat, y: height above the water. Returns colour and how snowy it is
    half4 Mix(half4 c, half3 s, half3 g, half3 p, half3 r, half mac, half ny, float y, out half wr, out half wp_)
    {
      s *= _CS.rgb * (.84 + .32 * mac); g *= _CG.rgb * (.55 + .9 * mac); r *= _CR.rgb; half lp = dot(p, half3(.33, .34, .33)); half sn = smoothstep(.30, .62, c.b + (mac - .5) * .55); half3 gr = lerp(g, s, sn); half snowy = sn;
      half3 sand = _CB.rgb * lerp(half3(1, 1, 1), half3(.62, .70, .80), sn) * (.62 + lp * 1.5) * (.90 + .2 * mac); half ws = smoothstep(1.75, .85, y + (mac - .5) * 1.4 + sn * .5); gr = lerp(gr, sand, ws); snowy *= 1 - ws;
      half3 way = lerp(p * _CP.rgb, _CI.rgb * (.78 + lp * .8), sn * .93); wp_ = saturate(c.r * 1.7 - .35 + (lp - .30) * .9) * (1 - ws * .5); gr = lerp(gr, way, wp_); snowy *= 1 - wp_ * .5;
      wr = saturate(c.g * 1.9 - .45 + (r.g - .30) * 1.1); half top = sn * smoothstep(.60, .80, ny + (r.g - .3) * .4); gr = lerp(gr, lerp(r, s, top), wr); snowy = lerp(snowy, top, wr);
      half wet = smoothstep(.62, .08, y + (mac - .5) * .35); gr *= lerp(half3(1, 1, 1), half3(.60, .60, .62), wet); gr *= lerp(half3(1, 1, 1), half3(.30, .58, .62), saturate(-y * .42)); return half4(gr, snowy * (1 - wet));
    }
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
      struct V { float4 cs : SV_POSITION; float4 u0 : TEXCOORD0; float4 u1 : TEXCOORD1; half4 c : TEXCOORD2; half4 lt : TEXCOORD3; half4 amb : TEXCOORD4; half4 fog : TEXCOORD5; float2 y : TEXCOORD6;
#if defined(TP_LOWSHADOW)
        float3 sc : TEXCOORD7;
#endif
      };
      V vert(A i) { V o; float3 wp = TransformObjectToWorld(i.p.xyz); half3 N = normalize(TransformObjectToWorldNormal(i.n)), L = _MainLightPosition.xyz; half wrap = .30 * i.c.b;
        o.u0 = float4(wp.xz * _T.x, wp.xz * _T.y); o.u1 = float4(wp.xz * _T.z, float2(dot(wp, float3(.80, .15, .60)), dot(wp, float3(-.35, 1, .45))) * _T.w); o.c = i.c; o.y = float2(wp.y, N.y); o.amb = half4((TPAmbient(N) + TPLamp(wp, N) * .45) * i.c.a, 1); o.fog = TPFogCorner(wp);
        o.lt = half4(saturate((dot(N, L) + wrap) / (1 + wrap)) * lerp(1, i.c.a, .55), L.x, L.z, 0);
#if defined(TP_LOWSHADOW)
        o.sc = TransformWorldToShadowCoord(wp).xyz; o.lt.a = TPShadowFar(wp);
#endif
        o.cs = TransformWorldToHClip(wp); return o; }
      half4 frag(V i) : SV_Target {
        half3 s = SAMPLE_TEXTURE2D(_S, sampler_S, i.u0.xy).rgb, g = SAMPLE_TEXTURE2D(_G, sampler_S, i.u0.zw).rgb, p = SAMPLE_TEXTURE2D(_P, sampler_S, i.u1.xy).rgb, r = SAMPLE_TEXTURE2D(_R, sampler_S, i.u1.zw).rgb; half mac = saturate(SAMPLE_TEXTURE2D(_P, sampler_S, i.u0.zw * .11).g * 1.35); half2 nt = TPUnpack(SAMPLE_TEXTURE2D(_PN, sampler_S, i.u1.xy)).xy; half wr, w;
        half4 c = Mix(i.c, s, g, p, r, mac, i.y.y, i.y.x, wr, w); half3 dir = _MainLightColor.rgb * max(i.lt.x + dot(nt, i.lt.yz) * .8, 0);
#if defined(TP_LOWSHADOW)
        dir *= TPShadow(i.sc, i.lt.a);
#endif
        return half4(TPFogPixel(c.rgb * (dir + i.amb.rgb), i.fog), 1); }
#else
      struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; };
      V vert(A i) { V o; o.wp = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
      half4 frag(V i) : SV_Target {
        half3 N = normalize(i.n); float2 q = i.wp.xz, u0 = q * _T.x, u1 = q * _T.y, u2 = q * _T.z; float dist = distance(i.wp, _WorldSpaceCameraPos);
        // rock: from the side on cliffs, from above on flat stone
        float2 ra = i.wp.zy * _T.w, rb = i.wp.xy * _T.w, rt = q * _T.w; float4 da = float4(ddx(ra), ddy(ra)), db = float4(ddx(rb), ddy(rb)), dt = float4(ddx(rt), ddy(rt)); bool xs = abs(N.x) > abs(N.z); float2 rs = xs ? ra : rb; float4 ds = xs ? da : db; half tp = smoothstep(.58, .82, N.y);
        half3 r = lerp(SAMPLE_TEXTURE2D_GRAD(_R, sampler_S, rs, ds.xy, ds.zw).rgb, SAMPLE_TEXTURE2D_GRAD(_R, sampler_S, rt, dt.xy, dt.zw).rgb, tp); r *= .62 + .76 * SAMPLE_TEXTURE2D(_R, sampler_S, rt * .23).g;
        half3 s = SAMPLE_TEXTURE2D(_S, sampler_S, u0).rgb, g = SAMPLE_TEXTURE2D(_G, sampler_S, u1).rgb, p = SAMPLE_TEXTURE2D(_P, sampler_S, u2).rgb; half mac = saturate(SAMPLE_TEXTURE2D(_P, sampler_S, u1 * .11).g * .9 + SAMPLE_TEXTURE2D(_P, sampler_S, u1 * .027).g * .45); half far = saturate(dist * .012); g = lerp(g, SAMPLE_TEXTURE2D(_G, sampler_S, u1 * .21).rgb, far * .6);
        half wr, w; half4 c = Mix(i.c, s, g, p, r, mac, N.y, i.wp.y, wr, w); half sn = c.a;
        half3 ns = TPUnpack(SAMPLE_TEXTURE2D(_SN, sampler_S, u0)), ng = TPUnpack(SAMPLE_TEXTURE2D(_GN, sampler_S, u1)), np = TPUnpack(SAMPLE_TEXTURE2D(_PN, sampler_S, u2)), nr = TPUnpack(SAMPLE_TEXTURE2D_GRAD(_RN, sampler_S, tp > .5 ? rt : rs, tp > .5 ? dt.xy : ds.xy, tp > .5 ? dt.zw : ds.zw)); half3 nt = lerp(lerp(ng, ns, sn), np, max(w, smoothstep(1.9, .9, i.wp.y))); nt.xy *= 1 - far * .6; nt = lerp(nt, half3(nr.xy * 1.5, nr.z), wr * (1 - sn));
        half3 Nw = normalize(half3(N.x + nt.x * N.y, N.y * nt.z, N.z + nt.y * N.y)); // texture x and y point along the world axes
        TPSurf o; o.alb = c.rgb; o.N = Nw; o.V = normalize(_WorldSpaceCameraPos - i.wp); o.wp = i.wp; o.smooth = lerp(.16, .30, sn) + smoothstep(.5, .1, i.wp.y) * step(-.2, i.wp.y) * .45; o.metal = 0; o.ao = i.c.a; o.wrap = sn * .35; o.trans = sn * half3(.05, .10, .16) * .6; o.emit = 0; tp_sun = lerp(1, i.c.a, .45); tp_lamp = .45; half3 k = TPShade(o);
        float3 gp = floor(i.wp * 95); float h = hash31(gp); half3 gn = normalize(half3(frac(h * 91.7), frac(h * 47.3), frac(h * 13.1)) * 2 - 1); half gl = pow(saturate(dot(gn, normalize(o.V + _MainLightPosition.xyz))), 220) * step(.72, h) * saturate(1 - dist / 22); k += gl * 8 * sn * _MainLightColor.rgb * i.c.a;
        return half4(TPFogMix(k, i.wp), 1); }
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
      float4 vs(A i) : SV_POSITION { float3 w = TransformObjectToWorld(i.p.xyz); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection))); } half4 fs() : SV_Target { return 0; }
      ENDHLSL }
  } }
