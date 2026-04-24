namespace MovieRankingSystem.Models;

public class SearchViewModel
{
    public string Query { get; set; } = string.Empty;

    public string ValidationMessage { get; set; } = string.Empty;

    public string DatasetPath { get; set; } = string.Empty;

    public int MovieCount { get; set; }

    public int TrainingQueryCount { get; set; }

    public List<ModelMetricViewModel> ModelMetrics { get; set; } = new();

    public List<MovieResultViewModel> RankedResults { get; set; } = new();

    public List<MovieResultViewModel> PointwisePreview { get; set; } = new();

    public List<MovieResultViewModel> PairwisePreview { get; set; } = new();

    public List<MovieResultViewModel> ListwisePreview { get; set; } = new();
}
