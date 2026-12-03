// =============================================================================
// Tunisie/Mist — particules de brume (URP, transparent, non éclairé).
// - Diffusion avant : la brume s'illumine quand on regarde vers le soleil
// - Fondu près de l'eau (évite les coupures nettes sans Depth Texture)
// - Fondu près de la caméra
// - Brouillard URP teinté avec le ciel à l'horizon
// =============================================================================
Shader "Tunisie/Mist"
{
    Properties
    {
        [MainTexture] _MainTex ("Texture de brume", 2D) = "white" {}
        [MainColor] _Tint ("Teinte", Color) = (0.85, 0.62, 0.55, 1)
        _SunScatter ("Diffusion solaire", Range(0, 4)) = 1.2
        _AmbientBoost ("Ambiance", Range(0, 4)) = 1.5
        _WaterLevel ("Niveau de l'eau (m)", Float) = 0
        _HeightFade ("Fondu au-dessus de l'eau (m)", Float) = 2
        _NearFadeStart ("Début du fondu proche (m)", Float) = 4
        _NearFadeRange ("Longueur du fondu proche (m)", Float) = 25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Mist"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Include/TunisieCommon.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Tint;
                float  _SunScatter;
                float  _AmbientBoost;
                float  _WaterLevel;
                float  _HeightFade;
                float  _NearFadeStart;
                float  _NearFadeRange;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float4 color      : COLOR;
                float  fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float a = tex.a * i.color.a * _Tint.a;

                float3 camPos = GetCameraPositionWS();
                float3 fromCam = i.positionWS - camPos;
                float dist = length(fromCam);
                float3 viewDir = fromCam / max(dist, 1e-4);
                float3 L = normalize(_TunisieSunDir.xyz + float3(0.0, 1e-4, 0.0));

                float scatter = pow(saturate(dot(viewDir, L)), 5.0);
                float3 col = _Tint.rgb * i.color.rgb * (_TunisieAmbient.rgb * _AmbientBoost + _TunisieSunColor.rgb * 0.2)
                           + _TunisieSunColor.rgb * scatter * _SunScatter;

                a *= saturate((i.positionWS.y - _WaterLevel) / max(_HeightFade, 0.01));
                a *= saturate((dist - _NearFadeStart) / max(_NearFadeRange, 0.01));

                col = MixFogColor(col, TunisieFogColor(viewDir), i.fogFactor);
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
