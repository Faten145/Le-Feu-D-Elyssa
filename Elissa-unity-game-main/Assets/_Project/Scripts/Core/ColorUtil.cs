using UnityEngine;

namespace Tunisie.Intro
{
    /// <summary>Conversions de couleurs pour les variables globales des shaders.</summary>
    public static class ColorUtil
    {
        /// <summary>
        /// Couleur saisie dans l'Inspector (sRGB) -> vecteur linéaire * intensité.
        /// Shader.SetGlobalVector ne convertit pas l'espace colorimétrique,
        /// d'où cette fonction (correcte en Linear comme en Gamma).
        /// </summary>
        public static Vector4 ToShader(Color c, float intensity = 1f)
        {
            Color lin = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
            return new Vector4(lin.r * intensity, lin.g * intensity, lin.b * intensity, c.a);
        }

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
