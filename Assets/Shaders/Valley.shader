Shader "Wings/Valley" {
Properties { _Color ("Tint", Color) = (1,1,1,1) _Shine ("Radiance",Float)=0 _Atelier ("Motifs", Float)=0 _Alert ("Eyes",Float)=0 _Crack ("Hazard",Float)=0 }
SubShader {
 Tags { "RenderType"="Opaque" }
 Cull Off
 Pass {
 Tags { "LightMode"="ForwardBase" }
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma multi_compile_instancing
 #pragma fragment frag
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "UnityCG.cginc"
 #include "AutoLight.cginc"
 struct V { float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct O { float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 color:COLOR; SHADOW_COORDS(2) };
 float _Dusk,_Shine,_Atelier,_CourseMap;
 float4 _Color;
 float _Alert,_Crack;
 float4 _Sight;
 O vert(V v) {
    UNITY_SETUP_INSTANCE_ID(v);
    O o;o.pos=UnityObjectToClipPos(v.vertex);
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.color=v.color;
    TRANSFER_SHADOW(o)
    return o;
 }

 float4 frag(O i):SV_Target {
    float3 view=_WorldSpaceCameraPos-i.w;
    float dist=length(view);view/=max(.0001,dist);
    if(_Sight.w>0){
        float3 rider=_Sight.xyz-i.w;
        if(dot(rider,view)<0){
            float r=length(cross(rider,view));
            clip(r-_Sight.w);
            if(r<_Sight.w+.025)return float4(1,.96,.73,1);
        }
    }
    float3 n=normalize(i.n+.000001);
    n*=dot(view,n)<0?-1:1;
    float tag=i.color.a*255;
    float3 base=i.color.rgb*_Color.rgb;
    if(_Atelier<.5){
        if(abs(tag-40)<3)base=base.r>.49?float3(1,.42,.29):lerp(float3(.19,.31,.7),float3(.12,.69,.8),saturate(11*(base.g-.31)));
        else if(abs(tag-85)<3)base=float3(.65,.85,.39);
        else if(abs(tag-100)<3)base=lerp(float3(.12,.53,.48),float3(.38,.81,.43),base.g);
        else if(abs(tag-140)<3)base=float3(.24,.8,.91);
        else if(abs(tag-190)<3)base=float3(.52,.65,.84);
        else if(abs(tag-230)<3)base=float3(1,.75,.24);
        else if(tag<4)base=lerp(float3(.32,.27,.52),float3(1,.9,.73),smoothstep(.14,.73,base.g));
        if(tag<250&&abs(tag-85)>3){
            float3 face=normalize(cross(ddy(i.w),ddx(i.w))+.000001);
            n=normalize(lerp(n,dot(face,view)<0?-face:face,.76));
        }
    }
    float3 light=normalize(_WorldSpaceLightPos0.xyz);
    float diff=dot(n,light);
    float shadow=SHADOW_ATTENUATION(i);
    float sun=(.59*smoothstep(-.25,.25,diff)+.41*saturate(.31+.79*diff))*lerp(.25,1.,shadow);
    float3 shade=lerp(float3(.63,.6,.78),float3(.77,.81,.93),saturate(n.y+.45));
    float3 c=base*lerp(shade,float3(1.08,1.025,.987),sun);
    float rim=1-saturate(dot(n,view));
    if(_Atelier>.5){
        if(abs(tag-172)<3)c+=.24*pow(saturate(dot(n,normalize(view+light))),27);
        if(abs(tag-120)<3)c=base*1.14;
        c+=rim*rim*rim*float3(.17,.16,.13)*(.3+.7*sun);
        if(_Atelier>2.5&&abs(tag-172)<3)c=lerp(c,float3(1,.22,.13),_Alert);
    }
    if(_Crack>.5){
        if(_Crack>1.5)c=lerp(float3(.9,.16,.18),float3(1,.85,.51),step(.71,frac((i.w.x+i.w.z)*2.8)));
        else{
            float2 p=frac((i.w.xz-float2(-1.33,-10.04))/1.12+.5)-.5;
            float path=abs(p.x-.12*sin(17.*p.y)-.3*p.y);
            if(path<.022||abs(p.y-p.x*.83)<.017&&p.x>.03)c=float3(.19,.13,.32);
        }
    }
    c+=base*_Shine;
    float mist=1.-exp(-max(dist-4.5,0.)*(_Atelier>.5?.007:.021)*lerp(1.,.125,_CourseMap));
    c=lerp(c,lerp(float3(.79,.912,1),float3(.84,.78,.975),_Dusk),mist);
    return float4(c,1);
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
}
