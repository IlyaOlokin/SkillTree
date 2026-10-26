Shader "SkillTree/Node Aura Particle"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Range(0,4)) = 0.9
        _Visibility ("Visibility", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            float4 _Color;
            float _Intensity, _Visibility;
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.color=v.color*_Color;
                o.uv=v.uv*2.0-1.0;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float2 p=i.uv;
                float diamond=abs(p.x)+abs(p.y)*0.8;
                float body=1.0-smoothstep(0.20,0.77,diamond);
                float halo=exp(-dot(p,p)*4.2)*(1.0-smoothstep(0.75,1.0,length(p)));
                float core=exp(-dot(p,p)*26.0);
                float coverage=body*0.60+halo*0.24+core*1.4;
                float3 rgb=i.color.rgb*i.color.a*coverage*max(0.0,_Intensity)*saturate(_Visibility);
                return float4(rgb,saturate(coverage*i.color.a*_Visibility));
            }
            ENDCG
        }
    }
}
