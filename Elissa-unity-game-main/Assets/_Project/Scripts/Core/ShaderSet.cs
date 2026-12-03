using System;
using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>
    /// Références aux shaders. Remplies automatiquement dans l'éditeur (Reset /
    /// OnValidate de IntroBootstrap) : comme la scène les sérialise, Unity les
    /// inclut dans le build Windows (Shader.Find seul ne suffit pas en build).
    /// </summary>
    [Serializable]
    public sealed class ShaderSet
    {
        public const string OceanName = "Tunisie/Ocean";
        public const string SkyName = "Tunisie/Sky";
        public const string MistName = "Tunisie/Mist";
        public const string FigureName = "Tunisie/Figure";
        public const string GlowUnlitName = "Tunisie/GlowUnlit";
        public const string MapName = "Tunisie/Map";
        public const string LitName = "Universal Render Pipeline/Lit";
        public const string UnlitName = "Universal Render Pipeline/Unlit";

        public Shader ocean;
        public Shader sky;
        public Shader mist;
        public Shader figure;
        public Shader glowUnlit;
        public Shader map;
        public Shader lit;
        public Shader unlit;

        /// <summary>Complète les champs vides avec Shader.Find.</summary>
        public void AutoFill()
        {
            if (ocean == null) ocean = Shader.Find(OceanName);
            if (sky == null) sky = Shader.Find(SkyName);
            if (mist == null) mist = Shader.Find(MistName);
            if (figure == null) figure = Shader.Find(FigureName);
            if (glowUnlit == null) glowUnlit = Shader.Find(GlowUnlitName);
            if (map == null) map = Shader.Find(MapName);
            if (lit == null) lit = Shader.Find(LitName);
            if (unlit == null) unlit = Shader.Find(UnlitName);
        }

        /// <summary>
        /// Crée un matériau de façon défensive : shader fourni, sinon Shader.Find,
        /// sinon shader d'erreur (rose) + message clair dans la console.
        /// </summary>
        public static Material CreateMaterial(Shader shader, string shaderName, string materialName)
        {
            Shader s = shader != null ? shader : Shader.Find(shaderName);
            if (s == null)
            {
                Debug.LogError($"[Intro] Shader introuvable : '{shaderName}'. Vérifiez qu'il est dans Assets/_Project/Shaders " +
                               "et sans erreur de compilation, et que le projet utilise URP.");
                s = Shader.Find(UnlitName);
                if (s == null) s = Shader.Find("Hidden/InternalErrorShader");
            }
            return new Material(s) { name = materialName };
        }
    }
}
