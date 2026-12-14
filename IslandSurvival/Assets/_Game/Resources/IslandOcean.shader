Shader "IslandSurvival/Ocean"
{
 Properties { _LightLevel("Light", Range(0,1)) = 1 }
 SubShader
 {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Pass
 {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;};
 float _LightLevel;
 V vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);return o;}
 half4 frag(V i):SV_Target
 {
 float2 p=i.world.xz;float t=_Time.y;
 float a=sin(dot(p,float2(.72,.31))+t*1.1);
 float b=sin(dot(p,float2(-.37,.93))-t*.8);
 float c=sin(dot(p,float2(1.7,-1.2))+t*1.6);
 float3 n=normalize(float3(.12*a+.06*c,1,.14*b));
 float3 v=normalize(_WorldSpaceCameraPos-i.world);
 float fresnel=pow(1-saturate(dot(n,v)),4);
 float3 col=lerp(float3(.025,.20,.25),float3(.27,.48,.59),fresnel);
 col+=.035*(a+b+c);
 col+=pow(saturate(dot(reflect(-normalize(float3(.4,.8,.3)),n),v)),48)*.35;
 col*=lerp(.13,1,_LightLevel);
 return half4(col,1);
 }
 ENDHLSL
 }
 }
}
