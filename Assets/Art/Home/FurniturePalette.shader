Shader "TimeChip/UI/FurniturePalette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Shadow ("Shadow", Color) = (0.22,0.08,0.1,1)
        _Mid ("Body", Color) = (0.84,0.4,0.48,1)
        _Light ("Light", Color) = (1,0.84,0.84,1)
        _Amount ("Strength", Range(0,1)) = 0.86
        [HideInInspector] _StencilComp ("Comparison", Float) = 8
        [HideInInspector] _Stencil ("Reference", Float) = 0
        [HideInInspector] _StencilOp ("Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Write mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Read mask", Float) = 255
        [HideInInspector] _ColorMask ("Color mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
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
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Interpolators
            {
                float4 clip : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _ClipRect;
            half4 _TextureSampleAdd, _Shadow, _Mid, _Light;
            half _Amount;

            Interpolators vert(Vertex v)
            {
                Interpolators o;
                o.clip = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.local = v.position.xy;
                o.color = v.color;
                return o;
            }

            half4 frag(Interpolators i) : SV_Target
            {
                half4 source = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                // 按明暗映射三个色阶，保留原图的深色描边、细小高光和织物起伏。
                half luma = dot(source.rgb, half3(0.299, 0.587, 0.114));
                half3 shade = lerp(_Shadow.rgb, _Mid.rgb, saturate((luma - 0.12) / 0.43));
                shade = lerp(shade, _Light.rgb, saturate((luma - 0.55) / 0.43));
                half weight = _Amount * smoothstep(0.08, 0.28, luma);
                // 让花叶、屏幕、抱枕等鲜艳的小部件保留一部分原来的颜色。
                half chroma = max(max(source.r, source.g), source.b) - min(min(source.r, source.g), source.b);
                weight *= 1.0 - 0.60 * smoothstep(0.32, 0.64, chroma);
                weight *= 1.0 - 0.65 * smoothstep(0.88, 1.0, luma);
                source.rgb = lerp(source.rgb, shade, weight);
                source *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                    source.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(source.a - 0.001);
                #endif
                return source;
            }
            ENDCG
        }
    }
}
