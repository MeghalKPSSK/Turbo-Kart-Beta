Shader "PMW/Fx"
{
    Properties { _MainTex("Map", 2D) = "white" {} [HDR] _Color("Colour", Color) = (1,1,1,1) _Dst("Blend", Float) = 10 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } ZWrite Off Cull Off Offset -1, -1 Blend SrcAlpha [_Dst]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; float4 _MainTex_ST; float _Dst; CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.c = i.c; o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color * i.c; }
            ENDHLSL
        }
    }
}
