using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace Biblioteca.Models;

public static class RecommendationTraining
{
    public static ITransformer Fit(MLContext ml, IDataView data, int iterations = 20, int rank = 16)
    {
        var options = new MatrixFactorizationTrainer.Options
        {
            MatrixColumnIndexColumnName = "UserKey",
            MatrixRowIndexColumnName = "BookKey",
            LabelColumnName = "Label",
            NumberOfIterations = iterations,
            ApproximationRank = rank
        };
        return ml.Transforms.Conversion.MapValueToKey("UserKey", nameof(BookRating.UserId))
            .Append(ml.Transforms.Conversion.MapValueToKey("BookKey", nameof(BookRating.BookId)))
            .Append(ml.Recommendation().Trainers.MatrixFactorization(options)).Fit(data);
    }

    public static RegressionMetrics Evaluate(MLContext ml, ITransformer model, IDataView test) =>
        ml.Regression.Evaluate(ml.Data.FilterRowsByMissingValues(model.Transform(test), "Score"));
}
