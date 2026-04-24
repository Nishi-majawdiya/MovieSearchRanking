using MovieRankingSystem.Models;
using OfficeOpenXml;

namespace MovieRankingSystem.Services;

public class DataLoaderService
{
    private readonly IWebHostEnvironment _environment;

    public DataLoaderService(IWebHostEnvironment environment)
    {
        _environment = environment;
        DatasetPath = Path.Combine(_environment.ContentRootPath, "Data", "Movies Sample.xlsx");
    }

    public string DatasetPath { get; }

    public List<MovieData> LoadMovies()
    {
        EnsureSampleDatasetExists();

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage(new FileInfo(DatasetPath));
        var worksheet = package.Workbook.Worksheets.First();
        var movies = new List<MovieData>();

        for (var row = 2; row <= worksheet.Dimension.End.Row; row++)
        {
            var title = worksheet.Cells[row, 1].GetValue<string>()?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            movies.Add(new MovieData
            {
                MovieTitle = title,
                Genre = worksheet.Cells[row, 2].GetValue<string>()?.Trim() ?? "Unknown",
                Rating = worksheet.Cells[row, 3].GetValue<float>(),
                Popularity = worksheet.Cells[row, 4].GetValue<float>()
            });
        }

        return movies;
    }

    private void EnsureSampleDatasetExists()
    {
        var directory = Path.GetDirectoryName(DatasetPath);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(DatasetPath))
        {
            return;
        }

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Movies");

        worksheet.Cells[1, 1].Value = "MovieTitle";
        worksheet.Cells[1, 2].Value = "Genre";
        worksheet.Cells[1, 3].Value = "Rating";
        worksheet.Cells[1, 4].Value = "Popularity";

        var sampleMovies = GetSampleMovies();

        for (var index = 0; index < sampleMovies.Count; index++)
        {
            var row = index + 2;
            worksheet.Cells[row, 1].Value = sampleMovies[index].MovieTitle;
            worksheet.Cells[row, 2].Value = sampleMovies[index].Genre;
            worksheet.Cells[row, 3].Value = sampleMovies[index].Rating;
            worksheet.Cells[row, 4].Value = sampleMovies[index].Popularity;
        }

        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
        package.SaveAs(new FileInfo(DatasetPath));
    }

    private static List<MovieData> GetSampleMovies()
    {
        return new List<MovieData>
        {
            new() { MovieTitle = "Sky Strike", Genre = "Action, Thriller", Rating = 5.0f, Popularity = 95f },
            new() { MovieTitle = "Urban Chase", Genre = "Action, Crime", Rating = 4.5f, Popularity = 88f },
            new() { MovieTitle = "Battle Horizon", Genre = "Action, Adventure", Rating = 5.0f, Popularity = 98f },
            new() { MovieTitle = "Galaxy Patrol", Genre = "Sci-Fi, Action", Rating = 4.6f, Popularity = 92f },
            new() { MovieTitle = "Hidden Cipher", Genre = "Thriller, Mystery", Rating = 4.1f, Popularity = 81f },
            new() { MovieTitle = "Laugh Track", Genre = "Comedy", Rating = 3.8f, Popularity = 73f },
            new() { MovieTitle = "Family Circus", Genre = "Comedy, Family", Rating = 3.6f, Popularity = 69f },
            new() { MovieTitle = "Love in Verona", Genre = "Romance, Drama", Rating = 4.0f, Popularity = 76f },
            new() { MovieTitle = "Broken Melody", Genre = "Drama", Rating = 5.0f, Popularity = 79f },
            new() { MovieTitle = "Quiet Harbor", Genre = "Drama, Romance", Rating = 4.2f, Popularity = 71f },
            new() { MovieTitle = "Pixel Kingdom", Genre = "Animation, Family", Rating = 4.4f, Popularity = 84f },
            new() { MovieTitle = "Jungle Quest", Genre = "Adventure, Family", Rating = 4.3f, Popularity = 86f },
            new() { MovieTitle = "Midnight Verdict", Genre = "Crime, Drama", Rating = 4.1f, Popularity = 77f },
            new() { MovieTitle = "Neon Orbit", Genre = "Sci-Fi, Thriller", Rating = 4.5f, Popularity = 90f },
            new() { MovieTitle = "Magic Vale", Genre = "Fantasy, Adventure", Rating = 3.9f, Popularity = 75f },
            new() { MovieTitle = "Dragon Realm", Genre = "Fantasy, Action", Rating = 4.2f, Popularity = 83f },
            new() { MovieTitle = "Campus LOL", Genre = "Comedy, Romance", Rating = 3.4f, Popularity = 65f },
            new() { MovieTitle = "Silent Witness", Genre = "Mystery, Crime", Rating = 4.3f, Popularity = 80f },
            new() { MovieTitle = "Ocean Hearts", Genre = "Romance", Rating = 3.5f, Popularity = 68f },
            new() { MovieTitle = "Rocket Summer", Genre = "Sci-Fi, Comedy", Rating = 3.7f, Popularity = 74f },
            new() { MovieTitle = "Final Whistle", Genre = "Sports, Drama", Rating = 3.9f, Popularity = 70f },
            new() { MovieTitle = "Code Phantom", Genre = "Thriller, Action", Rating = 4.4f, Popularity = 87f },
            new() { MovieTitle = "Moonlit Manor", Genre = "Mystery, Romance", Rating = 3.3f, Popularity = 62f },
            new() { MovieTitle = "Tiny Explorers", Genre = "Animation, Adventure", Rating = 4.1f, Popularity = 78f }
        };
    }
}
