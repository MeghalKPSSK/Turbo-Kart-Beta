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
            float4 _SunAt, _SunDir, _SunTint;      // _SunAt: on screen, z how much it is in view
            bool open(float raw) { return raw == UNITY_RAW_FAR_CLIP_VALUE; }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb; float raw = SampleSceneDepth(uv), dither = InterleavedGradientNoise(i.positionCS.xy, 0);
                if (!open(raw))
                {
                    float3 w = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); float away = distance(w, _WorldSpaceCameraPos);
                    if (away < 40)
                    {
                        float hidden = 0; const int n = 10; float reach = .5 + away * .012; [loop] for (int k = 0; k < n; k++) { float3 q = w + _SunDir.xyz * (reach * (k + .3 + dither) / n + .025 + away * .0016); float4 h = mul(UNITY_MATRIX_VP, float4(q, 1)); float2 s = ComputeNormalizedDeviceCoordinates(q, UNITY_MATRIX_VP); float gap = h.w - LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams); if (gap > .015 + away * .001 && gap < .3) { hidden = 1 - k / (float)n * .6; break; } }
                        c *= 1 - hidden * .42 * saturate((40 - away) / 15);
                    }
                }
                if (_SunAt.z > .01)
                {
                    float2 to = _SunAt.xy - uv; float lit = 0, weight = 1, total = 0; const int n = 26; [loop] for (int k = 0; k < n; k++) { float2 s = uv + to * ((k + dither) / n) * .92; lit += weight * (all(s == saturate(s)) && open(SampleSceneDepth(s)) ? 1 : 0); total += weight; weight *= .97; }
                    float near = saturate(1 - length(to * float2(_ScreenParams.x / _ScreenParams.y, 1)) * .75); c += _SunTint.rgb * (lit / total) * near * near * _SunAt.z * .2;
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
