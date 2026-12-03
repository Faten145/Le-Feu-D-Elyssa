using System.Collections.Generic;
using Tunisie.Intro;
using UnityEngine;

namespace Tunisie.Game
{
    public sealed class NotebookEntry
    {
        public int Id;
        public ChapterId Chapter;
        public string TitleFr, TitleAr;
        public string PeriodFr, PeriodAr;
        public string RegionFr, RegionAr;
        public string SummaryFr, SummaryAr;
        public string RealPlaceFr, RealPlaceAr;
        public string SouvenirFr, SouvenirAr;
        public Color AccentColor;
    }

    /// <summary>
    /// Textes bilingues (Français / Arabe avec mise en forme via ArabicShaper)
    /// et contenu éducatif du Carnet de mémoire.
    /// </summary>
    public static class GameLocalization
    {
        public static GameLanguage CurrentLanguage
        {
            get => (GameLanguage)SaveManager.Data.language;
            set
            {
                SaveManager.Data.language = (int)value;
                SaveManager.Save();
            }
        }

        public static bool IsArabic => CurrentLanguage == GameLanguage.Arabic;

        public static string Tr(string fr, string ar)
        {
            if (!IsArabic) return fr;
            return string.IsNullOrEmpty(ar) ? fr : ArabicShaper.Shape(ar);
        }

        public static readonly List<NotebookEntry> NotebookEntries = new List<NotebookEntry>
        {
            new NotebookEntry
            {
                Id = 0,
                Chapter = ChapterId.PrologueCarthage,
                TitleFr = "Élyssa (Didon) — Fondation de Carthage",
                TitleAr = "عليسة (ديدون) — تأسيس قرطاج",
                PeriodFr = "IXe siècle av. J.-C. (vers 814 av. J.-C.)",
                PeriodAr = "القرن التاسع قبل الميلاد",
                RegionFr = "Carthage (Colline de Byrsa)",
                RegionAr = "قرطاج (هضبة بيرصة)",
                SummaryFr =
                    "Selon la tradition antique, la princesse phénicienne Élyssa quitta Tyr par la mer et accosta sur les côtes du golfe de Tunis. " +
                    "Demandant aux habitants autant de terre qu'en pourrait couvrir une peau de taureau, elle la fit découper en lanières très fines pour encercler la colline de Byrsa. " +
                    "Carthage devint ainsi un grand carrefour maritime et culturel de la Méditerranée.",
                SummaryAr =
                    "تروي الأسطورة أن الأميرة الفينيقية عليسة أبحرت من صور ووصلت إلى خليج تونس. طلبت قدراً من الأرض يغطيه جلد ثور، فقصته إلى شرائط رفيعة أحاطت بهضبة بيرصة، لتؤسس قرطاج منارةً في المتوسط.",
                RealPlaceFr = "Lieu réel : Site archéologique de Carthage et colline de Byrsa (Tunis). Anecdote : le mot « Byrsa » rappelle le grec byrsa, qui signifie « peau de bœuf ».",
                RealPlaceAr = "موقع اليوم: الموقع الأثري بقرطاج وهضبة بيرصة. اسم بيرصة يرتبط بجلد الثور في الروايات القديمة.",
                SouvenirFr = "Pendentif de Tanit & Flamme-mémoire",
                SouvenirAr = "قلادة تانيت والشعلة الذاكرة",
                AccentColor = new Color(0.95f, 0.58f, 0.24f)
            },
            new NotebookEntry
            {
                Id = 4,
                Chapter = ChapterId.Kairouan,
                TitleFr = "Okba ibn Nafi — Fondation de Kairouan",
                TitleAr = "عقبة بن نافع — تأسيس القيروان",
                PeriodFr = "VIIe siècle (670 apr. J.-C.)",
                PeriodAr = "القرن السابع الميلادي",
                RegionFr = "Kairouan",
                RegionAr = "القيروان",
                SummaryFr =
                    "En 670, Okba ibn Nafi choisit une plaine intérieure, à l'abri des flottes côtières, pour fonder Kairouan. " +
                    "La ville naquit autour d'un premier repère et d'une grande mosquée qui allait devenir l'un des plus anciens centres de savoir du Maghreb. " +
                    "Ses bassins aghlabides et son architecture inspirèrent de nombreuses cités.",
                SummaryAr =
                    "اختار عقبة بن نافع سهلاً داخلياً آمناً عام 670 م ليؤسس مدينة القيروان. نشأت المدينة حول جامعها الكبير الذي صار من أقدم منارات العلم والعمارة في المغرب العربي.",
                RealPlaceFr = "Lieu réel : La Grande Mosquée de Kairouan et les Bassins des Aghlabides. Anecdote : le minaret carré de Kairouan compte parmi les plus anciens encore debout dans le monde.",
                RealPlaceAr = "موقع اليوم: الجامع الكبير بالقيروان وفسقيات الأغالبة.",
                SouvenirFr = "Pierre de repère & Boussole des étoiles",
                SouvenirAr = "حجر المعلم وبوصلة النجوم",
                AccentColor = new Color(0.88f, 0.58f, 0.22f)
            },
            new NotebookEntry
            {
                Id = 5,
                Chapter = ChapterId.Tunis,
                TitleFr = "Ibn Khaldoun — Le penseur de l'Histoire",
                TitleAr = "ابن خلدون — مؤسس علم العمران",
                PeriodFr = "XIVe siècle (1332 – 1406)",
                PeriodAr = "القرن الرابع عشر الميلادي",
                RegionFr = "Tunis (Médina & Zitouna)",
                RegionAr = "تونس (المدينة العتيقة والزيتونة)",
                SummaryFr =
                    "Né à Tunis en 1332, Abd al-Rahman Ibn Khaldoun étudia à la mosquée de la Zitouna avant de voyager à travers le monde méditerranéen. " +
                    "Dans sa célèbre Muqaddima, il expliqua que l'Histoire obéit à des causes sociales, économiques et humaines : la cohésion d'un peuple fait grandir les cités, tandis que l'injustice les affaiblit. " +
                    "Il est reconnu aujourd'hui comme un pionnier de la sociologie et de l'historiographie.",
                SummaryAr =
                    "ولد عبد الرحمن ابن خلدون في تونس عام 1332 وتعلم في جامع الزيتونة. شرح في المقدمة أن التاريخ يخضع لقوانين وأسباب، وأن العصبية والعدل يبنيان الحضارات.",
                RealPlaceFr = "Lieu réel : Médina de Tunis, maison natale d'Ibn Khaldoun (rue Tourbet El Bey) et Grande Mosquée Zitouna.",
                RealPlaceAr = "موقع اليوم: المدينة العتيقة بتونس وجامع الزيتونة ودار ابن خلدون.",
                SouvenirFr = "Calame d'ivoire & Page de la Muqaddima",
                SouvenirAr = "قلم العاج وصفحة من المقدمة",
                AccentColor = new Color(0.84f, 0.72f, 0.42f)
            },
            new NotebookEntry
            {
                Id = 6,
                Chapter = ChapterId.Andalous,
                TitleFr = "Les Andalous — Jardins, eau et savoir-faire",
                TitleAr = "الأندلسيون — البساتين والماء والفنون",
                PeriodFr = "XVIIe siècle (à partir de 1609)",
                PeriodAr = "القرن السابع عشر الميلادي",
                RegionFr = "Testour, Zaghouan, Cap Bon",
                RegionAr = "تستور وزغوان والوطن القبلي",
                SummaryFr =
                    "Accueillies en Tunisie au début du XVIIe siècle, des milliers de familles venues d'Espagne apportèrent leur maîtrise de l'hydraulique, des vergers et de l'architecture. " +
                    "À Testour, Soliman ou Grombalia, elles tracèrent des canaux d'irrigation, plantèrent oliviers, orangers et grenadiers, et ornèrent les façades de céramiques et de toits de tuiles. " +
                    "Leur héritage montre comment l'exil peut faire fleurir de nouveaux paysages.",
                SummaryAr =
                    "استقبلت تونس عائلات أندلسية في القرن السابع عشر جلبت معها فنون الري وغراسة البساتين والعمارة، فأنشأت القنوات والحدائق في تستور وزغوان والوطن القبلي.",
                RealPlaceFr = "Lieu réel : Testour (Grande Mosquée à l'horloge inversée) et Nymphée / aqueduc de Zaghouan.",
                RealPlaceAr = "موقع اليوم: تستور وساعتها الفريدة ومنبع الماء بزغوان.",
                SouvenirFr = "Carreau de zellige andalou",
                SouvenirAr = "بلاطة زليج أندلسي",
                AccentColor = new Color(0.24f, 0.68f, 0.42f)
            },
            new NotebookEntry
            {
                Id = 7,
                Chapter = ChapterId.Tozeur,
                TitleFr = "Abou el Kacem Chebbi — Le poète de la lumière",
                TitleAr = "أبو القاسم الشابي — شاعر الإرادة والنور",
                PeriodFr = "XXe siècle (1909 – 1934)",
                PeriodAr = "القرن العشرون الميلادي",
                RegionFr = "Tozeur (Oasis du Jérid)",
                RegionAr = "توزر (واحة الجريد)",
                SummaryFr =
                    "Né à Tozeur au cœur des palmeraies du Jérid, Abou el Kacem Chebbi composa dès sa jeunesse des poèmes devenus célèbres dans tout le monde arabe. " +
                    "À travers son poème « La Volonté de vivre », il chanta l'espérance, la nature et le désir de liberté avec une grande douceur et force intérieure. " +
                    "Ses vers résonnent encore aujourd'hui dans l'hymne national tunisien.",
                SummaryAr =
                    "ولد أبو القاسم الشابي في توزر وسط واحات النخيل. تغنّى بالحياة والأمل والطبيعة في قصيدته الخالدة إرادة الحياة التي تُردد كلماتها في النشيد الوطني.",
                RealPlaceFr = "Lieu réel : Oasis de Tozeur et Belvédère de Ras El Aïn (monument sculpté dans la roche).",
                RealPlaceAr = "موقع اليوم: واحة توزر ومنتزه رأس العين.",
                SouvenirFr = "Feuillet de poésie & Palme d'or",
                SouvenirAr = "ورقة شعر وسعفة ذهبية",
                AccentColor = new Color(0.95f, 0.78f, 0.34f)
            }
        };

        public static NotebookEntry GetEntry(ChapterId id)
        {
            foreach (NotebookEntry e in NotebookEntries)
                if (e.Chapter == id) return e;
            return null;
        }
    }
}
