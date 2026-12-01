Shader "UI/World Map Background"
{
    Properties
    {
        [PerRendererData] _MainTex ("Background Texture", 2D) = "white" {}
        [NoScaleOffset] _TransitionMask ("Transition Mask", 2D) = "black" {}
        _FirstBiomeTint ("First Biome Tint", Color) = (0, 0, 0, 1)
        _SecondBiomeTint ("Second Biome Tint", Color) = (0.095, 0.13, 0.17, 1)
        _ThirdBiomeTint ("Third Biome Tint", Color) = (0.175, 0.135, 0.205, 1)
        _TintTextureContrast ("Tint Texture Contrast", Range(0, 2)) = 1.25
        _MossWidth ("First Transition Height in Tiles", Range(0.05, 1)) = 0.34
        _PatinaWidth ("Second Transition Height in Tiles", Range(0.05, 1)) = 0.36
        [HideInInspector] _BiomeCenters ("Biome Centers in Tiles", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _TransitionMask;
            float4 _TransitionMask_TexelSize;
            half4 _FirstBiomeTint;
            half4 _SecondBiomeTint;
            half4 _ThirdBiomeTint;
            float _TintTextureContrast;
            float4 _BiomeCenters;
            float _MossWidth;
            float _PatinaWidth;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            half SampleTransition(float2 mapUV, float center, float height, float offset)
            {
                float2 maskSize = _TransitionMask_TexelSize.zw;
                float2 tileSize = max(height, 0.001) * float2(maskSize.x / maskSize.y, 1.0);
                float2 maskUV = (mapUV - float2(0.0, center)) / tileSize + float2(offset, 0.5);
                return tex2D(_TransitionMask, maskUV).r;
            }

            half4 frag(v2f input) : SV_Target
            {
                float2 uv = input.uv;
                // Mirror the shared background texture in map coordinates.
                float2 textureUV = 1.0 - abs(frac((uv + 0.5) * 0.5) * 2.0 - 1.0);
                half3 textureColor = tex2D(_MainTex, textureUV).rgb;
                half firstWeight = SampleTransition(uv, _BiomeCenters.x, _MossWidth, 0.06);
                half secondWeight = SampleTransition(uv, _BiomeCenters.y, _PatinaWidth, 0.28);
                half3 tint = lerp(_FirstBiomeTint.rgb, _SecondBiomeTint.rgb, firstWeight);
                tint = lerp(tint, _ThirdBiomeTint.rgb, secondWeight);

                // Keep the tint neutral at the original texture's median linear luminance.
                float luminance = dot(textureColor, float3(0.2126, 0.7152, 0.0722));
                float detail = luminance / 0.00924 - 1.0;
                float tintStrength = clamp(1.0 + detail * _TintTextureContrast, 0.35, 2.2);
                return half4(saturate(textureColor + tint * tintStrength), 1.0h);
            }
            ENDCG
        }
    }
}
