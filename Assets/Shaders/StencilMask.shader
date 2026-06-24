
Shader "Custom/StencilMask"
{
    Properties
    {
        _StencilRef ("Stencil Reference", Int) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry-1"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "StencilMask"

            Cull Off

            Stencil
            {
                Ref [_StencilRef]
                Comp Always
                Pass Replace
            }

            // ── KEY SETTINGS ──
            ColorMask 0      // Do NOT render any color
            ZWrite Off        // Do NOT write to depth buffer — let objects behind show through
            ZTest Always      // Always pass depth test so the mask is stamped regardless

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return 0; // No color output
            }
            ENDHLSL
        }
    }
}
