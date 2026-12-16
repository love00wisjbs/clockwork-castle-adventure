Shader "Twilight/Veil" {
Properties { _Color ("Color",Color)=(1,1,1,1) _Soft ("Falloff", Float)=0 }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Color;float _Soft,_Countdown;
 struct T{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 local:TEXCOORD1;};

 T vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    T o;o.pos=UnityObjectToClipPos(p);
    if(_Soft>4){
        float3 norm=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(n));
        float edge=min(5.,6.4/max(.43,o.pos.w));
        o.pos.xy+=normalize(norm.xy+.00001)*edge*o.pos.w*2./float2(1920,1080);
        #if defined(UNITY_REVERSED_Z)
        o.pos.z-=.003*o.pos.w;
        #else
        o.pos.z+=.003*o.pos.w;
        #endif
    }
    o.uv=uv;o.local=p.xz;return o;
 }
 float4 frag(T i):SV_Target{
    float4 c=_Color;
    float r=length(i.uv-.5)*2.;
    if(_Soft<-3.5){
        float2 uv=i.uv-.5;
        float2 d=abs(uv);
        float box=max(d.x,d.y);
        clip(.474-box);
        float3 navy=float3(.135,.13,.29);
        float3 butter=float3(1,.95,.79);
        if(_Countdown>0){
            float halo=1.-smoothstep(.033,.054,abs(r-.82));
            float target=1.-smoothstep(.033,.054,abs(r-.47));
            float3 paint=lerp(float3(.95,.13,.25),float3(.98,.46,.16),step(_Countdown,r));
            paint=lerp(paint,butter,saturate(halo+target+1.-smoothstep(.11,.16,r)));
            return float4(box>.425?navy:paint,.95);
        }
        float seam=abs(uv.x-.58*uv.y+(uv.y>0?.07:-.07));
        float crack=max(1.-smoothstep(.019,.043,seam),(1.-smoothstep(.014,.035,d.y))*step(d.x,.079))*step(box,.33);
        float3 pale=lerp(float3(1,.64,.12),navy,crack);
        return float4(box>.422?float3(.7,.24,.12):pale,box>.422?.95:.66+.34*crack);
    }
    if(_Soft<-1.5){
        float d=abs(i.local.y);
        float3 rgb=lerp(float3(1,.97,.9),c.rgb,smoothstep(.05,.11,d));
        return float4(lerp(rgb,float3(.12,.165,.36),smoothstep(.36,.41,d)),1);
    }
    if(_Soft<0){
        float2 d=i.uv-.5;
        float dash=step(.23,frac(atan2(d.y,d.x)*.95493));
        float ring=(_Soft>-.75?1:dash)*(1-smoothstep(.048,.082,abs(r-.81)));
        float crossMark=(1-smoothstep(.025,.043,abs(abs(d.x)-abs(d.y))))*(1-smoothstep(.33,.37,r));
        return float4(1,.18,.23,max(crossMark,ring));
    }
    if(_Soft>4)return c;
    if(_Soft>2.5)c.rgb=lerp(c.rgb,float3(1,.79,.36),step(.72,frac(4*i.uv.x+i.uv.y*1.55)));
    else if(_Soft>1.5){
        c.a*=1-smoothstep(.067,.092,abs(r-.82));
        c.rgb=lerp(c.rgb,1,smoothstep(.834,.86,r));
    }
    else if(_Soft>.5)c.a*=pow(saturate(1.-r*r),1.77);
    return c;
 }
 ENDCG
 }
}
}
