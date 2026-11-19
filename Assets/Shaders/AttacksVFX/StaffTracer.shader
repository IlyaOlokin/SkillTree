Shader "SkillTree/VFX/Staff Tracer"
{
    Properties
    {
        [PerRendererData][HDR] _Tint ("Element", Color) = (1, 1, 1, 1)
        [PerRendererData] _Life ("Life", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            Cull Off
            ZWrite Off
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Life;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes vertex)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(vertex.positionOS.xyz);
                output.uv = vertex.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float along = saturate(input.uv.x);
                float taper = smoothstep(0.0, 0.17, min(along, 1.0 - along));
                float width = 0.78 + 0.11 * sin(along * 16.0) + 0.07 * sin(along * 33.0 + 1.2);
                width *= lerp(0.12, 1.0, taper);
                float across = abs(input.uv.y * 2.0 - 1.0) / width;
                float aa = clamp(fwidth(across) * 0.65, 0.025, 0.4);
                float core = 1.0 - smoothstep(0.21 - aa, 0.21 + aa, across);
                float halo = exp2(-5.5 * across * across) * saturate(1.0 - across);
                float front = lerp(-0.24, 1.0, smoothstep(0.13, 1.0, _Life));
                float remaining = smoothstep(front, front + 0.24, along);
                half3 light = _Tint.rgb * (0.56 * halo + 0.65 * core) + 0.38 * core;
                return half4(light * remaining * taper, 0.0);
            }
            ENDHLSL
        }
    }
}
