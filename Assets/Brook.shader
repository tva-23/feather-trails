Shader "Feather/Stream"{
Properties{_Foam("Foam",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"}
Pass{Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Shaders/Water/Shaders/GerstnerWaves.hlsl"
TEXTURE2D(_Foam);SAMPLER(sampler_Foam);
struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
V vert(float4 p:POSITION){
V o;float3 d;
GerstnerWaves_float(p.xyz,.039,2.1,1.35,float4(.22,.31,.16,.28),d,o.n);
o.w=TransformObjectToWorld(p.xyz+d);o.p=TransformWorldToHClip(o.w);return o;}
half4 frag(V i):SV_Target{
float dep=LinearEyeDepth(SampleSceneDepth(i.p.xy/_ScaledScreenParams.xy),_ZBufferParams)-i.p.w;
float2 uv=i.w.xz*.19+float2(0,_Time.y*.14);
float f=SAMPLE_TEXTURE2D(_Foam,sampler_Foam,uv).r;
float foam=smoothstep(.57,.65,f+.48*saturate(1-dep*3)+.45*saturate(1-distance(i.w.xz,float2(-2,19))*.35));
float3 c=lerp(float3(.14,.81,.65),float3(.025,.39,.55),saturate(dep*.54));
c=lerp(c,1,foam*.85+smoothstep(.072,.11,i.n.z)*.32);
return half4(c*(.69+.31*MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w))),.84);}
ENDHLSL
}}}
