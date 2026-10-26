Shader "SkillTree/Node Light Aura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _AuraColor ("Corona Color", Color) = (1,0.62,0.17,1)
        [HDR] _CoreColor ("Core Color", Color) = (1,0.97,0.78,1)
        _Intensity ("Intensity", Range(0,4)) = 0.9
        _Visibility ("Visibility", Range(0,1)) = 1
        _Spread ("Aura Spread", Range(0.1,1.5)) = 0.65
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
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv * 2.0 - 1.0;
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 cell=floor(p), f=frac(p); f=f*f*(3.0-2.0*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1.0),f.x),f.y);
            }
            float Fbm(float2 p)
            {
                float value=0.0, weight=0.5;
                [unroll] for(int octave=0;octave<4;octave++)
                {
                    value += weight*Noise(p);
                    p=mul(float2x2(0.8,-0.6,0.6,0.8),p)*2.03+3.17;
                    weight*=0.5;
                }
                return value;
            }
            float Ring(float radius,float target,float width) { float d=(radius-target)/max(width,0.0001); return exp(-d*d); }
            float4 frag(v2f i) : SV_Target
            {
                float2 p=i.uv;
                float physicalRadius=length(p), angle=atan2(p.y,p.x);
                // Compress only the field outside the frame, keeping its attachment fixed.
                float radius=max(0.0,0.303+(physicalRadius-0.303)/max(0.1,_Spread*_StateScale));
                p*=radius/max(physicalRadius,0.0001);
                float phase=frac(_Seed*0.0001)*31.73;
                float t=_Time.y*_AnimationSpeed*_AnimationWeight+phase;
                float n=Fbm(p*8.0+float2(-t*0.16,t*0.12));
                float tongues=0.52+0.19*sin(angle*9.0+t*0.29)+0.13*sin(angle*15.0-t*0.47)+0.10*sin(angle*4.0+t*0.60);
                float extent=0.36+0.14*tongues+0.065*n;
                float corona=1.0-smoothstep(0.325,extent,radius);
                float licks=pow(max(0.0,sin(angle*11.0+0.8*sin(angle*3.0-t*0.4)+(radius-0.3)*8.0-t*0.26)),3.0);
                float energy=corona*(0.44+0.5*n)+licks*exp(-max(0.0,radius-0.31)*8.0)*0.36;
                energy+=exp(-pow((radius-0.36)/0.19,2.0))*0.19;
                float core=Ring(radius,0.323+0.005*sin(angle*12.0+t),0.014)*(0.5+0.3*sin(angle*7.0-t*0.6));
                [unroll] for(int wave=0;wave<3;wave++)
                {
                    float q=frac(t*0.17+wave/3.0);
                    float waveRadius=0.32+q*0.43;
                    float broken=0.35+0.65*pow(0.5+0.5*sin(angle*4.0+wave*2.0+t*0.24),2.0);
                    energy+=Ring(radius,waveRadius,0.011+q*0.018)*(1.0-q)*(1.0-q)*broken*0.24;
                }
                float dust=0.0;
                [unroll] for(int mote=0;mote<6;mote++)
                {
                    float id=(float)mote;
                    float q=frac(t*(0.095+id*0.003)+id*0.618);
                    float a=id*2.399+q*0.19+t*0.03;
                    float r=0.315+q*0.345;
                    float2 center=float2(cos(a),sin(a))*r;
                    float d=length(p-center);
                    float size=lerp(0.0028,0.0050,step(0.5,Hash(float2(id,phase))));
                    dust+=(exp(-d*d/(size*size))+exp(-d*d/(size*size*12.0))*0.17)*sin(q*UNITY_PI)*0.65;
                }
                float mask=smoothstep(0.272,0.303,physicalRadius)*(1.0-smoothstep(0.74,0.98,radius));
                float3 rgb=(_AuraColor.rgb*energy+_CoreColor.rgb*(core+dust))*mask;
                rgb*=max(0.0,_Intensity)*saturate(_Visibility)*i.color.rgb*i.color.a;
                return float4(rgb,saturate(max(rgb.r,max(rgb.g,rgb.b))));
            }
            ENDCG
        }
    }
}
