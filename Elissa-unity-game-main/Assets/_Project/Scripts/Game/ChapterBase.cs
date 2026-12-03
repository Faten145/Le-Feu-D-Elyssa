using System;
using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisie.Game
{
    /// <summary>
    /// Base commune aux 5 chapitres 3D jouables : gère la scène procédurale du chapitre,
    /// la palette de ciel/lumière, le contrôleur joueur à la 3e personne, les indices,
    /// l'objet-souvenir, l'aide de la flamme-mémoire et la lampe de fin de chapitre.
    /// </summary>
    public abstract class ChapterBase : MonoBehaviour
    {
        protected GameDirector Director;
        protected IntroContext IntroCtx;
        protected MaterialCache Mats;
        protected Transform ChapterRoot;
        protected ChapterPlayerController Player;
        protected GameUI Ui;

        protected bool UsedHint;
        protected int CluesFound;
        protected int TotalClues;
        protected bool SouvenirCollected;
        protected bool Completed;

        private readonly List<Renderer> lampFlames = new List<Renderer>();
        private Light finishLampLight;

        public abstract ChapterId Id { get; }
        public abstract string TitleFr { get; }
        public abstract string TitleAr { get; }
        protected virtual float ArenaRadius => 36f;

        public void Begin(GameDirector director, IntroContext introCtx)
        {
            Director = director;
            IntroCtx = introCtx;
            Mats = new MaterialCache(introCtx.Shaders);
            Ui = director.Ui;

            ChapterRoot = new GameObject("Chapter_" + Id).transform;
            ChapterRoot.SetParent(transform, false);

            Ui.ShowChapterMode(TitleFr, TitleAr);
            ApplyPalette();
            BuildWorld();
        }

        protected abstract void ApplyPalette();
        protected abstract void BuildWorld();
        protected virtual float GroundHeight(float x, float z) => 0f;

        protected void SpawnPlayer(Vector3 startPos)
        {
            Player = ChapterPlayerController.Create(
                ChapterRoot,
                startPos,
                GroundHeight,
                Mats,
                IntroCtx.Settings.cast,
                IntroCtx.Audio,
                IntroCtx.CameraDirector,
                ArenaRadius,
                -2.5f);
        }

        protected void ApplySkyColors(Color zenith, Color horizon, Color horizonAway, Color sunColor, float elevation, float brightness = 0.85f)
        {
            if (IntroCtx?.Settings?.sky == null || IntroCtx.Lighting == null) return;
            SkySettings sky = IntroCtx.Settings.sky;
            sky.zenith = zenith;
            sky.horizon = horizon;
            sky.horizonAway = horizonAway;
            sky.glow = horizon;
            sky.sunColor = sunColor;
            sky.sunElevation = elevation;
            sky.ambientSky = Color.Lerp(zenith, Color.white, 0.25f);
            sky.ambientEquator = Color.Lerp(horizon, horizonAway, 0.5f);
            IntroCtx.Lighting.Brightness = brightness;
            IntroCtx.Lighting.Apply();
        }

        protected GameObject BuildGroundPlane(Color dryColor, Color accentColor, float halfSize = 55f, int res = 64, int seed = 11)
        {
            Mesh m = MeshUtil.HeightField("ChapterGround", -halfSize, halfSize, -halfSize, halfSize, res, res,
                GroundHeight, (x, z) => new Vector2(x * 0.08f, z * 0.08f));

            Texture2D tex = new Texture2D(128, 128, TextureFormat.RGBA32, true, false)
            {
                name = "GroundTex_" + Id,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[128 * 128];
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float n = ProceduralTextures.Fbm(x * 0.09f, y * 0.09f, seed, 3, 12);
                    Color c = Color.Lerp(dryColor, accentColor, n * 0.55f) * (0.86f + 0.22f * n);
                    c.a = 1f;
                    px[y * 128 + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);

            Material mat = MeshUtil.LitMaterial(IntroCtx.Shaders, "GroundMat_" + Id, Color.white, 0.12f, tex);
            var go = new GameObject("Ground");
            go.transform.SetParent(ChapterRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        protected FigureRig SpawnNpc(string name, Vector3 pos, float yaw, Color robeColor, Color turbanOrHair, bool hasTurban = false)
        {
            pos.y = GroundHeight(pos.x, pos.z);
            return FigureBuilder.BuildNpc(
                ChapterRoot, name, pos, yaw, robeColor, turbanOrHair, hasTurban,
                Mats, IntroCtx?.Settings?.cast);
        }

        protected GameObject SpawnSouvenirPickup(string name, Vector3 pos, Color color, string titleFr, string titleAr, Action onCollected = null)
        {
            pos.y = GroundHeight(pos.x, pos.z) + 0.55f;
            var go = new GameObject("Souvenir_" + name);
            go.transform.SetParent(ChapterRoot, false);
            go.transform.position = pos;

            Shapes.Prim("Socle", go.transform, PrimitiveType.Cylinder, Mats.Lit(new Color(0.28f, 0.22f, 0.18f), 0.2f),
                new Vector3(0f, -0.35f, 0f), Vector3.zero, new Vector3(0.55f, 0.2f, 0.55f));
            GameObject gem = Shapes.Prim("Objet", go.transform, PrimitiveType.Sphere, Mats.Glow(color, 3.2f),
                Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.36f, 0.28f), false);

            var pt = new InteractablePoint
            {
                Id = "souvenir",
                Transform = go.transform,
                Radius = 2.4f,
                PromptFr = $"[E] Ramasser l'objet-souvenir : {titleFr}",
                PromptAr = $"[E] التقط التذكار: {titleAr}",
                IsAvailable = () => !SouvenirCollected,
                OnInteract = () =>
                {
                    SouvenirCollected = true;
                    gem.SetActive(false);
                    IntroCtx.Audio?.PlayOneShot(IntroCtx.Audio.FlameIgnite, 0.7f);
                    Ui.ShowToast($"Objet-souvenir collecté : {titleFr}", $"تم جمع التذكار: {titleAr}");
                    onCollected?.Invoke();
                }
            };
            Player.RegisterInteractable(pt);
            return go;
        }

        protected Transform SpawnChapterLamp(Vector3 pos, bool startLit = false)
        {
            pos.y = GroundHeight(pos.x, pos.z);
            var go = new GameObject("ChapterLamp");
            go.transform.SetParent(ChapterRoot, false);
            go.transform.position = pos;

            Material stone = Mats.Lit(new Color(0.32f, 0.27f, 0.22f), 0.2f);
            Material bronze = Mats.Lit(new Color(0.45f, 0.32f, 0.16f), 0.5f);
            Shapes.Prim("Pilier", go.transform, PrimitiveType.Cylinder, stone, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.45f, 0.55f, 0.45f));
            Shapes.Prim("Vasque", go.transform, PrimitiveType.Cylinder, bronze, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.65f, 0.12f, 0.65f));

            GameObject flame = Shapes.Prim("Flamme", go.transform, PrimitiveType.Sphere, Mats.Glow(new Color(1f, 0.62f, 0.22f), 6.5f),
                new Vector3(0f, 1.48f, 0f), Vector3.zero, new Vector3(0.30f, 0.52f, 0.30f), false);
            flame.SetActive(startLit);
            lampFlames.Add(flame.GetComponent<Renderer>());

            var lGo = new GameObject("LampLight");
            lGo.transform.SetParent(flame.transform, false);
            finishLampLight = lGo.AddComponent<Light>();
            finishLampLight.type = LightType.Point;
            finishLampLight.color = new Color(1f, 0.62f, 0.24f);
            finishLampLight.range = 14f;
            finishLampLight.intensity = 4.5f;
            finishLampLight.enabled = startLit;

            return go.transform;
        }

        protected void IgniteChapterLampAndComplete()
        {
            if (Completed) return;
            Completed = true;

            foreach (Renderer r in lampFlames)
                if (r != null) r.gameObject.SetActive(true);
            if (finishLampLight != null) finishLampLight.enabled = true;

            IntroCtx.Audio?.PlayOneShot(IntroCtx.Audio.FlameIgnite, 0.95f);
            IntroCtx.PostFx?.Pulse(0.65f, 1.2f);

            bool allClues = TotalClues <= 0 || CluesFound >= TotalClues;
            SaveManager.MarkChapterCompleted(Id, UsedHint, allClues && SouvenirCollected);
            SaveManager.MarkNotebookRead((int)Id);

            Ui.ShowDialogue(
                "La Flamme-Mémoire", "الشعلة الذاكرة",
                "La lampe de cette région brille à nouveau ! Un motif de sa couleur vient de se broder sur ta cape.",
                "أضاء مصباح هذه الجهة من جديد، وتطرّز ردائك بألوانها!",
                new DialogueChoice("Retourner à la carte de Tunisie", "العودة إلى خريطة تونس", () => Director.OpenHub()));
        }

        public virtual void OnFlameHintRequested()
        {
            UsedHint = true;
            Ui.ShowToast(
                "Regarde vers où penche la flamme de ta lanterne !",
                "انظر نحو الجهة التي تميل إليها شعلة المصباح!");
        }

        protected virtual void Update()
        {
            if (Player == null) return;
            Player.ControlsEnabled = !Ui.BlocksGameplay;

            InteractablePoint nearest = Player.NearestInteractable;
            if (!Ui.BlocksGameplay && nearest != null)
                Ui.ShowPrompt(nearest.PromptFr, nearest.PromptAr);
            else
                Ui.ShowPrompt(null, null);
        }

        public virtual void Cleanup()
        {
            if (ChapterRoot != null) Destroy(ChapterRoot.gameObject);
        }
    }
}
