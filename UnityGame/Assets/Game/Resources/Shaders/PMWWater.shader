// The sea: two layers of waves carried along by a slow current (flow mapping), sky by angle, sand showing through at the edge.
Shader "PMW/Water"
{
    Properties { _Bump("Waves", 2D) = "bump" {} _Deep("Deep", Color) = (.010,.070,.125,1) _Shallow("Shallow", Color) = (.07,.36,.36,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Deep, _Shallow; CBUFFER_END
            TEXTURE2D(_Bump); SAMPLER(sampler_Bump);
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float eye : TEXCOORD1; float fog : TEXCOORD2; };
            V vert(float4 p : POSITION) { V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); o.eye = -TransformWorldToView(o.ws).z; o.fog = ComputeFogFactor(o.cs.z); return o; }
            float2 wave(float2 uv) { return SAMPLE_TEXTURE2D(_Bump, sampler_Bump, uv).xy * 2 - 1; }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.ws.xz; float away = distance(i.ws, _WorldSpaceCameraPos), t = _Time.y; float2 flow = normalize(float2(.8, .55) + .6 * float2(sin(p.y * .004), cos(p.x * .003))); float a = frac(t * .11), b = frac(t * .11 + .5);
                // four sizes of wave: ripples, chop, swell, and wind patches that roughen some of the sea and leave the rest calm
                float2 near = lerp(wave(p * .06 - flow * a * .55), wave(p * .06 + .37 - flow * b * .55), abs(a * 2 - 1)), fine = wave(p * .21 - flow * t * .09), wide = wave(p * .011 - flow * t * .006), swell = wave(p * .0031 + float2(.0021, .0034) * t); float gust = saturate(.55 + wide.x * .9 + swell.y * 1.1);
                float2 w = near * lerp(.34, .07, saturate(away / 320)) * (.55 + .7 * gust) + fine * .16 * saturate(1 - away / 70) + wide * lerp(.24, .13, saturate(away / 1500)) + swell * .10; float3 n = normalize(float3(-w.x, 1, -w.y));
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws); float2 uv = GetNormalizedScreenSpaceUV(i.cs); float behind = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), through = max(0, behind - i.eye); Light l = GetMainLight();
                float3 floor_ = _WorldSpaceCameraPos + (i.ws - _WorldSpaceCameraPos) * (behind / max(i.eye, .01)); float deep = max(0, i.ws.y - floor_.y);                                             // how deep it is straight down, whatever the angle
                float path = min(through, deep * 3 + .15); float3 seen = exp(-path * float3(.62, .17, .13)); float light = .30 + Luminance(l.color) * saturate(l.direction.y + .12) * .62;
                float3 body = lerp(_Deep.rgb, _Shallow.rgb, exp(-deep * .26)) * light * (.8 + .4 * gust); body += float3(.02, .16, .13) * light * saturate(w.x * v.x + w.y * v.z + .05) * saturate(1 - away / 200);   // light through the backs of the waves
                float f = .02 + .98 * pow(1 - saturate(dot(n, v)), 5); f *= lerp(1, .55, saturate(away / 500)); float3 r = reflect(-v, n); r.y = abs(r.y) + .04; float3 sky = GlossyEnvironmentReflection(normalize(r), .16, 1); sky = lerp(sky, sky * float3(.60, .80, 1.02), .8); float3 c = lerp(body, sky, f * .85);
                float3 h = normalize(l.direction + v); float s = saturate(dot(n, h)); c += l.color * (pow(s, lerp(520, 140, saturate(away / 600))) * lerp(6, 1.6, saturate(away / 600)) + pow(s, 48) * .10) * saturate(l.direction.y * 6);
                // foam: lines rolling in to the shore, lace left behind them, and white horses out at sea where the wind is
                float churn = near.x * .6 + fine.y * .5 + wide.y * .5; float roll = frac(deep * .42 + t * .085 + wide.x * .35); float surf = smoothstep(.80, .97, roll) * smoothstep(1, .97, roll) * saturate(1 - deep / 3.4) * smoothstep(-.25, .35, churn); float lace = saturate(1 - deep / .8) * smoothstep(-.15, .4, churn + .12);
                float caps = smoothstep(.66, 1, gust) * smoothstep(.42, .66, near.x + fine.x * .45) * saturate(1 - away / 900) * step(3, deep); float foam = saturate(surf * 1.3 + lace + caps * .55); c = lerp(c, (l.color * (.3 + .5 * saturate(l.direction.y)) + unity_AmbientSky.rgb * .35), foam * .88);
                float alpha = saturate(max(1 - seen.g * .96, foam) * smoothstep(0, .06, deep)); c = lerp(c, MixFog(c, i.fog), .72);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
