Shader "IslandSurvival/IslandSky"
{
    Properties
    {
        _Daylight("Daylight", Range(0,1)) = 1
        _Overcast("Overcast", Range(0,1)) = 0
        _HorizonColor("Horizon", Color) = (.72,.80,.85,1)
        _SunColor("Sun", Color) = (1,.96,.86,1)
        _SunDirection("Sun direction", Vector) = (.4,.8,.3,0)
        _WindStrength("Wind", Range(0,1)) = .3
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 dir:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float4 _SunDirection;
                half4 _HorizonColor, _SunColor;
                half _Daylight, _Overcast, _WindStrength;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.dir=v.positionOS.xyz;
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 d=normalize(i.dir);
                float altitude=saturate(d.y);
                half3 zenith=lerp(half3(.008,.015,.038),half3(.075,.25,.49),_Daylight);
                zenith=lerp(zenith,lerp(half3(.025,.038,.06),half3(.34,.40,.46),_Daylight),_Overcast*.8);
                half3 color=lerp(_HorizonColor.rgb,zenith,smoothstep(0,.85,altitude));

                float sunDot=saturate(dot(d,normalize(_SunDirection.xyz)));
                float glow=pow(sunDot,18)*.28 + smoothstep(.9996,.99988,sunDot)*1.3;
                color+=_SunColor.rgb*glow*_Daylight*(1-_Overcast*.93)*smoothstep(0,.04,d.y);

                float2 uv=d.xz/max(.08,d.y)*2.1 + float2(.012,.004)*_Time.y*lerp(.4,2,_WindStrength);
                float n=noise(uv)*.58+noise(uv*2.03)*.28+noise(uv*4.1)*.14;
                float coverage=smoothstep(lerp(.53,.30,_Overcast),lerp(.76,.60,_Overcast),n);
                coverage*=smoothstep(.025,.24,d.y);
                half3 cloud=lerp(half3(.055,.075,.11),lerp(half3(.56,.63,.69),half3(.94,.94,.88),n),_Daylight);
                cloud*=lerp(1,.72,_Overcast);
                // Angular sun shafts, occluded by both the cloud field and the depth-tested skyline.
                float3 sunDir=normalize(_SunDirection.xyz);
                float3 tangent=normalize(cross(sunDir,abs(sunDir.y)<.98 ? float3(0,1,0) : float3(0,0,1)));
                float2 ray=float2(dot(d,tangent),dot(d,cross(tangent,sunDir)));
                float2 band=ray/max(length(ray),.0001);
                float shafts=noise(band*9+_Time.y*.011)*.72+noise(band*28-_Time.y*.019)*.28;
                float beamMask=smoothstep(.72,.99,sunDot)*(1-smoothstep(.997,1,sunDot))
                    *smoothstep(.005,.15,d.y)*smoothstep(.035,.18,sunDir.y);
                color+=_SunColor.rgb*pow(saturate(shafts),3)*beamMask*(1-_Overcast)*.62;
                cloud+=_SunColor.rgb*pow(sunDot,10)*coverage*(1-coverage)*.9*_Daylight;
                color=lerp(color,cloud,coverage);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
