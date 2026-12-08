// 원래 재질 위에 곱하기로 덧그리는 균열, 3D 보로노이 경계라 UV 없이 어떤 모델에도 씌울 수 있다
Shader "Arcane Circle/Crack Overlay"
{
    Properties
    {
        _CrackColor ("Crack Color", Color) = (0.08, 0.06, 0.05, 1)
        _CrackScale ("Cells Per Object", Float) = 4
        _CrackWidth ("Crack Width", Range(0, 0.3)) = 0.08
        _CrackAmount ("Crack Amount", Range(0, 1)) = 0
        _CrackSize ("Object Size", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "CrackOverlay"
            Blend DstColor Zero   // 결과 색을 아래 색에 곱해 금만 어둡게
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CrackColor;
                float _CrackScale;
                float _CrackWidth;
                float _CrackAmount;
                float _CrackSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 cellPos : TEXCOORD0;   // 오브젝트 크기로 나눈 위치 (크기와 상관없이 같은 개수의 균열)
            };

            // 셀 좌표로 셀 안의 특징점 위치를 만든다
            float3 Hash33(float3 p)
            {
                p = float3(dot(p, float3(127.1, 311.7, 74.7)), dot(p, float3(269.5, 183.3, 246.1)), dot(p, float3(113.5, 271.9, 124.6)));
                return frac(sin(p) * 43758.5453);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                output.positionCS = TransformWorldToHClip(positionWS);
                output.cellPos = (positionWS - originWS) * _CrackScale / max(_CrackSize, 0.0001);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 cell = floor(input.cellPos);
                float3 local = frac(input.cellPos);
                float f1 = 8.0;
                float f2 = 8.0;
                float3 id1 = 0;
                float3 id2 = 0;
                for (int z = -1; z <= 1; z++)
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float3 offset = float3(x, y, z);
                    float d = length(offset + Hash33(cell + offset) - local);
                    if (d < f1)
                    {
                        f2 = f1; id2 = id1;
                        f1 = d; id1 = cell + offset;
                    }
                    else if (d < f2)
                    {
                        f2 = d; id2 = cell + offset;
                    }
                }
                // 두 셀 사이 경계마다 다른 문턱값 → 깨진 정도가 오를수록 금이 하나씩 늘고 굵어진다
                float threshold = frac(sin(dot(id1 + id2, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float reveal = saturate((_CrackAmount * 1.1 - threshold) * 6.0);
                float width = _CrackWidth * reveal;
                float mask = width > 0 ? 1.0 - smoothstep(width * 0.6, width, f2 - f1) : 0;
                return half4(lerp(half3(1, 1, 1), _CrackColor.rgb, mask * _CrackColor.a), 1);
            }
            ENDHLSL
        }
    }
}
