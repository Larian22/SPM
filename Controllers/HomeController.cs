using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using SPM.Models;
using SPM.Services;

namespace SPM.Controllers
{
    public class HomeController : Controller
    {
        private const int CorpusMinWords = 78;
        private const int CorpusMaxWords = 1569;

        private readonly TextProcessingService _textService;
        private readonly MlClientService _mlClient;

        public HomeController(TextProcessingService textService, MlClientService mlClient)
        {
            _textService = textService;
            _mlClient = mlClient;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(new AnalysisViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AnalysisViewModel model)
        {
            try
            {
                string rawText = model.InputText ?? string.Empty;

                if (model.UploadedFile != null && model.UploadedFile.Length > 0)
                {
                    rawText = await _textService.ExtractTextFromFileAsync(model.UploadedFile);
                    model.SourceFileName = model.UploadedFile.FileName;
                    model.InputText = rawText;
                }

                var cleanedText = _textService.PreprocessRomanianText(rawText);

                if (string.IsNullOrWhiteSpace(cleanedText))
                {
                    model.ErrorMessage = "Introdu un text sau încarcă un fișier (.txt, .docx, .pdf) care conține text selectabil.";
                    return View(model);
                }

                // 1. Statistici & limite de lungime din metodologia corpusului (78 - 1.569 cuvinte)
                var stats = _textService.GetTextStatistics(cleanedText);
                model.WordCount = stats.WordCount;
                model.SentenceCount = stats.SentenceCount;
                model.ParagraphCount = stats.ParagraphCount;
                model.CharacterCount = stats.CharacterCount;
                model.CleanedText = cleanedText;
                model.IsWithinCorpusLength = stats.WordCount >= CorpusMinWords && stats.WordCount <= CorpusMaxWords;

                // 2. Validare limbă română, domeniu politic și temă (conform metodologiei)
                model.IsRomanianValid = _textService.ValidateRomanianLanguage(cleanedText);
                var domainCheck = _textService.EvaluatePoliticalDomain(cleanedText);
                model.IsPoliticalDomain = domainCheck.IsPolitical;
                model.PoliticalKeywordHits = domainCheck.KeywordHits;

                var topic = _textService.ClassifyPoliticalTopic(cleanedText);
                model.DetectedTopicLabel = topic.DatasetLabel;
                model.DetectedTopicDisplay = topic.DisplayName;

                // 3. Avertismente informative (nu blochează analiza ML)
                var warnings = new List<string>();
                if (!model.IsRomanianValid)
                    warnings.Add("Textul pare să conțină puțini markeri lexicali de limba română (modelul este calibrat pe limba română).");
                if (!model.IsPoliticalDomain)
                    warnings.Add("Au fost detectați puțini indicatori de domeniu politic românesc (< 2 termeni cheie).");
                if (stats.WordCount < CorpusMinWords)
                    warnings.Add($"Textul are {stats.WordCount} cuvinte, sub pragul minim de referință al corpusului ({CorpusMinWords} cuvinte).");
                else if (stats.WordCount > CorpusMaxWords)
                    warnings.Add($"Textul are {stats.WordCount} cuvinte (peste maximul corpusului de {CorpusMaxWords} cuvinte) și a fost analizat pe segmente.");

                if (warnings.Count > 0)
                    model.WarningMessage = string.Join(" ", warnings);

                // 4. Predicție ML (FastAPI)
                var prediction = await _mlClient.PredictAsync(cleanedText);

                model.HumanPercentage = prediction.Scores.GetValueOrDefault("LABEL_0", 0);
                model.AiPercentage = prediction.Scores.GetValueOrDefault("LABEL_1", 0);
                model.ModelName = prediction.Model;
                model.ChunksAnalyzed = prediction.ChunksAnalyzed;
                model.HasResult = true;

                model.Verdict = model.AiPercentage switch
                {
                    >= 75 => "Probabilitate ridicată de text generat de AI",
                    >= 40 => "Text mixt / incert (posibil editat cu AI)",
                    _ => "Probabilitate ridicată de text scris de om"
                };
            }
            catch (HttpRequestException)
            {
                model.ErrorMessage = "Nu s-a putut contacta serverul ML (http://127.0.0.1:8000). Verifică dacă terminalul cu uvicorn rulează.";
            }
            catch (Exception ex)
            {
                model.ErrorMessage = $"Eroare la procesare: {ex.Message}";
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ExportCsv(AnalysisViewModel model)
        {
            var sb = new StringBuilder();
            sb.AppendLine("analysis_date,source_category,linguistic_style,topic,word_count,paragraphs,is_romanian,is_political_domain,ai_percentage,human_percentage,verdict,model_name,text");

            var row = string.Join(",",
                CsvEscape(DateTime.Now.ToString("yyyy-MM-dd")),
                CsvEscape(model.SelectedSourceCategory ?? "nespecificat"),
                CsvEscape(model.SelectedLinguisticStyle ?? "nespecificat"),
                CsvEscape(model.DetectedTopicLabel ?? "guvernare_coaliție"),
                model.WordCount.ToString(CultureInfo.InvariantCulture),
                model.ParagraphCount.ToString(CultureInfo.InvariantCulture),
                model.IsRomanianValid.ToString().ToLowerInvariant(),
                model.IsPoliticalDomain.ToString().ToLowerInvariant(),
                model.AiPercentage.ToString("0.00", CultureInfo.InvariantCulture),
                model.HumanPercentage.ToString("0.00", CultureInfo.InvariantCulture),
                CsvEscape(model.Verdict ?? ""),
                CsvEscape(model.ModelName ?? ""),
                CsvEscape(model.CleanedText ?? "")
            );

            sb.AppendLine(row);

            // UTF-8 cu BOM (identic cu specificația corpusului pentru compatibilitate Excel)
            var bom = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
            var finalBytes = bom.Concat(contentBytes).ToArray();

            return File(finalBytes, "text/csv; charset=utf-8", $"analiza_politic_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }

        private static string CsvEscape(string value)
        {
            var escaped = value.Replace("\"", "\"\"");
            return $"\"{escaped}\"";
        }
    }
}