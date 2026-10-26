Shader "SkillTree/Node Darkness Aura"
{
    Properties
    {
        [HDR] _AuraColor ("Branch Color", Color) = (0.423529,0.231373,1,1)
        [HDR] _CoreColor ("Emissive Core", Color) = (0.72,0.25,2.7,1)
        _Intensity ("Intensity", Range(0,4)) = 0.9
        _Visibility ("Visibility", Range(0,1)) = 1
        _AnimationSpeed ("Animation Speed", Range(0,4)) = 1.05
        _AnimationWeight ("Animation Weight", Range(0,1)) = 1
        _Seed ("Seed", Float) = 0
        _PaintStrength ("Paint Strength", Range(0,1)) = 1
        _PaintSteps ("Paint Tonal Steps", Range(2,12)) = 3
        _PaintPatchSize ("Paint Patch Size", Range(0.001,0.5)) = 0.025
        _PaintVariation ("Paint Variation", Range(0,2)) = 0.649
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
            #include "PainterlyColor.hlsl"
            float4 _AuraColor, _CoreColor;
            float _Intensity, _Visibility, _AnimationSpeed, _AnimationWeight, _Seed;
            float _PaintStrength, _PaintSteps, _PaintPatchSize, _PaintVariation;
            // uv: signed cross-section, along-branch fraction, primitive kind, branch phase.
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float2 local:TEXCOORD1; float pulse:TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                float t=_Time.y*_AnimationSpeed*_AnimationWeight;
                float phase=v.uv.w+frac(_Seed*0.0001)*6.283185;
                float movement=sin(t*0.56+phase)*0.022*_AnimationWeight*(1.0-step(0.5,v.uv.z));
                // Main branch and its forks share phase, so attachment points stay joined.
                v.vertex.xy*=1.0+movement*smoothstep(0.72,1.7,length(v.vertex.xy));
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.local=v.vertex.xy;
                o.uv=v.uv;
                o.color=v.color;
                o.pulse=0.81+0.13*sin(t*0.83+phase)+0.06*sin(t*1.31+phase*1.7);
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 rgb;
                if(i.uv.z>0.5)
                {
                    float radius=length(i.local);
                    float halo=exp(-pow((radius-0.95)/0.63,2.0))*smoothstep(0.72,0.96,radius)*(1.0-smoothstep(1.85,2.2,radius));
                    rgb=_AuraColor.rgb*halo*0.15;
                }
                else
                {
                    float x=abs(i.uv.x);
                    float aa=max(fwidth(i.uv.x)*0.6,0.005);
                    float body=1.0-smoothstep(0.82-aa,1.0+aa,x);
                    float shoulder=pow(saturate(1.0-x),0.65);
                    float core=exp(-x*x/0.032);
                    float glow=exp(-x*x*0.72)*(1.0-smoothstep(2.5,3.2,x));
                    float tipFade=1.0-smoothstep(0.93,1.0,i.uv.y);
                    rgb=_AuraColor.rgb*(body*(0.24+0.68*shoulder)+glow*0.15)+_CoreColor.rgb*core*0.48;
                    float patch=SkillTreePaintPatch(i.local,_PaintPatchSize);
                    rgb=SkillTreePaintColor(rgb,patch,_PaintStrength,_PaintSteps,_PaintVariation)*tipFade;
                }
                rgb*=max(0.0,_Intensity)*saturate(_Visibility)*i.pulse*i.color.rgb*i.color.a;
                return float4(rgb,saturate(max(rgb.r,max(rgb.g,rgb.b))));
            }
            ENDCG
        }
    }
}
