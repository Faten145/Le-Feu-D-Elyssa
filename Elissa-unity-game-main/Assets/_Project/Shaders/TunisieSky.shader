// =============================================================================
// Tunisie/Sky — skybox procédural du coucher de soleil (URP).
// Dégradé, halo solaire, nuages fBm projetés, disque solaire HDR (-> Bloom).
// Toute la logique est dans TunisieSky() (TunisieCommon.hlsl), partagée avec la mer.
// =============================================================================
Shader "Tunisie/Sky"
{
    Properties
    {
        _Exposure ("Exposition", Range(0, 4)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Sky"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Include/TunisieCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Exposure;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz; // pour un skybox, position objet = direction
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 col = TunisieSky(i.dir, 1.0, 1.0) * _Exposure;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
