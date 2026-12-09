// 벽 위치와 상관없이 카메라에서 바라본 방향으로 큐브맵을 그려, 방이 끝없는 우주에 떠 있는 것처럼 보이게 한다
Shader "Arcane/RoomVoidSky"
{
    Properties
    {
        [NoScaleOffset] _Cube ("Cubemap", Cube) = "black" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Exposure ("Exposure", Float) = 1
        _Rotation ("Rotation (Y)", Range(0, 360)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURECUBE(_Cube);
            SAMPLER(sampler_Cube);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Exposure;
                float _Rotation;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            // 월드 위치를 넘겨 픽셀에서 카메라 방향을 구한다
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            // 카메라 → 픽셀 방향을 Y축으로 돌려 큐브맵을 읽는다
            half4 Frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.positionWS - _WorldSpaceCameraPos);
                float r = radians(_Rotation);
                float s = sin(r), c = cos(r);
                dir = float3(c * dir.x - s * dir.z, dir.y, s * dir.x + c * dir.z);
                half3 col = SAMPLE_TEXTURECUBE(_Cube, sampler_Cube, dir).rgb;
                return half4(col * _Tint.rgb * _Exposure, 1);
            }
            ENDHLSL
        }

        // 깊이 텍스처가 필요한 효과에서도 벽이 빠지지 않게
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            float4 Vert(Attributes input) : SV_POSITION { return TransformObjectToHClip(input.positionOS.xyz); }
            half Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
