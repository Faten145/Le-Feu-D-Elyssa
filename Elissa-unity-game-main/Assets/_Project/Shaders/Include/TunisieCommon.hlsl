// =============================================================================
// TunisieCommon.hlsl
// Variables globales partagées (soleil, ciel, temps des vagues) + bruit + ciel.
// Toutes les valeurs sont poussées depuis C# (SkyAndLighting / OceanSurface)
// via Shader.SetGlobal*, en espace LINÉAIRE et déjà multipliées par l'intensité.
// Le ciel, la mer et la brume utilisent la MÊME fonction TunisieSky() :
// le reflet du ciel dans l'eau et la couleur du brouillard à l'horizon
// correspondent donc exactement au ciel affiché.
// =============================================================================
#ifndef TUNISIE_COMMON_INCLUDED
#define TUNISIE_COMMON_INCLUDED

float4 _TunisieSunDir;        // xyz : direction VERS le soleil (normalisée)
float4 _TunisieSunColor;      // rgb : couleur linéaire * intensité
float4 _TunisieAmbient;       // rgb : lumière ambiante linéaire
float4 _TunisieSkyZenith;
float4 _TunisieSkyHorizon;     // horizon côté soleil (or/orange)
float4 _TunisieSkyHorizonAway; // horizon à l'opposé du soleil (mauve/bleu)
float4 _TunisieSkyGlow;       // halo autour du soleil
float4 _TunisieSkyGround;     // sous l'horizon
float4 _TunisieCloudColor;    // dessous des nuages (mauve)
float4 _TunisieCloudParams;   // x couverture, y échelle, z vitesse, w opacité
float  _TunisieWaveTime;      // temps commun (secondes) : vagues, nuages

// ---------------------------------------------------------------- bruit ----
float TN_Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float TN_ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = TN_Hash21(i);
    float b = TN_Hash21(i + float2(1.0, 0.0));
    float c = TN_Hash21(i + float2(0.0, 1.0));
    float d = TN_Hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float TN_Fbm(float2 p)
{
    float s = 0.0;
    float a = 0.5;
    [unroll] for (int k = 0; k < 5; k++)
    {
        s += a * TN_ValueNoise(p);
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return s;
}

// ----------------------------------------------------------------- ciel ----
// dir           : direction de vue (monde), normalisée ou non
// sunDiscAmount : 1 = dessine le disque solaire, 0 = non (reflets : le soleil
//                 est géré par le spéculaire de la mer)
// clouds        : 1 = nuages, 0 = sans (moins coûteux, ex. brouillard)
float3 TunisieSky(float3 dir, float sunDiscAmount, float clouds)
{
    dir = normalize(dir);
    float3 L = normalize(_TunisieSunDir.xyz + float3(0.0, 1e-4, 0.0));
    float y = dir.y;
    float up = saturate(y);
    float sunDot = saturate(dot(dir, L));

    // couleur d'horizon selon l'azimut : dorée vers le soleil, mauve à l'opposé
    float2 dh = dir.xz;
    float2 lh = L.xz;
    float az = dot(dh, lh) * rsqrt(max(dot(dh, dh) * dot(lh, lh), 1e-8));
    float towardSun = pow(saturate(az * 0.5 + 0.5), 3.0);
    float3 horizon = lerp(_TunisieSkyHorizonAway.rgb, _TunisieSkyHorizon.rgb, towardSun);

    // dégradé horizon -> crépuscule rose-mauve -> zénith (évite la bande verdâtre entre bleu et orange)
    float3 midSky = lerp(_TunisieSkyHorizonAway.rgb, _TunisieSkyZenith.rgb, 0.25);
    midSky = lerp(midSky, horizon * float3(1.0, 0.72, 0.85), 0.35 * towardSun);
    float3 col = lerp(horizon, midSky, smoothstep(0.0, 0.22, up));
    col = lerp(col, _TunisieSkyZenith.rgb, smoothstep(0.14, 0.78, up));

    // halo solaire doux (lueur d'horizon + couronne)
    float horizonMask = 1.0 - up;
    col += _TunisieSkyGlow.rgb * (pow(sunDot, 7.0) * 0.42 * horizonMask + pow(sunDot, 36.0) * 0.85 + pow(sunDot, 220.0) * 1.4);

    if (y > 0.0)
    {
        if (clouds > 0.5)
        {
            // nuages projetés sur un plan : s'aplatissent vers l'horizon
            float2 uv = dir.xz / (y + 0.15) * _TunisieCloudParams.y
                      + float2(_TunisieWaveTime * _TunisieCloudParams.z, 0.0);
            float n  = TN_Fbm(uv);
            float n2 = TN_Fbm(uv * 2.7 + 5.3);
            float cover = smoothstep(_TunisieCloudParams.x, _TunisieCloudParams.x + 0.25, n * 0.75 + n2 * 0.25);
            cover *= smoothstep(0.0, 0.06, y) * (1.0 - smoothstep(0.35, 0.8, y) * 0.6);
            float lit = pow(sunDot, 3.0);
            float3 cloud = lerp(_TunisieCloudColor.rgb, _TunisieSkyGlow.rgb * 1.6, lit * 0.8 + 0.1);
            cloud += _TunisieSunColor.rgb * 0.25 * pow(sunDot, 12.0) * (1.0 - cover); // bords dorés
            col = lerp(col, cloud, cover * _TunisieCloudParams.w);
        }
    }
    else
    {
        col = lerp(horizon * 0.6, _TunisieSkyGround.rgb, saturate(-y * 4.0));
    }

    // bande de brume à l'horizon
    col = lerp(col, horizon, exp(-abs(y) * 25.0) * 0.6);

    // disque solaire (~1,5°, lumineux sans écraser la voile du navire)
    float disc = smoothstep(0.99972, 0.99990, dot(dir, L));
    col += _TunisieSunColor.rgb * disc * 3.8 * sunDiscAmount;
    return col;
}

// Couleur de brouillard dans une direction : le ciel à l'horizon (sans nuages).
// Permet un raccord parfait mer / ciel, y compris la lueur côté soleil.
float3 TunisieFogColor(float3 viewDirFromCamera)
{
    float3 d = float3(viewDirFromCamera.x, 0.02, viewDirFromCamera.z);
    return TunisieSky(d, 0.0, 0.0);
}

#endif // TUNISIE_COMMON_INCLUDED
