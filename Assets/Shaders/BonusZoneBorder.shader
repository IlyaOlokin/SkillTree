Shader "SkillTree/Bonus Zone Border"
{
    Properties
    {
        _Tint ("Energy tint", Color) = (0.12,0.94,0.92,1)
        _LineWidth ("Contour width", Float) = 0.018
        _HaloWidth ("Halo width", Float) = 0.16
        _Brightness ("Contour brightness", Float) = 1.25
        _HaloBrightness ("Halo brightness", Float) = 0.22
        _SparkCount ("Sparks around perimeter", Float) = 300
        _SparkSpeed ("Perimeter cycles per second", Float) = 0.004
        _SparkIntensity ("Spark intensity", Float) = 0.8
        _Phase ("Phase seed", Float) = 1.7
        [Header(Painterly Color)]
        _BorderGain ("Contour energy", Range(0,2)) = 0.72
        _SparkSpacing ("Spark count multiplier", Range(0.05,1)) = 0.22
        _PaintStrength ("Paint Strength", Range(0,1)) = 1
        _PaintSteps ("Paint Tonal Steps", Range(2,12)) = 3
        _PaintSize ("Paint Patch Size in tree units", Range(0.1,5)) = 1.6
        _PaintVariation ("Paint Patch Variation", Range(0,1)) = 0.65
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PainterlyColor.hlsl"
            float4 _Tint;
            float _LineWidth,_HaloWidth,_Brightness,_HaloBrightness,_SparkCount,_SparkSpeed,_SparkIntensity,_Phase;
            float _BorderGain,_SparkSpacing,_PaintStrength,_PaintSteps,_PaintSize,_PaintVariation;
            struct Input { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; };
            Output Vert(Input i) { Output o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.uv=i.uv; o.local=i.positionOS.xy; return o; }
            half4 Frag(Output i) : SV_Target
            {
                float d=abs(i.uv.y), aa=max(fwidth(i.uv.y),0.0005);
                float core=1-smoothstep(_LineWidth*.5,_LineWidth*.5+aa,d);
                float halo=exp(-d*d/max(_HaloWidth*_HaloWidth*.13,0.00001))*(1-smoothstep(_HaloWidth*.7,_HaloWidth,d));
                // Local positions keep the patch scale consistent with the fill and across the seam.
                float patch=SkillTreePaintPatch(i.local,_PaintSize);
                halo=SkillTreePaintEnergy(halo,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                // Integer count and periodic phase make the closing edge seamless.
                float u=frac(i.uv.x+_Time.y*_SparkSpeed+_Phase)*max(1,round(_SparkCount*_SparkSpacing));
                float id=floor(u);
                float offset=sin(id*12.9898+_Phase)*_HaloWidth*.42;
                float shimmer=pow(.5+.5*sin(_Time.y*1.3+id*2.399),3);
                float spark=exp(-pow((frac(u)-.5)*9,2)-pow((i.uv.y-offset)/max(_LineWidth*.55,aa),2))*shimmer;
                float crest=pow(.5+.5*sin(i.uv.x*18.8495559-_Time.y*.45+_Phase),8);
                float energy=SkillTreePaintEnergy(.65+crest*.55,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                // Preserve smooth geometric coverage on the thin line while banding its energy/color.
                float intensity=(core*_Brightness*energy+halo*_HaloBrightness+spark*_SparkIntensity)*_BorderGain;
                float3 highlightTint=lerp(_Tint.rgb,float3(1,1,1),.4);
                float3 color=lerp(_Tint.rgb,highlightTint,saturate(core*(.25+crest*.6)));
                color=SkillTreePaintColor(color,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                return half4(color,intensity*_Tint.a);
            }
            ENDHLSL
        }
    }
}
