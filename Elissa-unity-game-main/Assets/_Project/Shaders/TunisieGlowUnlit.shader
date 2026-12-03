Shader "Tunisie/GlowUnlit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.55, 0.18, 1)
        _Intensity ("Intensity", Float) = 4.0
        _Reveal ("Reveal (0..1)", Range(0, 1)) = 1.0
        _EdgeSoft ("Edge Softness", Range(0.001, 0.2)) = 0.03
        _TipBoost ("Tip Boost", Float) = 3.0
        _PulseSpeed ("Pulse Speed", Float) = 3.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogCoord : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Intensity;
                float _Reveal;
                float _EdgeSoft;
                float _TipBoost;
                float _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float progress = IN.uv.x;
                float mask = 1.0 - smoothstep(_Reveal - _EdgeSoft, _Reveal + 0.002, progress);
                if (_Reveal >= 0.999) mask = 1.0;

                // Bright ember tip near the advancing flame front
                float distToTip = abs(progress - _Reveal);
                float tip = exp(-distToTip * 35.0) * step(0.001, _Reveal) * step(_Reveal, 0.995);

                // Soft cross-ribbon core glow
                float across = 1.0 - abs(IN.uv.y * 2.0 - 1.0);
                float core = pow(saturate(across), 0.75);
                float pulse = 0.88 + 0.12 * sin(_Time.y * _PulseSpeed + progress * 18.0);

                half3 col = _BaseColor.rgb * (_Intensity * pulse * (0.65 + 0.75 * core) + tip * _TipBoost);
                col = MixFog(col, IN.fogCoord);
                half alpha = saturate(_BaseColor.a * mask * (0.45 + 0.55 * core));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
