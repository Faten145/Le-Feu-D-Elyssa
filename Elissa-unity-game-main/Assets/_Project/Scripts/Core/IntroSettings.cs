using System;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Tous les réglages exposés de la scène (visibles sur IntroBootstrap).
    /// Valeurs par défaut = rendu prévu ; "liveUpdate" permet de régler en Play.
    /// </summary>
    [Serializable]
    public sealed class IntroSettings
    {
        public FlowSettings flow = new FlowSettings();
        public SkySettings sky = new SkySettings();
        public OceanSettings ocean = new OceanSettings();
        public BeachSettings beach = new BeachSettings();
        public MistSettings mist = new MistSettings();
        public PropSettings props = new PropSettings();
        public BoatSettings boat = new BoatSettings();
        public CastSettings cast = new CastSettings();
        public UiSettings ui = new UiSettings();
        public PostSettings post = new PostSettings();
        public CameraSettings camera = new CameraSettings();
        public AudioSlots audio = new AudioSlots();
        public DebugSettings debug = new DebugSettings();
    }

    // ------------------------------------------------------------------ flux
    [Serializable]
    public sealed class FlowSettings
    {
        [Tooltip("Phase de départ (pratique pour tester).")]
        public IntroPhase startPhase = IntroPhase.Arrivee;
        [Tooltip("Durée de la phase A (s).")]
        [Min(1f)] public float arrivalDuration = 40f;
        [Tooltip("Pause avant l'événement SceneComplete (s).")]
        [Min(0f)] public float endPause = 1f;
    }

    // ------------------------------------------------------------ ciel/soleil
    [Serializable]
    public sealed class SkySettings
    {
        [Tooltip("Mettre à jour lumière/ciel/brouillard à chaque image (réglage en Play).")]
        public bool liveUpdate = true;

        [Header("Soleil")]
        [Range(-5f, 30f)] public float sunElevation = 7.2f;
        [Tooltip("Azimut par rapport à l'axe de la mer (+Z). Négatif = vers la gauche.")]
        [Range(-60f, 60f)] public float sunAzimuth = -2.5f;
        public Color sunColor = new Color(1f, 0.72f, 0.40f);
        [Range(0f, 8f)] public float sunLightIntensity = 2.45f;
        [Tooltip("Intensité du soleil dans les shaders (disque, reflets).")]
        [Range(0f, 20f)] public float sunShaderIntensity = 2.8f;
        [Range(0f, 1f)] public float shadowStrength = 0.76f;

        [Header("Ciel")]
        public Color zenith = new Color(0.14f, 0.13f, 0.30f);
        [Tooltip("Horizon côté soleil.")]
        public Color horizon = new Color(1.0f, 0.62f, 0.34f);
        [Tooltip("Horizon à l'opposé du soleil (donne le bleu/mauve à la mer hors du reflet).")]
        public Color horizonAway = new Color(0.42f, 0.28f, 0.40f);
        public Color glow = new Color(1.0f, 0.58f, 0.28f);
        public Color ground = new Color(0.04f, 0.05f, 0.08f);
        [Range(0f, 4f)] public float skyIntensity = 1.0f;

        [Header("Nuages")]
        public Color cloudColor = new Color(0.46f, 0.28f, 0.38f);
        [Range(0f, 1f)] public float cloudCoverage = 0.46f;
        [Range(0.05f, 4f)] public float cloudScale = 0.9f;
        [Range(0f, 0.1f)] public float cloudSpeed = 0.004f;
        [Range(0f, 1f)] public float cloudOpacity = 0.78f;

        [Header("Ambiance (crépuscule chaud lisible)")]
        public Color ambientSky = new Color(0.38f, 0.32f, 0.48f);
        public Color ambientEquator = new Color(0.56f, 0.40f, 0.36f);
        public Color ambientGround = new Color(0.18f, 0.14f, 0.12f);
        [Range(0f, 2f)] public float ambientShaderIntensity = 0.68f;

        [Header("Brouillard URP")]
        public bool fog = true;
        [Range(0f, 0.05f)] public float fogDensity = 0.0028f;
        [Tooltip("Multiplie la couleur d'horizon pour obtenir la couleur du brouillard.")]
        public Color fogTint = new Color(0.95f, 0.82f, 0.78f);
    }

    // -------------------------------------------------------------- vagues
    [Serializable]
    public sealed class WaveDef
    {
        [Tooltip("Direction de propagation (plan XZ du monde).")]
        public Vector2 direction = new Vector2(0f, -1f);
        [Tooltip("Cambrure 0..1 (la somme des 4 doit rester < 1).")]
        [Range(0f, 1f)] public float steepness = 0.1f;
        [Tooltip("Longueur d'onde (m).")]
        [Min(0.5f)] public float wavelength = 20f;

        public WaveDef() { }

        public WaveDef(Vector2 dir, float steep, float length)
        {
            direction = dir;
            steepness = steep;
            wavelength = length;
        }

        public Vector4 ToVector() => new Vector4(direction.x, direction.y, steepness, wavelength);
    }

    // ------------------------------------------------------------------ mer
    [Serializable]
    public sealed class OceanSettings
    {
        [Header("Couleurs")]
        public Color deepColor = new Color(0.02f, 0.06f, 0.12f);
        public Color shallowColor = new Color(0.04f, 0.22f, 0.24f);
        public Color scatterColor = new Color(0.12f, 0.42f, 0.36f);
        public Color foamColor = new Color(0.92f, 0.86f, 0.80f);
        [Min(0.1f)] public float depthRange = 5f;

        [Header("Reflets")]
        [Range(1f, 10f)] public float fresnelPower = 5f;
        [Range(0f, 1.5f)] public float reflectionStrength = 0.72f;
        [Range(8f, 4096f)] public float sunSpecPower = 750f;
        [Range(0f, 100f)] public float sunSpecIntensity = 22f;
        [Range(0f, 4f)] public float sunPathIntensity = 1.45f;
        [Range(0f, 4f)] public float scatterStrength = 1.35f;

        [Header("Micro-vagues")]
        [Range(0f, 1f)] public float detailNormalStrength = 0.35f;
        [Min(0.01f)] public float detailScale = 1f;
        [Min(1f)] public float detailFadeDistance = 250f;

        [Header("Écume")]
        [Min(0.01f)] public float foamShoreDepth = 0.6f;
        [Range(0f, 1f)] public float foamCrest = 0.3f;

        [Header("Vagues de Gerstner (4 exactement)")]
        public WaveDef[] waves =
        {
            new WaveDef(new Vector2(0.2f, -1f), 0.12f, 28f),
            new WaveDef(new Vector2(-0.5f, -0.8f), 0.10f, 17f),
            new WaveDef(new Vector2(0.7f, -0.6f), 0.08f, 9f),
            new WaveDef(new Vector2(-0.2f, -1f), 0.05f, 6f),
        };

        [Header("Rivage (fond en pente : z > shoreZ = mer)")]
        public bool useShore = true;
        public float shoreZ = 0f;
        [Range(0.005f, 0.3f)] public float shoreSlope = 0.06f;
        [Min(0.01f)] public float shoreDampDepth = 2.5f;
        [Range(0f, 1f)] public float shoreMinAmplitude = 0.3f;

        [Header("Maillage")]
        public float waterLevel = 0f;
        public Vector2 centerXZ = new Vector2(0f, 60f);
        [Min(100f)] public float halfSize = 1500f;
        [Range(64, 512)] public int resolution = 320;
    }

    // ---------------------------------------------------------------- plage
    [Serializable]
    public sealed class BeachSettings
    {
        public Color drySand = new Color(0.76f, 0.66f, 0.54f);
        public Color wetSand = new Color(0.34f, 0.28f, 0.24f);
        [Range(0f, 1f)] public float smoothness = 0.28f;
        public Vector2 sizeX = new Vector2(-170f, 170f);
        public Vector2 sizeZ = new Vector2(-120f, 25f);
        [Range(16, 256)] public int resolutionX = 170;
        [Range(16, 256)] public int resolutionZ = 90;
        [Min(0f)] public float duneHeight = 1.2f;
        [Tooltip("Au-delà (vers -Z) le terrain remonte en dune.")]
        public float backRiseZ = -45f;
        [Min(1f)] public float textureTileU = 8f;
        [Range(0, 24)] public int rockCount = 10;
        public bool headland = true;
        public Color rockColor = new Color(0.22f, 0.19f, 0.17f);
        public Color headlandColor = new Color(0.16f, 0.13f, 0.12f);
        public int seed = 7;
    }

    // ------------------------------------------------- accessoires de plage
    [Serializable]
    public sealed class PropSettings
    {
        public bool enabled = true;
        [Tooltip("Ordre de coupe n°2 : 5 objets seulement (barque, amphore, 2 palmiers, colonne).")]
        public bool reduced = false;
        [Header("Slots : un prefab ici remplace le modèle procédural")]
        public GameObject palmPrefab;
        public GameObject pricklyPearPrefab;
        public GameObject amphoraPrefab;
        public GameObject fishingNetPrefab;
        public GameObject smallBoatPrefab;
        public GameObject columnPrefab;
        public GameObject whiteHousePrefab;
        public GameObject jasminePrefab;
    }

    // --------------------------------------------------------------- bateau
    [Serializable]
    public sealed class BoatSettings
    {
        [Tooltip("Départ (x, z) dans la brume, et arrêt près du rivage.")]
        public Vector2 startXZ = new Vector2(-26f, 230f);
        public Vector2 stopXZ = new Vector2(-2.5f, 13f);
        [Min(1f)] public float approachDuration = 26f;
        [Range(0f, 2f)] public float floatResponse = 1f;
        public Color hullColor = new Color(0.30f, 0.20f, 0.13f);
        public Color sailColor = new Color(0.88f, 0.80f, 0.66f);
        public Color sailStripeColor = new Color(0.42f, 0.16f, 0.30f);
        [Tooltip("Slot : modèle importé (pivot à la ligne de flottaison, proue vers +Z).")]
        public GameObject modelOverride;
    }

    // ---------------------------------------------------------- personnages
    [Serializable]
    public sealed class CastSettings
    {
        [Tooltip("Position (x, z) où l'enfant attend sur la plage.")]
        public Vector2 childXZ = new Vector2(1.5f, -2.9f);
        [Tooltip("Point où Élissa pose le pied sur le sable sec.")]
        public Vector2 landingXZ = new Vector2(-1.4f, 0.6f);
        [Min(0.3f)] public float elissaWalkSpeed = 1.3f;
        [Min(0.5f)] public float giveDistance = 1.15f;
        [Tooltip("Délai max avant que l'enfant prenne l'objet tout seul (s).")]
        [Min(0.5f)] public float autoTakeDelay = 3.5f;
        public Color elissaDress = new Color(0.36f, 0.14f, 0.50f);
        public Color elissaHair = new Color(0.12f, 0.08f, 0.07f);
        public Color skin = new Color(0.74f, 0.58f, 0.50f);
        public Color gold = new Color(0.90f, 0.68f, 0.26f);
        public Color childTunic = new Color(0.78f, 0.72f, 0.62f);
        [Header("Slots : modèles importés (le pivot au sol, regard vers +Z)")]
        public GameObject elissaModel;
        public GameObject childModel;
        public GameObject lanternModel;
    }

    // ------------------------------------------------------- UI / langues
    public enum SubtitleLanguage { Francais, English, Arabic }

    [Serializable]
    public sealed class UiSettings
    {
        public SubtitleLanguage language = SubtitleLanguage.Francais;
        [Tooltip("Ajoute une 2e ligne plus petite dans une autre langue (aucune si identique).")]
        public SubtitleLanguage secondaryLanguage = SubtitleLanguage.Francais;
        [TextArea] public string lineFr = "Suis la lumière, ya weldi.";
        [TextArea] public string lineEn = "Follow the light, ya weldi.";
        [Tooltip("À faire valider par un locuteur.")]
        [TextArea] public string lineAr = "تبّع الضوء يا ولدي";
        [Tooltip("Police TTF couvrant « Arabic Presentation Forms-B » (Amiri, Noto Naskh Arabic…).")]
        public Font arabicFont;
        [Tooltip("Police FR/EN ; vide = police intégrée d'Unity.")]
        public Font latinFont;
        [Range(16, 72)] public int subtitleSize = 38;
        [Min(0.5f)] public float subtitleDuration = 3.8f;
        [Min(0.5f)] public float paperFullscreenSeconds = 3f;
    }

    // ---------------------------------------------------------------- brume
    [Serializable]
    public sealed class MistSettings
    {
        public bool enabled = true;
        public Color tint = new Color(0.94f, 0.68f, 0.58f, 1f);
        [Range(0f, 4f)] public float sunScatter = 1.35f;
        [Range(10, 200)] public int lowLayerParticles = 70;
        [Range(0f, 1f)] public float lowLayerAlpha = 0.18f;
        [Range(5, 100)] public int farLayerParticles = 30;
        [Range(0f, 1f)] public float farLayerAlpha = 0.28f;
        [Range(0f, 3f)] public float drift = 0.6f;
        [Range(32, 256)] public int textureSize = 128;
    }

    // ------------------------------------------------------ post-traitement
    [Serializable]
    public sealed class PostSettings
    {
        public bool liveUpdate = true;
        [Header("Bloom")]
        [Range(0f, 5f)] public float bloomIntensity = 0.72f;
        [Range(0f, 5f)] public float bloomThreshold = 1.15f;
        [Range(0f, 1f)] public float bloomScatter = 0.68f;
        public Color bloomTint = new Color(1f, 0.86f, 0.68f);
        [Header("Color Adjustments")]
        [Range(-3f, 3f)] public float postExposure = 0.18f;
        [Range(-100f, 100f)] public float contrast = 14f;
        [Range(-100f, 100f)] public float saturation = 4f;
        public Color colorFilter = new Color(1f, 0.98f, 0.96f);
        [Header("Vignette")]
        [Range(0f, 1f)] public float vignetteIntensity = 0.28f;
        [Range(0.01f, 1f)] public float vignetteSmoothness = 0.45f;
        [Header("Étalonnage (Split Toning)")]
        public Color splitShadows = new Color(0.22f, 0.24f, 0.42f);
        public Color splitHighlights = new Color(1.0f, 0.84f, 0.62f);
        [Range(-100f, 100f)] public float splitBalance = -15f;
    }

    // --------------------------------------------------------------- caméra
    [Serializable]
    public sealed class CameraSettings
    {
        public Vector3 beachPosition = new Vector3(0f, 1.65f, -8f);
        public Vector3 beachLookTarget = new Vector3(0f, 2.5f, 120f);
        [Range(20f, 90f)] public float fov = 42f;
        [Tooltip("Tremblé « caméra à l'épaule » (degrés).")]
        [Range(0f, 3f)] public float handheldAmplitude = 0.35f;
        [Range(0.01f, 2f)] public float handheldFrequency = 0.22f;
        [Min(1f)] public float farClip = 3000f;
    }

    // ---------------------------------------------------------------- audio
    [Serializable]
    public sealed class AudioSlots
    {
        [Tooltip("Laisser vide = son synthétisé fourni (Resources/Audio).")]
        public AudioClip seaLoop;
        public AudioClip windLoop;
        public AudioClip woodCreak;
        public AudioClip heartbeat;
        public AudioClip flameIgnite;
        public AudioClip flameLoop;
        [Range(0f, 1f)] public float seaVolume = 0.55f;
        [Range(0f, 1f)] public float windVolume = 0.25f;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
    }

    // ---------------------------------------------------------------- debug
    [Serializable]
    public sealed class DebugSettings
    {
        [Tooltip("Touches 1..7 = sauter à une phase, F1 = overlay, F2 = accéléré x4.")]
        public bool enableDebugKeys = true;
        public bool showOverlay = true;
    }
}
