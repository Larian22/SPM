using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace SPM.Services
{
    public class TextProcessingService
    {
        private static readonly string[] RomanianLexicalMarkers =
        {
            "și", "în", "pentru", "care", "este", "sunt", "din", "sau", "dar",
            "românia", "româniei", "într", "către", "această", "acest", "prin",
            "după", "fost", "poate", "însă", "dacă", "până", "când", "unde",
            "si", "in", "romania", "romaniei", "aceasta", "dupa"
        };

        private static readonly string[] PoliticalDomainKeywords =
        {
            "guvern", "guvernare", "parlament", "senat", "deputat", "partid",
            "coaliție", "coalitie", "premier", "ministru", "minister", "președinte", "presedinte",
            "psd", "pnl", "aur", "usr", "reper", "udmr", "lege", "legisla", "ordonanță", "ordonanta",
            "buget", "fiscal", "taxe", "impozit", "inflație", "inflatie", "economie",
            "alegeri", "electoral", "campanie", "vot", "candidat", "scrutin",
            "justiție", "justitie", "constituțional", "constitutional", "ccr", "parchet", "dna", "instanță", "instanta",
            "ue", "uniunea europeană", "european", "bruxelles", "nato", "securitate", "diploma",
            "administrație", "administratie", "primărie", "primarie", "politic", "reformă", "reforma"
        };

        private static readonly Dictionary<string, (string DisplayName, string[] Keywords)> TopicLexicons = new()
        {
            ["economie_taxe"] = (
                "Economie, Buget & Fiscalitate",
                new[] { "buget", "taxe", "impozit", "fiscal", "economi", "pib", "inflaț", "inflat", "deficit", "finanț", "finant", "bnr", "salari", "pensi", "investiț", "investit", "tva", "fonduri europene", "pnrr" }
            ),
            ["politică_externă"] = (
                "Politică Externă, UE & Securitate",
                new[] { "uniunea european", "parlamentul european", "comisia european", "bruxelles", "nato", "securitate", "apărare", "aparare", "ucraina", "rusia", "moldova", "extern", "diploma", "schengen", "ambasad", "geopolitic", "summit" }
            ),
            ["alegeri_campanie"] = (
                "Alegeri & Campanii Politice",
                new[] { "alegeri", "electoral", "campanie", "vot", "alegător", "alegator", "candidat", "sondaj", "scrutin", "prezidențial", "prezidential", "parlamentar", "europarlamentar", "bec", "aep", "turul" }
            ),
            ["social_infrastructură"] = (
                "Social, Energie & Infrastructură",
                new[] { "energie", "gaze", "electric", "mediu", "infrastructur", "autostrad", "drumuri", "transport", "cfr", "social", "locuri de muncă", "munca", "agricultur", "climatic", "poluare", "tranziție verde" }
            ),
            ["sănătate_educație"] = (
                "Sănătate & Educație",
                new[] { "sănătate", "sanatate", "spital", "medic", "pacient", "cnas", "educație", "educatie", "școal", "scoal", "profesor", "elev", "student", "universit", "învățământ", "invatamant", "bacalaureat" }
            ),
            ["justiție"] = (
                "Justiție, Stat de Drept & Constituție",
                new[] { "justiți", "justiti", "constituț", "constitut", "ccr", "curtea constituțională", "parchet", "procuror", "judecător", "judecator", "dna", "diicot", "îccj", "iccj", "stat de drept", "corupți", "corupti", "magistra", "dosar penal" }
            )
        };

        public async Task<string> ExtractTextFromFileAsync(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            memoryStream.Position = 0;

            return extension switch
            {
                ".txt" => await ReadTxtAsync(memoryStream),
                ".docx" => ReadDocx(memoryStream),
                ".pdf" => ReadPdf(memoryStream),
                _ => throw new NotSupportedException("Format nesuportat. Încarcă doar fișiere .txt, .docx sau .pdf.")
            };
        }

        public string PreprocessRomanianText(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                return string.Empty;

            // Normalizare diacritice vechi (sedilă -> virgulă) păstrând textul verbatim
            var text = rawText
                .Replace('ş', 'ș')
                .Replace('Ş', 'Ș')
                .Replace('ţ', 'ț')
                .Replace('Ţ', 'Ț')
                .Replace("\u00A0", " ")
                .Replace("\r\n", "\n")
                .Replace('\r', '\n');

            // Eliminare caractere de control invizibile (păstrând \n și \t)
            text = Regex.Replace(text, @"[\p{C}-[\n\t]]+", "");

            // Curățare spații excesive pe fiecare paragraf, păstrând separarea paragrafelor
            var paragraphs = text
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => Regex.Replace(p, @"[ \t]+", " ").Trim())
                .Where(p => !string.IsNullOrWhiteSpace(p));

            return string.Join(Environment.NewLine + Environment.NewLine, paragraphs);
        }

        public (int WordCount, int SentenceCount, int ParagraphCount, int CharacterCount) GetTextStatistics(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return (0, 0, 0, 0);

            var words = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
            var sentences = Regex.Matches(text, @"[.!?]+").Count;
            if (sentences == 0 && words > 0) sentences = 1;

            var paragraphs = text
                .Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Length;

            return (words, sentences, Math.Max(1, paragraphs), text.Length);
        }

        public bool ValidateRomanianLanguage(string text)
        {
            var tokens = Regex.Matches(text.ToLowerInvariant(), @"\p{L}+")
                .Select(m => m.Value)
                .ToHashSet();

            int markerHits = RomanianLexicalMarkers.Count(marker => tokens.Contains(marker));
            return markerHits >= 3;
        }

        public (bool IsPolitical, int KeywordHits) EvaluatePoliticalDomain(string text)
        {
            var lower = text.ToLowerInvariant();
            int hits = PoliticalDomainKeywords.Count(kw => lower.Contains(kw));
            return (hits >= 2, hits);
        }

        public (string DatasetLabel, string DisplayName) ClassifyPoliticalTopic(string text)
        {
            var lower = text.ToLowerInvariant();
            string bestLabel = "guvernare_coaliție";
            string bestDisplay = "Guvernare & Dinamica Coaliției";
            int bestScore = 0;

            foreach (var entry in TopicLexicons)
            {
                int score = entry.Value.Keywords.Count(kw => lower.Contains(kw));
                if (score > bestScore)
                {
                    bestScore = score;
                    bestLabel = entry.Key;
                    bestDisplay = entry.Value.DisplayName;
                }
            }

            // Fallback implicit conform metodologiei: guvernare_coaliție
            return bestScore >= 2
                ? (bestLabel, bestDisplay)
                : ("guvernare_coaliție", "Guvernare & Dinamica Coaliției");
        }

        private static async Task<string> ReadTxtAsync(Stream stream)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return await reader.ReadToEndAsync();
        }

        private static string ReadDocx(Stream stream)
        {
            using var wordDoc = WordprocessingDocument.Open(stream, false);
            var body = wordDoc.MainDocumentPart?.Document?.Body;
            if (body == null) return string.Empty;

            var paragraphs = body.Descendants<Paragraph>()
                .Select(p => p.InnerText)
                .Where(t => !string.IsNullOrWhiteSpace(t));

            return string.Join(Environment.NewLine + Environment.NewLine, paragraphs);
        }

        private static string ReadPdf(Stream stream)
        {
            using var pdf = PdfDocument.Open(stream);
            var sb = new StringBuilder();

            foreach (var page in pdf.GetPages())
            {
                sb.AppendLine(page.Text);
                sb.AppendLine();
            }

            return sb.ToString();
        }
    }
}