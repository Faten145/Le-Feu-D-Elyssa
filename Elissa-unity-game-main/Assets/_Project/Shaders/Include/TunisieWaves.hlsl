// =============================================================================
// TunisieWaves.hlsl
// Somme de 4 vagues de Gerstner. MIROIR EXACT de WaveFunction.cs (C#) :
// toute modification ici doit être reportée là-bas (le bateau flotte grâce à
// la version C#).
// Prérequis : _WaveA.._WaveD (dirX, dirZ, cambrure, longueur d'onde),
//             _ShoreParams (z du rivage, pente, profondeur d'amortissement,
//             amplitude minimale), _UseShore, et _TunisieWaveTime.
// =============================================================================
#ifndef TUNISIE_WAVES_INCLUDED
#define TUNISIE_WAVES_INCLUDED

#define TW_GRAVITY 9.81

// Profondeur d'eau au repos (fond = plage en pente linéaire).
float TW_ShoreDepth(float3 restWS)
{
    return (restWS.z - _ShoreParams.x) * _ShoreParams.y;
}

// Amortissement des vagues en eau peu profonde.
float TW_Damp(float3 restWS)
{
    if (_UseShore < 0.5) return 1.0;
    float d = TW_ShoreDepth(restWS);
    return lerp(_ShoreParams.w, 1.0, saturate(d / max(_ShoreParams.z, 0.01)));
}

float3 TW_Gerstner(float4 wave, float damp, float3 p, float t, inout float3 tangent, inout float3 binormal)
{
    float steep = wave.z * damp;
    float wl = max(wave.w, 0.01);
    float k = 6.28318530718 / wl;
    float c = sqrt(TW_GRAVITY / k);
    float2 d = wave.xy;
    float len = length(d);
    d = len > 1e-5 ? d / len : float2(0.0, -1.0);
    float f = k * (dot(d, p.xz) - c * t);
    float a = steep / k;
    float s, co;
    sincos(f, s, co);
    tangent  += float3(-d.x * d.x * steep * s, d.x * steep * co, -d.x * d.y * steep * s);
    binormal += float3(-d.x * d.y * steep * s, d.y * steep * co, -d.y * d.y * steep * s);
    return float3(d.x * a * co, a * s, d.y * a * co);
}

// Renvoie la position déplacée ; normalWS en sortie.
float3 TW_Displace(float3 restWS, out float3 normalWS)
{
    float t = _TunisieWaveTime;
    float damp = TW_Damp(restWS);
    float3 tangent = float3(1.0, 0.0, 0.0);
    float3 binormal = float3(0.0, 0.0, 1.0);
    float3 p = restWS;
    p += TW_Gerstner(_WaveA, damp, restWS, t, tangent, binormal);
    p += TW_Gerstner(_WaveB, damp, restWS, t, tangent, binormal);
    p += TW_Gerstner(_WaveC, damp, restWS, t, tangent, binormal);
    p += TW_Gerstner(_WaveD, damp, restWS, t, tangent, binormal);
    normalWS = normalize(cross(binormal, tangent));
    return p;
}

#endif // TUNISIE_WAVES_INCLUDED
