// Cloth on a pole, and birds: thin things that bend by themselves. uv.x is how far from what holds it.
Shader "PMW/Cloth"
{
    Properties { _Color("Colour", Color) = (1,1,1,1) _Second("Second colour", Color) = (0,0,0,1) _Bird("Bird", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" } Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PMWGust.hlsl"
            float4 _Color, _Second; float _Bird, _Soak;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; float fog : TEXCOORD2; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); float3 p = i.p.xyz, root = TransformObjectToWorld(float3(0, 0, 0)); float who = frac(dot(root.xz, float2(.137, .271))) * 6.28;
                if (_Bird > .5) { float beat = sin(_Time.y * 9 + who * 3) * saturate(sin(_Time.y * .7 + who) + .7); p.y += abs(p.x) * beat * .9; o.ws = TransformObjectToWorld(p); }
                else { float h = i.uv.x, t = _Time.y * 4.2 + who, gust = .6 + .4 * sin(_Time.y * .8 + who); if (_GustNow.z > .5) gust = .34 + .75 * gustAt(root.xz); o.ws = TransformObjectToWorld(p); float3 side = normalize(TransformObjectToWorldDir(float3(0, 0, 1))); o.ws += side * (sin(h * 7 - t) * .22 + sin(h * 13 - t * 1.7 + p.y * 2) * .07) * h * gust; o.ws.y -= h * h * (.5 * (1 - gust) + .5 * _Soak) + sin(h * 7 - t) * h * .05; }
                o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(cross(ddy(i.ws), ddx(i.ws))), to = GetWorldSpaceNormalizeViewDir(i.ws); if (dot(n, to) < 0) n = -n; float3 a = _Bird > .5 ? _Color.rgb : lerp(_Color.rgb, _Second.rgb, step(.5, frac((i.uv.x * 1.6 + i.uv.y) * 1.5)) * step(abs(i.uv.y - .5), .30)); Light l = GetMainLight(TransformWorldToShadowCoord(i.ws)); float d = dot(n, l.direction);
                return half4(MixFog(a * (SampleSH(n) + l.color * l.shadowAttenuation * (saturate(d) + saturate(-d) * .45)), i.fog), 1);
            }
            ENDHLSL
        }
    }
}
