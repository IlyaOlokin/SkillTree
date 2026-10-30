Shader "SkillTree/Lethal Strike Fireball"
{
    Properties
    {
        _MainTex ("Projectile Silhouette", 2D) = "white" {}
        [HDR] _FlameColor ("Flame", Color) = (1.65,0.008,0.045,1)
        [HDR] _CoreColor ("Core", Color) = (2.2,0.07,0.16,1)
        _Intensity ("Intensity", Range(0,3)) = 1
        _FlowSpeed ("Internal Flow Speed", Range(0,15)) = 7
        [Toggle] _UseVertexColor ("Use Particle Color", Float) = 0
        _PaintStrength ("Paint Strength", Range(0,1)) = 1
        _PaintSteps ("Paint Tonal Steps", Range(2,12)) = 5
        _PaintSize ("Paint Patch Size", Range(0.001,1)) = 0.14
        _PaintVariation ("Paint Patch Variation", Range(0,1)) = 0.65
        [HideInInspector] _AnimationTime ("Animation Time", Float) = 0
        [HideInInspector] _Seed ("Seed", Float) = 0
        [HideInInspector] _Opacity ("Opacity", Float) = 1
        [HideInInspector] _Direction ("Travel Direction", Vector) = (0,-1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PainterlyColor.hlsl"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _FlameColor, _CoreColor, _Direction;
            float _Intensity, _FlowSpeed, _PaintStrength, _PaintSteps, _PaintSize, _PaintVariation;
            float _AnimationTime, _Seed, _Opacity, _UseVertexColor;
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            v2f vert(appdata input)
            {
                v2f output; output.vertex=UnityObjectToClipPos(input.vertex);
                // Mesh heads need no COLOR channel; optional sparks keep native lifetime tint.
                output.color=lerp(float4(1,1,1,1),input.color,saturate(_UseVertexColor));
                output.uv=input.uv; return output;
            }
            float4 frag(v2f input):SV_Target
            {
                float2 p=input.uv*2.0-1.0;
                float2 direction=dot(_Direction.xy,_Direction.xy)>.000001
                    ? normalize(_Direction.xy) : float2(0,-1);
                float2 across=float2(-direction.y,direction.x);
                float2 flow=float2(dot(p,across),dot(p,direction));
                float clock=_AnimationTime*_FlowSpeed;
                float stream=sin(flow.y*8.0-clock+sin(flow.x*7.0+_Seed)*.7);
                float eddy=sin(flow.y*13.0-clock*.8-flow.x*9.0+_Seed);
                // The authored image owns the contour; rotate its downward-facing UVs with motion.
                float2 maskUV=float2(flow.x*.5+.5,.5-flow.y*.5);
                float coverage=tex2D(_MainTex,maskUV*_MainTex_ST.xy+_MainTex_ST.zw).a;
                float core=saturate(1.0-abs(flow.x)*2.2);
                float movingHeat=saturate(.5+stream*.3+eddy*.2);
                float3 flame=_FlameColor.rgb*(.7+coverage*.35+movingHeat*.35);
                float3 rgb=lerp(flame,_CoreColor.rgb,core*(.4+movingHeat*.5))*_Intensity;
                float patch=SkillTreePaintPatch(flow+float2(_Seed,_Seed*.37),_PaintSize);
                rgb=SkillTreePaintColor(rgb,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                float alpha=saturate(SkillTreePaintEnergy(1.0,patch,_PaintStrength,_PaintSteps,_PaintVariation))*coverage;
                // Preserve the sprite's alpha edge and smooth lifetime fade after paint.
                return float4(rgb*input.color.rgb,saturate(alpha)*input.color.a*_Opacity);
            }
            ENDCG
        }
    }
}
