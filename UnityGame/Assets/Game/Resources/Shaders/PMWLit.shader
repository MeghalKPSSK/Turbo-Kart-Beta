// One shader for the whole game. _Kind 0: ordinary surfaces (smoothness in the map's alpha).
// _Kind 1: sculpted cars, whose sheet says pixel by pixel what is paint (red), glass (green) and trim (blue).
Shader "PMW/Lit"
{
    Properties
    {
        _MainTex("Map", 2D) = "white" {} _Glow("Glow", 2D) = "black" {} [Normal] _Bump("Normal", 2D) = "bump" {}
        _Color("Colour", Color) = (1,1,1,1) _Emit("Emission", Color) = (0,0,0,0) _Scale("Map scale", Float) = 1
        _Metal("Metal", Float) = 0 _Smooth("Smoothness", Float) = .4 _UseAlpha("Smoothness from alpha", Float) = 0 _BumpAmount("Bump", Float) = 0 _Shape("Bump holds the full model's own directions", Float) = 0
        _Cut("Cutoff", Float) = 0 _Macro("Variation", Float) = 0 _Wet("Wet", Float) = 0 _Kind("Kind", Float) = 0
        _Paint("Paint", Color) = (1,.4,.1,1) _Paint2("Second paint", Color) = (1,1,1,1) _Livery("Livery", Float) = 0 _Matte("Matte", Float) = 0 _Head("Head lamps", Float) = 0 _Tail("Tail lamps", Float) = 0
        _Height("Relief", 2D) = "white" {} _Parallax("Relief depth", Float) = 0 _Dirt("Dirt", Float) = 0 _Land("Land", Float) = 0 _Area("Area", 2D) = "white" {} _AreaST("Area place", Vector) = (1,1,0,0) _Baked("Baked shade", Float) = 0 _Skin("Skin", Float) = 0 _Mud("Mud road", Float) = 0 _Soft("Lit as a whole crown", Float) = 0 _Near("Hidden nearer than", Float) = 0 _WoodST("Woods place", Vector) = (0,0,0,0) _Burnt("Heat colours", Float) = 0 _Pearl("Pearl", Float) = 0 _Flake("Flake", Float) = 0 _Lamp("Lamp colour", Color) = (1,.94,.84,1) _Film("Window film", Color) = (0,0,0,1) _Bias("Depth bias", Float) = 0 _Facade("Facade windows", Float) = 0 _Clear("Clearcoat paint", Float) = 0 _Line("Two-tone cut into the sheet", Float) = 0 _Dress("Clothes to dye, middle brightness of jacket", Float) = 0 _Dress2("and of trousers", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull] Offset [_Bias], [_Bias]
        HLSLINCLUDE
        #if defined(_COAT)      // lacquer and window glass only: everything else skips the second reflection
        #define _CLEARCOAT 1
        #endif
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        #include "PMWGust.hlsl"
        TEXTURE2D(_Pools); SAMPLER(sampler_Pools); TEXTURE2D(_Tread); SAMPLER(sampler_Tread); float4 _TreadAt;
        float4 _Color, _Emit, _Paint, _Paint2, _AreaST, _Lamp, _Film, _WoodST; float _Mud, _Soft, _Near, _Facade, _Baked, _Skin, _Burnt, _Pearl, _Flake, _Parallax, _Dirt, _Land, _Scale, _Metal, _Smooth, _UseAlpha, _BumpAmount, _Cut, _Macro, _Wet, _Kind, _Livery, _Matte, _Head, _Tail, _Bias, _Cull, _Clear, _Line, _Shape, _Dress, _Dress2;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Glow); SAMPLER(sampler_Glow); TEXTURE2D(_Bump); SAMPLER(sampler_Bump); TEXTURE2D(_Area); SAMPLER(sampler_Area); TEXTURE2D(_Height); SAMPLER(sampler_Height);
        float _CardNear, _Soak, _Drops;       // how wet the world is, and whether it is still coming down
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; float4 col : COLOR; float3 at : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float2 uv1 : TEXCOORD3; float3 os : TEXCOORD4; float fog : TEXCOORD5; float4 col : TEXCOORD6; UNITY_VERTEX_INPUT_INSTANCE_ID };
        V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.ws = TransformObjectToWorld(i.p.xyz); if (_Cut > 0) { float w = sin(_Time.y * 1.7 + o.ws.x * .35 + o.ws.z * .27) * .05 + sin(_Time.y * 4.3 + o.ws.x * 1.3 + o.ws.y) * .022; if (_GustNow.z > .5) { float g = gustAt(o.ws.xz); w = w * (.55 + 1.3 * g) + g * .11; } o.ws.xz += w * float2(1, .6); }   // leaves in the wind
            o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv * _Scale; o.uv1 = i.uv1; o.os = i.p.xyz + i.at; o.fog = ComputeFogFactor(o.cs.z); o.col = i.col; return o; }
        // Leaves that hang in front of the lens thin out, so a tree never hides the car. Their shadow stays.
        void lens(V i)
        {
            #if defined(_CUTOUT)
            if (_Cut > 0) clip(distance(i.ws, _WorldSpaceCameraPos) - 2.2 - 3.6 * InterleavedGradientNoise(i.cs.xy, 0));
            #endif
        }
        void clipped(V i)
        {
            #if defined(_CUTOUT)    // leaves and stickers only: a shader that can throw pixels away stops the graphics card skipping what is hidden
            clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cut);
            if (_Near > 0 && _CardNear > 0) clip(distance(i.ws.xz, _WorldSpaceCameraPos.xz) - _CardNear - 9 * InterleavedGradientNoise(i.cs.xy, 0));     // the picture of a tree steps aside for the tree
            #endif
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _CUTOUT _COAT
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            // Parallax occlusion: walks the view ray down into the wall's relief, so windows sit back in it.
            float2 relief(V i, float3 n, out float shade)
            {
                shade = 1; float away = distance(i.ws, _WorldSpaceCameraPos); if (away > 72) return i.uv; float3 dp1 = ddx(i.ws), dp2 = ddy(i.ws); float2 d1 = ddx(i.uv), d2 = ddy(i.uv); float det = d1.x * d2.y - d1.y * d2.x; if (abs(det) < 1e-12) return i.uv;
                float3 U = (dp1 * d2.y - dp2 * d1.y) / det, W = (dp2 * d1.x - dp1 * d2.x) / det, v = GetWorldSpaceNormalizeViewDir(i.ws); float c = max(dot(v, n), .22); float3 o = -(v - n * dot(v, n)) / c * _Parallax * saturate((72 - away) / 24); float2 total = float2(dot(o, U) / dot(U, U), dot(o, W) / dot(W, W)), uv = i.uv; float h = 1, last = 1, t = 0;
                const int steps = 12; [loop] for (int k = 0; k < steps; k++) { last = h; h = SAMPLE_TEXTURE2D_GRAD(_Height, sampler_Height, uv, d1, d2).r; if (1 - t <= h) break; t += 1. / steps; uv = i.uv + total * t; } if (t > 0) { float under = h - (1 - t), over = (1 - t + 1. / steps) - last; float back = saturate(under / max(under + over, 1e-4)); t -= back / steps; uv = i.uv + total * t; } shade = lerp(1, .48, saturate(t * 1.25) * saturate(last - h + .45)); return uv;
            }
            float3 bump(V i, float3 n)
            {
                float3 t = UnpackNormal(SAMPLE_TEXTURE2D(_Bump, sampler_Bump, i.uv)); t.xy *= _BumpAmount;
                float3 dp1 = ddx(i.ws), dp2 = ddy(i.ws); float2 d1 = ddx(i.uv), d2 = ddy(i.uv);
                float3 p2 = cross(dp2, n), p1 = cross(n, dp1); float3 T = p2 * d1.x + p1 * d2.x, B = p2 * d1.y + p1 * d2.y; float m = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-12));
                return normalize(T * m * t.x + B * m * t.y + n * t.z);
            }
            // One lookup, no softening: leaves lie over one another many times and nobody can see the difference.
            float crisp(float3 w)
            {
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                float4 c = TransformWorldToShadowCoord(w); float lit = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz).r; return c.z <= 0 || c.z >= 1 ? 1 : lerp(1, lit, GetMainLightShadowParams().x);
                #else
                return 1;
                #endif
            }
            // The sun's shade for everything solid: five lookups near you, where the soft edge shows, easing to one further off.
            float shaded(float3 w, float away)
            {
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                float4 c = TransformWorldToShadowCoord(w); if (c.z <= 0 || c.z >= 1) return 1; float lit = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz).r;
                [branch] if (away < 48) { float2 o = _MainLightShadowmapSize.xy * 1.15; float4 q; q.x = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + o * float2(-.5, -1), c.z)).r; q.y = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + o * float2(1, -.5), c.z)).r; q.z = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + o * float2(.5, 1), c.z)).r; q.w = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + o * float2(-1, .5), c.z)).r; lit = lerp((lit + dot(q, 1)) * .2, lit, saturate((away - 36) / 12)); }
                return lerp(lerp(1, lit, GetMainLightShadowParams().x), 1, GetMainLightShadowFade(w));
                #else
                return 1;
                #endif
            }
            // URP's own physically based light, with our shade in it.
            half4 lit(InputData d, SurfaceData s, float away)
            {
                BRDFData b; InitializeBRDFData(s, b); BRDFData coat = CreateClearCoatBRDFData(s, b); AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(d, s); Light sun = GetMainLight(); sun.shadowAttenuation = shaded(d.positionWS, away); sun.color *= ao.directAmbientOcclusion;
                half3 c = GlobalIllumination(b, coat, s.clearCoatMask, d.bakedGI, ao.indirectAmbientOcclusion, d.positionWS, d.normalWS, d.viewDirectionWS, d.normalizedScreenSpaceUV) + LightingPhysicallyBased(b, coat, sun, d.normalWS, d.viewDirectionWS, s.clearCoatMask, false);
                #if defined(_ADDITIONAL_LIGHTS)
                [branch] if (away < 260) { InputData inputData = d; uint pixelLightCount = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(pixelLightCount) Light q = GetAdditionalLight(lightIndex, d, half4(1, 1, 1, 1), ao); c += LightingPhysicallyBased(b, coat, q, d.normalWS, d.viewDirectionWS, s.clearCoatMask, false); LIGHT_LOOP_END }     // every lamp is near you
                #endif
                return half4(c + s.emission, 1);
            }
            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            // A room behind each window: follow the eye through the glass to the wall, floor or ceiling it lands on. Nothing is built; it only looks it.
            float3 room(V i, float3 n, float2 at, float2 cell, float h1, float h2, out float lampless)
            {
                float3 dp1 = ddx(i.ws), dp2 = ddy(i.ws); float2 d1 = ddx(i.uv), d2 = ddy(i.uv); float det = d1.x * d2.y - d1.y * d2.x; float3 U = (dp1 * d2.y - dp2 * d1.y) / (abs(det) < 1e-12 ? 1e-12 : det); float3 T = U / max(length(U), 1e-6);
                float3 e = -GetWorldSpaceNormalizeViewDir(i.ws); float3 r = float3(dot(e, T), e.y, max(-dot(e, n), .06)); float deep = .9 + h1 * .9; float3 o = float3(at, 0), t = float3(((r.x > 0 ? 1.0 : 0.0) - o.x) / (abs(r.x) < 1e-4 ? 1e-4 : r.x), ((r.y > 0 ? 1.0 : 0.0) - o.y) / (abs(r.y) < 1e-4 ? 1e-4 : r.y), deep / r.z); float d = min(t.x, min(t.y, t.z)); float3 q = o + r * d; float back = q.z / deep;
                float3 paint = lerp(float3(.62, .55, .45), lerp(float3(.45, .55, .58), float3(.60, .42, .32), step(.6, h2)), step(.35, h2)); float3 c;
                if (d == t.y) { c = r.y > 0 ? float3(.72, .71, .68) : lerp(float3(.26, .17, .10), float3(.30, .30, .32), step(.5, h1)) * (frac(q.x * 7) < .05 ? .7 : 1); if (r.y > 0 && length(float2(q.x - .5, (q.z - deep * .5) * 1.2)) < .13) c = 2.2; }
                else if (d == t.x) c = paint * .78 * (abs(back - .5) < .17 && q.y > .25 && q.y < .72 ? .45 : 1);
                else { c = paint; float2 w = float2(q.x, q.y); float s = frac(h1 * 7); if (abs(w.x - .28 - s * .4) < .13 && w.y > .46 && w.y < .70) c = lerp(float3(.25, .10, .08), float3(.10, .20, .28), frac(h2 * 5)) * 1.3;   /* a picture */
                    if (w.y < .30 + .10 * step(.5, s) && abs(w.x - .62 + s * .3) < .24) c = lerp(float3(.12, .08, .06), float3(.20, .22, .26), frac(h1 * 3)) * (w.y > .27 ? 1.3 : 1); if (w.x > .84 - s * .08 && w.y < .62) c = float3(.07, .05, .045); }   /* a sofa, a cupboard */
                if (h1 > .52)       // someone at home: standing a step back from the glass, moving a little
                {
                    float3 m = o + r * ((.22 + h2 * .3) / r.z); float x = m.x - (.3 + frac(h1 * 11) * .4) - sin(_Time.y * (.3 + h2 * .5) + h1 * 40) * .03, y = m.y; float tall = .46 + .05 * frac(h2 * 9); float head = length(float2(x, (y - tall) * .88)) - .034, neck = max(abs(x) - .014, abs(y - tall + .05) - .03), body = max(abs(x) - lerp(.055, .078, saturate((y - .18) / .2)), max(y - tall + .065, .06 - y)), armL = max(abs(abs(x) - .088) - .014, max(y - tall + .08, .2 - y)); float h3 = frac(h1 * 31);
                    if (m.x > 0 && m.x < 1) { if (min(body, armL) < 0) c = y < .24 ? float3(.05, .06, .09) : lerp(lerp(float3(.6, .08, .06), float3(.10, .25, .5), step(.33, h3)), float3(.75, .7, .6), step(.66, h3)); if (min(head, neck) < 0) c = y > tall + .008 ? float3(.03, .02, .02) : float3(.45, .28, .19); }
                }
                lampless = lerp(1, .22, saturate(back)) ; return c;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); clipped(i); lens(i);
                #if defined(_CUTOUT)
                if (_Soft > .5)     // a whole crown's leaves: plain light, shade and what shines through them, and nothing they do not need
                {
                    float3 to = i.ws - _WorldSpaceCameraPos; float away = length(to); to /= max(away, 1e-3); float3 nl = normalize(i.n + _MainLightPosition.xyz * .45); float3 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _Color.rgb * i.col.rgb * float3(.95, .91, .74); float inside = lerp(1, i.uv1.x, _Baked); a *= saturate(.35 + inside * .75); if (_Near <= 0) { float hue = hash21(floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 4)); a *= lerp(lerp(float3(.78, .92, .72), float3(1.02, 1, .92), saturate(hue * 2)), float3(1.28, 1.08, .66), saturate(hue * 2.6 - 1.6)); }     // no two trees the same green, and here and there one turning
                    Light l = GetMainLight(); float shade = away < 140 ? lerp(crisp(i.ws), 1, saturate((away - 110) / 30)) : 1; float3 c = a * (SampleSH(nl) * lerp(.55, 1, inside) + l.color * shade * (saturate(dot(nl, l.direction)) * .82 + pow(saturate(dot(to, l.direction)), 3) * .5 + .04));
                    #if defined(_ADDITIONAL_LIGHTS)
                    if (away < 70) { InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalWS = nl; inputData.viewDirectionWS = -to; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); uint pixelLightCount = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(pixelLightCount) Light q = GetAdditionalLight(lightIndex, i.ws); c += a * q.color * (q.distanceAttenuation * (saturate(dot(nl, q.direction)) * .8 + .15)); LIGHT_LOOP_END }
                    #endif
                    c = MixFog(c, i.fog); c += l.color * pow(saturate(dot(to, l.direction)), 5) * (1 - exp(-away * .00035)) * .16; return half4(c, 1);
                }
                #endif
                float3 n = normalize(i.n); if (!front) n = -n;
                float sunk = 1; if (_Parallax > 0) i.uv = relief(i, n, sunk);
                float4 m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_Dress > 0)        // the sheet of a dressed figure: jacket, trousers and skin, each dyed without losing its seams and creases
                {
                    float3 wear = SAMPLE_TEXTURE2D(_Area, sampler_Area, i.uv).rgb; float lum = dot(m.rgb, float3(.3, .59, .11));
                    m.rgb = lerp(m.rgb, _Paint.rgb * clamp(lum / _Dress, .35, 1.9) * .62, wear.r * _Paint.a); m.rgb = lerp(m.rgb, _Paint2.rgb * clamp(lum / _Dress2, .35, 1.9) * .62, wear.g * _Paint2.a); m.rgb = lerp(m.rgb, saturate(m.rgb * _Film.rgb), wear.b * _Film.a);
                }
                SurfaceData s = (SurfaceData)0; s.occlusion = 1; s.alpha = 1; s.normalTS = float3(0, 0, 1);
                if (_Kind > .5)
                {
                    if (_Shape > .01) { float3 o = SAMPLE_TEXTURE2D(_Bump, sampler_Bump, i.uv).rgb * 2 - 1; if (i.os.x < 0) o.x = -o.x; n = normalize(lerp(n, TransformObjectToWorldDir(o), _Shape * smoothstep(.3, .6, dot(o, o)))); }   // light follows the million-triangle original, not the light game mesh
                    float3 eye = GetWorldSpaceNormalizeViewDir(i.ws); float away = dot(n, eye); if (away < .16) n = normalize(n + eye * (.16 - away));   // a visible surface can't face away from us: without this, edges turned into hard-edged mirrors
                    float paintRaw = m.r, glassRaw = m.g; float paint = smoothstep(.35, .65, paintRaw), glass = smoothstep(.35, .65, glassRaw);   // sharpen the sheet's masks: bilinear/mip bleed at paint-glass-trim borders is what made edges look moulded/toy-like
                    float gap = max(paintRaw * (1 - paintRaw), glassRaw * (1 - glassRaw)) * 4 * saturate(1 - distance(i.ws, _WorldSpaceCameraPos) / 45);   // panel-gap line where the mask crosses over, faded out with distance so far cars don't darken whole
                    float room = lerp(.28, 1, i.uv1.x); float3 body = _Paint.rgb;
                    float x = abs(i.os.x), z = i.os.z, y = i.os.y;
                    if (_Livery > .5 && _Livery < 1.5) body = (x > .09 && x < .3) ? _Paint2.rgb : body;                       // twin stripes
                    else if (_Livery < 2.5 && _Livery > 1.5) body = (_Line > .5 ? m.b > .5 && paintRaw > .5 : y < .52 + z * .07) ? _Paint2.rgb : body;                      // two-tone
                    else if (_Livery < 3.5 && _Livery > 2.5) body = abs(frac((z * .9 + y * 1.6) * .8) - .5) < .13 && x > .6 ? _Paint2.rgb : body;   // slashes
                    else if (_Livery > 3.5) body = z > -.95 && z < .85 && x > .55 ? _Paint2.rgb : (z > -1 && z < .4 && y > 1.1 ? _Paint2.rgb : body);     // police doors and roof
                    float facing = saturate(dot(n, eye)); body = lerp(body, _Livery > .5 ? saturate(body * 1.5 + .03) : _Paint2.rgb, _Pearl * pow(1 - facing, 1.6)); float3 grain = floor(i.os * 520); float fleck = frac(sin(dot(grain, float3(12.99, 78.23, 37.7))) * 43758.5); body *= 1 + _Flake * step(.965, fleck) * 2.2 * saturate(1.6 - length(fwidth(i.os)) * 520);
                    s.albedo = (body * paint + pow(abs(m.b), 2.2) * (1 - paint) + _Film.rgb * step(.98, glass) * step(m.b, .05)) * room * (1 - .32 * gap);
                    s.smoothness = lerp(lerp(.34, .97, glass), lerp(.95, .45, _Matte), paint); s.metallic = lerp(lerp(.22, .55, _Flake), .05, _Matte) * paint;   // trim less plasticky, paint deeper/tighter highlight: more contrast between the two
                    s.clearCoatMask = max(glass, paint * (1 - _Matte)) * room; s.clearCoatSmoothness = .99;
                    float3 g = SAMPLE_TEXTURE2D(_Glow, sampler_Glow, i.uv).rgb; s.emission = _Lamp.rgb * g.g * _Head + float3(1, .03, .02) * g.r * _Tail;
                }
                else
                {
                    s.albedo = m.rgb * _Color.rgb * sunk * i.col.rgb; s.metallic = _Metal; s.smoothness = _UseAlpha > .1 ? m.a * .92 : _Smooth;
                    if (_Clear > .5) { s.clearCoatMask = 1 - _Matte; s.clearCoatSmoothness = .99; s.smoothness = lerp(s.smoothness, .92, 1 - _Matte); }   // VehiclePaint (bikes/bus/traffic): same lacquer cars get, instead of flat plastic
                    if (_Land > .5)     // the island: colour from its map, grain from the texture, bare rock where it is steep
                    {
                        float3 g = SAMPLE_TEXTURE2D(_Area, sampler_Area, i.ws.xz * _AreaST.xy + _AreaST.zw).rgb; float mean = max(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv, 9).g, .02), away = saturate(distance(i.ws, _WorldSpaceCameraPos) / 220);
                        float grain = lerp(m.g, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv * .11).g, .4) / mean; float shore = saturate(1.25 - i.ws.y / 24) * step(0, i.ws.y + 3); float rock = smoothstep(.86 + .09 * shore, .7 + .14 * shore, n.y + (grain - 1) * .05 * shore); float3 cliff = float3(.2, .185, .17); float g2_ = saturate(grain - .5); if (rock > .02)     // rock faces: looked at from the side, in beds, with cracks and grass on the ledges
                        {
                            float2 sc = abs(n.x) + (g2_ - .5) * .7 > abs(n.z) ? i.ws.zy : i.ws.xy; float big = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sc * float2(.021, .047)).g / mean, mid = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sc.yx * float2(.16, .055)).g / mean, small = lerp(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sc * .37).g / mean, 1, away);
                            float bed = i.ws.y * .55 + big * 1.9 + sc.x * .045, seam = smoothstep(.10, .0, abs(frac(bed) - .5)), tone = hash21(float2(floor(bed + .5), 3)); cliff = lerp(lerp(float3(.105, .097, .092), float3(.15, .125, .10), shore), lerp(float3(.215, .19, .165), float3(.40, .33, .25), shore), saturate(tone * .7 + (mid - 1) * .9 + .2)) * clamp(big * .55 + small * .5, .45, 1.5) * (1 - .55 * seam); cliff = lerp(cliff, g * .55, smoothstep(.62, .8, n.y + (mid - 1) * .25) * .8);
                        }
                        s.albedo = lerp(lerp(g, dot(g, float3(.3, .59, .11)), .18) * .66 * lerp(clamp(grain, .4, 1.7), 1, away * .8), cliff, rock); s.smoothness = .08; float tide = saturate(1 - (i.ws.y - .45 - grain * .12) / .8) * step(0, _Land); s.albedo = lerp(s.albedo, s.albedo * float3(.48, .47, .44), tide); s.smoothness = lerp(.08, .72, tide * .9);      // wet where the sea has just been
                        if (_WoodST.x > 0) { float deep = SAMPLE_TEXTURE2D(_Glow, sampler_Glow, i.ws.xz * _WoodST.xy + _WoodST.zw).r; if (deep > .02) { float3 f = SAMPLE_TEXTURE2D(_Height, sampler_Height, i.ws.xz * .30).rgb; float3 f2 = SAMPLE_TEXTURE2D(_Height, sampler_Height, i.ws.zx * .071).rgb; float k = saturate(deep * 2.2 - .25 + (f2.g - .25) * 1.2); s.albedo = lerp(s.albedo, lerp(f, f2, .35) * lerp(1, .8, away), k * (1 - rock)); } }
                    }
                    if (_Mud > .5)      // the road's edge is lost in what lies beside it
                    {
                        float3 g = SAMPLE_TEXTURE2D(_Area, sampler_Area, i.ws.xz * _AreaST.xy + _AreaST.zw).rgb * .66; float deep = SAMPLE_TEXTURE2D(_Glow, sampler_Glow, i.ws.xz * _WoodST.xy + _WoodST.zw).r; float3 f = lerp(SAMPLE_TEXTURE2D(_Height, sampler_Height, i.ws.xz * .30).rgb, SAMPLE_TEXTURE2D(_Height, sampler_Height, i.ws.zx * .071).rgb, .35); g = lerp(g, f, saturate(deep * 2.2 - .1));
                        float edge = saturate((i.col.a - .32 + (f.g - .22) * 1.5 + (m.g - .2) * .6) * 3.2); s.albedo = lerp(g, s.albedo * (1 - .25 * _Soak), edge); s.smoothness = lerp(.08, saturate(s.smoothness + .25 * _Soak), edge); s.occlusion = 1; if (_TreadAt.w > .5 && distance(i.ws.xz, _TreadAt.xz) < 30) { float track = SAMPLE_TEXTURE2D_LOD(_Tread, sampler_Tread, i.ws.xz / 64, 0).g * edge; s.albedo *= 1 - .48 * track; s.smoothness = lerp(s.smoothness, .58 + .34 * _Soak, track * .8); }      // your own tracks, packed dark and shiny
                       
                    }
                    if (_BumpAmount > 0) n = _Mud > .5 ? normalize(lerp(n, bump(i, n), saturate(i.col.a * 1.6 - .3))) : bump(i, n);
                    if (_Baked > 0) { s.occlusion = lerp(1, i.uv1.x, _Baked); s.albedo *= lerp(1, saturate(.35 + i.uv1.x * .75), _Baked); }
                    if (_Skin > 0) { float nail = step(.75, i.uv1.x), warm = saturate(i.uv1.x * 2) * (1 - nail); s.albedo *= lerp(float3(1, 1, 1), float3(1.10, .80, .76), warm); s.albedo = lerp(s.albedo, s.albedo * float3(1.22, 1.16, 1.12) + .03, nail); s.smoothness = lerp(s.smoothness, .68, nail); }
                    if (_Burnt > 0) { float h = frac(i.uv.y * .9 + i.uv.x * .4); s.albedo = lerp(float3(.55, .36, .20), lerp(float3(.45, .20, .48), float3(.16, .30, .62), saturate(h * 2 - 1)), saturate(h * 2)); }
                    if (_Macro > 0)
                    {
                        float2 mc = abs(normalize(i.n).y) > .5 ? i.ws.xz : (abs(normalize(i.n).x) > abs(normalize(i.n).z) ? i.ws.zy : i.ws.xy); float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, mc * .013).g, b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, mc.yx * .0041 + .3).g;
                        s.albedo *= lerp(1, saturate(.45 + (a + b) * 1.5), _Macro); float damp = _Wet * smoothstep(.27, .4, b * .65 + a * .35);
                        s.albedo *= 1 - .45 * damp; s.smoothness = lerp(s.smoothness, .9, damp); n = normalize(lerp(n, normalize(i.n), damp * .85));
                    }
                    float glowK = 1;
                    if (_UseAlpha > .5)   // facade / shopfront glass (alpha is the window mask)
                    {
                        float win = smoothstep(.72, .88, m.a); float3 vd = GetWorldSpaceNormalizeViewDir(i.ws);
                        float fres = pow(1 - saturate(dot(n, vd)), 3); float day = 1 - saturate(_Emit.a * .75);
                        s.metallic = win * .35; s.smoothness = lerp(s.smoothness, .97, win); s.clearCoatMask = win; s.clearCoatSmoothness = .98;
                        s.albedo *= lerp(1, .5, win);
                        s.emission += win * (fres * .55 + .05) * day * (SampleSH(reflect(-vd, n)) * .9 + float3(.02, .03, .045));   // sky reflected in glass at grazing angles
                        if (_Facade > .5)   // 8x8 windows per tile: each one its own interior
                        {
                            float2 cell = floor(i.uv * 8); float h1 = hash21(cell), h2 = hash21(cell + 19.7);
                            s.albedo *= lerp(1, .68 + .62 * h2, win);                                   // varied glass / blinds darkness
                            s.albedo = lerp(s.albedo, s.albedo * float3(1.18, .94, .74) + float3(.035, .018, 0), win * step(.55, h1) * .4 * day);   // warm lived-in interiors by day
                            float fy = frac(i.uv.y * 8);
                            s.albedo *= 1 - .3 * smoothstep(.18, .02, fy) * (1 - win);                  // shadow line under each floor slab
                            s.albedo *= 1 - .16 * smoothstep(.72, .96, hash21(float2(cell.x, floor(i.uv.y * 2)))) * smoothstep(.55, 0, fy) * (1 - win);   // grime streaks down the wall
                            float seen = win * smoothstep(.17, .07, dot(m.rgb, float3(.3, .5, .2))) * saturate((130 - distance(i.ws, _WorldSpaceCameraPos)) / 40);
                            [branch] if (seen > .01) { float dim; float3 rm = room(i, normalize(i.n), frac(i.uv * 8), cell, h1, h2, dim); float lit = step(.30, h1) * (1 - day) * (.5 + h2); s.albedo = lerp(s.albedo, rm * .05, seen); s.emission += seen * (1 - fres) * rm * (day * dim * .20 * (_MainLightColor.rgb * .35 + .1) + float3(1, .72, .42) * lit * .55); glowK *= 1 - .8 * seen; }
                            glowK *= lerp(.3, 1.8, h2) * step(.18, h1);                                  // at night some windows lit bright, some dark
                        }
                    }
                    s.emission += SAMPLE_TEXTURE2D(_Glow, sampler_Glow, i.uv).rgb * _Emit.rgb * _Emit.a * glowK + (_Emit.a < 0 ? -_Emit.a * _Emit.rgb : 0);
                }
                if (_Soak > .004 && _Kind < .5 && _Cut <= 0 && _Skin <= 0)      // rain: everything darker, and water lying in the low spots
                {
                    float up = saturate((normalize(i.n).y - .55) * 3) * _Soak; float2 q = i.ws.xz * .13; float2 a = floor(q), f = frac(q); f = f * f * (3 - 2 * f); float low = SAMPLE_TEXTURE2D_LOD(_Pools, sampler_Pools, (a + f + .5) / 64, 0).r * .75 + .25 * m.g;      // the same sheet the tyres feel (Tread.cs)
                    float pool = smoothstep(.60, .74, low) * (_Land > .5 ? .25 : 1); s.albedo *= 1 - .36 * up; s.smoothness = lerp(s.smoothness, lerp(.66, .97, pool), up * (_Land > .5 ? .45 : 1)); float3 flat = normalize(i.n);
                    float2 r = 0; if (_Drops > .05 && distance(i.ws, _WorldSpaceCameraPos) < 26) { float2 g = i.ws.xz * 3.1, c = floor(g); float t = _Time.y * 1.7 + frac(sin(dot(c, float2(41.3, 289.1))) * 45758.5) * 9; float2 o = frac(g) - .5 - (frac(sin(float2(dot(c, float2(27.1, 61.7)), dot(c, float2(113.5, 71.9))) + floor(t)) * 43758.5) - .5) * .5; float l = length(o), w = frac(t) * .5; r = o / max(l, .02) * sin((l - w) * 46) * exp(-abs(l - w) * 26) * (1 - frac(t)) * _Drops; }
                    n = normalize(lerp(n, flat, up * (.35 + .6 * pool)) + float3(r.x, 0, r.y) * .30 * up);
                }
                if (_Dirt > 0)      // road dirt: thickest low down, thrown up behind the wheels
                {
                    float3 q = i.os; float spots = sin(q.z * 6 + sin(q.y * 9 + q.x * 4) * 1.6) * .5 + sin(q.x * 23 + q.z * 17 + sin(q.y * 31)) * .22 + .5; float mud = saturate(_Dirt * (saturate(1.15 - q.y * 1.05) * 1.1 + .25) * (.45 + spots * .8)); s.albedo = lerp(s.albedo, float3(.17, .135, .095), mud * .85); s.smoothness = lerp(s.smoothness, .12, mud); s.clearCoatMask *= 1 - mud; s.metallic *= 1 - mud; s.smoothness = max(s.smoothness, .8 * _Soak);
                }
                InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = 1;
                half4 c = lit(d, s, distance(i.ws, _WorldSpaceCameraPos));
                if (_Cut > 0) { Light l = GetMainLight(d.shadowCoord); c.rgb += s.albedo * l.color * (l.shadowAttenuation * (pow(saturate(dot(-d.viewDirectionWS, l.direction)), 3) * .5 + saturate(-dot(n, l.direction)) * .34) + .05); }   // leaves let light through
                if (_Skin > 0) { Light l = GetMainLight(d.shadowCoord); float k = dot(n, l.direction), wrap = saturate((k + .45) / 1.45) - saturate(k); c.rgb += s.albedo * l.color * l.shadowAttenuation * wrap * float3(.62, .24, .14); }   // light that gets in and comes out red
                c.rgb = MixFog(c.rgb, i.fog); { Light l = GetMainLight(); float air = 1 - exp(-distance(i.ws, _WorldSpaceCameraPos) * .00035); c.rgb += l.color * pow(saturate(dot(-d.viewDirectionWS, l.direction)), 5) * air * .16; }     // haze lit up towards the sun
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            #pragma multi_compile_local _ _CUTOUT
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            V sv(A i) { V o = vert(i); float3 to = _LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                to = normalize(_LightPosition - o.ws);
                #endif
                o.cs = TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, to)); o.cs = ApplyShadowClamping(o.cs); return o; }
            half4 sf(V i) : SV_Target { clipped(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            #pragma multi_compile_local _ _CUTOUT
            #pragma multi_compile_instancing
            half4 df(V i) : SV_Target { clipped(i); lens(i); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            #pragma multi_compile_local _ _CUTOUT
            #pragma multi_compile_instancing
            half4 nf(V i) : SV_Target { clipped(i); lens(i); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
