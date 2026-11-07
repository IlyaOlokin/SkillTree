Shader "SkillTree/Bonus Zone Fill"
{
    Properties
    {
        [PerRendererData] _MainTex ("SpriteShape texture", 2D) = "white" {}
        _Tint ("Energy tint", Color) = (0.12,0.94,0.92,1)
        _Opacity ("Fill opacity", Range(0,0.3)) = 0.065
        _FillContrast ("Transparent valley contrast", Range(1,5)) = 2.6
        _DotDensity ("Interior dot density", Range(0.1,5)) = 1.8
        _DotRadius ("Interior dot radius", Range(0.003,0.06)) = 0.018
        _DotIntensity ("Interior dot intensity", Range(0,1)) = 0.5
        _DotSpeed ("Interior dot motion speed", Range(0,1)) = 0.12
        _NoiseScale ("Pattern scale", Float) = 0.8
        _Flow ("Flow velocities", Vector) = (0.035,0.022,-0.015,0.028)
        _Phase ("Phase seed", Float) = 1.7
        [Header(Painterly Color)]
        _FlowScale ("Flow detail scale", Range(0.1,1)) = 0.48
        _PaintStrength ("Paint Strength", Range(0,1)) = 1
        _PaintSteps ("Paint Tonal Steps", Range(2,12)) = 3
        _PaintSize ("Paint Patch Size in tree units", Range(0.1,5)) = 1.6
        _PaintVariation ("Paint Patch Variation", Range(0,1)) = 0.65
        [Header(Source)]
        _SourceEnabled ("Source enabled", Range(0,1)) = 0
        _SourcePosition ("Source position in zone coordinates", Vector) = (0,0,0,0)
        _SourceRadius ("Source radius in zone units", Float) = 0.35
        _SourceStrength ("Source flow strength", Range(0,3)) = 1
        _SourceHover ("Source hover", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PainterlyColor.hlsl"
            float4 _Tint, _Flow, _SourcePosition;
            float _Opacity, _NoiseScale, _Phase;
            float _FillContrast, _DotDensity, _DotRadius, _DotIntensity, _DotSpeed;
            float _FlowScale, _PaintStrength, _PaintSteps, _PaintSize, _PaintVariation;
            float _SourceEnabled, _SourceRadius, _SourceStrength, _SourceHover;
            struct Input { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Output { float4 positionCS : SV_POSITION; float2 local : TEXCOORD0; float4 color : COLOR; };
            Output Vert(Input i) { Output o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.local=i.positionOS.xy; o.color=i.color; return o; }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 cell=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }
            float Fractal(float2 p) { return Noise(p)*0.8 + Noise(p*2.03+4.7)*0.2; }
            half4 Frag(Output i) : SV_Target
            {
                float2 p=i.local*_NoiseScale*_FlowScale;
                float t=_Time.y;
                // Keep larger patterns drifting gently in tree units, independently of their scale.
                float flowTime=t*_FlowScale*.7;
                float n=Fractal(p+_Flow.xy*flowTime+_Phase);
                float m=Fractal(float2(p.x*.7-p.y*.7,p.x*.7+p.y*.7)+_Flow.zw*flowTime-_Phase);
                float veinDistance=abs(n+m-1)*3.5;
                float wisps=pow(saturate(1-veinDistance),5);
                float veil=0.3+n*0.45+m*0.25;
                float strength=veil*0.6+wisps*1.3;
                // Lower already dim areas nearly to zero while retaining the bright flow peaks.
                strength=pow(saturate(strength/1.7),_FillContrast)*1.7;
                // A wider Gaussian shoulder fades gradually around the narrow bright veins.
                // Fade its contribution at the core to retain the existing peak brightness.
                float veinHalo=exp(-veinDistance*veinDistance*2.8);
                strength+=veinHalo*.65*(1-wisps);
                // Reuse the same broad, faceted tonal transitions as combat VFX.
                // Band the spatial energy before the low global opacity is applied.
                float patch=SkillTreePaintPatch(i.local,_PaintSize);
                strength=SkillTreePaintEnergy(strength,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                // The source moves independently of the polygon. Its local contribution is
                // clipped by the existing SpriteShape fill, including when placed near an edge.
                float2 source=(i.local-_SourcePosition.xy)/max(_SourceRadius,.001);
                float sourceDistance=length(source);
                float angle=t*.14+_Phase;
                float2 q=float2(source.x*cos(angle)-source.y*sin(angle),source.x*sin(angle)+source.y*cos(angle));
                float firstFlow=exp(-pow((q.y-.36*sin(q.x*1.5+t*.21))/.25,2));
                float secondFlow=exp(-pow((q.x+.4*sin(q.y*1.35-t*.17))/.32,2));
                float localHalo=exp(-sourceDistance*sourceDistance*.8)*.3;
                float sourceFade=1-smoothstep(1.8,3,sourceDistance);
                float sourceEnergy=((firstFlow*.65+secondFlow*.45)*exp(-sourceDistance*.4)+localHalo)*sourceFade;
                sourceEnergy=SkillTreePaintEnergy(sourceEnergy,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                sourceEnergy*=saturate(_SourceEnabled)*max(0,_SourceStrength);
                // Stable random dot positions in tree units, softly wandering inside each cell.
                // The SpriteShape mesh clips this field to the same authored polygon as the fill.
                float2 dotPosition=i.local*_DotDensity;
                float2 cell=floor(dotPosition), local=frac(dotPosition);
                float seed=Hash(cell+_Phase);
                float2 center=.18+.64*float2(Hash(cell+17.3),Hash(cell-9.2));
                center+=.08*float2(sin(t*_DotSpeed+seed*31),cos(t*_DotSpeed*.73+seed*47));
                float distance=length(local-center);
                float radius=_DotRadius*_DotDensity*1.2;
                // Derivatives must use continuous coordinates: distance jumps between random cells.
                float aa=max(length(fwidth(dotPosition))*.5,.0005);
                float core=1-smoothstep(max(0,radius-aa),radius+aa,distance);
                float halo=exp(-distance*distance/max(radius*radius*5,.00001));
                float shimmer=.2+.8*pow(.5+.5*sin(t*.9+seed*53),2);
                float dots=(core+halo*.16)*shimmer*step(.65,seed)*_DotIntensity*.65;
                // Dots fill the negative space without competing with the brightest wisps.
                dots*=1-wisps*.65;
                float fillAlpha=saturate(_Opacity*strength*1.15+sourceEnergy*(.035+.025*saturate(_SourceHover)));
                float alpha=saturate(fillAlpha+dots);
                // The zone tint is the sole hue authority; highlights never retain a cyan palette.
                float3 deepTint=_Tint.rgb*.57;
                float3 highlightTint=lerp(_Tint.rgb,float3(1,1,1),.4);
                float tone=saturate(max(strength*.9,sourceEnergy*.65));
                float3 color=lerp(deepTint,_Tint.rgb,tone);
                color=lerp(color,highlightTint,saturate((tone-.5)*1.6));
                color=SkillTreePaintColor(color,patch,_PaintStrength,_PaintSteps,_PaintVariation);
                color=lerp(color,highlightTint,saturate(dots/max(alpha,.0001))*.65);
                return half4(color*i.color.rgb,alpha*_Tint.a*i.color.a);
            }
            ENDHLSL
        }
    }
}
