Shader "SkillTree/Node Darkness Aura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _AuraColor ("Veil Color", Color) = (0.40,0.045,0.95,1)
        [HDR] _CoreColor ("Emissive Core", Color) = (0.93,0.20,1.80,1)
        _Intensity ("Intensity", Range(0,4)) = 0.9
        _Visibility ("Visibility", Range(0,1)) = 1
        _Spread ("Aura Spread", Range(0.1,1.5)) = 0.72
        _StateScale ("State Size", Range(0.1,1.5)) = 1
        _AnimationSpeed ("Animation Speed", Range(0,4)) = 1.05
        _AnimationWeight ("Animation Weight", Range(0,1)) = 1
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Color, _AuraColor, _CoreColor;
            float _Intensity, _Visibility, _Spread, _StateScale, _AnimationSpeed, _AnimationWeight, _Seed;
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv*2.0-1.0;
                o.color=v.color*_Color;
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3.0-2.0*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1.0),f.x),f.y);
            }
            float Fbm(float2 p)
            {
                float value=0.0,weight=0.5;
                [unroll] for(int octave=0;octave<4;octave++)
                {
                    value+=weight*Noise(p);
                    p=mul(float2x2(0.8,-0.6,0.6,0.8),p)*2.03+3.17;
                    weight*=0.5;
                }
                return value;
            }
            float Ring(float radius,float target,float width)
            {
                float distance=(radius-target)/max(width,0.0001);
                return exp(-distance*distance);
            }
            float4 frag(v2f i):SV_Target
            {
                float2 p=i.uv;
                float physicalRadius=length(p),angle=atan2(p.y,p.x);
                float radius=max(0.0,0.303+(physicalRadius-0.303)/max(0.1,_Spread*_StateScale));
                p*=radius/max(physicalRadius,0.0001);
                float phase=frac(_Seed*0.0001)*31.73;
                float t=_Time.y*_AnimationSpeed*_AnimationWeight+phase;

                // Opposing currents form smoky folds. Channels are gaps in
                // emission, allowing the dark backdrop to remain visible.
                float n=Fbm(p*7.5+float2(t*0.12,-t*0.17));
                float warp=Fbm(p*4.1+float2(-t*0.09,t*0.06));
                float twist=angle+radius*5.7-t*0.18+(warp-0.5)*1.25;
                float folds=pow(0.5+0.5*sin(twist*5.0+n*2.6),2.2);
                float torn=0.5+0.5*sin(angle*7.0+warp*3.0+t*0.24);
                float extent=0.385+folds*0.105+n*0.055;
                float body=1.0-smoothstep(0.315,extent,radius);
                float channels=smoothstep(0.18,0.76,n*0.75+folds*0.45);
                float smoke=exp(-pow((radius-0.365)/0.145,2.0))*(0.24+0.5*folds)*channels;
                float energy=body*(0.24+0.38*n)*channels+smoke*0.45;
                float hot=Ring(radius,0.324+(n-0.5)*0.024,0.013)*(0.17+0.37*torn)*channels;

                // Broken arcs contract toward the node, opposite to Light waves.
                [unroll] for(int arc=0;arc<3;arc++)
                {
                    float q=frac(t*0.115+arc/3.0);
                    float arcRadius=0.66-q*0.34;
                    float opening=pow(0.5+0.5*sin(angle*3.0+arc*2.2+t*0.13+n),4.0);
                    float stream=Ring(radius,arcRadius,0.014+q*0.012)*sin(q*UNITY_PI)*opening;
                    energy+=stream*0.23;
                    hot+=stream*0.055;
                }
                float flicker=0.86+0.09*sin(t*1.1+n*4.0)+0.05*sin(t*0.61+phase);
                float mask=smoothstep(0.272,0.303,physicalRadius)*(1.0-smoothstep(0.72,0.94,radius));
                float3 rgb=(_AuraColor.rgb*energy+_CoreColor.rgb*hot)*mask*flicker;
                rgb*=max(0.0,_Intensity)*saturate(_Visibility)*i.color.rgb*i.color.a;
                return float4(rgb,saturate(max(rgb.r,max(rgb.g,rgb.b))));
            }
            ENDCG
        }
    }
}
