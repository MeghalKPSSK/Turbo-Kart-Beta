// Smoke and dust. Mist is worked out at the corners of each puff, never per pixel; the puffs themselves are drawn into a picture of half the size (Haze.cs), however many lie over each other, and laid over the scene once.
Shader "PMW/Smoke"
{
    Properties { _MainTex("Map", 2D) = "white" {} [HDR] _Color("Colour", Color) = (1,1,1,1) _Dst("Blend", Float) = 10 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } ZWrite Off Cull Off
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; float4 _MainTex_ST; float _Dst; CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _HazeHalf;
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 sp : TEXCOORD1; };
            V body(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.c = i.c * _Color; o.c.rgb = MixFog(o.c.rgb, ComputeFogFactor(o.cs.z)); o.uv = i.uv; o.sp = ComputeScreenPos(o.cs); return o; }
        ENDHLSL
        Pass      // the old way, at full size
        {
            Tags { "LightMode"="UniversalForward" } Offset -1, -1 Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            V vert(A i) { V o = body(i); if (_HazeHalf > .5) o.cs = float4(2, 2, 2, 1); return o; }
            half4 frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c; }
            ENDHLSL
        }
        Pass      // at half size: alpha keeps how much of the scene still shows through
        {
            Tags { "LightMode"="PMWHaze" } ZTest Always Blend SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            V vert(A i) { return body(i); }
            half4 frag(V i) : SV_Target { half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c; float d = LinearEyeDepth(SampleSceneDepth(i.sp.xy / i.sp.w), _ZBufferParams); c.a *= saturate((d - i.sp.w) * 6 + .5); return c; }
            ENDHLSL
        }
    }
}
