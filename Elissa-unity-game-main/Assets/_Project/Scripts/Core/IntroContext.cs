using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Références partagées par toutes les phases (construit par IntroBootstrap).
    /// Les lots suivants ajouteront ici bateau, personnages, carte, etc.
    /// Tous les champs peuvent être null si un module est désactivé :
    /// les phases doivent le vérifier.
    /// </summary>
    public sealed class IntroContext
    {
        public IntroSettings Settings;
        public ShaderSet Shaders;
        public Transform Root;

        public Camera Camera;
        public CameraDirector CameraDirector;
        public SkyAndLighting Lighting;
        public PostFxController PostFx;
        public OceanSurface Ocean;
        public BeachBuilder.Result Beach;
        public MistLayers Mist;
        public AmbientAudio Audio;
        public IntroFlowController Flow;

        // Lot 2
        public MaterialCache Materials;
        public ContourData Contour;
        public Transform BeachProps;
        public StoryCast Cast;
        public UiRoot Ui;

        // Lots 3-5
        public HideCutter HideCutter;
        public MapBuilder Map;
        public MapReveal MapReveal;
        public OutlineTracer Tracer;
        public DetailSpawner Details;
    }
}
