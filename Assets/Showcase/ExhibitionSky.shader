Shader "Wings/Exhibition sky" {
SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct O { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; };
 O vert(float4 v:POSITION){O o;o.pos=UnityObjectToClipPos(v);o.uv=ComputeScreenPos(o.pos);return o;}
 float puff(float2 p,float2 center,float r){return 1-smoothstep(r-.002,r+.002,length(p-center));}
 float cloud(float2 p){
    return saturate(max(puff(p,float2(-.086,-.008),.042),max(puff(p,float2(0,0),.081),puff(p,float2(.077,-.024),.047))))*smoothstep(-.053,-.049,p.y);
 }
 float4 frag(O i):SV_Target{
    float2 uv=i.uv.xy/i.uv.w;
    float2 p=float2((uv.x-.5)*_ScreenParams.x/_ScreenParams.y,uv.y);
    float3 c=lerp(float3(.83,.955,1),float3(.32,.737,.997),smoothstep(.07,1.26,p.y));
    float d=max(cloud((p-float2(-.62,.822))*.96),cloud((p-float2(.65,.763))*1.15));
    c=lerp(c,float3(.962,.991,1),d*.8);
    float b=.155+.042*sin(8.*p.x+1.)+.02*cos(19.*p.x-1.);
    c=lerp(c,float3(.931,.976,1),1.-smoothstep(b,b+.003,p.y));
    float2 cell=frac(p*6.)-.5;
    float s=sin(dot(floor(p*6.),float2(9.351,51.22)));
    c=lerp(c,1.,.67*step(.63,s)*(1.-smoothstep(.34,.41,sqrt(abs(cell.x))+.76*sqrt(abs(cell.y)))));
    return float4(c,1);
 }
 ENDCG
 }
}
}
