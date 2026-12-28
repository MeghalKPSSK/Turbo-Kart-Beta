// Cracks, oil, patches and tyre marks: multiplied onto the road, so they take its light and shadow.
Shader "PMW/Decal"
{
    Properties { _MainTex("Map", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" "RenderType"="Transparent" }
        Pass
        {
            Blend DstColor Zero ZWrite Off Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float away : TEXCOORD1; };
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(w); o.uv = i.uv; o.away = distance(w, _WorldSpaceCameraPos); return o; }
            half4 frag(V i) : SV_Target { return half4(lerp(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rrr, 1, saturate((i.away - 60) / 90)), 1); }
            ENDHLSL
        }
    }
}
