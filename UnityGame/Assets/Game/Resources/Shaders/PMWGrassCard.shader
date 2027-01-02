// The thick of the grass: three crossed pictures of a clump, out of one sheet (young, plain, dry, trampled). The real blades stand among them near the camera and give the outline.
Shader "PMW/GrassCard"
{
    Properties { _Cards("Clumps", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" } Cull Off AlphaToMask On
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
            TEXTURE2D(_Cards); SAMPLER(sampler_Cards); TEXTURE2D(_Area); SAMPLER(sampler_Area); TEXTURE2D(_Woods_); SAMPLER(sampler_Woods_); TEXTURE2D(_Tread); SAMPLER(sampler_Tread); float4 _AreaST, _WoodST, _GrassCar, _TreadAt; float _CardFar;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; float4 c : TEXCOORD2; float fog : TEXCOORD3; float sheen : TEXCOORD4; };
            float h21(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); float3 at = TransformObjectToWorld(float3(0, 0, 0)), ws = TransformObjectToWorld(i.p.xyz), root = TransformObjectToWorld(float3(i.p.x, 0, i.p.z)); float t = i.uv.y, tall = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)), wide = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), deepz = length(float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22)), luck = h21(floor(at.xz * 16));
                float kind = floor((deepz / wide - 1) * 100 + .5); float under = distance(at.xz, _TreadAt.xz) < 30 ? SAMPLE_TEXTURE2D_LOD(_Tread, sampler_Tread, at.xz / 64, 0).r : 0; if (under > .55) kind = 3;      // what is driven over looks it
                o.uv = float2((floor(luck * 4) + i.uv.x) * .25, 1 - (kind + 1 - i.uv.y) * .25);
                float3 g = SAMPLE_TEXTURE2D_LOD(_Area, sampler_Area, root.xz * _AreaST.xy + _AreaST.zw, 0).rgb; float keep = smoothstep(1.0, 1.12, g.g / max(g.r, .001)), deep = SAMPLE_TEXTURE2D_LOD(_Woods_, sampler_Woods_, root.xz * _WoodST.xy + _WoodST.zw, 0).r; float3 base = lerp(g, dot(g, float3(.3, .59, .11)), .18) * .66; base = lerp(base, float3(.105, .165, .04), saturate(deep * 2) * .75); keep = max(keep, step(.08, deep));
                float gust = _GustNow.z > .5 ? gustAt(at.xz) : .25 + .2 * sin(_Time.y + at.x * .2), sway = gust * 1.25 + sin(_Time.y * 2.9 + at.x * 1.7 + at.z + i.p.x * 3) * (.04 + .06 * gust); ws.xz += float2(.866, .5) * sway * t * .85 * tall; ws.y -= tall * sway * sway * t * .24; o.sheen = 3.9 * (1 + .42 * gust * t);      // bent over they show their lighter side: that is the wave you see coming
                ws.y -= under * tall * t * .6;
                float2 off = root.xz - _GrassCar.xz; float d = length(off), push = saturate(1.9 - d) * _GrassCar.w * step(abs(root.y - _GrassCar.y), 2); ws.xz += off / max(d, .01) * push * t * tall; ws.y -= push * tall * t * .75;
                float away = distance(at, _WorldSpaceCameraPos); keep *= saturate((_CardFar - away) / (_CardFar * .22)); ws = lerp(at - float3(0, .05, 0), ws, keep); o.ws = ws; o.cs = TransformWorldToHClip(ws); o.fog = ComputeFogFactor(o.cs.z); o.c = float4(base * lerp(.86, 1.14, luck), t); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 m = SAMPLE_TEXTURE2D(_Cards, sampler_Cards, i.uv); float a = saturate((m.a - .42) / max(fwidth(m.a), .001) + .5); clip(a - .02);
                float3 to = GetWorldSpaceNormalizeViewDir(i.ws), n = float3(0, 1, 0); Light l = GetMainLight(TransformWorldToShadowCoord(i.ws)); float through = pow(saturate(dot(-to, l.direction)), 3) * i.c.a; float3 tint = i.c.rgb * lerp(dot(m.rgb, float3(.3, .59, .11)), m.rgb, .5) * i.sheen;
                float3 c = tint * (SampleSH(n) + l.color * l.shadowAttenuation * (saturate(l.direction.y) * .92 + through * float3(.9, 1.1, .35)));
                #if defined(_ADDITIONAL_LIGHTS)
                { InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalWS = n; inputData.viewDirectionWS = to; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); uint pixelLightCount = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(pixelLightCount) Light q = GetAdditionalLight(lightIndex, i.ws); c += tint * q.color * (q.distanceAttenuation * (saturate(dot(n, q.direction)) * .7 + .3)); LIGHT_LOOP_END }
                #endif
                return half4(MixFog(c, i.fog), a);
            }
            ENDHLSL
        }
    }
}
