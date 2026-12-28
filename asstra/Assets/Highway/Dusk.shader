Shader "Mendeleevsk/Dusk" {
SubShader { Tags {"Queue"="Background" "RenderType"="Background"} Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Dusk.hlsl"
struct V {float4 p:SV_POSITION; float3 d:TEXCOORD0;};
V vert(float3 v:POSITION){V o;o.p=TransformObjectToHClip(v);o.d=v;return o;}
float4 frag(V i):SV_Target{
float3 d=normalize(i.d);float3 c=DuskSky(d);
float s=distance(d,normalize(float3(.057,.077,1)));
c+=float3(1,.42,.097)*1.4*(1-smoothstep(.025,.027,s));
return float4(c,1);}
ENDHLSL
}}}
