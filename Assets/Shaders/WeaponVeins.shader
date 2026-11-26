Shader "SkillTree/Weapon Veins"
{
    Properties
    {
        [PerRendererData] _MainTex ("Weapon Sprite", 2D) = "white" {}
        [PerRendererData] _VeinMask ("Weapon Veins", 2D) = "black" {}
        [HDR] _VeinTint ("Vein Color", Color) = (0,0,0,0)
        _GlowStrength ("Vein Glow", Range(0,6)) = 2
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _MaskTex ("Light Mask", 2D) = "white" {}
        [HideInInspector] _NormalMap ("Normal Map", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

        struct Attributes
        {
            COMMON_2D_INPUTS
            half4 color : COLOR;
        };
        struct Varyings
        {
            COMMON_2D_LIT_OUTPUTS
            half4 color : COLOR;
        };

        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
        TEXTURE2D(_VeinMask);
        SAMPLER(sampler_VeinMask);

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _VeinTint;
            float _GlowStrength;
        CBUFFER_END

        Varyings Vert(Attributes input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            SetUpSpriteInstanceProperties();
            input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
            Varyings output = CommonLitVertex(input);
            output.color = input.color * _Color * unity_SpriteColor;
            return output;
        }

        half4 ApplyVeins(float2 uv, half4 body, half opacity)
        {
            // Coverage of the engraving, shaped highlight, and soft local light spill.
            half3 mask = SAMPLE_TEXTURE2D(_VeinMask, sampler_VeinMask, uv).rgb;
            half relief = 1.0h - 0.42h * mask.r + 0.35h * mask.g;
            // Impact flashes have different HDR exposures. Keep their hue and preserve the orb's shading.
            half peak = max(_VeinTint.r, max(_VeinTint.g, _VeinTint.b));
            half3 hue = _VeinTint.rgb / max(1.0h, peak);
            relief *= 1.0h - 0.75h * mask.r * saturate(peak);
            half highlight = mask.g * saturate(mask.g / max(mask.r, 0.001h));
            half3 inlay = hue * highlight * 1.15h;
            // Premultiplied color lets the soft halo extend into transparent parts of the sprite.
            half halo = mask.b * (1.0h - mask.r) * opacity;
            half3 glow = hue * _GlowStrength * (highlight * body.a + halo);
            return half4((body.rgb * relief + inlay) * body.a + glow, body.a);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            half4 Frag(Varyings input) : SV_Target
            {
                half4 body = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                SurfaceData2D surface;
                InputData2D lighting;
                InitializeSurfaceData(body.rgb, 1.0h, surface);
                InitializeInputData(input.uv, input.lightingUV, lighting);
                half3 lit = CombinedShapeLightShared(surface, lighting).rgb;
                return ApplyVeins(input.uv, half4(lit, body.a), input.color.a);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Varyings input) : SV_Target
            {
                half4 body = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                return ApplyVeins(input.uv, body, input.color.a);
            }
            ENDHLSL
        }
    }
}
