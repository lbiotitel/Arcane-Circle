// 해 높이에 따라 낮 하늘·노을·밤하늘을 섞고, 밤에는 반짝이는 별과 달을 그리는 스카이박스
Shader "Skybox/DayNight"
{
    Properties
    {
        [Header(Day)]
        _DayTop ("Day Top", Color) = (0.24, 0.48, 0.88, 1)
        _DayHorizon ("Day Horizon", Color) = (0.72, 0.86, 1.0, 1)
        [Header(Sunset)]
        _SunsetColor ("Sunset", Color) = (1.0, 0.45, 0.2, 1)
        [Header(Night)]
        _NightTop ("Night Top", Color) = (0.008, 0.012, 0.045, 1)
        _NightHorizon ("Night Horizon", Color) = (0.04, 0.05, 0.12, 1)
        _Ground ("Ground", Color) = (0.12, 0.11, 0.1, 1)

        [Header(Sun and Moon)]
        _SunColor ("Sun", Color) = (1.0, 0.95, 0.85, 1)
        _SunSize ("Sun Size", Range(0.001, 0.1)) = 0.035
        _MoonColor ("Moon", Color) = (0.85, 0.9, 1.0, 1)
        _MoonSize ("Moon Size", Range(0.001, 0.1)) = 0.03

        [Header(Stars)]
        _StarScale ("Star Grid Scale", Float) = 140
        _StarDensity ("Star Density", Range(0, 1)) = 0.12
        _StarSize ("Star Size", Range(0.02, 0.5)) = 0.16
        _StarBrightness ("Star Brightness", Float) = 2.2
        _TwinkleSpeed ("Twinkle Speed", Float) = 2.5
        _Exposure ("Exposure", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DayTop, _DayHorizon, _SunsetColor, _NightTop, _NightHorizon, _Ground;
                half4 _SunColor, _MoonColor;
                float _SunSize, _MoonSize;
                float _StarScale, _StarDensity, _StarSize, _StarBrightness, _TwinkleSpeed, _Exposure;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            // 스카이박스 정점 위치를 그대로 하늘 방향으로 쓴다
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            // 격자 칸마다 고정된 난수 3개
            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // 방향을 3D 격자로 나눠 일부 칸에만 별을 찍고 반짝이게 한다
            float Stars(float3 dir)
            {
                float3 p = dir * _StarScale;
                float3 cell = floor(p);
                float3 h = Hash33(cell);
                if (h.x > _StarDensity) return 0;
                float3 starPos = cell + 0.25 + h * 0.5;
                float d = length(p - starPos);
                float star = smoothstep(_StarSize, 0, d);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * _TwinkleSpeed * (0.5 + h.y) + h.z * 6.283);
                return star * twinkle * (0.4 + h.y * 0.6);
            }

            // 해·달 원반: 가장자리만 살짝 부드럽게
            float Disc(float3 dir, float3 center, float size)
            {
                float c = dot(dir, center);
                return smoothstep(cos(size * 1.15), cos(size), c);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float3 sunDir = normalize(_MainLightPosition.xyz);
                float sunH = sunDir.y;
                float day = smoothstep(-0.12, 0.25, sunH);
                float night = 1 - smoothstep(-0.25, 0.02, sunH);

                float up = saturate(dir.y);
                float horizonMix = pow(up, 0.45);
                half3 daySky = lerp(_DayHorizon.rgb, _DayTop.rgb, horizonMix);
                half3 nightSky = lerp(_NightHorizon.rgb, _NightTop.rgb, horizonMix);
                half3 col = lerp(nightSky, daySky, day);

                // 노을: 해가 지평선 근처일 때 해 쪽 지평선을 물들인다
                float sunset = saturate(1 - abs(sunH) * 4.5);
                float towardSun = pow(saturate(dot(dir, sunDir) * 0.5 + 0.5), 3);
                col = lerp(col, _SunsetColor.rgb, sunset * towardSun * (1 - up) * 0.85);

                // 지평선 아래는 땅색
                float below = saturate(-dir.y * 6);
                col = lerp(col, _Ground.rgb * (0.25 + 0.75 * day), below);

                float aboveHorizon = saturate(dir.y * 8);
                col += _SunColor.rgb * Disc(dir, sunDir, _SunSize) * 4 * aboveHorizon;
                col += _MoonColor.rgb * Disc(dir, -sunDir, _MoonSize) * 1.5 * night * aboveHorizon;
                col += Stars(dir) * _StarBrightness * night * saturate(dir.y * 3);

                return half4(col * _Exposure, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
