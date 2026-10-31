Shader "World Map/Dashed Path"
{
    Properties
    {
        [HDR] _PathColor ("Path Color", Color) = (1,.87,.56,1)
        _DashRatio ("Dash Fraction", Range(0,1)) = .571429
        [HideInInspector] _UseClip ("Clip To Viewport", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _PathColor;
            float _DashRatio, _UseClip;
            float4 _ClipRect;
            float4x4 _WorldToClip;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float2 clipPosition : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.clipPosition = mul(_WorldToClip, mul(unity_ObjectToWorld, v.vertex)).xy;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                if (_UseClip > .5)
                {
                    clip(i.clipPosition - _ClipRect.xy);
                    clip(_ClipRect.zw - i.clipPosition);
                }
                clip(_DashRatio - frac(i.uv.x));
                return half4(_PathColor.rgb, 1);
            }
            ENDCG
        }
    }
}
