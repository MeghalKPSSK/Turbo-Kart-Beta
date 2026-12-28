// The sea: two layers of waves carried along by a slow current (flow mapping), sky by angle, sand showing through at the edge.
Shader "PMW/Water"
{
    Properties { _Bump("Waves", 2D) = "bump" {} _Deep("Deep", Color) = (.012,.075,.115,1) _Shallow("Shallow", Color) = (.06,.32,.34,1) }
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
                float2 near = lerp(wave(p * .06 - flow * a * .55), wave(p * .06 + .37 - flow * b * .55), abs(a * 2 - 1)), wide = wave(p * .011 - flow * t * .006); float2 w = near * lerp(.3, .04, saturate(away / 260)) + wide * lerp(.22, .07, saturate(away / 1500)); float3 n = normalize(float3(-w.x, 1, -w.y));
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws); float2 uv = GetNormalizedScreenSpaceUV(i.cs); float deep = max(0, LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - i.eye) * saturate(v.y * 1.5 + .15); float clear = exp(-deep * .45); Light l = GetMainLight();
                float3 body = lerp(_Deep.rgb, _Shallow.rgb, clear) * (.35 + l.color * saturate(l.direction.y) * .5) ; float f = .02 + .98 * pow(1 - saturate(dot(n, v)), 5); float3 r = reflect(-v, n); r.y = abs(r.y); float3 sky = GlossyEnvironmentReflection(r, .12, 1); float3 c = lerp(body, sky, f);
                float3 h = normalize(l.direction + v); c += l.color * (pow(saturate(dot(n, h)), 420) * 5 + pow(saturate(dot(n, h)), 60) * .12);
                float lace = saturate(1 - deep / 1.6) * smoothstep(.1, .55, near.x + near.y + sin(deep * 5 - t * 1.4) * .5 + .25); c = lerp(c, l.color * .75, lace * .8);
                return half4(MixFog(c, i.fog), saturate(deep * 1.6 + lace));
            }
            ENDHLSL
        }
    }
}
