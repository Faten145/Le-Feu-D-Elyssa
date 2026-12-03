// =============================================================================
// Tunisie/Figure — personnages, bateau, objets tenus (URP, HLSL à la main).
// Pensé pour le CONTRE-JOUR :
// - ambiance + soleil rasant (faibles) -> silhouettes sombres
// - liseré lumineux (rim) quand le soleil est derrière l'objet
// - translucidité (voile éclairée par le soleil à travers la toile)
// - éclairage par la LANTERNE via des globales (_TunisieLanternPos/Color) :
//   indépendant du mode Forward / Forward+ d'URP
// - disparition tramée (_Fade, dithering 4x4) : opaque, sans tri, sans mot-clé
// - brouillard teinté avec le ciel, ombres portées (ShadowCaster)
// =============================================================================
Shader "Tunisie/Figure"
{
    Properties
    {
        [MainColor] _BaseColor ("Couleur", Color) = (0.5, 0.45, 0.4, 1)
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        _RimColor ("Couleur du liseré", Color) = (1, 0.75, 0.5, 1)
        _RimPower ("Finesse du liseré", Range(0.5, 8)) = 3
        _RimStrength ("Force du liseré", Range(0, 4)) = 1.2
        _Translucency ("Translucidité (voile)", Range(0, 2)) = 0
        _LanternResponse ("Réponse à la lanterne", Range(0, 3)) = 1
        _Emission ("Émission", Color) = (0, 0, 0, 1)
        _Fade ("Opacité (tramée)", Range(0, 1)) = 1
        [Enum(Off, 0, Back, 2)] _Cull ("Faces", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Include/TunisieCommon.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _RimColor;
            float  _RimPower;
            float  _RimStrength;
            float  _Translucency;
            float  _LanternResponse;
            float4 _Emission;
            float  _Fade;
            float  _Cull;
        CBUFFER_END

        // Lanterne (poussée par LanternLight.cs)
        float4 _TunisieLanternPos;   // xyz position, w portée
        float4 _TunisieLanternColor; // rgb linéaire * intensité

        // Tramage de Bayer 4x4 : seuil 0..1 selon le pixel écran
        static const float TF_Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        float TF_Dither(float2 pixel)
        {
            uint2 p = uint2(pixel) % 4u;
            return (TF_Bayer[p.y * 4 + p.x] + 0.5) / 16.0;
        }

        void TF_ClipFade(float2 pixel)
        {
            clip(_Fade - TF_Dither(pixel));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                TF_ClipFade(i.positionCS.xy);

                float3 N = normalize(i.normalWS);
                N = front ? N : -N; // faces arrière (voile, filet) correctement éclairées
                float3 camPos = GetCameraPositionWS();
                float3 viewDir = normalize(i.positionWS - camPos); // caméra -> point
                float3 V = -viewDir;
                float3 L = normalize(_TunisieSunDir.xyz + float3(0.0, 1e-4, 0.0));

                float3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;

                float3 ambient = _TunisieAmbient.rgb * (1.35 + 0.55 * N.y);
                float3 sun = _TunisieSunColor.rgb * saturate(dot(N, L)) * 0.38;
                // léger rebond chaud du sable côté opposé au soleil (laisse lire le pourpre et l'or)
                float3 bounceDir = normalize(float3(-L.x, 0.35, -L.z));
                float3 bounce = _TunisieSunColor.rgb * saturate(dot(N, bounceDir)) * 0.14;

                // lanterne : atténuation douce + lambert enveloppé
                float3 toLantern = _TunisieLanternPos.xyz - i.positionWS;
                float d2 = dot(toLantern, toLantern);
                float r = max(_TunisieLanternPos.w, 0.01);
                float att = saturate(1.0 - d2 / (r * r));
                att = att * att / (1.0 + d2 * 0.5);
                float wrap = saturate(dot(N, toLantern * rsqrt(max(d2, 1e-4))) * 0.6 + 0.4);
                float3 lantern = _TunisieLanternColor.rgb * att * wrap * _LanternResponse;

                // contre-jour : liseré doré + translucidité
                float backLit = saturate(dot(viewDir, L));
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower) * (0.28 + 0.72 * pow(backLit, 1.8));
                float3 rimCol = _RimColor.rgb * _TunisieSunColor.rgb * rim * _RimStrength * 0.42;
                float3 transl = base * _TunisieSunColor.rgb * _Translucency * pow(backLit, 3.5);

                float3 col = base * (ambient + sun + bounce + lantern) + rimCol + transl + _Emission.rgb;
                col = MixFogColor(col, TunisieFogColor(viewDir), i.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertShadow(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                o.positionCS = ApplyShadowClamping(positionCS);
                return o;
            }

            half4 fragShadow(Varyings i) : SV_Target
            {
                // pas de tramage ici (coordonnées de la shadow map) : l'ombre s'éteint avec _Fade
                clip(_Fade - 0.5);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertDepth(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }

            half4 fragDepth(Varyings i) : SV_Target
            {
                TF_ClipFade(i.positionCS.xy);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
