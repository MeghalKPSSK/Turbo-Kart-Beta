// Over the finished picture: small shadows where things touch, and shafts of sun through whatever is in the way.
Shader "PMW/Air"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZTest Always ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _SunAt, _SunDir, _SunTint; float _Crisp, _Toon, _Soak;      // _SunAt: on screen, z how much it is in view
            bool open(float raw) { return raw == UNITY_RAW_FAR_CLIP_VALUE; }
            float3 tap(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb; }
            // Brush strokes: of the four patches round a point, the plainest one gives the colour.
            float3 brush(float2 uv, float3 c, float2 t) { float3 best = c; float least = 1e9; [unroll] for (int q = 0; q < 4; q++) { float2 d = float2(q & 1 ? 1 : -1, q & 2 ? 1 : -1) * t; float3 a = tap(uv + d * float2(.5, .5)), b = tap(uv + d * float2(2.2, .6)), e = tap(uv + d * float2(.6, 2.2)), f = tap(uv + d * float2(2.3, 2.3)), m = (a + b + e + f) * .25; float3 v = (a - m) * (a - m) + (b - m) * (b - m) + (e - m) * (e - m) + (f - m) * (f - m); float w = dot(v, float3(.3, .59, .11)) / (dot(m, m) + .002); if (w < least) { least = w; best = m; } } return lerp(best, c, smoothstep(.012, .05, least)); }
            // Light falls in steps with narrow edges instead of one smooth slope.
            float3 steps(float3 c) { float l = max(dot(c, float3(.3, .59, .11)), 1e-4), x = log2(l * 14 + 1) * 1.9, n = floor(x), f = x - n; x = n + smoothstep(.40, .60, f); float to = (exp2(x / 1.9) - 1) / 14; c *= lerp(1, to / l, .72); return max(0, lerp(dot(c, float3(.3, .59, .11)), c, 1.22)); }
            // Ink where one thing ends in front of another, thinner with distance.
            float ink(float2 uv, float raw) { float2 t = _BlitTexture_TexelSize.xy * 1.15; float d = LinearEyeDepth(raw, _ZBufferParams); if (d > 170) return 0; float a = LinearEyeDepth(SampleSceneDepth(uv + float2(t.x, t.y)), _ZBufferParams), b = LinearEyeDepth(SampleSceneDepth(uv - float2(t.x, t.y)), _ZBufferParams), e = LinearEyeDepth(SampleSceneDepth(uv + float2(t.x, -t.y)), _ZBufferParams), f = LinearEyeDepth(SampleSceneDepth(uv - float2(t.x, -t.y)), _ZBufferParams); float g = max(abs(a + b - 2 * d), abs(e + f - 2 * d)) / d; return smoothstep(.022, .07, g) * (1 - d / 170); }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb; float raw = SampleSceneDepth(uv), dither = InterleavedGradientNoise(i.positionCS.xy, 0);
                if (_Toon > .5) { c = steps(brush(uv, c, _BlitTexture_TexelSize.xy * 1.25)); }
                else if (_Crisp > .5 && !open(raw))
                {
                    // Sharpens by the four neighbours, never past the lightest or darkest of them, so no halos round lamps.
                    float2 t = _BlitTexture_TexelSize.xy; float3 n = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(0, t.y)).rgb, s = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - float2(0, t.y)).rgb, e = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(t.x, 0)).rgb, w = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - float2(t.x, 0)).rgb;
                    float3 lo = min(c, min(min(n, s), min(e, w))), hi = max(c, max(max(n, s), max(e, w))); c = clamp(c + (c - (n + s + e + w) * .25) * .55, lo, hi);
                }
                if (_Soak > .15 && !open(raw))
                {
                    // Wet ground gives back what stands on it: the look along the mirrored ray, for level ground near you only.
                    float3 w = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); float away = distance(w, _WorldSpaceCameraPos); if (away < 60)
                    {
                        float2 t = _BlitTexture_TexelSize.xy; float3 wx = ComputeWorldSpacePosition(uv + float2(t.x * 2, 0), SampleSceneDepth(uv + float2(t.x * 2, 0)), UNITY_MATRIX_I_VP) - w, wy = ComputeWorldSpacePosition(uv + float2(0, t.y * 2), SampleSceneDepth(uv + float2(0, t.y * 2)), UNITY_MATRIX_I_VP) - w; float3 n = normalize(cross(wy, wx)); n *= sign(n.y);
                        if (n.y > .985)
                        {
                            float3 to = normalize(w - _WorldSpaceCameraPos), r = reflect(to, float3(0, 1, 0)); float2 q2 = w.xz * .35; float pool = saturate(sin(q2.x + sin(q2.y * 1.3)) * sin(q2.y * .8 + sin(q2.x * .6)) * 1.4 + _Soak * 1.1 - .35); r.xz += sin(w.zx * 9 + _Time.y * 2) * .006; float go = .35 + dither * .5; float3 hit = 0; float got = 0;
                            [loop] for (int k = 0; k < 18; k++) { float3 q = w + r * go; float4 h = mul(UNITY_MATRIX_VP, float4(q, 1)); float2 s = ComputeNormalizedDeviceCoordinates(q, UNITY_MATRIX_VP); if (h.w < .1 || any(s != saturate(s))) break; float d = LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams); float gap = h.w - d; if (gap > 0 && gap < go * .35 + .6) { hit = tap(s); float2 e = saturate((.5 - abs(s - .5)) * 8); got = e.x * e.y; break; } go *= 1.32; }
                            float f = .04 + .96 * pow(1 - saturate(-to.y), 4); c = lerp(c, min(hit, 6), got * f * lerp(.35, .95, pool) * saturate(_Soak * 1.3) * saturate((60 - away) / 20));
                        }
                    }
                }
                if (!open(raw))
                {
                    float3 w = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); float away = distance(w, _WorldSpaceCameraPos);
                    if (away < 28)
                    {
                        float hidden = 0; const int n = 6; float reach = .5 + away * .012; [loop] for (int k = 0; k < n; k++) { float3 q = w + _SunDir.xyz * (reach * (k + .3 + dither) / n + .025 + away * .0016); float4 h = mul(UNITY_MATRIX_VP, float4(q, 1)); float2 s = ComputeNormalizedDeviceCoordinates(q, UNITY_MATRIX_VP); float gap = h.w - LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams); if (gap > .015 + away * .001 && gap < .3) { hidden = 1 - k / (float)n * .6; break; } }
                        c *= 1 - hidden * .42 * saturate((28 - away) / 10);
                    }
                }
                if (_SunAt.z > .06)
                {
                    float2 to = _SunAt.xy - uv; float lit = 0, weight = 1, total = 0; const int n = 12; [loop] for (int k = 0; k < n; k++) { float2 s = uv + to * ((k + dither) / n) * .92; lit += weight * (all(s == saturate(s)) && open(SampleSceneDepth(s)) ? 1 : 0); total += weight; weight *= .94; }
                    float near = saturate(1 - length(to * float2(_ScreenParams.x / _ScreenParams.y, 1)) * .75); c += _SunTint.rgb * (lit / total) * near * near * _SunAt.z * .2;
                }
                if (_Toon > .5 && !open(raw)) c *= 1 - .88 * ink(uv, raw);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
