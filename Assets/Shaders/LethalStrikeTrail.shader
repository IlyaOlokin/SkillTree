Shader "SkillTree/Lethal Strike Trail"
{
    Properties
    {
        [HDR] _EmissionColor ("Emission Color", Color) = (1.65,0.008,0.045,1)
        _GeometryJitter ("Geometry Irregularity", Range(0,.05)) = .012
        _FlowSpeed ("Flow Speed", Range(0,15)) = 5
        _PaintStrength ("Paint Strength", Range(0,1)) = 1
        _PaintSteps ("Paint Tonal Steps", Range(2,12)) = 5
        _PaintSize ("Paint Patch Size", Range(.001,1)) = .14
        _PaintVariation ("Paint Patch Variation", Range(0,1)) = .65
        [HideInInspector] _AnimationTime ("Animation Time", Float) = 0
        [HideInInspector] _Seed ("Seed", Float) = 0
        [HideInInspector] _Opacity ("Opacity", Float) = 1
        [HideInInspector] _GeometryScale ("Geometry Scale", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PainterlyColor.hlsl"
            float4 _EmissionColor;
            float _GeometryJitter,_FlowSpeed,_PaintStrength,_PaintSteps,_PaintSize,_PaintVariation;
            float _AnimationTime,_Seed,_Opacity,_GeometryScale;
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 patch:TEXCOORD1; };
            v2f vert(appdata input)
            {
                v2f output;
                float4 world=mul(unity_ObjectToWorld,input.vertex);
                float scale=max(_GeometryScale,.0001);
                float2 samplePosition=world.xy/scale;
                float phase=dot(samplePosition,float2(11.3,8.7))+_Seed*2.1;
                float wave=sin(phase+_AnimationTime*3.0);
                float detail=sin(dot(samplePosition,float2(-16.9,22.1))-_AnimationTime*4.0+_Seed);
                // Native TrailRenderer owns the path; only its small surface unevenness moves.
                world.xy+=float2(wave+detail*.35,detail-wave*.25)*(_GeometryJitter*scale);
                output.vertex=mul(UNITY_MATRIX_VP,world);
                output.color=input.color; output.uv=input.uv;
                output.patch=samplePosition;
                return output;
            }
            float4 frag(v2f input):SV_Target
            {
                float clock=_AnimationTime*_FlowSpeed;
                float across=abs(input.uv.y*2.0-1.0);
                float flameEdge=.79+.1*sin(input.uv.x*37.0-clock+_Seed)
                    +.045*sin(input.uv.x*63.0+clock*.7);
                float body=1.0-smoothstep(flameEdge*.42,flameEdge,across);
                float hot=pow(saturate(1.0-across),2.0);
                float flow=.85+.15*sin(input.uv.x*31.0-clock);
                float3 rgb=_EmissionColor.rgb*(.65+body*.35+hot*.3)*flow;
                float patch=SkillTreePaintPatch(input.patch+float2(_Seed,_Seed*.37),_PaintSize);
                rgb=SkillTreePaintColor(rgb,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                float alpha=SkillTreePaintEnergy(body,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                // Keep native TrailRenderer lifetime/color-gradient fading smooth after paint.
                return float4(rgb*input.color.rgb,saturate(alpha)*input.color.a*_EmissionColor.a*_Opacity);
            }
            ENDCG
        }
    }
}