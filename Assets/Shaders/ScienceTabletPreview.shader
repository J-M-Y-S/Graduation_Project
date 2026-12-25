Shader "Science/TabletPreview"
{
    Properties
    {
        [MainColor] _BaseColor ("Tablet color", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Grain", 2D) = "white" {}
        [Normal] _BumpMap ("Micropores", 2D) = "bump" {}
        _BumpScale ("Surface detail", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _BumpScale;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalVS : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(normalOS));
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 正交预览只用视角刻画圆边，背光侧也保持明亮。
                half3 n = normalize(i.normalVS);
                half shape = 0.76h + 0.34h * saturate(n.z) + 0.085h * n.y;
                // 纹理随药片旋转。包衣比裸露片芯细腻，限制微孔的明暗范围。
                half2 pores = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv * 0.55)).xy;
                half strength = 0.085h + 0.17h * _BumpScale;
                half relief = clamp(dot(pores, half2(-0.8h, 0.6h)) * 3.5h, -1, 1) * strength;
                half grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r;
                half detail = (1 + relief) * lerp(1, grain, 0.65h);
                return half4(_BaseColor.rgb * shape * detail, 1);
            }
            ENDHLSL
        }
    }
}
