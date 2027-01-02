// Real blades. One small tuft drawn thousands of times; the grooming (clumps, lean, curl) and the wind are done here, per corner, so the processor only hands over places.
Shader "PMW/Grass"
{
    Properties { _Lawn("Lawn", Float) = 0 _Color("Lawn colour", Color) = (.10,.19,.045,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PMWGust.hlsl"
            TEXTURE2D(_Area); SAMPLER(sampler_Area); TEXTURE2D(_Woods_); SAMPLER(sampler_Woods_); float4 _AreaST, _WoodST, _Color, _GrassCar, _GrassGust; float _Lawn, _GrassFar, _GrassBlades; TEXTURE2D(_Tread); SAMPLER(sampler_Tread); float4 _TreadAt;      // where wheels have been lately: r pressed grass, g tracks in the mud; 64 m round the camera, over and over
            struct A { float4 p : POSITION; float3 root : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };      // root: where the blade stands (x,z) and its own chance (y)
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; float fog : TEXCOORD3; };
            float h21(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float soft(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + 1), f.x), f.y); }
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); float3 root = TransformObjectToWorld(float3(i.root.x, 0, i.root.z)), ws = TransformObjectToWorld(i.p.xyz); float t = i.uv.y, chance = i.root.y, tall = ws.y - root.y; float3 base;
                float keep = 1, dry = soft(root.xz * .09) * .7 + chance * .3;
                if (_Lawn > .5) base = _Color.rgb * lerp(.85, 1.15, soft(root.xz * .5));
                else
                {
                    float3 g = SAMPLE_TEXTURE2D_LOD(_Area, sampler_Area, root.xz * _AreaST.xy + _AreaST.zw, 0).rgb; keep = smoothstep(1.0, 1.12, g.g / max(g.r, .001)); base = lerp(g, dot(g, float3(.3, .59, .11)), .18) * .66;
                    float deep = SAMPLE_TEXTURE2D_LOD(_Woods_, sampler_Woods_, root.xz * _WoodST.xy + _WoodST.zw, 0).r; base = lerp(base, float3(.105, .165, .04), saturate(deep * 2) * .75); keep = max(keep, step(.08, deep)); base = lerp(base, float3(.23, .19, .075), dry * dry * .3);
                }
                // clumps lean together, blades keep a little will of their own, tips curl over
                float2 cell = floor(root.xz / .9 + soft(root.xz * 2) * .6); float turn = h21(cell) * 6.283 + (chance - .5) * 1.6; float2 lean = float2(cos(turn), sin(turn)); float bend = (.16 + .30 * h21(cell + 7)) * t * t + .16 * t * t * t * t;
                float gust = soft(root.xz * .11 - _Time.y * float2(.95, .55)), sway = (gust * gust * 1.1 + sin(_Time.y * 3.1 + root.x * 1.7 + root.z + chance * 5) * .07) * (.35 + _GrassGust.x); if (_GustNow.z > .5) { float g = gustAt(root.xz); sway = g * 1.7 + sin(_Time.y * 3.1 + root.x * 1.7 + root.z + chance * 5) * (.05 + .07 * g); } ws.xz += (lean * bend + float2(.866, .5) * sway * t * t * .55) * tall / max(t, .01); ws.y -= tall * (bend * .35 + sway * sway * t * .18);
                float under = distance(root.xz, _TreadAt.xz) < 30 ? SAMPLE_TEXTURE2D_LOD(_Tread, sampler_Tread, root.xz / 64, 0).r : 0; ws.y -= under * tall * .82; ws.xz += float2(cos(chance * 9), sin(chance * 9)) * under * t * tall * .55;      // flat where a tyre went, up again bit by bit
                float2 off = root.xz - _GrassCar.xz; float d = length(off), push = saturate(1.9 - d) * _GrassCar.w * step(abs(root.y - _GrassCar.y), 2); ws.xz += off / max(d, .01) * push * t * tall; ws.y -= push * tall * .75;       // flattened under the car
                float away = distance(root, _WorldSpaceCameraPos); float reach = _Lawn > .5 || _GrassBlades < 1 ? _GrassFar : _GrassBlades; keep *= saturate((reach - away) / (reach * .3)); ws = lerp(root - float3(0, .04, 0), ws, keep);
                float3 side = normalize(float3(-lean.y, 0, lean.x)); o.n = normalize(float3(0, 1, 0) + float3(lean.x, 0, lean.y) * (.35 + bend) + side * (i.uv.x - .5) * .9); o.ws = ws; o.cs = TransformWorldToHClip(ws); o.fog = ComputeFogFactor(o.cs.z);
                o.c = float4(base * lerp(.38, 1.75, t) * lerp(.82, 1.18, chance) * (_GustNow.z > .5 ? 1 + .42 * t * gustAt(root.xz) : 1), t); return o;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n), to = GetWorldSpaceNormalizeViewDir(i.ws); Light l = GetMainLight(TransformWorldToShadowCoord(i.ws)); float ndl = saturate(dot(n, l.direction)), through = pow(saturate(dot(-to, l.direction)), 3) * i.c.a;
                float3 c = i.c.rgb * (SampleSH(n) + l.color * l.shadowAttenuation * (ndl + through * float3(.9, 1.1, .35)));
                #if defined(_ADDITIONAL_LIGHTS)
                { InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalWS = n; inputData.viewDirectionWS = to; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); uint pixelLightCount = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(pixelLightCount) Light q = GetAdditionalLight(lightIndex, i.ws); c += i.c.rgb * q.color * (q.distanceAttenuation * (saturate(dot(n, q.direction)) * .7 + .3)); LIGHT_LOOP_END }
                #endif
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
