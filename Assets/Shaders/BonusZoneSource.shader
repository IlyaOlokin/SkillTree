Shader "SkillTree/Bonus Zone Source"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Tint ("Zone energy tint", Color) = (0.12,0.94,0.92,1)
        _Hover ("Hover", Range(0,1)) = 0
        _Phase ("Phase seed", Float) = 1.7
        _NotchIntensity ("Four-notch glow", Range(0,1)) = 0.4
        [Header(Painterly Color)]
        _PaintStrength ("Paint Strength", Range(0,1)) = 1
        _PaintSteps ("Paint Tonal Steps", Range(2,12)) = 3
        _PaintSize ("Paint Patch Size", Range(0.01,1)) = 0.22
        _PaintVariation ("Paint Patch Variation", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PainterlyColor.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _Tint;
            float _Hover, _Phase, _NotchIntensity;
            float _PaintStrength, _PaintSteps, _PaintSize, _PaintVariation;

            struct Input { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Output { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            Output Vert(Input input)
            {
                Output output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=input.uv;
                output.color=input.color;
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                float2 p=input.uv*2-1;
                float radius=length(p);
                float hover=saturate(_Hover);
                float pulse=.9+.1*sin(_Time.y*1.3+_Phase);
                float patch=SkillTreePaintPatch(p,_PaintSize);
                float halo=exp(-radius*radius*8)*(.11+.07*hover);
                float core=exp(-radius*radius*340)*pulse;
                float shoulder=exp(-radius*radius*65)*(.28+.12*hover);
                float innerRim=exp(-pow((radius-.7)/.025,2))*(.015+.09*hover);
                float cardinal=max(abs(p.x),abs(p.y))/max(radius,.0001);
                float notch=exp(-pow((radius-.72)/.065,2))*pow(saturate(cardinal),70)*_NotchIntensity*(.25+.75*hover);
                float energy=halo+shoulder+innerRim+notch;
                energy=SkillTreePaintEnergy(energy,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                // The small central ember retains a smooth antialiased shoulder at game scale.
                float alpha=saturate(energy+core*(.8+.2*hover));
                float spriteAlpha=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv).a;
                float coverage=smoothstep(0,.04,spriteAlpha)*(1-smoothstep(.88,1,radius));
                float3 highlight=lerp(_Tint.rgb,float3(1,1,1),.45);
                float3 color=lerp(_Tint.rgb,highlight,saturate(core+notch*.7));
                color=SkillTreePaintColor(color,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                return half4(color*input.color.rgb,alpha*coverage*_Tint.a*input.color.a);
            }
            ENDHLSL
        }
    }
}
