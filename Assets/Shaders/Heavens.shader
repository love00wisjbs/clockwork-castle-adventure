Shader "Twilight/Heavens" {
SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
 v2f vert(float4 v:POSITION){v2f o;o.pos=UnityObjectToClipPos(v);o.dir=v.xyz;return o;}
 float _Dusk;

 float _SkyTime;
 float4 frag(v2f i):SV_Target{
    float3 d=normalize(i.dir);
    float h=saturate(d.y);
    float3 sky=lerp(float3(.83,.944,1),float3(.25,.683,1),smoothstep(-.18,.58,h));
    sky=lerp(sky,float3(.64,.6,1),_Dusk*.61);
    float2 p=float2(atan2(d.z,d.x)*2.54+_SkyTime*.013,d.y*3.35);
    float x=frac(p.x)-.5;
    float y=p.y-.52-.29*sin(floor(p.x)*3.71);
    float cloud=min(length(float2(x+.22,y))-.178,min(length(float2(x,y-.082))-.235,length(float2(x-.19,y))-.154));
    float edge=max(cloud,-y-.13);
    sky=lerp(sky,lerp(float3(.84,.91,1),float3(1,.996,.96),smoothstep(-.12,.01,y)),1-smoothstep(-.004,.004,edge));
    return float4(sky,1);
 }
 ENDCG
 }
}
}
