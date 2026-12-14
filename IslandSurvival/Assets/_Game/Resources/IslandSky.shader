Shader "IslandSurvival/IslandSky"
{
 Properties { _Daylight ("Daylight", Range(0,1)) = 1 _Overcast ("Overcast", Range(0,1)) = 0 }
 SubShader
 {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass
 {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata { float4 vertex:POSITION; };
 struct v2f { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 float _Daylight, _Overcast;
 half4 frag(v2f i):SV_Target
 {
 float3 d=normalize(i.dir);
 float h=saturate(d.y);
 float3 col=lerp(float3(.72,.83,.89),float3(.19,.43,.70),pow(h,.55));
 float2 uv=d.xz/max(.08,d.y)*2.2+float2(_Time.y*.012,_Time.y*.004);
 float n=noise(uv)*.55+noise(uv*2.03)*.28+noise(uv*4.1)*.12+noise(uv*8.2)*.05;
 float cloud=smoothstep(.48,.72,n)*smoothstep(.02,.18,d.y);
 col=lerp(col,lerp(float3(.70,.76,.80),float3(1,.98,.93),smoothstep(.48,.78,n)),cloud);
 col=lerp(col,float3(.42,.46,.51),_Overcast*.65);
 col=lerp(float3(.018,.028,.065),col,_Daylight);
 return half4(col,1);
 }
 ENDHLSL
 }
 }
 Fallback Off
}
