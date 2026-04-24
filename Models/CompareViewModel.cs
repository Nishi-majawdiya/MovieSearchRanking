namespace MovieRankingSystem.Models;

public class CompareViewModel
{
    public string Query { get; set; } = string.Empty;

    public string Notice { get; set; } = string.Empty;

    public float BaselineNdcg { get; set; }

    public float BaselineMap { get; set; }

    public float RankedNdcg { get; set; }

    public float RankedMap { get; set; }

    public List<MovieResultViewModel> BaselineResults { get; set; } = new();

    public List<MovieResultViewModel> RankedResults { get; set; } = new();
}
