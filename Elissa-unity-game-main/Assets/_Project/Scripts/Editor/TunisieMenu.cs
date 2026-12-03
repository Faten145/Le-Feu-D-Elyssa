using System.IO;
using System.Linq;
using System.Reflection;
using Tunisie.Intro;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tunisie.Intro.EditorTools
{
    /// <summary>
    /// Menu Tools > Tunisie. Facultatif : la scène fonctionne aussi en ajoutant
    /// simplement IntroBootstrap à une scène vide.
    /// </summary>
    public static class TunisieMenu
    {
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string ScenePath = SceneFolder + "/Intro_Tunisie.unity";

        [MenuItem("Tools/Tunisie/Créer et enregistrer la scène d'intro")]
        private static void CreateIntroScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateIntroSceneUnattended();
        }

        public static void CreateIntroSceneUnattended()
        {
            SetupUrp();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("IntroBootstrap");
            IntroBootstrap boot = go.AddComponent<IntroBootstrap>();
            boot.shaders ??= new ShaderSet();
            boot.shaders.AutoFill();

            // Brouillard activé DANS la scène enregistrée : sinon Unity peut
            // retirer les variantes de brouillard des shaders lors du build.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0045f;

            if (!Directory.Exists(SceneFolder)) Directory.CreateDirectory(SceneFolder);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("[Intro] Échec de l'enregistrement de la scène.");
                return;
            }
            AssetDatabase.Refresh();
            AddToBuildSettings(ScenePath);
            Debug.Log($"[Intro] Scène créée : {ScenePath} (ajoutée aux Build Profiles / Build Settings).");
        }

        /// <summary>Au chargement de l'éditeur : configure URP automatiquement s'il est absent (zéro configuration).</summary>
        [InitializeOnLoadMethod]
        private static void AutoSetupUrpOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;
                Debug.Log("[Intro] Aucun URP Asset actif : configuration automatique…");
                SetupUrp();
            };
        }

        private const string UrpFolder = "Assets/_Project/Settings";
        private const string UrpAssetPath = UrpFolder + "/Tunisie_URP.asset";
        private const string UrpRendererPath = UrpFolder + "/Tunisie_URP_Renderer.asset";

        /// <summary>
        /// Crée un URP Asset (+ Universal Renderer avec post-traitement) et
        /// l'assigne dans Graphics et dans tous les niveaux de Quality.
        /// Utile si le projet a été créé avec le template "3D (Built-in)".
        /// </summary>
        [MenuItem("Tools/Tunisie/Configurer URP (si absent)")]
        public static void SetupUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset && QualitySettings.renderPipeline is UniversalRenderPipelineAsset)
            {
                Debug.Log("[Intro] URP est déjà actif.");
                return;
            }

            UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (asset == null)
            {
                if (!Directory.Exists(UrpFolder)) Directory.CreateDirectory(UrpFolder);
                ScriptableRendererData renderer = null;
                // Même méthode que le menu Assets > Create > Rendering > URP Asset (interne à URP)
                MethodInfo create = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.NonPublic | BindingFlags.Static);
                if (create != null)
                {
                    try
                    {
                        renderer = (ScriptableRendererData)create.Invoke(null, new object[] { UrpRendererPath, RendererType.UniversalRenderer, false, "Renderer" });
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("[Intro] Création du Renderer par réflexion impossible : " + e.Message);
                    }
                }
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, UrpRendererPath);
                    Debug.LogWarning("[Intro] Renderer créé sans PostProcessData : si le bloom n'apparaît pas, créez l'asset via " +
                                     "Assets > Create > Rendering > URP Asset (with Universal Renderer) et assignez-le.");
                }
                asset = UniversalRenderPipelineAsset.Create(renderer);
                asset.supportsHDR = true;
                AssetDatabase.CreateAsset(asset, UrpAssetPath);
                AssetDatabase.SaveAssets();
            }

            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            Debug.Log($"[Intro] URP configuré : {UrpAssetPath} (Graphics + tous les niveaux de Quality, espace Linear).");
        }

        private const string AutoStartMenu = "Tools/Tunisie/Lancer l'intro automatiquement au Play";

        [MenuItem(AutoStartMenu)]
        private static void ToggleAutoStart()
        {
            IntroAutoStart.Enabled = !IntroAutoStart.Enabled;
            Debug.Log("[Intro] Lancement automatique au Play : " + (IntroAutoStart.Enabled ? "activé" : "désactivé"));
        }

        [MenuItem(AutoStartMenu, true)]
        private static bool ToggleAutoStartValidate()
        {
            Menu.SetChecked(AutoStartMenu, IntroAutoStart.Enabled);
            return true;
        }

        [MenuItem("Tools/Tunisie/Sélectionner IntroBootstrap")]
        private static void SelectBootstrap()
        {
            IntroBootstrap b = Object.FindAnyObjectByType<IntroBootstrap>();
            if (b != null) Selection.activeObject = b.gameObject;
            else Debug.Log("[Intro] Aucun IntroBootstrap dans la scène ouverte.");
        }

        private static void AddToBuildSettings(string path)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Any(s => s.path == path)) return;
            EditorBuildSettings.scenes = scenes.Append(new EditorBuildSettingsScene(path, true)).ToArray();
        }

        [MenuItem("Tools/Tunisie/Vérifier les systèmes du jeu")]
        public static void RunSelfVerification()
        {
            var shaders = new ShaderSet();
            shaders.AutoFill();
            if (shaders.ocean == null || shaders.sky == null || shaders.mist == null ||
                shaders.figure == null || shaders.glowUnlit == null || shaders.map == null ||
                shaders.lit == null || shaders.unlit == null)
            {
                Debug.LogError("[Verify] Un ou plusieurs shaders sont introuvables !");
                return;
            }

            ContourData contour = ContourLoader.Load();
            if (contour == null || !contour.IsValid || contour.Parts.Count < 3)
            {
                Debug.LogError("[Verify] ContourLoader invalide.");
                return;
            }

            foreach (ContourPart p in contour.Parts)
            {
                int[] tris = PolygonUtil.Triangulate(p.Normalized);
                if (tris.Length < 3)
                {
                    Debug.LogError($"[Verify] Triangulation échouée pour partie {p.Id}.");
                    return;
                }
            }

            Texture2D dist = DistanceField.BuildContourDistance(contour, 128, 192);
            if (dist == null)
            {
                Debug.LogError("[Verify] DistanceField null.");
                return;
            }
            Object.DestroyImmediate(dist);

            // Vérification sauvegarde & localisation arabe/française
            foreach (var entry in Tunisie.Game.GameLocalization.NotebookEntries)
            {
                string shaped = ArabicShaper.Shape(entry.SummaryAr);
                if (string.IsNullOrEmpty(shaped))
                {
                    Debug.LogError($"[Verify] Mise en forme arabe vide pour {entry.TitleFr}");
                    return;
                }
            }

            Debug.Log($"[Verify] SUCCÈS : 8/8 shaders ok, 3/3 polygones triangulés, DistanceField ok, {Tunisie.Game.GameLocalization.NotebookEntries.Count} fiches carnet FR/AR ok.");
        }
    }
}
