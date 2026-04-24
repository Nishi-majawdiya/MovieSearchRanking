using Microsoft.ML.Data;

namespace MovieRankingSystem.Models;

public class PredictionOutput
{
    [ColumnName("Score")]
    public float Score { get; set; }
}
