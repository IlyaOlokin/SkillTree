Shader "UI/World Map Background"
{
    Properties
    {
        [PerRendererData] _MainTex ("Background Texture", 2D) = "white" {}
        [NoScaleOffset] _TransitionMask ("Transition Mask", 2D) = "black" {}
        _TintTextureContrast ("Tint Texture Contrast", Range(0, 2)) = 1.25
        [HideInInspector] _BottomTint ("Bottom Tint", Vector) = (0, 0, 0, 1)
        [HideInInspector] _TransitionCount ("Transition Count", Float) = 0
        [HideInInspector] _TransitionData ("Transition Data", 2D) = "black" {}
        [HideInInspector] _ContentTop ("Content Top in Tiles", Float) = 0
        [HideInInspector] _MapUvTransform ("Map UV Scale and Offset", Vector) = (1, 1, 0, 0)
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
            sampler2D _TransitionData;
            float4 _TransitionMask_TexelSize;
            float4 _TransitionData_TexelSize;
            half4 _BottomTint;
            float _TintTextureContrast;
            float _TransitionCount;
            float _ContentTop;
            float4 _MapUvTransform;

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
                output.uv = input.uv * _MapUvTransform.xy + _MapUvTransform.zw;
                return output;
            }

            half3 SampleTint(float2 mapUV)
            {
                half3 tint = _BottomTint.rgb;
                float y = mapUV.y - _ContentTop;
                float2 maskSize = _TransitionMask_TexelSize.zw;
                float2 mapDx = ddx(mapUV);
                float2 mapDy = ddy(mapUV);

                [loop]
                for (int i = 0; i < (int)_TransitionCount; i++)
                {
                    float row = (i + 0.5) * _TransitionData_TexelSize.y;
                    float3 transition = tex2Dlod(_TransitionData, float4(0.25, row, 0.0, 0.0)).rgb;
                    float distance = y - transition.x;
                    float halfHeight = transition.y * 0.5;
                    if (distance < -halfHeight)
                        continue;

                    half3 colorAbove = tex2Dlod(_TransitionData, float4(0.75, row, 0.0, 0.0)).rgb;
                    if (distance >= halfHeight)
                    {
                        tint = colorAbove;
                        continue;
                    }

                    float2 tileSize = transition.y * float2(maskSize.x / maskSize.y, 1.0);
                    float2 maskUV = float2(mapUV.x, distance) / tileSize + float2(transition.z, 0.5);
                    half weight = tex2Dgrad(_TransitionMask, maskUV, mapDx / tileSize, mapDy / tileSize).r;
                    tint = lerp(tint, colorAbove, weight);
                }

                return tint;
            }

            half4 frag(v2f input) : SV_Target
            {
                float2 uv = input.uv;
                // Mirror the shared background texture in map coordinates.
                float2 textureUV = 1.0 - abs(frac((uv + 0.5) * 0.5) * 2.0 - 1.0);
                half3 textureColor = tex2D(_MainTex, textureUV).rgb;
                half3 tint = SampleTint(uv);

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
