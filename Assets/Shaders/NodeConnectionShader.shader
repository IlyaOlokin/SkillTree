Shader "Unlit/NodeConnectionShader"
{
Properties
    {
        _StateTex ("State Texture", 2D) = "white" {}
        _ProgressTex ("Progress Texture", 2D) = "black" {}
        _StateTexWidth ("State Tex Width", Float) = 1
        _BaseWidth ("Base Width", Float) = 1
        _DefaultWidth ("Default Width", Float) = 0.08
        _AllocatedWidth ("Allocated Width", Float) = 0.15
        _DefaultColor ("Default Color", Color) = (1,1,1,1)
        _QueuedColor ("Queued Color", Color) = (0.655,0.596,0.784,1)
        _QueuedWidth ("Queued Width", Float) = 0.13
        _QueuedCoreRatio ("Queued Core Width Ratio", Range(0.01,1)) = 0.3
        _QueuedDashLength ("Queued Thick Segment Length", Float) = 0.09
        _QueuedGapLength ("Queued Thin Segment Length", Float) = 0.07
        _FrontWidth ("Front Width", Float) = 0.05
        _FrontThicknessBoost ("Front Thickness Boost", Float) = 0.35
        _FrontThicknessWidth ("Front Thickness Width", Float) = 0.08
        [HDR]_FrontGlowColor ("Front Glow Color", Color) = (1.5,1.8,1.2,1)
        _FrontGlowWidth ("Front Glow Width", Float) = 0.06
        _FrontGlowIntensity ("Front Glow Intensity", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local_fragment _ SKILL_TREE_ENGRAVED_GROOVE
            #include "UnityCG.cginc"

            sampler2D _StateTex;
            sampler2D _ProgressTex;
            float _StateTexWidth;
            float _BaseWidth;
            float _DefaultWidth;
            float _AllocatedWidth;
            float4 _DefaultColor;
            float4 _QueuedColor;
            float _QueuedWidth;
            float _QueuedCoreRatio;
            float _QueuedDashLength;
            float _QueuedGapLength;
            float _FrontWidth;
            float _FrontThicknessBoost;
            float _FrontThicknessWidth;
            float4 _FrontGlowColor;
            float _FrontGlowWidth;
            float _FrontGlowIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0; // x = t, y = side
                float2 uv2    : TEXCOORD1; // x = connection id, y = distance along connection
                float3 normal : NORMAL; 
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 allocatedCol : COLOR;
                float t : TEXCOORD0;
                float4 progressData : TEXCOORD1; // progress, direction, front active, queued
                float3 lineData : TEXCOORD2; // signed cross distance, along distance, ordinary half width
            };

            v2f vert (appdata v)
            {
                v2f o;

                float id = v.uv2.x;
                float2 stateUV = float2((id + 0.5) / _StateTexWidth, 0.5);
                float4 state = tex2Dlod(_StateTex, float4(stateUV, 0, 0));
                float4 progressState = tex2Dlod(_ProgressTex, float4(stateUV, 0, 0));

                float directedT = progressState.g > 0.5 ? (1.0 - v.uv.x) : v.uv.x;
                float frontActive = progressState.b;
                float frontWidth = max(_FrontWidth, 0.0001);
                float bandLerp = saturate((progressState.r + frontWidth - directedT) / (2.0 * frontWidth));
                float fullyFilled = 1.0 - step(progressState.r - frontWidth, directedT);
                float fullyUnfilled = step(progressState.r + frontWidth, directedT);
                float bandMask = saturate(1.0 - fullyFilled - fullyUnfilled);
                float frontThicknessWidth = max(_FrontThicknessWidth, 0.0001);
                float frontDistance = abs(directedT - progressState.r);
                float frontThicknessMask = (1.0 - smoothstep(0.0, frontThicknessWidth, frontDistance)) * frontActive;
                float restThickness = state.r;
                float animatedThickness = fullyFilled * _AllocatedWidth
                    + fullyUnfilled * _DefaultWidth
                    + bandMask * lerp(_DefaultWidth, _AllocatedWidth, bandLerp);
                float baseThickness = frontActive > 0.5 ? animatedThickness : restThickness;
                float thickness = baseThickness * (1.0 + frontThicknessMask * _FrontThicknessBoost);
                float ordinaryThickness = thickness;
                // Cover the thick bars with one ribbon; the fragment shader cuts their
                // silhouette without changing geometry or introducing extra renderers.
                thickness = lerp(thickness, max(thickness, _QueuedWidth), progressState.a);
                float side = v.uv.y;

                float3 normal = v.normal;
                float3 offset = normal * side * thickness * _BaseWidth;
                v.vertex.xyz += offset;

                o.pos = UnityObjectToClipPos(v.vertex);
                o.allocatedCol = float4(state.gba, 1);
                o.t = v.uv.x;
                o.progressData = progressState;
                o.lineData = float3(side * thickness * _BaseWidth, v.uv2.y, ordinaryThickness * _BaseWidth);

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float directedT = i.progressData.y > 0.5 ? (1.0 - i.t) : i.t;
                float frontWidth = max(_FrontWidth, 0.0001);
                float bandLerp = saturate((i.progressData.x + frontWidth - directedT) / (2.0 * frontWidth));
                float fullyFilled = 1.0 - step(i.progressData.x - frontWidth, directedT);
                float fullyUnfilled = step(i.progressData.x + frontWidth, directedT);
                float bandMask = saturate(1.0 - fullyFilled - fullyUnfilled);
                float glowWidth = max(_FrontGlowWidth, 0.0001);
                float frontDistance = abs(directedT - i.progressData.x);
                float glowMask = (1.0 - smoothstep(0.0, glowWidth, frontDistance)) * i.progressData.z;
                float3 animatedColor = fullyFilled * i.allocatedCol.rgb
                    + fullyUnfilled * _DefaultColor.rgb
                    + bandMask * lerp(_DefaultColor.rgb, i.allocatedCol.rgb, bandLerp);
                float3 baseColor = i.progressData.z > 0.5 ? animatedColor : i.allocatedCol.rgb;
                float unfilledAmount = fullyUnfilled + bandMask * (1.0 - bandLerp);
                #if defined(SKILL_TREE_ENGRAVED_GROOVE)
                // Shade the cross-section of the existing ribbon. At small screen widths,
                // blend back to its solid color before the rim becomes subpixel.
                float halfWidth = max(i.lineData.z, 0.000001);
                float pixelWidth = max(fwidth(i.lineData.x), 0.000001);
                float detail = smoothstep(1.0, 2.1, halfWidth / pixelWidth);
                float rim = smoothstep(0.41, 0.76, abs(i.lineData.x) / halfWidth);
                float filledAmount = i.progressData.z > 0.5 ? 1.0 - unfilledAmount : i.progressData.x;
                float profile = lerp(lerp(0.52, 1.62, rim), lerp(1.14, 0.70, rim), filledAmount);
                baseColor *= lerp(1.0, profile, detail);
                #endif
                float queuedAmount = i.progressData.w * (i.progressData.z > 0.5 ? unfilledAmount : 1.0);
                baseColor = lerp(baseColor, _QueuedColor.rgb, queuedAmount);
                float3 glowColor = _FrontGlowColor.rgb * (_FrontGlowIntensity * glowMask);
                if (i.progressData.w < 0.5)
                    return float4(baseColor + glowColor, 1);

                float dashLength = max(_QueuedDashLength, 0.0001);
                float period = dashLength + max(_QueuedGapLength, 0.0001);
                // Center each periodic box before measuring distance. Derivatives use
                // continuous line coordinates so cell boundaries cannot create seams.
                float alongDistance = abs(frac((i.lineData.y - dashLength * 0.5) / period + 0.5) - 0.5)
                    * period - dashLength * 0.5;
                float crossDistance = abs(i.lineData.x);
                float queuedHalfWidth = max(_QueuedWidth * _BaseWidth, 0.000001);
                float coreDistance = crossDistance - queuedHalfWidth * clamp(_QueuedCoreRatio, 0.01, 1.0);
                float dashDistance = max(crossDistance - queuedHalfWidth, alongDistance);
                // Union a continuous thin strip with periodic rectangular thick bars.
                float queuedDistance = min(coreDistance, dashDistance);
                float ordinaryDistance = crossDistance - i.lineData.z;
                float shapeDistance = lerp(ordinaryDistance, queuedDistance, queuedAmount);
                float antialiasWidth = max(max(fwidth(i.lineData.x), fwidth(i.lineData.y)), 0.000001);
                float coverage = saturate(0.5 - shapeDistance / antialiasWidth);
                float alpha = lerp(1.0, coverage, i.progressData.w);
                return float4(baseColor + glowColor, alpha);
            }
            ENDCG
        }
    }
}
