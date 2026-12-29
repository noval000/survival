Shader "IslandSurvival/FieldSurface"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct InData { float4 v:POSITION; float3 n:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct OutData { float4 clipPos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1;
                float3 local:TEXCOORD2; half4 tint:COLOR; };
            OutData vert(InData a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                OutData o;
                o.local = a.v.xyz;
                o.p = TransformObjectToWorld(o.local);
                o.clipPos = TransformWorldToHClip(o.p);
                o.n = TransformObjectToWorldNormal(a.n);
                o.tint = half4(a.color.rgb, ComputeFogFactor(o.clipPos.z));
                return o;
            }
            float grain(float3 p)
            {
                float3 a = frac(floor(p)*.1031);
                a += dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            half4 frag(OutData i):SV_Target
            {
                half3 n = normalize(i.n);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.p));
                half3 eye = GetWorldSpaceNormalizeViewDir(i.p);
                half3 baseColor = i.tint.rgb;
                half metal = saturate((baseColor.b - baseColor.r + .03h)*12.h);
                #ifndef UNITY_COLORSPACE_GAMMA
                baseColor = SRGBToLinear(baseColor);
                #endif
                float detail = saturate(1.0-length(_WorldSpaceCameraPos-i.p)*.055);
                half wear = (grain(i.local*float3(43,142,43))-.5)*.24
                    + (grain(i.local*float3(14,32,14))-.5)*.12;
                baseColor *= 1 + detail*wear;
                half3 radiance = sun.color*sun.shadowAttenuation*saturate(dot(n,sun.direction));
                half spec = pow(saturate(dot(n,normalize(sun.direction+eye))),24);
                half3 lit = baseColor*(max(SampleSH(n),half3(.16,.17,.19))+radiance)
                    + radiance * spec * (.055h + metal*.26h);
                return half4(MixFog(lit,i.tint.a),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
