namespace MovieRankingSystem.Models;

public class MovieResultViewModel
{
    public string MovieTitle { get; set; } = string.Empty;

    public string Genre { get; set; } = string.Empty;

    public float Rating { get; set; }

    public float Popularity { get; set; }

    public float Score { get; set; }

    public float Relevance { get; set; }

    public bool GenreMatch { get; set; }
}
