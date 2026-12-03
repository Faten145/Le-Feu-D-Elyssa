using System.Collections.Generic;
using System.Text;

namespace Tunisie.Intro
{
    /// <summary>
    /// Mise en forme de l'arabe pour les moteurs de texte sans "shaping"
    /// (uGUI Text, TextMeshPro sans plugin) :
    /// 1) choisit la forme contextuelle de chaque lettre (isolée, finale,
    ///    initiale, médiane) dans le bloc "Arabic Presentation Forms-B" ;
    /// 2) forme les ligatures lam-alif ;
    /// 3) inverse l'ordre pour l'affichage de droite à gauche
    ///    (les séquences latines / chiffres restent dans le bon sens).
    /// La police doit contenir U+FE70–U+FEFF (Amiri, Noto Naskh Arabic, Arial…).
    /// Les signes diacritiques (harakat, shadda) sont retirés par défaut : les
    /// moteurs sans shaping les placent mal.
    /// </summary>
    public static class ArabicShaper
    {
        // forme isolée de base ; nombre de formes : 2 = liaison à droite seulement, 4 = double liaison
        private static readonly Dictionary<char, (char iso, int forms)> Table = new Dictionary<char, (char, int)>
        {
            { 'ء', ('ﺀ', 1) }, { 'آ', ('ﺁ', 2) }, { 'أ', ('ﺃ', 2) },
            { 'ؤ', ('ﺅ', 2) }, { 'إ', ('ﺇ', 2) }, { 'ئ', ('ﺉ', 4) },
            { 'ا', ('ﺍ', 2) }, { 'ب', ('ﺏ', 4) }, { 'ة', ('ﺓ', 2) },
            { 'ت', ('ﺕ', 4) }, { 'ث', ('ﺙ', 4) }, { 'ج', ('ﺝ', 4) },
            { 'ح', ('ﺡ', 4) }, { 'خ', ('ﺥ', 4) }, { 'د', ('ﺩ', 2) },
            { 'ذ', ('ﺫ', 2) }, { 'ر', ('ﺭ', 2) }, { 'ز', ('ﺯ', 2) },
            { 'س', ('ﺱ', 4) }, { 'ش', ('ﺵ', 4) }, { 'ص', ('ﺹ', 4) },
            { 'ض', ('ﺽ', 4) }, { 'ط', ('ﻁ', 4) }, { 'ظ', ('ﻅ', 4) },
            { 'ع', ('ﻉ', 4) }, { 'غ', ('ﻍ', 4) }, { 'ف', ('ﻑ', 4) },
            { 'ق', ('ﻕ', 4) }, { 'ك', ('ﻙ', 4) }, { 'ل', ('ﻝ', 4) },
            { 'م', ('ﻡ', 4) }, { 'ن', ('ﻥ', 4) }, { 'ه', ('ﻩ', 4) },
            { 'و', ('ﻭ', 2) }, { 'ى', ('ﻯ', 2) }, { 'ي', ('ﻱ', 4) },
        };

        private static bool IsMark(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';
        private static bool IsArabicLetter(char c) => Table.ContainsKey(c);
        private static bool JoinsForward(char c) => Table.TryGetValue(c, out var t) && t.forms == 4;
        private static bool JoinsBackward(char c) => Table.TryGetValue(c, out var t) && t.forms >= 2;

        private static char LamAlef(char alef, bool final)
        {
            char baseForm;
            switch (alef)
            {
                case 'آ': baseForm = 'ﻵ'; break;
                case 'أ': baseForm = 'ﻷ'; break;
                case 'إ': baseForm = 'ﻹ'; break;
                case 'ا': baseForm = 'ﻻ'; break;
                default: return '\0';
            }
            return final ? (char)(baseForm + 1) : baseForm;
        }

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (c >= '؀' && c <= 'ۿ') return true;
            return false;
        }

        /// <summary>Texte logique (tel que saisi) -> texte visuel prêt à afficher.</summary>
        public static string Shape(string logical, bool stripMarks = true)
        {
            if (string.IsNullOrEmpty(logical) || !ContainsArabic(logical)) return logical;

            // 1) retire les diacritiques (ou les garde attachés à la lettre précédente)
            var letters = new List<char>();
            var marks = new List<string>();
            foreach (char c in logical)
            {
                if (IsMark(c))
                {
                    if (!stripMarks && marks.Count > 0) marks[marks.Count - 1] += c;
                    continue;
                }
                letters.Add(c);
                marks.Add(string.Empty);
            }

            // 2) formes contextuelles + lam-alif
            var shaped = new List<string>();
            for (int i = 0; i < letters.Count; i++)
            {
                char c = letters[i];
                if (!IsArabicLetter(c))
                {
                    shaped.Add(c + marks[i]);
                    continue;
                }
                bool prevJoins = i > 0 && JoinsForward(letters[i - 1]);
                if (c == 'ل' && i + 1 < letters.Count)
                {
                    char lig = LamAlef(letters[i + 1], prevJoins);
                    if (lig != '\0')
                    {
                        shaped.Add(lig + marks[i] + marks[i + 1]);
                        i++;
                        continue;
                    }
                }
                bool nextJoins = JoinsForward(c) && i + 1 < letters.Count && JoinsBackward(letters[i + 1]);
                var entry = Table[c];
                char form = entry.iso;
                if (entry.forms == 4)
                {
                    if (prevJoins && nextJoins) form = (char)(entry.iso + 3);
                    else if (prevJoins) form = (char)(entry.iso + 1);
                    else if (nextJoins) form = (char)(entry.iso + 2);
                }
                else if (entry.forms == 2 && prevJoins)
                {
                    form = (char)(entry.iso + 1);
                }
                shaped.Add(form + marks[i]);
            }

            // 3) ordre visuel : inverse tout, puis remet à l'endroit les séquences LTR
            shaped.Reverse();
            var sb = new StringBuilder();
            int k = 0;
            while (k < shaped.Count)
            {
                if (IsLtr(shaped[k]))
                {
                    int start = k;
                    while (k < shaped.Count && (IsLtr(shaped[k]) || (shaped[k] == " " && k + 1 < shaped.Count && IsLtr(shaped[k + 1])))) k++;
                    for (int j = k - 1; j >= start; j--) sb.Append(shaped[j]);
                }
                else
                {
                    sb.Append(MirrorPunctuation(shaped[k]));
                    k++;
                }
            }
            return sb.ToString();
        }

        private static bool IsLtr(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            char c = s[0];
            return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        private static string MirrorPunctuation(string s)
        {
            switch (s)
            {
                case "(": return ")";
                case ")": return "(";
                case "«": return "»";
                case "»": return "«";
                default: return s;
            }
        }
    }
}
