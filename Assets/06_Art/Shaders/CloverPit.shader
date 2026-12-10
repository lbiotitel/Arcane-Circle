// 화면을 세로 해상도 기준 큰 픽셀로 나누고 채도·대비를 키운 뒤 적은 색 단계와 거친 디더링으로 레트로 PS1 느낌을 만든다
Shader "Arcane/CloverPit"
{
    Properties
    {
        _Intensity ("Intensity", Range(0, 1)) = 1
        _TargetHeight ("Target Height (px)", Range(90, 720)) = 270
        _Exposure ("Exposure", Range(0.5, 2.5)) = 1.15
        _Saturation ("Saturation", Range(0, 3)) = 1.4
        _Contrast ("Contrast", Range(0.5, 2)) = 1.25
        _ShadowCrush ("Shadow Crush", Range(0.5, 2)) = 1.15
        _ColorSteps ("Color Steps", Range(2, 32)) = 8
        _Dither ("Dither", Range(0, 1)) = 0.85
        _Vignette ("Vignette", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "CloverPit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half _Intensity, _TargetHeight, _Exposure, _Saturation, _Contrast, _ShadowCrush, _ColorSteps, _Dither, _Vignette;

            static const float BAYER[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            // 블록 픽셀화 → 노출 → 채도·대비 → 그림자 누르기 → 디더링·색 단계 → 비네트 순서로 적용한다
            half4 Frag(Varyings input) : SV_Target
            {
                // 세로 _TargetHeight 줄이 되도록 블록 크기를 정하고 블록 가운데 색 하나만 쓴다
                float2 screen = _ScreenParams.xy;
                float pixelSize = max(1.0, screen.y / _TargetHeight);
                float2 block = floor(input.texcoord * screen / pixelSize);
                float2 uv = (block + 0.5) * pixelSize / screen;
                half3 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;

                // 선형 색을 눈에 보이는 밝기(sRGB)로 바꿔서 보정한다
                half3 c = LinearToSRGB(saturate(src * _Exposure));

                // 회색에서 멀어지게 채도를 키우고 0.5를 중심으로 대비를 키운다
                half luma = dot(c, half3(0.2126, 0.7152, 0.0722));
                c = saturate(lerp(luma.xxx, c, _Saturation));
                c = saturate((c - 0.5) * _Contrast + 0.5);

                // 어두운 곳을 더 눌러 밝은 색이 도드라지게 한다
                c = pow(c, _ShadowCrush);

                // 블록 좌표의 4x4 바이어 값으로 채널별 색 단계 경계를 흩뿌린다
                uint2 p = (uint2)block % 4;
                half t = (BAYER[p.y * 4 + p.x] + 0.5) / 16 - 0.5;
                c = saturate(floor(c * _ColorSteps + 0.5 + t * _Dither) / _ColorSteps);

                // 화면 가장자리를 어둡게 한다
                float2 d = input.texcoord - 0.5;
                c *= saturate(1 - _Vignette * dot(d, d) * 2.5);

                // 보정이 끝난 색을 다시 선형으로 되돌린다
                return half4(lerp(src, SRGBToLinear(c), _Intensity), 1);
            }
            ENDHLSL
        }
    }
}
