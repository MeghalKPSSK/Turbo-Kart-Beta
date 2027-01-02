// A whole block seen from far off: its own colours, sky, sun and haze, and nothing else. No lookups at all, so a skyline costs next to nothing.
Shader "PMW/Far"
{
    Properties { _Dummy("", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Dummy; CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 col : COLOR; };
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; half3 col : TEXCOORD3; };
        V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.fog = ComputeFogFactor(o.cs.z); o.col = saturate(i.col.rgb); return o; }
        float3 facing(float3 n) { return dot(n, n) > .01 ? normalize(n) : float3(0, 1, 0); }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            half4 frag(V i) : SV_Target
            {
                float3 n = facing(i.n); float3 sky = n.y > 0 ? lerp(unity_AmbientEquator.rgb, unity_AmbientSky.rgb, n.y) : lerp(unity_AmbientEquator.rgb, unity_AmbientGround.rgb, -n.y); float3 to = i.ws - _WorldSpaceCameraPos; float away = length(to); to /= max(away, 1);
                float3 c = i.col * (sky + _MainLightColor.rgb * saturate(dot(n, _MainLightPosition.xyz))); c = MixFog(c, i.fog); c += _MainLightColor.rgb * pow(saturate(dot(to, _MainLightPosition.xyz)), 5) * (1 - exp(-away * .00035)) * .16; return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return half4(facing(i.n), 0); }
            ENDHLSL
        }
    }
}
