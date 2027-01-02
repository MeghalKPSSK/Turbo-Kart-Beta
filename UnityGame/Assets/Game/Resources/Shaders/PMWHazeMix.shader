// Lays the half-size smoke over the scene. Of the four nearest small pixels those at the same depth count most, so nothing bleeds round the edge of a car.
Shader "PMW/HazeMix"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZTest Always ZWrite Off Cull Off Blend One SrcAlpha, Zero One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord, size = _BlitTexture_TexelSize.zw, at = uv * size - .5, base = floor(at), f = at - base; float here = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); half4 sum = 0; float all = 0;
                half4 plain = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv); if (plain.a > .995) return plain;
                [unroll] for (int k = 0; k < 4; k++) { float2 o = float2(k & 1, k >> 1), q = (base + o + .5) / size; float w = (o.x > .5 ? f.x : 1 - f.x) * (o.y > .5 ? f.y : 1 - f.y) / (.02 + abs(LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams) - here) / here); sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, q) * w; all += w; }
                return sum / max(all, 1e-4);
            }
            ENDHLSL
        }
    }
}
