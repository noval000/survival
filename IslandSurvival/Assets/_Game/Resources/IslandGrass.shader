Shader "IslandSurvival/Grass"
{
    Properties
    {
        _WindStrength("Wind", Range(0,1)) = .3
        _AmbientColor("Ambient", Color) = (.6,.68,.76,1)
        _FadeDistance("Fade distance", Float) = 36
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _AmbientColor;
                half _WindStrength;
                float _FadeDistance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float3 p=TransformObjectToWorld(v.positionOS.xyz);
                float h=saturate(v.positionOS.y*1.9);
                float wind=lerp(.035,.22,_WindStrength);
                p.x+=sin(root.x*.22+root.z*.17+_Time.y*lerp(.8,2.1,_WindStrength))*h*h*wind;
                p.z+=cos(root.z*.19+_Time.y*1.1)*h*h*wind*.55;
                float distanceToView=length(root.xz-_WorldSpaceCameraPos.xz);
                float fade=1-smoothstep(_FadeDistance*.72,_FadeDistance,distanceToView);
                p=lerp(root,p,fade);
                o.positionCS=TransformWorldToHClip(p);
                o.fog=ComputeFogFactor(o.positionCS.z);
                half variation=sin(root.x*.71+root.z*.93)*.5+.5;
                half3 tips=lerp(half3(.16,.27,.055),half3(.34,.38,.115),variation);
                half3 albedo=lerp(half3(.045,.075,.025),tips,h);
                Light sun=GetMainLight();
                half face=abs(dot(TransformObjectToWorldNormal(v.normalOS),sun.direction));
                // Thin leaves transmit a little light on both sides.
                half3 illumination=_AmbientColor.rgb*.75+sun.color*(.18+.32*face);
                o.color=albedo*illumination;
                return o;
            }

            half4 frag(Varyings i):SV_Target
            {
                return half4(MixFog(i.color,i.fog),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
