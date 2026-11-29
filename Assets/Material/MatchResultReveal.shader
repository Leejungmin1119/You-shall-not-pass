Shader "Game/UI/MatchResultReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Progress ("Reveal Progress", Range(0,1)) = 0
        _Aspect ("Screen Aspect", Float) = 1.777778
        _Softness ("Wave Edge", Float) = 0.045
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            float4 _Color;
            float _Progress, _Aspect, _Softness;

            v2f vert(appdata input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            // 원 안은 투명하게 열고 원 밖의 어둠만 남긴다. 밝은 테두리는 그리지 않는다.
            float4 frag(v2f input) : SV_Target
            {
                float2 aspect = float2(max(0.01, _Aspect), 1);
                float distanceFromCenter = length((input.uv - 0.5) * aspect);
                float softness = max(0.001, _Softness);
                float radius = lerp(-softness * 2, length(aspect * 0.5) + softness * 2, saturate(_Progress));
                float darkness = smoothstep(radius - softness, radius + softness, distanceFromCenter);
                return float4(0, 0, 0, darkness * 0.98 * input.color.a);
            }
            ENDCG
        }
    }
}
