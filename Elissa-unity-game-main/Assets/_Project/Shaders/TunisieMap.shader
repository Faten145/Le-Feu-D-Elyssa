Shader "Tunisie/Map"
{
    Properties
    {
        _DarkColor ("Unlit Hide Color", Color) = (0.07, 0.05, 0.04, 1)
        _LitColor ("Lit Sand Color", Color) = (0.76, 0.63, 0.45, 1)
        _BorderColor ("Border Flame Color", Color) = (1.0, 0.58, 0.20, 1)
        _BorderIntensity ("Border Intensity", Float) = 3.2
        _DistTex ("Distance Field", 2D) = "white" {}
        _LightTex ("Light Mask", 2D) = "black" {}
        _FillAmount ("Fill Reveal (0..1)", Range(0, 1)) = 0.0
        _BorderWidth ("Border Width", Range(0.005, 0.15)) = 0.035
        _DashFreq ("Dash Frequency", Float) = 28.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "MapForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Include/TunisieCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            TEXTURE2D(_DistTex);
            SAMPLER(sampler_DistTex);
            TEXTURE2D(_LightTex);
            SAMPLER(sampler_LightTex);

            float4 _TunisieLanternPos;
            float4 _TunisieLanternColor;

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkColor;
                half4 _LitColor;
                half4 _BorderColor;
                float _BorderIntensity;
                float _FillAmount;
                float _BorderWidth;
                float _DashFreq;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float dist = SAMPLE_TEXTURE2D(_DistTex, sampler_DistTex, IN.uv).r;
                float lightMask = SAMPLE_TEXTURE2D(_LightTex, sampler_LightTex, IN.uv).r;

                // Real-time lantern proximity illumination
                float3 toLantern = _TunisieLanternPos.xyz - IN.positionWS;
                float lanternRange = max(_TunisieLanternPos.w, 0.01);
                float dL = length(toLantern);
                float atten = saturate(1.0 - dL / (lanternRange * 2.2));
                atten = atten * atten;

                // Subtle parchment / bull-hide grain
                float grain = TN_ValueNoise(IN.uv * 48.0) * 0.14 + TN_ValueNoise(IN.uv * 130.0) * 0.07;

                // Interior sand reveal combining painted mask and global fill wave
                float fillWave = smoothstep(dist - 0.06, dist + 0.06, _FillAmount * 1.15);
                float revealed = saturate(max(lightMask, fillWave * _FillAmount));

                half3 baseCol = lerp(_DarkColor.rgb, _LitColor.rgb * (0.9 + grain), revealed);

                // Warm lantern pool on unlit hide
                baseCol += _TunisieLanternColor.rgb * atten * 0.35;

                // Glowing border edge from distance field
                float edge = 1.0 - smoothstep(0.0, _BorderWidth, dist);
                float dash = 0.65 + 0.35 * sin((IN.uv.x + IN.uv.y) * _DashFreq * 6.2831 - _Time.y * 2.2);
                float borderGlow = edge * saturate(lightMask * 1.5 + _FillAmount + atten * 0.8) * dash;
                baseCol += _BorderColor.rgb * (_BorderIntensity * borderGlow);

                baseCol = MixFog(baseCol, IN.fogCoord);
                return half4(baseCol, 1.0);
            }
            ENDHLSL
        }
    }
}
