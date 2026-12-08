namespace SPM.Models
{
    public class BatchTextResult
    {
        public string TextId { get; set; } = string.Empty;
        public string AuthorOrEntity { get; set; } = string.Empty;
        public string PoliticalAffiliation { get; set; } = string.Empty;
        public string SourceName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public double AiPercentage { get; set; }
        public double HumanPercentage { get; set; }
    }

    public class EntityAverageSummary
    {
        public string EntityName { get; set; } = string.Empty;
        public int TextCount { get; set; }
        public double AverageAiPercentage { get; set; }
        public double AverageHumanPercentage { get; set; }
        public int FlaggedAsAiCount { get; set; }
    }

    public class BatchEvaluationViewModel
    {
        public IFormFile? CsvFile { get; set; }
        public string GroupByColumn { get; set; } = "author_or_entity";
        public int MaxRowsToProcess { get; set; } = 20;

        public bool HasResults { get; set; }
        public string? FileName { get; set; }
        public int TotalProcessed { get; set; }
        public double OverallAverageAi { get; set; }
        public double OverallAverageHuman { get; set; }

        public List<EntityAverageSummary> EntitySummaries { get; set; } = new();
        public List<BatchTextResult> DetailedResults { get; set; } = new();

        public string? ErrorMessage { get; set; }
    }
}