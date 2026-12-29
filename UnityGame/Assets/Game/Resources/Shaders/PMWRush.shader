// Streaks of light racing past the edges of the screen while the nitro burns.
Shader "PMW/Rush"
{
    Properties { _MainTex("Map", 2D) = "white" {} _Tint("Tint", Color) = (.4,.7,1,1) _Power("Power", Float) = 0 _Kick("Kick", Float) = 0 _Wide("Aspect", Float) = 1.78 _Clock("Clock", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" } ZWrite Off ZTest Always Cull Off Blend SrcAlpha One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint, _MainTex_ST; float _Power, _Kick, _Wide, _Clock; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            float h(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 45758.5453); }
            float streaks(float a, float r, float many, float pace) { float k = floor(a * many), f = frac(a * many) - .5; float s = h(float2(k, many)); float z = frac(1 / max(r, .05) * .35 + _Clock * pace * (.6 + s) + s * 9); float w = lerp(.10, .34, h(float2(k, 3))); return smoothstep(w, 0, abs(f)) * smoothstep(.0, .12, z) * smoothstep(.55, .12, z) * step(.52, s); }
            half4 frag(V i) : SV_Target
            {
                float2 d = i.uv - float2(.5, .46); d.x *= _Wide; float r = length(d) / 1.02, a = atan2(d.y, d.x) / 6.28318 + .5; float edge = smoothstep(.34, 1, r); float s = streaks(a, r, 90, 1.5) * .8 + streaks(a, r, 47, 1.1);
                float glow = pow(saturate(r), 3.4) * .30; float ring = exp(-pow((r - _Kick * 1.5) / .07, 2)) * saturate(1 - _Kick) * step(.001, _Kick);
                return half4(lerp(_Tint.rgb, 1, s * .55), saturate((s * edge * .50 + glow) * _Power + ring * .32));
            }
            ENDHLSL
        }
    }
}
