// A jet of burning gas. The mesh is a tube along Z; uv.y runs from the pipe to the tip.
Shader "PMW/Nitro"
{
    Properties { [HDR] _Hot("Core", Color) = (6,7,9,1) [HDR] _Color("Flame", Color) = (.5,1.6,6,1) _Power("Power", Range(0,1)) = 1 _Seed("Seed", Float) = 0 _Inner("Inner", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" } ZWrite Off Cull Off Blend One One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Hot, _Color; float _Power, _Seed, _Inner; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; };
            float h2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7)) + _Seed) * 43758.5453); }
            float ns(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + 1), f.x), f.y); }
            float fb(float2 p) { return ns(p) * .55 + ns(p * 2.1 + 7) * .3 + ns(p * 4.3 + 3) * .15; }
            V vert(A i) { V o; float t = _Time.y; float y = i.uv.y; float3 p = i.p.xyz; float w = y * y * .09; p.x += (ns(float2(y * 3 - t * 9, 1)) - .5) * w * 2; p.y += (ns(float2(y * 3 - t * 8, 9)) - .5) * w * 2 + y * y * .05; float3 ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(ws); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); o.v = GetWorldSpaceViewDir(ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y, y = i.uv.y; float face = abs(dot(normalize(i.n), normalize(i.v))); float body = pow(face, _Inner > .5 ? 1.1 : 1.9);
                float lick = fb(float2(i.uv.x * 6, y * 4 - t * 13)); float tip = smoothstep(1.02, .25 + lick * .5, y) * smoothstep(0, .03, y);
                float beads = pow(saturate(.5 + .5 * cos(y * 34 - 1.2)), 3) * exp(-y * 3.6);       // shock diamonds
                float3 c = lerp(_Hot.rgb, _Color.rgb, saturate(y * (_Inner > .5 ? 1.5 : 4) + (1 - face) * .7)); c += _Hot.rgb * beads * (_Inner > .5 ? 1.3 : .25); c *= .65 + lick * .8;
                return half4(c * body * tip * _Power * (_Inner > .5 ? .9 : .42), 1);
            }
            ENDHLSL
        }
    }
}
