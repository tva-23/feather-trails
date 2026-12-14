Shader "Feather/Cascade" {
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
Pass { Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0){V o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;return o;}
half4 frag(V i):SV_Target{
float x=i.uv.x,y=i.uv.y+_Time.y*.76;
float bands=sin(x*97+sin(y*6))+sin(x*178+y*8)+cos(y*14+x*7);
float a=smoothstep(.35,2.4,bands)+smoothstep(.2,0.,i.uv.y)+smoothstep(.38,.5,abs(x-.5));
return half4(lerp(float3(.085,.62,.75),float3(.88,1,1),saturate(a)),1);}
ENDHLSL
}}}
