namespace MovieRankingSystem.Models;

public class ModelMetricViewModel
{
    public string ModelName { get; set; } = string.Empty;

    public float Ndcg { get; set; }

    public float Map { get; set; }

    public string Description { get; set; } = string.Empty;
}
