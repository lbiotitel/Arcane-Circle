// 다리 밑의 물: 얕은 곳은 물속이 비치고, 깊은 곳은 이미 그린 화면을 되짚어 비추고, 물가에는 거품이 인다
Shader "Arcane/Water"
{
    Properties
    {
        _ShallowColor ("얕은 색", Color) = (0.36, 0.60, 0.64, 1)
        _DeepColor ("깊은 색", Color) = (0.12, 0.30, 0.37, 1)
        _GlintColor ("물결과 거품 색", Color) = (0.84, 0.93, 0.90, 1)
        _Reflection ("비치는 정도", Range(0, 1)) = 0.6
        _Wave ("흔들리는 폭 (m)", Range(0, 0.5)) = 0.1
        _Speed ("물결 빠르기", Float) = 1.4
        _PixelsPerMeter ("도트 촘촘함 (1m당)", Float) = 17.14
        _ClearDepth ("물속이 비치는 깊이 (m)", Float) = 0.75
        _FarZ ("먼 물가의 z (m)", Float) = 26.5
    }
    SubShader
    {
        // 화면 색과 깊이(불투명 뒤)를 읽어야 해서 불투명보다 늦게 그린다
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            #define NEAR_Z -9.0        // 비출 물체가 시작되는 z (m)
            #define STEP_COUNT 34      // 되짚는 횟수
            #define STEP_SIZE 0.5      // 한 번에 나아가는 z (m)
            #define THICKNESS 0.9      // 물체로 보는 두께 (m)
            #define FAR_SQUEEZE 0.55   // 먼 산이 앞쪽 물까지 비치게 높이를 줄이는 배율

            CBUFFER_START(UnityPerMaterial)
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _GlintColor;
            float _Reflection;
            float _Wave;
            float _Speed;
            float _PixelsPerMeter;
            float _ClearDepth;
            float _FarZ;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // 월드 자리가 화면 어디에 보이는지
            float2 ToScreen(float3 positionWS)
            {
                return ComputeNormalizedDeviceCoordinates(positionWS, UNITY_MATRIX_VP);
            }

            // 화면 한 점에 보이는 물체의 월드 자리
            float3 SceneAt(float2 uv)
            {
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                return ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
            }

            // 수면에서 튕긴 시선이 닿는 물체의 색, 없으면 먼 배경의 색
            half3 Reflect(float3 surface, float3 view, float shift, half3 fallback)
            {
                float3 ray = float3(view.x, -view.y, view.z) / max(view.z, 0.05);   // z로 1m 나아갈 때의 이동
                float start = max(NEAR_Z, surface.z);
                [loop]
                for (int i = 0; i < STEP_COUNT; i++)
                {
                    float z = start + (i + 0.5) * STEP_SIZE;
                    if (z > 8) break;
                    float3 hit = surface + ray * (z - surface.z);
                    float2 uv = ToScreen(hit + float3(shift, 0, 0));
                    if (uv.y > 1) return fallback;
                    float behind = hit.z - SceneAt(uv).z;
                    if (behind > 0 && behind < THICKNESS) return SampleSceneColor(uv);
                }
                float away = max(_FarZ - surface.z, 0);
                float2 far = ToScreen(surface + float3(ray.x, ray.y * FAR_SQUEEZE, 1) * away + float3(shift, 0, 0));
                return SceneAt(far).z > 12 ? SampleSceneColor(float2(far.x, min(far.y, 0.995))) : fallback;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 surface = input.positionWS;
                float3 view = normalize(-GetWorldSpaceViewDir(surface));
                float steep = abs(view.y);   // 위에서 볼수록 1

                float time = _Time.y * _Speed;
                float2 cell = floor(surface.xz * float2(_PixelsPerMeter, _PixelsPerMeter * max(steep, 0.1)));
                float wave = sin(cell.y * 0.9 + time) + sin(cell.y * 0.37 - time * 1.3 + cell.x * 0.02);
                float closeness = saturate((14 - surface.z) / 30);   // 앞쪽 물일수록 크게 흔들린다
                float shift = round(wave * _Wave * closeness * _PixelsPerMeter) / _PixelsPerMeter;

                half3 water = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate((surface.z + 26) / 40));
                half3 color = water;
                float mirror = _Reflection * (1 - smoothstep(0.45, 0.85, steep));
                if (mirror > 0) color = lerp(water, Reflect(surface, view, shift, water), mirror);

                float depth = surface.y - SceneAt(uv).y;   // 물속 바닥까지의 깊이
                float clear = saturate(1 - depth / _ClearDepth);
                color = lerp(color, SampleSceneColor(uv) * lerp(water * 1.3, 1, 0.45), clear * 0.75);

                float swell = 0.5 + 0.5 * sin(cell.x * 0.23 + time * 1.7 + sin(cell.x * 0.071) * 4);
                float reach = 0.03 + 0.05 * swell;
                float isFoam = step(depth, reach) + step(abs(depth - 0.16 - 0.05 * swell), 0.012) * step(0.45, Hash(float2(floor(cell.x / 5), floor(time))));
                color = lerp(color, _GlintColor.rgb, saturate(isFoam) * 0.75);

                float2 dash = float2(floor((cell.x + floor(time * 2) * (Hash(cell.yy) > 0.5 ? 1 : -1)) / 14), cell.y);
                float isGlint = step(0.985, Hash(dash)) * closeness;
                return half4(lerp(color, _GlintColor.rgb, isGlint * 0.4), 1);
            }
            ENDHLSL
        }
    }
}
