// =============================================================================
// Tunisie/Ocean — mer stylisée-réaliste pour URP (HLSL écrit à la main).
// - Somme de 4 vagues de Gerstner (même formule que WaveFunction.cs)
// - Micro-vagues procédurales (normales de détail, sans texture)
// - Fresnel (Schlick), reflet du ciel (même fonction que le skybox)
// - Reflet solaire : chemin large + paillettes nettes
// - Couleur selon la profondeur (fond analytique de la plage : aucune
//   dépendance à la Depth Texture d'URP)
// - Diffusion dans les crêtes en contre-jour, écume au rivage et sur les crêtes
// - Brouillard URP, teinté avec la couleur du ciel à l'horizon
// Opaque : rapide, pas de tri, compatible Forward / Forward+.
// =============================================================================
Shader "Tunisie/Ocean"
{
    Properties
    {
        [Header(Couleurs)]
        _DeepColor ("Couleur profonde", Color) = (0.02, 0.07, 0.12, 1)
        _ShallowColor ("Couleur peu profonde", Color) = (0.04, 0.20, 0.19, 1)
        _ScatterColor ("Couleur de diffusion (crêtes)", Color) = (0.10, 0.38, 0.30, 1)
        _FoamColor ("Couleur de l'écume", Color) = (0.92, 0.86, 0.80, 1)
        _DepthRange ("Profondeur de transition (m)", Float) = 5

        [Header(Reflets)]
        _FresnelPower ("Puissance Fresnel", Range(1, 10)) = 5
        _ReflectionStrength ("Force du reflet du ciel", Range(0, 1.5)) = 1
        _SunSpecPower ("Netteté des paillettes", Range(8, 4096)) = 900
        _SunSpecIntensity ("Intensité des paillettes", Range(0, 100)) = 25
        _SunPathIntensity ("Intensité du chemin solaire", Range(0, 4)) = 1.2
        _ScatterStrength ("Force de la diffusion", Range(0, 4)) = 1.2

        [Header(Micro vagues)]
        _DetailNormalStrength ("Force", Range(0, 1)) = 0.35
        _DetailScale ("Échelle", Float) = 1
        _DetailFadeDistance ("Distance d'atténuation (m)", Float) = 250

        [Header(Ecume)]
        _FoamShoreDepth ("Profondeur d'écume au rivage (m)", Float) = 0.35
        _FoamCrest ("Écume des crêtes", Range(0, 1)) = 0.3

        [Header(Vagues   dirX dirZ cambrure longueur)]
        _WaveA ("Vague A", Vector) = (0.2, -1, 0.12, 28)
        _WaveB ("Vague B", Vector) = (-0.5, -0.8, 0.10, 17)
        _WaveC ("Vague C", Vector) = (0.7, -0.6, 0.08, 9)
        _WaveD ("Vague D", Vector) = (-0.2, -1, 0.05, 6)

        [Header(Rivage   zRivage pente profAmort ampMin)]
        _ShoreParams ("Paramètres du rivage", Vector) = (0, 0.06, 2.5, 0.3)
        _UseShore ("Utiliser le rivage (0/1)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Include/TunisieCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor;
            float4 _ShallowColor;
            float4 _ScatterColor;
            float4 _FoamColor;
            float  _DepthRange;
            float  _FresnelPower;
            float  _ReflectionStrength;
            float  _SunSpecPower;
            float  _SunSpecIntensity;
            float  _SunPathIntensity;
            float  _ScatterStrength;
            float  _DetailNormalStrength;
            float  _DetailScale;
            float  _DetailFadeDistance;
            float  _FoamShoreDepth;
            float  _FoamCrest;
            float4 _WaveA;
            float4 _WaveB;
            float4 _WaveC;
            float4 _WaveD;
            float4 _ShoreParams;
            float  _UseShore;
        CBUFFER_END

        #include "Include/TunisieWaves.hlsl"
        ENDHLSL

        // ------------------------------------------------------------ couleur
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 restWS     : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 rest = TransformObjectToWorld(input.positionOS.xyz);
                float3 n;
                float3 p = TW_Displace(rest, n);
                o.positionWS = p;
                o.normalWS = n;
                o.restWS = rest;
                o.positionCS = TransformWorldToHClip(p);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // Pente des micro-vagues (dérivées analytiques de sinus + bruit).
            float2 DetailSlope(float2 p, float t)
            {
                p *= _DetailScale;
                float2 s = 0;
                const float2 d0 = float2(0.287, -0.958);
                const float2 d1 = float2(-0.848, -0.530);
                const float2 d2 = float2(0.976, -0.217);
                const float2 d3 = float2(-0.206, 0.979);
                s += d0 * cos(dot(d0, p) * 1.9 + t * 4.3) * 0.30;
                s += d1 * cos(dot(d1, p) * 2.7 + t * 5.1) * 0.25;
                s += d2 * cos(dot(d2, p) * 4.3 + t * 6.5) * 0.22;
                s += d3 * cos(dot(d3, p) * 6.1 + t * 7.7) * 0.18;
                // bruit : casse la régularité des sinus
                float2 q = p * 0.9 + float2(t * 0.35, -t * 0.22);
                float n0 = TN_ValueNoise(q);
                float nx = TN_ValueNoise(q + float2(0.15, 0.0));
                float nz = TN_ValueNoise(q + float2(0.0, 0.15));
                s += float2(nx - n0, nz - n0) * 4.0;
                return s;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _TunisieWaveTime;
                float3 camPos = GetCameraPositionWS();
                float3 toCam = camPos - i.positionWS;
                float dist = length(toCam);
                float3 V = toCam / max(dist, 1e-4);
                float3 L = normalize(_TunisieSunDir.xyz + float3(0.0, 1e-4, 0.0));

                // normale = Gerstner + micro-vagues (atténuées au loin contre l'aliasing)
                float detailFade = saturate(1.0 - dist / max(_DetailFadeDistance, 1.0));
                float2 slope = DetailSlope(i.positionWS.xz, t) * _DetailNormalStrength * (0.25 + 0.75 * detailFade);
                float3 N = normalize(normalize(i.normalWS) + float3(-slope.x, 0.0, -slope.y));

                // Fresnel (Schlick, F0 de l'eau = 0,02)
                float NdotV = saturate(dot(N, V));
                float fresnel = 0.02 + 0.98 * pow(1.0 - NdotV, _FresnelPower);

                // reflet du ciel (jamais sous l'horizon)
                float3 R = reflect(-V, N);
                R.y = max(R.y, 0.002);
                float3 skyRefl = TunisieSky(R, 0.0, 1.0) * _ReflectionStrength;

                // reflet solaire : chemin large + paillettes nettes
                float RdotL = saturate(dot(normalize(R), L));
                float sunPath = pow(RdotL, 60.0) * _SunPathIntensity;
                float glitter = pow(RdotL, _SunSpecPower) * _SunSpecIntensity;
                float3 sunRefl = _TunisieSunColor.rgb * (sunPath + glitter);

                // corps de l'eau : couleur selon la profondeur (fond analytique)
                float depth = (_UseShore > 0.5) ? max(0.0, TW_ShoreDepth(i.restWS) + (i.positionWS.y - i.restWS.y)) : 100.0;
                float depthT = 1.0 - exp(-depth / max(_DepthRange, 0.01));
                float3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);
                float sunLit = saturate(dot(N, L) * 0.5 + 0.5);
                body *= _TunisieAmbient.rgb + _TunisieSunColor.rgb * 0.12 * sunLit;

                // diffusion dans les crêtes en contre-jour (vert émeraude)
                float crest = i.positionWS.y - i.restWS.y;
                float backLit = pow(saturate(dot(-V, L)), 4.0);
                float sss = backLit * saturate(crest * 1.5 + 0.25);
                body += _ScatterColor.rgb * _TunisieSunColor.rgb * sss * _ScatterStrength * 0.25;

                float3 col = lerp(body, skyRefl, fresnel) + sunRefl;

                // écume : rivage + crêtes, découpée par du bruit
                float foamNoise = TN_ValueNoise(i.positionWS.xz * 0.9 + float2(t * 0.3, t * 0.1)) * 0.6
                                + TN_ValueNoise(i.positionWS.xz * 3.1 - float2(t * 0.2, 0.0)) * 0.4;
                float shoreFoam = (_UseShore > 0.5) ? saturate(1.0 - depth / max(_FoamShoreDepth, 0.01)) : 0.0;
                shoreFoam = smoothstep(0.35, 0.75, shoreFoam * (0.6 + foamNoise));
                float crestFoam = smoothstep(0.55, 0.95, crest) * _FoamCrest * smoothstep(0.4, 0.8, foamNoise);
                float foam = saturate(shoreFoam + crestFoam);
                float3 foamLit = _FoamColor.rgb * (_TunisieAmbient.rgb * 3.0 + _TunisieSunColor.rgb * 0.6 * sunLit);
                col = lerp(col, foamLit, foam);

                // brouillard URP, teinté avec le ciel à l'horizon
                col = MixFogColor(col, TunisieFogColor(-V), i.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // --------------------------------------------- profondeur (prépasse)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertDepth(Attributes input)
            {
                Varyings o;
                float3 n;
                float3 p = TW_Displace(TransformObjectToWorld(input.positionOS.xyz), n);
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            half4 fragDepth(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        // ------------------------------------- profondeur + normales (SSAO…)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings vertDN(Attributes input)
            {
                Varyings o;
                float3 n;
                float3 p = TW_Displace(TransformObjectToWorld(input.positionOS.xyz), n);
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = n;
                return o;
            }

            half4 fragDN(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    float2 rg = saturate(oct * 0.5 + 0.5);
                    return half4(PackFloat2To888(rg), 0.0);
                #else
                    return half4(n, 0.0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
