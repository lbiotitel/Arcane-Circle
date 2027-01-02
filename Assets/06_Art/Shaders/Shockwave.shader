// 음파가 퍼지는 고리: 뒤에 보이는 화면을 휘고 흐리게 한다
Shader "NoKingLeft/Shockwave"
{
    Properties
    {
        _Progress ("퍼진 정도", Range(0, 1)) = 0
        _Width ("고리 두께", Range(0.05, 1)) = 0.4
        _Ripples ("물결 수", Range(1, 6)) = 3
        _Distortion ("휘는 정도", Range(0, 0.1)) = 0.035
        _Blur ("흐린 정도", Range(0, 0.1)) = 0.03
        _Glow ("물결 밝기", Range(0, 0.5)) = 0.12
    }
    SubShader
    {
        // 물보다 먼저 그려 물을 지우지 않는다
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-150" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            #define BLUR_STEPS 8         // 흐리게 섞는 횟수
            #define OPACITY_GAIN 3.0     // 고리 가장자리까지 또렷하게 하는 배율

            CBUFFER_START(UnityPerMaterial)
            float _Progress;
            float _Width;
            float _Ripples;
            float _Distortion;
            float _Blur;
            float _Glow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 offset : TEXCOORD0; float2 centerUV : TEXCOORD1; };

            // 판을 늘 카메라 쪽으로 세운다
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float size = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 centerVS = TransformWorldToView(centerWS);
                output.positionCS = TransformWViewToHClip(centerVS + float3(input.positionOS.xy * size, 0));
                output.offset = input.positionOS.xy * 2;
                output.centerUV = ComputeNormalizedDeviceCoordinates(centerWS, UNITY_MATRIX_VP);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float behind = (_Progress - length(input.offset)) / _Width;   // 고리 앞에서 뒤로 들어간 정도 (0~1이면 고리 안)
                clip(min(behind, 1 - behind));
                float envelope = sin(behind * PI) * (1 - _Progress);
                float wave = sin(behind * _Ripples * TWO_PI) * envelope;

                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 direction = normalize(uv - input.centerUV + 1e-5);
                float2 bent = uv - direction * wave * _Distortion;

                half3 color = 0;
                for (int i = 0; i < BLUR_STEPS; i++)
                {
                    float shift = (i + 0.5) / BLUR_STEPS - 0.5;
                    color += SampleSceneColor(bent + direction * shift * _Blur * envelope);
                }
                color = color / BLUR_STEPS + max(wave, 0) * _Glow;
                return half4(color, saturate(envelope * OPACITY_GAIN));
            }
            ENDHLSL
        }
    }
}
