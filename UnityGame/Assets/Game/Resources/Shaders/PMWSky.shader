// Three photographs of a sky, turned so their sun is where ours is, with a deck of cloud that can close over them.
Shader "PMW/Sky"
{
    Properties { _Day("Day", 2D) = "black" {} _Dusk("Dusk", 2D) = "black" {} _Night("Night", 2D) = "black" {} _Mix("Mix", Vector) = (1,0,0,0) _Turn("Turn", Vector) = (0,0,0,0) _Cloud("Cloud", Float) = 0 _CloudLit("Cloud light", Color) = (.7,.72,.76,1) _CloudDark("Cloud dark", Color) = (.35,.37,.42,1) _Air("Horizon", Color) = (.6,.65,.75,1) _Haze("Haze", Float) = .1 _Flash("Flash", Float) = 0 _Drift("Drift", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Mix, _Turn, _CloudLit, _CloudDark, _Air, _Drift; float _Cloud, _Haze, _Flash; CBUFFER_END
            TEXTURE2D(_Day); TEXTURE2D(_Dusk); TEXTURE2D(_Night); SAMPLER(sampler_Day);
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float h(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h(i), h(i + float2(1, 0)), f.x), lerp(h(i + float2(0, 1)), h(i + 1), f.x), f.y); }
            float fbm(float2 p) { float s = 0, a = .5; for (int k = 0; k < 5; k++) { s += a * n(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.1; a *= .5; } return s; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float az = atan2(d.x, d.z) / 6.2831853; float v = asin(clamp(d.y, -1, 1)) / 3.14159265 + .5; v = max(v, .502); float3 c = 0;
                if (_Mix.x > .002) c += SAMPLE_TEXTURE2D_LOD(_Day, sampler_Day, float2(frac(az + _Turn.x), v), 0).rgb * _Mix.x; if (_Mix.y > .002) c += SAMPLE_TEXTURE2D_LOD(_Dusk, sampler_Day, float2(frac(az + _Turn.y), v), 0).rgb * _Mix.y; if (_Mix.z > .002) c += SAMPLE_TEXTURE2D_LOD(_Night, sampler_Day, float2(frac(az + _Turn.z), v), 0).rgb * _Mix.z; c *= float3(1.32, 1.28, 1.22) * lerp(1, 1.25, _Mix.z);
                if (_Cloud > .01) { float2 q = d.xz / (max(d.y, 0) + .16); float a = fbm(q * .55 + _Drift.xy), b = fbm(q * 1.7 - _Drift.yx * 1.6 + a * 1.4); float body = a * .72 + b * .38; float cover = smoothstep(.98 - _Cloud * 1.02, 1.12 - _Cloud * .82, body); float3 g = lerp(_CloudDark.rgb, _CloudLit.rgb, saturate((b - .18) * 1.5 + (.5 - a) * .5)); g += _Flash * float3(.9, 1, 1.25) * smoothstep(.3, .75, b); c = lerp(c, g, cover * saturate(_Cloud * 1.6)); }
                c = lerp(c, _Air.rgb * (1 + _Flash * .5), saturate(exp(-max(d.y, 0) * lerp(16, 1.6, _Haze)) * saturate(_Haze * 3 + .15)));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
