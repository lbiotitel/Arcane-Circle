// 기물 아웃라인, 기물 모양을 스텐실에 적은 뒤 조금 부풀린 껍데기를 그 바깥에만 그린다 (스텐실 설정은 PieceOutline.cs가 정한다)
Shader "ArcaneCircle/PieceOutline"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Width ("Width (m)", Float) = 0.04
        [HideInInspector] _StencilRef ("Stencil Ref", Float) = 1
        [HideInInspector] _StencilComp ("Stencil Comp", Float) = 8
        [HideInInspector] _StencilPass ("Stencil Pass", Float) = 0
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            ColorMask [_ColorMask]
            Stencil
            {
                Ref [_StencilRef]
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width;
                float _StencilRef;
                float _StencilComp;
                float _StencilPass;
                float _ColorMask;
            CBUFFER_END

            // 꼭짓점을 축마다 같은 두께로 밀어낸다 (모형 크기가 달라도 두께가 같다)
            float4 Vert(float3 positionOS : POSITION, float3 pushOS : NORMAL) : SV_POSITION
            {
                float3x3 axes = (float3x3)GetObjectToWorldMatrix();
                float3 push = normalize(axes._m00_m10_m20) * pushOS.x + normalize(axes._m01_m11_m21) * pushOS.y + normalize(axes._m02_m12_m22) * pushOS.z;
                return TransformWorldToHClip(TransformObjectToWorld(positionOS) + push * _Width);
            }

            half4 Frag() : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
