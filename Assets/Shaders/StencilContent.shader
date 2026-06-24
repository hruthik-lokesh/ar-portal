// ═══════════════════════════════════════════════════════════════════════════
// StencilContent.shader
// ═══════════════════════════════════════════════════════════════════════════
// Generic stencil-gated content shader for additional portal interior objects
// (e.g., floor plane, props, furniture, etc.).
//
// Render Queue: Geometry+1  (draws AFTER the sphere at Geometry)
// Stencil:      Ref 1, Comp configurable (default Equal)
// ZTest:        Configurable (default LEqual)
//
// Use this for any EXTRA objects you want visible only through the portal.
// ═══════════════════════════════════════════════════════════════════════════

Shader "Custom/StencilContent"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color Tint", Color) = (1,1,1,1)
        _StencilRef ("Stencil Reference", Int) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comparison", Int) = 3
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTestMode ("Z Test Mode", Int) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry+1"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "StencilContent"

            Stencil
            {
                Ref [_StencilRef]
                Comp [_StencilComp]
            }

            Cull Back
            ZTest [_ZTestMode]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                col *= _Color;
                return col;
            }
            ENDHLSL
        }
    }
}
