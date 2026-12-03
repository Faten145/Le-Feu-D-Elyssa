using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tunisie.Intro
{
    /// <summary>
    /// POINT D'ENTRÉE "zéro configuration" :
    /// scène vide + un GameObject avec ce script + Play = la scène se joue.
    /// Construit par code : lumière, ciel, brouillard, post-traitement, caméra,
    /// mer, plage, brume, audio, machine à états et overlay debug.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1000)]
    public sealed class IntroBootstrap : MonoBehaviour
    {
        [Tooltip("Rempli automatiquement dans l'éditeur. Garantit l'inclusion des shaders dans le build.")]
        public ShaderSet shaders = new ShaderSet();

        public IntroSettings settings = new IntroSettings();

        public IntroContext Context { get; private set; }

        private static IntroBootstrap instance;

        // Appelé quand on ajoute le composant dans l'éditeur
        private void Reset()
        {
            shaders ??= new ShaderSet();
            shaders.AutoFill();
        }

        private void OnValidate()
        {
            shaders ??= new ShaderSet();
            shaders.AutoFill();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogWarning("[Intro] Un seul IntroBootstrap par scène : ce doublon est désactivé.");
                enabled = false;
                return;
            }
            instance = this;
            Build();
        }

        private void Start()
        {
            if (Context?.Flow == null) return;
            Context.Flow.StartFlow(settings.flow != null ? settings.flow.startPhase : IntroPhase.Arrivee);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Build()
        {
            settings ??= new IntroSettings();
            shaders ??= new ShaderSet();
            shaders.AutoFill();
            CheckPipeline();

            var root = new GameObject("[Intro Runtime]").transform;
            root.SetParent(transform, false);

            Context = new IntroContext
            {
                Settings = settings,
                Shaders = shaders,
                Root = root
            };

            // Ordre : lumière/ciel d'abord (variables globales des shaders), puis le reste
            Context.Lighting = SkyAndLighting.Create(root, settings.sky, shaders);
            Context.Camera = SetupCamera(settings.camera);
            Context.CameraDirector = Context.Camera.GetComponent<CameraDirector>();
            if (Context.CameraDirector == null) Context.CameraDirector = Context.Camera.gameObject.AddComponent<CameraDirector>();
            Context.CameraDirector.Initialize(Context.Camera, settings.camera);

            Context.PostFx = PostFxController.Create(root, settings.post);
            Context.Ocean = OceanSurface.Create(root, settings.ocean, shaders);
            Context.Beach = BeachBuilder.Build(root, settings.beach, settings.ocean, shaders);
            if (settings.mist != null && settings.mist.enabled)
                Context.Mist = MistLayers.Create(root, settings.mist, settings.ocean, shaders);
            Context.Audio = AmbientAudio.Create(root, settings.audio);

            // Lot 2 : contour, détails de plage, acteurs, interface
            Context.Materials = new MaterialCache(shaders);
            Context.Contour = ContourLoader.Load();
            Context.BeachProps = PropFactory.BuildBeach(root, settings.props, settings.beach, Context.Beach, Context.Materials);
            Context.Cast = StoryCast.Build(root, settings, Context.Materials, Context.Ocean, Context.Audio, Context.Beach);
            Context.Ui = UiRoot.Create(root, settings.ui, Context.Contour);

            // Lots 3-5 : découpe, carte de Tunisie, tracé du feu, repères
            Vector3 cutCenter = Context.Cast.ChildPosition + new Vector3(-0.9f, 0f, 0.7f);
            Context.HideCutter = HideCutter.Create(root, cutCenter, shaders, Context.Materials);
            System.Func<float, float, float> groundAt = Context.Beach != null ? Context.Beach.HeightAt : (x, z) => 0f;
            Context.Map = MapBuilder.Build(root, Context.Contour, shaders, groundAt);
            Context.MapReveal = MapReveal.Create(root, Context.Map);
            Context.Tracer = OutlineTracer.Create(root, Context.Map, Context.MapReveal, shaders);
            Context.Details = DetailSpawner.Create(root, Context.Map, Context.Materials, groundAt);

            // Machine à états + phases (une phase = un composant)
            var flowGo = new GameObject("Flow");
            flowGo.transform.SetParent(root, false);
            Context.Flow = flowGo.AddComponent<IntroFlowController>();
            var phases = new List<IntroPhaseRunner>
            {
                flowGo.AddComponent<ArrivalPhase>(),
                flowGo.AddComponent<TransmissionPhase>(),
                flowGo.AddComponent<CutPhase>(),
                flowGo.AddComponent<TracePhase>(),
                flowGo.AddComponent<ZoomOutPhase>(),
                flowGo.AddComponent<FillPhase>()
            };
            Context.Flow.Initialize(Context, phases);

            var dbg = flowGo.AddComponent<DebugOverlay>();
            dbg.Initialize(Context);

            // Position initiale de la caméra (avant le premier LateUpdate)
            CameraSettings c = settings.camera;
            Context.CameraDirector.Cut(new StaticShot(c.beachPosition, c.beachLookTarget, c.fov));
        }

        private static void CheckPipeline()
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null)
                Debug.LogError("[Intro] Aucun Render Pipeline actif : assignez un URP Asset (Project Settings > Graphics et Quality).");
            else if (!(rp is UniversalRenderPipelineAsset))
                Debug.LogError($"[Intro] Le pipeline actif ({rp.GetType().Name}) n'est pas URP.");
        }

        private static Camera SetupCamera(CameraSettings c)
        {
            c ??= new CameraSettings();
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = Mathf.Max(100f, c.farClip);
            cam.fieldOfView = c.fov;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.Skybox;

            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.Medium;
            }

            EnsureSingleAudioListener(cam);
            return cam;
        }

        /// <summary>Exactement un AudioListener actif : celui de la caméra principale.</summary>
        private static void EnsureSingleAudioListener(Camera cam)
        {
            AudioListener mine = cam.GetComponent<AudioListener>();
            if (mine == null) mine = cam.gameObject.AddComponent<AudioListener>();
            mine.enabled = true;
            foreach (AudioListener l in Resources.FindObjectsOfTypeAll<AudioListener>())
            {
                if (l == null || l == mine || !l.gameObject.scene.IsValid()) continue;
                if (l.enabled)
                {
                    l.enabled = false;
                    Debug.Log($"[Intro] AudioListener supplémentaire désactivé : {l.name}");
                }
            }
        }
    }
}
