Shader "SkillTree/Limited Zone Stone"
{
    Properties
    {
        _InnerColor ("Inner rim", Color) = (0.403922, 0.333333, 0.258824, 1)
        _OuterColor ("Outer rim", Color) = (0.247059, 0.2, 0.152941, 1)
        _FillColor ("Fill", Color) = (0.082353, 0.062745, 0.047059, 1)
        _FillStoneColor ("Light stone tone", Color) = (0.137255, 0.109804, 0.082353, 1)
        [NoScaleOffset] _FillTexture ("Stone fill texture", 2D) = "gray" {}
        _FillTextureSize ("Stone texture span in tree units", Float) = 10
        _InnerWidth ("Inner rim width", Float) = 0.045
        _OuterWidth ("Outer rim width", Float) = 0.1
        _CornerCut ("Rectangle corner cut", Float) = 0.08
        _GrainScale ("Grain cells per tree unit", Float) = 54
        _GrainStrength ("Grain strength", Range(0, 1)) = 0.22
        [HDR] _AvailableOutline ("Available outline", Color) = (0.42, 1.30, 2.85, 1)
        [HDR] _FullOutline ("Limit reached outline", Color) = (2.85, 0.80, 0.22, 1)
        _OutlineWidth ("HDR Outline Width", Range(0, 0.1)) = 0.022
        [HideInInspector] _LimitReached ("Limit reached", Float) = 0
        [HideInInspector] _QuadSize ("Quad size", Vector) = (1, 1, 0, 0)
        [HideInInspector] _QuadCenter ("Quad center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _ShapeSize ("Rectangle half size", Vector) = (0.5, 0.5, 0, 0)
        [HideInInspector] _OutlineCount ("Outline point count", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define MAX_OUTLINE_POINTS 128

            TEXTURE2D(_FillTexture);
            SAMPLER(sampler_FillTexture);

            CBUFFER_START(UnityPerMaterial)
                half4 _InnerColor;
                half4 _OuterColor;
                half4 _FillColor;
                half4 _FillStoneColor;
                float _FillTextureSize;
                float _InnerWidth;
                float _OuterWidth;
                float _CornerCut;
                float _GrainScale;
                float _GrainStrength;
                half4 _AvailableOutline;
                half4 _FullOutline;
                float _OutlineWidth;
                float _LimitReached;
                float4 _QuadSize;
                float4 _QuadCenter;
                float4 _ShapeSize;
                float _OutlineCount;
                float4 _OutlinePoints[MAX_OUTLINE_POINTS];
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 layoutPosition : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.layoutPosition = input.positionOS.xy * _QuadSize.xy + _QuadCenter.xy;
                return output;
            }

            float SegmentDistanceSquared(float2 delta, float2 edge)
            {
                float t = saturate(dot(delta, edge) / max(dot(edge, edge), 0.00000001));
                float2 nearest = delta - t * edge;
                return dot(nearest, nearest);
            }

            float RectangleDistance(float2 position)
            {
                float2 p = abs(position);
                float2 halfSize = _ShapeSize.xy;
                float cornerCut = clamp(_CornerCut, 0.0, min(halfSize.x, halfSize.y));
                float2 top = float2(halfSize.x - cornerCut, halfSize.y);
                float2 right = float2(halfSize.x, halfSize.y - cornerCut);

                float topDistance = SegmentDistanceSquared(p - top, float2(-top.x, 0.0));
                float rightDistance = SegmentDistanceSquared(p - right, float2(0.0, -right.y));
                float cornerDistance = SegmentDistanceSquared(p - top, right - top);
                float distanceToEdge = sqrt(min(topDistance, min(rightDistance, cornerDistance)));
                bool inside = all(p <= halfSize) && p.x + p.y <= halfSize.x + halfSize.y - cornerCut;
                return inside ? -distanceToEdge : distanceToEdge;
            }

            float PolygonDistance(float2 position, int count)
            {
                float distanceSquared = 1e20;
                bool inside = false;
                float2 start = _OutlinePoints[count - 1].xy;

                [loop]
                for (int i = 0; i < count; i++)
                {
                    float2 end = _OutlinePoints[i].xy;
                    float2 edge = end - start;
                    float2 delta = position - start;
                    distanceSquared = min(distanceSquared, SegmentDistanceSquared(delta, edge));

                    // Count crossings of a ray to the right using a half-open Y interval.
                    if ((start.y > position.y) != (end.y > position.y))
                    {
                        float cross = edge.x * delta.y - edge.y * delta.x;
                        inside = inside != (edge.y > 0.0 ? cross > 0.0 : cross < 0.0);
                    }
                    start = end;
                }

                float distanceToEdge = sqrt(distanceSquared);
                return inside ? -distanceToEdge : distanceToEdge;
            }

            float GrainHash(float2 cell)
            {
                float3 p = frac(cell.xyx * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float SmoothNoise(float2 position)
            {
                float2 cell = floor(position);
                float2 blend = frac(position);
                blend = blend * blend * (3.0 - 2.0 * blend);
                float bottom = lerp(GrainHash(cell), GrainHash(cell + float2(1, 0)), blend.x);
                float top = lerp(GrainHash(cell + float2(0, 1)), GrainHash(cell + 1), blend.x);
                return lerp(bottom, top, blend.y);
            }

            float FilteredGrain(float2 position)
            {
                float2 footprint = fwidth(position);
                float visibility = 1.0 - smoothstep(0.45, 1.35, max(footprint.x, footprint.y));
                return (SmoothNoise(position) - 0.5) * visibility;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int outlineCount = min((int)_OutlineCount, MAX_OUTLINE_POINTS);
                float distanceToEdge;
                [branch]
                if (outlineCount >= 3)
                    distanceToEdge = PolygonDistance(input.layoutPosition, outlineCount);
                else
                    distanceToEdge = RectangleDistance(input.layoutPosition);
                float pixelWidth = max(0.5 * fwidth(distanceToEdge), 0.0001);
                float halfInnerWidth = 0.5 * max(_InnerWidth, 0.0);
                float outerEdge = halfInnerWidth + max(_OuterWidth, 0.0);
                float inner = 1.0 - smoothstep(halfInnerWidth - pixelWidth, halfInnerWidth + pixelWidth, distanceToEdge);
                float fill = 1.0 - smoothstep(-halfInnerWidth - pixelWidth, -halfInnerWidth + pixelWidth, distanceToEdge);
                float coverage = 1.0 - smoothstep(outerEdge - pixelWidth, outerEdge + pixelWidth, distanceToEdge);
                half4 color = lerp(_OuterColor, _InnerColor, inner);

                // Planar sampling keeps the grain isotropic at curves, corners and the closing edge.
                float2 grainPosition = input.layoutPosition * max(_GrainScale, 0.01);
                float grain = 0.7 * FilteredGrain(grainPosition)
                    + 0.3 * FilteredGrain(grainPosition * 0.35 + float2(4.2, 8.7));
                color.rgb *= 1.0 + grain * _GrainStrength * lerp(0.52, 1.0, inner);
                float2 fillUv = input.layoutPosition / max(_FillTextureSize, 0.001) + 0.5;
                half3 stoneSample = SAMPLE_TEXTURE2D(_FillTexture, sampler_FillTexture, fillUv).rgb;
                half shade = smoothstep(0.34, 0.52, dot(stoneSample, half3(0.2126, 0.7152, 0.0722)));
                half4 stone = _FillColor;
                stone.rgb = lerp(_FillColor.rgb * 0.72, _FillStoneColor.rgb, shade);
                color = lerp(color, stone, fill);
                color.a *= coverage;

                // Emit only the narrow outline. The camera's Bloom creates the spill around it.
                float outside = distanceToEdge - outerEdge;
                float lineStart = 0.010;
                float lineEnd = lineStart + _OutlineWidth;
                float enter = saturate(0.5 + (outside - lineStart) / (2.0 * pixelWidth));
                float exit = saturate(0.5 + (outside - lineEnd) / (2.0 * pixelWidth));
                half3 emission = lerp(_AvailableOutline.rgb, _FullOutline.rgb, _LimitReached);
                float lineAlpha = (enter - exit) * (1.0 - coverage);
                float combinedAlpha = color.a + lineAlpha;
                half3 rgb = (color.rgb * color.a + emission * lineAlpha) / max(combinedAlpha, 0.0001);
                return half4(rgb, combinedAlpha);
            }
            ENDHLSL
        }
    }
}
