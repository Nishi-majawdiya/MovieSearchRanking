namespace MovieRankingSystem.Models;

public class MovieRankingData
{
    public string MovieTitle { get; set; } = string.Empty;

    public string Genre { get; set; } = string.Empty;

    public string Query { get; set; } = string.Empty;

    public string GroupId { get; set; } = string.Empty;

    public float GenreMatch { get; set; }

    public float Rating { get; set; }

    public float Popularity { get; set; }

    public float Label { get; set; }
}
