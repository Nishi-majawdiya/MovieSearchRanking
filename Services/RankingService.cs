using System.Text.RegularExpressions;
using Microsoft.ML;
using Microsoft.ML.Trainers.LightGbm;
using MovieRankingSystem.Models;

namespace MovieRankingSystem.Services;

public class RankingService
{
    private readonly DataLoaderService _dataLoaderService;
    private readonly MLContext _mlContext = new(seed: 42);
    private readonly object _syncLock = new();

    private List<MovieData> _movies = new();
    private List<string> _trainingQueries = new();
    private List<ModelMetricViewModel> _globalMetrics = new();

    private ITransformer? _pointwiseModel;
    private ITransformer? _pairwiseModel;
    private ITransformer? _listwiseModel;
    private bool _initialized;

    public RankingService(DataLoaderService dataLoaderService)
    {
        _dataLoaderService = dataLoaderService;
    }

    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        lock (_syncLock)
        {
            if (_initialized)
            {
                return;
            }

            _movies = _dataLoaderService.LoadMovies();
            _trainingQueries = BuildTrainingQueries(_movies);

            TrainModels();
            _globalMetrics = BuildGlobalMetrics();
            _initialized = true;
        }
    }

    public SearchViewModel BuildSearchViewModel(string? query)
    {
        Initialize();

        var viewModel = new SearchViewModel
        {
            Query = query?.Trim() ?? string.Empty,
            DatasetPath = _dataLoaderService.DatasetPath,
            MovieCount = _movies.Count,
            TrainingQueryCount = _trainingQueries.Count,
            ModelMetrics = _globalMetrics
                .Select(metric => new ModelMetricViewModel
                {
                    ModelName = metric.ModelName,
                    Ndcg = metric.Ndcg,
                    Map = metric.Map,
                    Description = metric.Description
                })
                .ToList()
        };

        if (string.IsNullOrWhiteSpace(query))
        {
            viewModel.ValidationMessage = "Enter a search term such as action, drama, comedy, thriller, romance, or sci-fi.";
            return viewModel;
        }

        var normalizedQuery = NormalizeQuery(query);
        viewModel.RankedResults = ScoreMovies(normalizedQuery, ModelKind.Listwise, 12);
        viewModel.PointwisePreview = ScoreMovies(normalizedQuery, ModelKind.Pointwise, 5);
        viewModel.PairwisePreview = ScoreMovies(normalizedQuery, ModelKind.Pairwise, 5);
        viewModel.ListwisePreview = ScoreMovies(normalizedQuery, ModelKind.Listwise, 5);

        return viewModel;
    }

    public CompareViewModel BuildCompareViewModel(string? query)
    {
        Initialize();

        var effectiveQuery = string.IsNullOrWhiteSpace(query) ? "action" : NormalizeQuery(query);
        var baselineResults = GetBaselineResults(effectiveQuery, 10);
        var rankedResults = ScoreMovies(effectiveQuery, ModelKind.Listwise, 10);
        var baselineMetrics = EvaluateRanking(baselineResults);
        var rankedMetrics = EvaluateRanking(rankedResults);

        return new CompareViewModel
        {
            Query = effectiveQuery,
            Notice = string.IsNullOrWhiteSpace(query)
                ? "Search query was empty, so the comparison page is showing a demo search for \"action\"."
                : string.Empty,
            BaselineResults = baselineResults,
            RankedResults = rankedResults,
            BaselineNdcg = baselineMetrics.Ndcg,
            BaselineMap = baselineMetrics.Map,
            RankedNdcg = rankedMetrics.Ndcg,
            RankedMap = rankedMetrics.Map
        };
    }

    private void TrainModels()
    {
        var pointwiseTrainingData = _mlContext.Data.LoadFromEnumerable(
            BuildTrainingRows((movie, query) => BuildPointwiseLabel(movie, query)));

        var pairwiseTrainingData = _mlContext.Data.LoadFromEnumerable(
            BuildTrainingRows((movie, query) => BuildPairwiseLabel(movie, query)));

        var listwiseTrainingData = _mlContext.Data.LoadFromEnumerable(
            BuildTrainingRows((movie, query) => BuildListwiseLabel(movie, query)));

        var pointwisePipeline = _mlContext.Transforms.Concatenate(
                "Features",
                nameof(MovieRankingData.GenreMatch),
                nameof(MovieRankingData.Rating),
                nameof(MovieRankingData.Popularity))
            .Append(_mlContext.Regression.Trainers.LightGbm(new LightGbmRegressionTrainer.Options
            {
                LabelColumnName = nameof(MovieRankingData.Label),
                FeatureColumnName = "Features",
                NumberOfIterations = 120,
                LearningRate = 0.08
            }));

        var pairwisePipeline = _mlContext.Transforms.Conversion.MapValueToKey(
                outputColumnName: "QueryGroupKey",
                inputColumnName: nameof(MovieRankingData.GroupId))
            .Append(_mlContext.Transforms.Concatenate(
                "Features",
                nameof(MovieRankingData.GenreMatch),
                nameof(MovieRankingData.Rating),
                nameof(MovieRankingData.Popularity)))
            .Append(_mlContext.Ranking.Trainers.LightGbm(new LightGbmRankingTrainer.Options
            {
                LabelColumnName = nameof(MovieRankingData.Label),
                FeatureColumnName = "Features",
                RowGroupColumnName = "QueryGroupKey",
                NumberOfIterations = 100,
                LearningRate = 0.08
            }));

        var listwisePipeline = _mlContext.Transforms.Conversion.MapValueToKey(
                outputColumnName: "QueryGroupKey",
                inputColumnName: nameof(MovieRankingData.GroupId))
            .Append(_mlContext.Transforms.Concatenate(
                "Features",
                nameof(MovieRankingData.GenreMatch),
                nameof(MovieRankingData.Rating),
                nameof(MovieRankingData.Popularity)))
            .Append(_mlContext.Ranking.Trainers.LightGbm(new LightGbmRankingTrainer.Options
            {
                LabelColumnName = nameof(MovieRankingData.Label),
                FeatureColumnName = "Features",
                RowGroupColumnName = "QueryGroupKey",
                NumberOfIterations = 150,
                LearningRate = 0.07,
                MinimumExampleCountPerLeaf = 2
            }));

        _pointwiseModel = pointwisePipeline.Fit(pointwiseTrainingData);
        _pairwiseModel = pairwisePipeline.Fit(pairwiseTrainingData);
        _listwiseModel = listwisePipeline.Fit(listwiseTrainingData);
    }

    private List<MovieRankingData> BuildTrainingRows(Func<MovieData, string, float> labelBuilder)
    {
        var rows = new List<MovieRankingData>();

        foreach (var query in _trainingQueries)
        {
            foreach (var movie in _movies)
            {
                rows.Add(new MovieRankingData
                {
                    MovieTitle = movie.MovieTitle,
                    Genre = movie.Genre,
                    Query = query,
                    GroupId = query,
                    GenreMatch = IsGenreMatch(movie.Genre, query) ? 1f : 0f,
                    Rating = movie.Rating,
                    Popularity = movie.Popularity,
                    Label = labelBuilder(movie, query)
                });
            }
        }

        return rows;
    }

    private List<MovieResultViewModel> ScoreMovies(string query, ModelKind modelKind, int take)
    {
        var inputs = _movies.Select(movie => new MovieRankingData
        {
            MovieTitle = movie.MovieTitle,
            Genre = movie.Genre,
            Query = query,
            GroupId = query,
            GenreMatch = IsGenreMatch(movie.Genre, query) ? 1f : 0f,
            Rating = movie.Rating,
            Popularity = movie.Popularity,
            Label = BuildListwiseLabel(movie, query)
        }).ToList();

        var model = modelKind switch
        {
            ModelKind.Pointwise => _pointwiseModel,
            ModelKind.Pairwise => _pairwiseModel,
            _ => _listwiseModel
        };

        if (model is null)
        {
            return new List<MovieResultViewModel>();
        }

        var predictionData = _mlContext.Data.LoadFromEnumerable(inputs);
        var transformedData = model.Transform(predictionData);
        var scores = _mlContext.Data
            .CreateEnumerable<PredictionOutput>(transformedData, reuseRowObject: false)
            .Select(item => item.Score)
            .ToList();

        return inputs
            .Zip(scores, (input, score) => new MovieResultViewModel
            {
                MovieTitle = input.MovieTitle,
                Genre = input.Genre,
                Rating = input.Rating,
                Popularity = input.Popularity,
                Score = score,
                Relevance = BuildListwiseLabel(new MovieData
                {
                    MovieTitle = input.MovieTitle,
                    Genre = input.Genre,
                    Rating = input.Rating,
                    Popularity = input.Popularity
                }, query),
                GenreMatch = input.GenreMatch > 0
            })
            .OrderByDescending(movie => movie.Score)
            .ThenByDescending(movie => movie.Rating)
            .ThenByDescending(movie => movie.Popularity)
            .Take(take)
            .ToList();
    }

    private List<MovieResultViewModel> GetBaselineResults(string query, int take)
    {
        return _movies
            .Select(movie => new MovieResultViewModel
            {
                MovieTitle = movie.MovieTitle,
                Genre = movie.Genre,
                Rating = movie.Rating,
                Popularity = movie.Popularity,
                Score = movie.Rating,
                Relevance = BuildListwiseLabel(movie, query),
                GenreMatch = IsGenreMatch(movie.Genre, query)
            })
            .OrderByDescending(movie => movie.Score)
            .ThenByDescending(movie => movie.Popularity)
            .Take(take)
            .ToList();
    }

    private List<ModelMetricViewModel> BuildGlobalMetrics()
    {
        return new List<ModelMetricViewModel>
        {
            BuildMetric("Pointwise Regression", "Independent relevance prediction per movie.", query => ScoreMovies(query, ModelKind.Pointwise, _movies.Count)),
            BuildMetric("Pairwise Ranking", "Learns relative order using LightGBM ranking groups.", query => ScoreMovies(query, ModelKind.Pairwise, _movies.Count)),
            BuildMetric("Listwise Ranking", "Optimizes full query groups and is used for the final ranked output.", query => ScoreMovies(query, ModelKind.Listwise, _movies.Count))
        };
    }

    private ModelMetricViewModel BuildMetric(string modelName, string description, Func<string, List<MovieResultViewModel>> scorer)
    {
        var metrics = _trainingQueries
            .Select(query => EvaluateRanking(scorer(query)))
            .ToList();

        return new ModelMetricViewModel
        {
            ModelName = modelName,
            Description = description,
            Ndcg = metrics.Count == 0 ? 0f : (float)metrics.Average(metric => metric.Ndcg),
            Map = metrics.Count == 0 ? 0f : (float)metrics.Average(metric => metric.Map)
        };
    }

    private static (float Ndcg, float Map) EvaluateRanking(List<MovieResultViewModel> rankedResults)
    {
        if (rankedResults.Count == 0)
        {
            return (0f, 0f);
        }

        var dcg = 0d;
        for (var index = 0; index < rankedResults.Count; index++)
        {
            var relevance = rankedResults[index].Relevance;
            dcg += (Math.Pow(2, relevance) - 1d) / Math.Log(index + 2, 2);
        }

        var idealResults = rankedResults
            .OrderByDescending(movie => movie.Relevance)
            .ThenByDescending(movie => movie.Rating)
            .ToList();

        var idcg = 0d;
        for (var index = 0; index < idealResults.Count; index++)
        {
            var relevance = idealResults[index].Relevance;
            idcg += (Math.Pow(2, relevance) - 1d) / Math.Log(index + 2, 2);
        }

        var totalRelevant = rankedResults.Count(movie => movie.GenreMatch);
        var relevantSeen = 0;
        var precisionAccumulator = 0d;

        for (var index = 0; index < rankedResults.Count; index++)
        {
            if (!rankedResults[index].GenreMatch)
            {
                continue;
            }

            relevantSeen++;
            precisionAccumulator += relevantSeen / (double)(index + 1);
        }

        var ndcg = idcg == 0 ? 0f : (float)(dcg / idcg);
        var map = totalRelevant == 0 ? 0f : (float)(precisionAccumulator / totalRelevant);

        return (ndcg, map);
    }

    private static float BuildPointwiseLabel(MovieData movie, string query)
    {
        var baseRelevance = ConvertRatingToRelevance(movie.Rating);
        return IsGenreMatch(movie.Genre, query) ? MathF.Min(baseRelevance + 1f, 4f) : baseRelevance;
    }

    private static float BuildPairwiseLabel(MovieData movie, string query)
    {
        var baseRelevance = ConvertRatingToRelevance(movie.Rating);
        return IsGenreMatch(movie.Genre, query) ? MathF.Min(baseRelevance + 1f, 4f) : baseRelevance;
    }

    private static float BuildListwiseLabel(MovieData movie, string query)
    {
        var baseRelevance = ConvertRatingToRelevance(movie.Rating);
        return IsGenreMatch(movie.Genre, query) ? MathF.Min(baseRelevance + 2f, 5f) : baseRelevance;
    }

    private static float ConvertRatingToRelevance(float rating)
    {
        var normalizedRating = MathF.Round(rating, MidpointRounding.AwayFromZero);

        return normalizedRating switch
        {
            >= 5f => 3f,
            >= 3f => 2f,
            _ => 1f
        };
    }

    private static List<string> BuildTrainingQueries(IEnumerable<MovieData> movies)
    {
        var seededQueries = new[]
        {
            "action", "adventure", "animation", "comedy", "crime", "drama", "family", "fantasy",
            "mystery", "romance", "sci-fi", "science fiction", "sports", "thriller"
        };

        var datasetQueries = movies
            .SelectMany(movie => Regex.Split(movie.Genre, @"[^A-Za-z0-9]+"))
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .Select(token => token.Trim().ToLowerInvariant());

        return seededQueries
            .Concat(datasetQueries)
            .Distinct()
            .OrderBy(query => query)
            .ToList();
    }

    private static string NormalizeQuery(string query)
    {
        return query.Trim().ToLowerInvariant();
    }

    private static bool IsGenreMatch(string genre, string query)
    {
        var normalizedGenre = Canonicalize(genre);
        var normalizedQuery = Canonicalize(query);

        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            return false;
        }

        if (normalizedGenre.Contains(normalizedQuery, StringComparison.Ordinal))
        {
            return true;
        }

        var queryTokens = normalizedQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return queryTokens.All(token => normalizedGenre.Contains(token, StringComparison.Ordinal));
    }

    private static string Canonicalize(string value)
    {
        var normalized = value.ToLowerInvariant()
            .Replace("science fiction", "sci fi", StringComparison.Ordinal)
            .Replace("sci-fi", "sci fi", StringComparison.Ordinal)
            .Replace("&", " and ", StringComparison.Ordinal);

        return Regex.Replace(normalized, @"[^a-z0-9]+", " ").Trim();
    }

    private enum ModelKind
    {
        Pointwise,
        Pairwise,
        Listwise
    }
}
