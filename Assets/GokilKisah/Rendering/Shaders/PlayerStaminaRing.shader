Shader "TokTokMart/Player Stamina Ring"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ring sprite", 2D) = "white" {}
        _StaminaFill ("Stamina", Range(0, 1)) = 1
        _EmptyColor ("Depleted arc", Color) = (0.13, 0.22, 0.24, 0.8)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent"
               "RenderType" = "Transparent" "DisableBatching" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex RingVertex
            #pragma fragment RingFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _StaminaFill;
                half4 _EmptyColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 positionOS : TEXCOORD1;
            };

            Varyings RingVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.positionOS = input.positionOS.xy;
                return output;
            }

            half4 RingFragment(Varyings input) : SV_Target
            {
                half4 ring = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // PlayerRing.png is an ellipse with a 60:27 radius ratio.
                float turns = frac(atan2(input.positionOS.x, input.positionOS.y * (60.0 / 27.0))
                    * 0.159154943 + 1.0);
                float filled = _StaminaFill >= 1.0 ? 1.0 : 1.0 - step(_StaminaFill, turns);
                return half4(lerp(_EmptyColor.rgb, ring.rgb, filled), ring.a * lerp(_EmptyColor.a, 1.0, filled));
            }
            ENDHLSL
        }
    }
}
