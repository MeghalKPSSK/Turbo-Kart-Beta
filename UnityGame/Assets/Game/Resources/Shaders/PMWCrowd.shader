// The people in the streets. Each one is a plain mesh whose corners know which limb they hang from; the walking is done here, so a street full costs the processor nothing.
Shader "PMW/Crowd"
{
    Properties { _Dummy("", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" } Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        float4 _Hip, _Knee, _Shoulder, _Elbow; float _Tone; TEXTURE2D(_Sheet); SAMPLER(sampler_Sheet); float4 _Dyes[40];
        UNITY_INSTANCING_BUFFER_START(Who) UNITY_DEFINE_INSTANCED_PROP(float4, _Pose) UNITY_DEFINE_INSTANCED_PROP(float4, _Dress) UNITY_INSTANCING_BUFFER_END(Who)
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 a : TEXCOORD0; float2 b : TEXCOORD1; float2 t : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 os : TEXCOORD2; nointerpolation float3 dye : TEXCOORD3; float fog : TEXCOORD4; nointerpolation float part : TEXCOORD5; float3 uv : TEXCOORD6; };
        // Turns a point about a joint, forwards for a positive angle. The normal goes with it.
        void hinge(inout float3 p, inout float3 n, float3 j, float a) { float s, c; sincos(a, s, c); float y = p.y - j.y, z = p.z - j.z; p.y = j.y + y * c + z * s; p.z = j.z + z * c - y * s; float2 m = n.yz; n.y = m.x * c + m.y * s; n.z = m.y * c - m.x * s; }
        V vert(A i)
        {
            V o; UNITY_SETUP_INSTANCE_ID(i); float4 pose = UNITY_ACCESS_INSTANCED_PROP(Who, _Pose), dress = UNITY_ACCESS_INSTANCED_PROP(Who, _Dress); float3 p = i.p.xyz, n = i.n; o.os = p;
            float leg = i.a.x, knee = i.a.y, arm = i.b.x, part = floor(i.b.y + .001), elbow = saturate((i.b.y - part) / .9), ph = pose.y, k = pose.z; float other = leg < 0 ? 3.14159 : 0, breath = sin(ph) * .5 + .5;
            float hip = 0, bend = .03, sh = 0, el = .25, drop = 0;
            if (pose.x < .5) { hip = lerp(.42, .85, k) * sin(ph) * leg; bend = lerp(.85, 1.5, k) * max(0, cos(ph + other)) + .06; sh = -lerp(.38, .9, k) * sin(ph) * arm; el = lerp(.3, 1.5, k); drop = -_Hip.y * .92 * (1 - cos(lerp(.42, .85, k) * sin(ph))) * lerp(1, .55, k); }
            else if (pose.x < 1.5) { sh = (.04 + .05 * breath) * abs(arm); el = .22 + .1 * breath; }
            else if (pose.x < 2.5) { sh = (arm < 0 ? .42 + .03 * breath : .04) * abs(arm); el = arm < 0 ? 1.95 : .2; }          // on the phone
            else if (pose.x < 3.5) { sh = .62 * abs(arm); el = .95 + .05 * breath; hip = .12 * abs(leg); }                       // leaning on a rail
            else if (pose.x < 4.5) { hip = 1.42 * abs(leg); bend = 1.42; sh = .5 * abs(arm); el = .8 + .1 * breath; drop = -(_Hip.y - .50); }     // sitting
            else { float up = saturate(.55 + .6 * sin(ph * 2.3 + (arm < 0 ? .9 : 0))); sh = (1.9 + .8 * up) * abs(arm); el = .35; drop = .05 * max(0, sin(ph * 2.3)); }       // cheering
            // Legs, arms and head are separate blocks: what the arms do while walking is each one's own, and the head looks where it likes.
            float own = floor(pose.w + .001), face = (frac(pose.w) - .45) * 3.57;
            if (pose.x < .5 && k < .3) { if (own == 1 && arm < 0) { sh = 1.0 * abs(arm); el = 2.0; } else if (own == 2 && arm > 0) { sh = .06 * abs(arm); el = .06; } else if (own == 3) { sh *= .25; sh += .28 * abs(arm); el = 1.15; } else if (own == 4) { sh *= 1.5; el = .5; } else if (own == 5 && arm > 0) { sh = .75 * abs(arm) + .05 * sin(ph); el = 1.5; } }
            if (own == 6 && arm < 0) { sh = .55 * abs(arm); el = 1.75; }      // holding an umbrella
            if (k > .75) { float up = saturate((k - .75) * 4); sh = lerp(sh, (1.5 + .5 * sin(ph * 1.3 + arm * 2)) * abs(arm), up); el = lerp(el, .9, up); }      // arms up, getting clear
            { float top = smoothstep(_Shoulder.y + .05, _Shoulder.y + .13, p.y) * (1 - saturate(abs(arm) * 4)); float s2, c2; sincos(face * top, s2, c2); p.xz = float2(p.x * c2 + p.z * s2, p.z * c2 - p.x * s2); n.xz = float2(n.x * c2 + n.z * s2, n.z * c2 - n.x * s2); }
            { float foot = smoothstep(_Knee.y * .30, _Knee.y * .17, p.y) * saturate(knee), swing = max(0, cos(ph + other)); hinge(p, n, float3(0, _Knee.y * .17, _Knee.z - .01), foot * (pose.x < .5 ? clamp(bend * lerp(1, .55, swing) - hip, -.45, .7) : bend - hip)); }      // the ankle keeps the sole to the ground
            { float fore = _Elbow.y - _Hip.y * .27, hand = smoothstep(fore + .03, fore - .03, p.y) * step(.5, elbow); hinge(p, n, float3(0, fore, _Elbow.z), hand * (pose.x < .5 ? .16 + .30 * sin(ph - .9 + (arm < 0 ? 3.14159 : 0)) : .14 + .10 * sin(ph * .7 + arm))); }      // the hands trail behind the arms and are never quite still
            hinge(p, n, _Knee.xyz, -bend * knee); hinge(p, n, _Hip.xyz, hip); hinge(p, n, _Elbow.xyz, el * elbow); hinge(p, n, _Shoulder.xyz, sh); p.y += drop; if (pose.x < .5) { float up = saturate((p.y - _Hip.y) * 2); p.z += up * (p.y - _Hip.y) * .16 * k; } p.x += sin(ph * (pose.x < .5 ? 1 : .5)) * .012 * saturate(p.y);
            float dye_ = -1; o.uv = float3(i.t, frac(dress.w * .37 + dress.y * .21) < .72 ? 1 : 0); if (part > 5.5) dye_ = dress.y; float dye = part < .5 ? dress.x : part < 1.5 ? dress.y : part < 2.5 ? dress.z : part < 3.5 ? 6 + fmod(dress.w, 3) : part < 4.5 ? 9 + fmod(dress.w, 5) : 14 + fmod(dress.w + dress.y, 22); if (dye_ >= 0) dye = dye_; o.dye = _Dyes[(int)(dye + .5)].rgb; o.part = part;
            o.ws = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(n); o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z); return o;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n); if (!front) n = -n; float3 a = i.dye; if (i.part > 5.5) { float4 s = SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, i.uv.xy); a = lerp(s.rgb, i.dye * clamp(dot(s.rgb, .3333) / _Tone, .1, 1.6), s.a * i.uv.z); } float3 to = GetWorldSpaceNormalizeViewDir(i.ws); bool cloth = i.part > .5 && i.part < 2.5;
                if (cloth) { float f = sin(i.os.y * 34 + sin(i.os.x * 21 + i.os.z * 17) * 2.2) * .5 + sin(i.os.x * 47 - i.os.y * 12 + i.os.z * 39) * .5; a *= 1 + f * .07; n = normalize(n + float3(f, f * .6, -f) * .07); if (i.part > 1.5) a *= lerp(.82, 1, saturate(i.os.y)); }     // folds
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws)); float ndl = dot(n, l.direction); float3 c = a * (SampleSH(n) + l.color * l.shadowAttenuation * (cloth ? saturate(ndl * .85 + .15) : saturate(ndl))); if (i.part < .5 || i.part > 5.5) c += a * (i.part > 5.5 ? .5 : 1) * l.color * l.shadowAttenuation * (saturate((ndl + .4) / 1.4) - saturate(ndl)) * float3(.5, .2, .12);
                c += SampleSH(reflect(-to, n)) * pow(1 - saturate(dot(n, to)), 4) * .22;
                #if defined(_ADDITIONAL_LIGHTS)
                { InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalWS = n; inputData.viewDirectionWS = to; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); uint pixelLightCount = GetAdditionalLightsCount(); LIGHT_LOOP_BEGIN(pixelLightCount) Light q = GetAdditionalLight(lightIndex, i.ws); c += a * q.color * (q.distanceAttenuation * saturate(dot(n, q.direction) * .9 + .1)); LIGHT_LOOP_END }
                #endif
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            V sv(A i) { V o = vert(i); float3 to = _LightDirection;
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                to = normalize(_LightPosition - o.ws);
                #endif
                o.cs = TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, to)); o.cs = ApplyShadowClamping(o.cs); return o; }
            half4 sf(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            half4 df(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            half4 nf(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
