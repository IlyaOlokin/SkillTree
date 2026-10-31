Shader "UI/World Map Frame"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _RimIntensity ("Rim HDR Brightness", Float) = 1.4
        _SurfaceBrightness ("Surface Brightness", Float) = 1
        [Toggle] _RimOnly ("Tint Only Pale Contour", Float) = 1
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="TransparentCutout" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            half4 _Color, _TextureSampleAdd;
            float4 _ClipRect;
            float _RimIntensity, _SurfaceBrightness, _RimOnly;
            struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.local = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half4 tex = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                float alpha = tex.a * i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.local.xy, _ClipRect);
                #endif
                // Solid face and contour, transparent exterior. No alpha gradients.
                clip(alpha - .5);
                float luminance = max(tex.r, max(tex.g, tex.b));
                float contour = smoothstep(.4, .78, luminance);
                half3 face = tex.rgb * _SurfaceBrightness;
                half3 rim = i.color.rgb * luminance * _RimIntensity;
                half3 rgb = _RimOnly > .5 ? lerp(face, rim, contour) : tex.rgb * i.color.rgb * _SurfaceBrightness;
                return half4(rgb, 1);
            }
            ENDCG
        }
    }
}
