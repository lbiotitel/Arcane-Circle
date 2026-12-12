// SpriteRenderer용, 스프라이트를 조명 없이 그리고 알파 컷 실루엣으로 바닥에 그림자를 드리운다 (좌우 뒤집기·색 틴트·피격 흰색·프리즘 무지개·조준 아웃라인 지원)
Shader "Arcane/SpriteShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [PerRendererData] _FlashAmount ("Flash Amount", Range(0, 1)) = 0
        [PerRendererData] _Prism ("Prism", Range(0, 1)) = 0
        _PrismSpeed ("Prism Speed", Float) = 0.5
        _PrismScale ("Prism Scale", Float) = 1.5
        _PrismStrength ("Prism Strength", Range(0, 1)) = 0.7
        _PrismGlint ("Prism Glint", Range(0, 1)) = 0.5
        [PerRendererData] _Outline ("Outline", Range(0, 1)) = 0
        _OutlineColor ("Outline Color", Color) = (1, 0.15, 0.15, 1)
        _OutlineWidth ("Outline Width (texel)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            half _Cutoff;
            half _FlashAmount;
            half _Prism;
            float _PrismSpeed;
            float _PrismScale;
            half _PrismStrength;
            half _PrismGlint;
            half _Outline;
            half4 _OutlineColor;
            float _OutlineWidth;
        CBUFFER_END

        float4 _MainTex_TexelSize;   // 텍스처마다 Unity가 채운다
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            // 좌우 뒤집기를 적용해 클립 공간으로 옮기고 스프라이트 색(틴트)을 넘긴다
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                Varyings o;
                o.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                o.uv = input.uv;
                o.color = input.color * unity_SpriteColor;
                return o;
            }

            // 색상(0~1)을 채도·명도 최대인 무지개 색으로 바꾼다
            half3 HueToRgb(float hue)
            {
                return saturate(abs(frac(hue + float3(0, 2.0 / 3.0, 1.0 / 3.0)) * 6 - 3) - 1);
            }

            // 프리즘이면 대각선으로 흐르는 무지개를 원래 밝기에 입히고 지나가는 반짝임 띠를 더한다
            half3 ApplyPrism(half3 rgb, float2 uv)
            {
                float flow = (uv.x + uv.y) * _PrismScale - _Time.y * _PrismSpeed;
                half luma = dot(rgb, half3(0.299, 0.587, 0.114));
                half3 rainbow = HueToRgb(frac(flow)) * (0.5 + luma);
                half glint = smoothstep(0.9, 1.0, frac(flow * 0.5)) * _PrismGlint;
                return lerp(rgb, rainbow, _PrismStrength * _Prism) + glint * _Prism;
            }

            // 투명한 칸 둘레 네 방향에 불투명한 칸이 있으면 아웃라인 자리다
            half NeighborAlpha(float2 uv)
            {
                float2 d = _MainTex_TexelSize.xy * _OutlineWidth;
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(d.x, 0)).a;
                a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(d.x, 0)).a);
                a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, d.y)).a);
                a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0, d.y)).a);
                return a;
            }

            // 스프라이트 색에 틴트를 곱하고 반투명한 부분은 잘라 낸 뒤 프리즘을 입히고 피격 정도만큼 흰색으로 덮는다, 조준 중이면 바깥 둘레를 아웃라인 색으로 칠한다
            half4 Frag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                if (_Outline > 0.5 && c.a < _Cutoff && NeighborAlpha(input.uv) >= _Cutoff) return half4(_OutlineColor.rgb, 1);
                clip(c.a - _Cutoff);
                half3 rgb = ApplyPrism(c.rgb, input.uv);
                return half4(lerp(rgb, 1, _FlashAmount), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            // 그림자 바이어스를 적용해 라이트 시점 클립 공간으로 옮긴다 (스프라이트는 법선이 없어 앞면 방향을 쓴다)
            Varyings ShadowVert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                float3 positionWS = TransformObjectToWorld(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                float3 normalWS = TransformObjectToWorldNormal(float3(0, 0, -1));
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                Varyings o;
                o.positionCS = positionCS;
                o.uv = input.uv;
                return o;
            }

            // 투명한 부분은 그림자에서 빼 실루엣 모양만 남긴다
            half4 ShadowFrag(Varyings input) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
