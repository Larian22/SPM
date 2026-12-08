using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualBasic.FileIO;
using SPM.Models;
using SPM.Services;

namespace SPM.Controllers
{
    public class BatchController : Controller
    {
        private readonly TextProcessingService _textService;
        private readonly MlClientService _mlClient;

        public BatchController(TextProcessingService textService, MlClientService mlClient)
        {
            _textService = textService;
            _mlClient = mlClient;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(new BatchEvaluationViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(BatchEvaluationViewModel model)
        {
            if (model.CsvFile == null || model.CsvFile.Length == 0)
            {
                model.ErrorMessage = "Selectează fișierul CSV (ex. corpus_politic_final_200.csv) înainte de a porni evaluarea.";
                return View(model);
            }

            try
            {
                model.FileName = model.CsvFile.FileName;
                var results = new List<BatchTextResult>();

                using var stream = model.CsvFile.OpenReadStream();
                using var parser = new TextFieldParser(stream);
                parser.TextFieldType = FieldType.Delimited;
                parser.SetDelimiters(",");
                parser.HasFieldsEnclosedInQuotes = true;
                parser.TrimWhiteSpace = false;

                if (parser.EndOfData)
                {
                    model.ErrorMessage = "Fișierul CSV este gol.";
                    return View(model);
                }

                var headers = parser.ReadFields() ?? Array.Empty<string>();
                var colIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < headers.Length; i++)
                {
                    var cleanHeader = headers[i].Trim().TrimStart('\uFEFF');
                    if (!colIndex.ContainsKey(cleanHeader))
                        colIndex[cleanHeader] = i;
                }

                if (!colIndex.ContainsKey("text"))
                {
                    model.ErrorMessage = "Fișierul CSV nu conține coloana obligatorie 'text'.";
                    return View(model);
                }

                int processed = 0;
                int limit = model.MaxRowsToProcess <= 0 ? int.MaxValue : model.MaxRowsToProcess;

                while (!parser.EndOfData && processed < limit)
                {
                    var fields = parser.ReadFields();
                    if (fields == null) continue;

                    var rawText = GetCol(fields, colIndex, "text");
                    var cleanedText = _textService.PreprocessRomanianText(rawText);
                    if (string.IsNullOrWhiteSpace(cleanedText))
                        continue;

                    var prediction = await _mlClient.PredictAsync(cleanedText);

                    var humanPct = prediction.Scores.GetValueOrDefault("LABEL_0", 0);
                    var aiPct = prediction.Scores.GetValueOrDefault("LABEL_1", 0);

                    results.Add(new BatchTextResult
                    {
                        TextId = string.IsNullOrWhiteSpace(GetCol(fields, colIndex, "text_id"))
                            ? $"ROW_{processed + 1}"
                            : GetCol(fields, colIndex, "text_id"),
                        AuthorOrEntity = NormalizeName(GetCol(fields, colIndex, "author_or_entity")),
                        PoliticalAffiliation = NormalizeName(GetCol(fields, colIndex, "political_affiliation")),
                        SourceName = NormalizeName(GetCol(fields, colIndex, "source_name")),
                        Title = GetCol(fields, colIndex, "title"),
                        AiPercentage = aiPct,
                        HumanPercentage = humanPct
                    });

                    processed++;
                }

                if (results.Count == 0)
                {
                    model.ErrorMessage = "Nu au fost găsite texte valide în coloana 'text' a fișierului CSV.";
                    return View(model);
                }

                model.DetailedResults = results;
                model.TotalProcessed = results.Count;
                model.OverallAverageAi = Math.Round(results.Average(r => r.AiPercentage), 2);
                model.OverallAverageHuman = Math.Round(results.Average(r => r.HumanPercentage), 2);

                model.EntitySummaries = results
                    .GroupBy(r => model.GroupByColumn switch
                    {
                        "political_affiliation" => r.PoliticalAffiliation,
                        "source_name" => r.SourceName,
                        _ => r.AuthorOrEntity
                    })
                    .Select(g => new EntityAverageSummary
                    {
                        EntityName = g.Key,
                        TextCount = g.Count(),
                        AverageAiPercentage = Math.Round(g.Average(x => x.AiPercentage), 2),
                        AverageHumanPercentage = Math.Round(g.Average(x => x.HumanPercentage), 2),
                        FlaggedAsAiCount = g.Count(x => x.AiPercentage >= 50.0)
                    })
                    .OrderByDescending(x => x.AverageAiPercentage)
                    .ToList();

                model.HasResults = true;
            }
            catch (HttpRequestException)
            {
                model.ErrorMessage = "Nu s-a putut contacta serverul ML (http://127.0.0.1:8000). Verifică dacă terminalul cu uvicorn rulează.";
            }
            catch (Exception ex)
            {
                model.ErrorMessage = $"Eroare la procesarea CSV: {ex.Message}";
            }

            return View(model);
        }

        private static string GetCol(string[] fields, Dictionary<string, int> colIndex, string columnName)
        {
            if (colIndex.TryGetValue(columnName, out int idx) && idx < fields.Length)
                return fields[idx] ?? string.Empty;
            return string.Empty;
        }

        private static string NormalizeName(string? value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() == "-")
                return "Nespecificat";
            return value.Trim();
        }
    }
}