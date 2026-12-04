// 시야 안개 메시용 셰이더. 탐색 기억 텍스처 색 × 정점 색(알파)으로 그린다.
// 시야 부채꼴 안쪽 정점은 알파 0이라 구멍이 뚫리고, 가장자리에서 1로 올라가며 그림자처럼 부드럽게 어두워진다.
// URP 2D 스프라이트 셰이더는 SpriteRenderer 전용 색 값을 곱해 MeshRenderer에서는 쓸 수 없어 따로 둔다.
// 기억 텍스처는 1픽셀 = 1칸이라 그대로 쓰면 대각선 경계가 칸 계단으로 보인다. 3×3 탭으로 흐리게 읽어 번진 그림자처럼 만든다
Shader "GameAi/VisionFog"
{
    Properties
    {
        _MainTex ("Fog", 2D) = "white" {}
        _FogTexel ("Fog texel (1/w, 1/h, w, h)", Vector) = (0.01, 0.01, 100, 100)
        _BlurTexels ("Blur radius (texels)", Float) = 1.25
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _FogTexel;
            float _BlurTexels;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 가운데 4, 상하좌우 2, 대각 1 가중치(가우스 근사). 쌍선형 보간과 겹쳐 칸 경계가 부드럽게 이어진다
                float2 d = _FogTexel.xy * _BlurTexels;
                float2 uv = input.uv;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * 4.0h;
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(d.x, 0)) * 2.0h;
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(d.x, 0)) * 2.0h;
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, d.y)) * 2.0h;
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0, d.y)) * 2.0h;
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + d);
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - d);
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(d.x, -d.y));
                c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(-d.x, d.y));
                return c * (1.0h / 16.0h) * input.color;
            }
            ENDHLSL
        }
    }
}
