Shader "IslandSurvival/Ocean"
{
    Properties
    {
        _LightLevel("Light", Range(0,1)) = 1
        _Overcast("Overcast", Range(0,1)) = 0
        _WindStrength("Wind", Range(0,1)) = .3
        _HorizonColor("Horizon", Color) = (.72,.80,.85,1)
        _SunColor("Sun", Color) = (1,.96,.86,1)
        _SunDirection("Sun direction", Vector) = (.4,.8,.3,0)
        _CoastalDepth("Coastal depth", 2D) = "white" {}
        _TerrainRect("Terrain rectangle", Vector) = (0,0,1,1)
        _HasCoast("Coastal depth available", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CoastalDepth);
            SAMPLER(sampler_CoastalDepth);
            CBUFFER_START(UnityPerMaterial)
                float4 _TerrainRect, _SunDirection;
                half4 _HorizonColor, _SunColor;
                half _LightLevel, _Overcast, _WindStrength, _HasCoast;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float distanceToView = length(_WorldSpaceCameraPos - i.world);
                float detail = 1 - smoothstep(35, 180, distanceToView);
                float t = _Time.y;
                float2 phase = float2(dot(p,float2(.45,.24)) + t*.85, dot(p,float2(-.26,.68)) - t*.66);
                float fine = dot(p,float2(2.1,-1.7)) + t*1.9;
                float amplitude = lerp(.07,.20,_WindStrength);
                float3 n = normalize(float3(amplitude*cos(phase.x)+.055*cos(fine)*detail,1,
                                              amplitude*cos(phase.y)+.035*sin(fine)*detail));
                half fresnel = .02 + .98*pow(1-saturate(dot(n,view)),5);

                float2 uv = (p-_TerrainRect.xy)/max(_TerrainRect.zw,float2(1,1));
                float onTerrain = step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                // The height samples cover the terrain vertices, including its edges.
                uv = (saturate(uv)*255+.5)/256;
                half depth = lerp(1,SAMPLE_TEXTURE2D(_CoastalDepth,sampler_CoastalDepth,uv).r,
                                  onTerrain*_HasCoast);
                half shallow = 1-smoothstep(.04,.65,depth);
                half3 deepColor = half3(.018,.105,.15);
                half3 shallowColor = half3(.065,.30,.27);
                half3 water = lerp(deepColor,shallowColor,shallow)*lerp(.14,1,_LightLevel);
                water *= lerp(1,.70,_Overcast);
                half3 reflection = lerp(_HorizonColor.rgb*.55,_HorizonColor.rgb,fresnel);
                half3 color = lerp(water,reflection,fresnel);
                float3 sun = normalize(_SunDirection.xyz);
                float glint = pow(saturate(dot(n,normalize(sun+view+float3(0,.0001,0)))),lerp(100,35,_WindStrength));
                color += glint*_SunColor.rgb*saturate(sun.y)*.65;
                // Low-frequency wave fronts break up the shallow band near shore.
                half wave = smoothstep(.60,.95,sin(phase.x+phase.y*.4)*.5+.5);
                half foam = wave*(1-smoothstep(.05,.24,depth))*detail*onTerrain*_HasCoast;
                color = lerp(color,half3(.66,.75,.70)*lerp(.18,1,_LightLevel),foam*.45);
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
}
