Shader "UI/StatisticsColoredPencil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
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

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 world : TEXCOORD1; };
            float4 _Color;
            float4 _ClipRect;

            v2f vert(appdata input)
            {
                v2f output;
                output.world = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color * _Color;
                output.uv = input.uv;
                return output;
            }

            // 시간과 무관한 종이 결이다. 채색 애니메이션 중에도 잡티가 움직이지 않는다.
            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Grain(float2 p)
            {
                float2 cell = floor(p);
                float2 part = frac(p);
                part = part * part * (3.0 - 2.0 * part);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1,0)), part.x),
                    lerp(Hash(cell + float2(0,1)), Hash(cell + float2(1,1)), part.x), part.y);
            }

            half4 frag(v2f input) : SV_Target
            {
                half4 color = input.color;

                // 외곽선·구분선은 원래 색으로 유지하고 색면에만 연필 가루와 겹침을 표시한다.
                if (input.uv.w > 0.5)
                {
                    float2 paper = input.uv.xy * float2(33.0, 60.0) + input.uv.w * 17.13;
                    float tooth = Grain(paper * 2.3);
                    float pigment = Grain(paper * float2(0.37, 0.73));
                    float layers = Grain(paper * 0.13);
                    float coverage = smoothstep(0.02, 0.92, input.uv.z + (layers - 0.5) * 0.4);
                    float opacity = lerp(0.54, 0.91, tooth) * lerp(0.8, 1.0, pigment);
                    // 드문 밝은 종이 틈을 남겨 단색 페인트나 평행 빗금처럼 보이지 않게 한다.
                    opacity *= lerp(0.45, 1.0, smoothstep(0.18, 0.38, tooth));
                    color.rgb *= lerp(0.88, 1.02, pigment);
                    color.a *= opacity * coverage;
                }

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.world.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
