// 화면을 큰 픽셀로 나누고 따뜻한 횃불 톤·색 단계·디더링을 입혀 로우파이 픽셀 던전 느낌을 만든다
Shader "Arcane/PixelDungeon"
{
    Properties
    {
        _Intensity ("Intensity", Range(0, 1)) = 1
        _PixelSize ("Pixel Size", Range(1, 12)) = 3
        _Exposure ("Exposure", Range(0.5, 2.5)) = 1.1
        _ShadowColor ("Shadow Color", Color) = (0.10, 0.08, 0.18, 1)
        _MidColor ("Mid Color", Color) = (0.72, 0.48, 0.22, 1)
        _HighlightColor ("Highlight Color", Color) = (1.0, 0.92, 0.70, 1)
        _WarmBlend ("Warm Blend", Range(0, 1)) = 0.4
        _ColorSteps ("Color Steps", Range(2, 64)) = 24
        _Dither ("Dither", Range(0, 1)) = 0.5
        _Vignette ("Vignette", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "PixelDungeon"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half _Intensity, _PixelSize, _Exposure, _WarmBlend, _ColorSteps, _Dither, _Vignette;
            half4 _ShadowColor, _MidColor, _HighlightColor;

            static const float BAYER[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            // 블록 픽셀화 → 노출 → 횃불 톤 → 디더링·색 단계 → 약한 비네트 순서로 적용한다
            half4 Frag(Varyings input) : SV_Target
            {
                // 화면을 _PixelSize 크기 블록으로 나눠 블록 가운데 색 하나만 쓴다
                float2 screen = _ScreenParams.xy;
                float2 block = floor(input.texcoord * screen / _PixelSize);
                float2 uv = (block + 0.5) * _PixelSize / screen;
                half3 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;

                // 선형 색을 눈에 보이는 밝기(sRGB)로 바꿔서 보정한다
                half3 c = LinearToSRGB(saturate(src * _Exposure));
                half luma = dot(c, half3(0.2126, 0.7152, 0.0722));

                // 밝기에 따라 남보라 그림자 → 호박색 중간 → 크림색 하이라이트로 물들인다
                half3 low = lerp(_ShadowColor.rgb, _MidColor.rgb, saturate(luma * 2));
                half3 high = lerp(_MidColor.rgb, _HighlightColor.rgb, saturate(luma * 2 - 1));
                c = lerp(c, luma < 0.5 ? low : high, _WarmBlend);

                // 블록 좌표의 4x4 바이어 값으로 색 단계 경계를 흩뿌린다
                uint2 p = (uint2)block % 4;
                half t = (BAYER[p.y * 4 + p.x] + 0.5) / 16 - 0.5;
                c = floor(c * _ColorSteps + 0.5 + t * _Dither) / _ColorSteps;

                // 화면 가장자리만 살짝 어둡게 한다
                float2 d = input.texcoord - 0.5;
                c *= 1 - _Vignette * dot(d, d) * 2;

                // 보정이 끝난 색을 다시 선형으로 되돌린다
                return half4(lerp(src, SRGBToLinear(saturate(c)), _Intensity), 1);
            }
            ENDHLSL
        }
    }
}
