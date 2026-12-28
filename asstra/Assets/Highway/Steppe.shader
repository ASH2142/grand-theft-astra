Shader "Mendeleevsk/Steppe" {
SubShader { Tags {"RenderType"="Opaque"} Cull Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Dusk.hlsl"
float _HazeEnd;
struct V{float4 p:SV_POSITION;float4 c:COLOR;float3 w:TEXCOORD0;};
V vert(float3 v:POSITION,float4 c:COLOR,float3 n:NORMAL){
V o;o.w=TransformObjectToWorld(v);o.p=TransformWorldToHClip(o.w);
float3 N=TransformObjectToWorldNormal(n);
o.c=float4(c.rgb*(.57+.38*saturate(N.y)+.36*saturate(dot(N,normalize(float3(-.45,.34,.82)))))*float3(1,.82,.69),c.a);return o;}
float noise(float2 p){float3 a=frac(floor(p).xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z)-.5;}
float4 frag(V i):SV_Target{
float r=distance(i.w,_WorldSpaceCameraPos)*lerp(1,.095,saturate((_WorldSpaceCameraPos.y-15)/240));
float2 p=i.w.xz+i.w.y*float2(.45,1);
float grain=(noise(p*35)*.65+noise(p*15)*.52+noise(p*6)*.32)*saturate(1-r/42)+noise(p*1.1)*.14;
float3 c=i.c.rgb*(1+grain*i.c.a*1.85);
c*=.56+.44*MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
// Light haze that closes completely right before the draw distance.
float end=_HazeEnd>0?_HazeEnd:650;
float haze=1-exp(-.0017*r)*(1-smoothstep(.42*end,.96*end,r));
c=lerp(c,lerp(float3(.82,.35,.145),DuskSky(normalize(i.w-_WorldSpaceCameraPos)),smoothstep(.2*end,.75*end,r)),haze);
return float4(c,1);}
ENDHLSL
}}}
