Shader "IslandSurvival/Grass"
{
 SubShader
 {
 Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Cull Off
 Pass
 {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Attributes {float4 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Varyings {float4 positionCS:SV_POSITION;float height:TEXCOORD0;float variation:TEXCOORD1;};
 Varyings vert(Attributes v)
 {
 UNITY_SETUP_INSTANCE_ID(v);
 Varyings o;
 float3 p=TransformObjectToWorld(v.positionOS.xyz);
 float h=saturate(v.positionOS.y*2);
 p.x+=sin(p.x*.22+p.z*.17+_Time.y*1.6)*h*h*.12;
 p.z+=cos(p.z*.19+_Time.y*1.1)*h*h*.07;
 o.positionCS=TransformWorldToHClip(p);
 o.height=h;
 o.variation=sin(p.x*.7+p.z*.9)*.5+.5;
 return o;
 }
 half4 frag(Varyings i):SV_Target
 {
 return half4(lerp(float3(.12,.20,.055),lerp(float3(.29,.40,.10),float3(.43,.48,.16),i.variation),i.height),1);
 }
 ENDHLSL
 }
 }
 Fallback Off
}
