namespace SPM.Models
{
    public class AnalysisViewModel
    {
        // Input & Metadate opționale (schema corpusului)
        public string? InputText { get; set; }
        public IFormFile? UploadedFile { get; set; }
        public string? SourceFileName { get; set; }
        public string? SelectedSourceCategory { get; set; }
        public string? SelectedLinguisticStyle { get; set; }

        // Rezultat ML
        public bool HasResult { get; set; }
        public double AiPercentage { get; set; }
        public double HumanPercentage { get; set; }
        public string? Verdict { get; set; }
        public string? ModelName { get; set; }
        public int ChunksAnalyzed { get; set; }

        // Statistici & Preprocesare
        public int WordCount { get; set; }
        public int SentenceCount { get; set; }
        public int ParagraphCount { get; set; }
        public int CharacterCount { get; set; }
        public string? CleanedText { get; set; }

        // Validare & Clasificare conform Metodologiei Corpusului
        public bool IsRomanianValid { get; set; }
        public bool IsPoliticalDomain { get; set; }
        public int PoliticalKeywordHits { get; set; }
        public bool IsWithinCorpusLength { get; set; }
        public string? DetectedTopicLabel { get; set; }
        public string? DetectedTopicDisplay { get; set; }

        // Mesaje
        public string? ErrorMessage { get; set; }
        public string? WarningMessage { get; set; }
    }
}