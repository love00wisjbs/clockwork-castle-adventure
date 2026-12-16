Shader "Clockwork/MoonGhost" {
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        struct Output {
            float4 pos : SV_POSITION;
            fixed3 tint : COLOR;
            half rim : TEXCOORD0;
        };
        Output vert(appdata_full v) {
            Output o;
            o.pos = UnityObjectToClipPos(v.vertex);
            float3 normal = UnityObjectToWorldNormal(v.normal);
            float3 view = normalize(WorldSpaceViewDir(v.vertex));
            o.rim = pow(1-saturate(abs(dot(view,normal))),2);
            o.tint = lerp(v.color.rgb, float3(.18,.96,.84),.43)*(.86+.14*normal.y);
            return o;
        }
        fixed4 frag(Output i) : SV_Target {
            return fixed4(lerp(i.tint, fixed3(.74,1,1), i.rim), .41+.47*i.rim);
        }
        ENDCG
        // Keep the front surface of the suit, including the ears and goggles.
        Pass {
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDCG
        }
        Pass {
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDCG
        }
    }
}
