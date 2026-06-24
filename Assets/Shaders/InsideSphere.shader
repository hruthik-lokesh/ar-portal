
Shader "Custom/InsideSphere"
{
    Properties
    {
        _MainTex ("360 Video Texture", 2D) = "black" {}
        _Color ("Color Tint", Color) = (1,1,1,1)
        _StencilRef ("Stencil Reference", Int) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comparison", Int) = 3
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "InsideSphere360Video"

            Stencil
            {
                Ref [_StencilRef]
                Comp [_StencilComp]   // Configurable: Equal (3) for outside, Always (8) for inside
            }

            Cull Front            // Render inside faces of the sphere
            ZTest LEqual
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

                // Flip U coordinate so the panorama reads correctly from inside
                output.uv = float2(1.0 - input.uv.x, input.uv.y);
                output.uv = TRANSFORM_TEX(output.uv, _MainTex);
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
