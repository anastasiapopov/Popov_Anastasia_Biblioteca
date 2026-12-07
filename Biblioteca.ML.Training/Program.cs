using Biblioteca.Models;
using Microsoft.ML;

var ml = new MLContext(seed: 1);
var data = ml.Data.LoadFromTextFile<BookRating>(Path.Combine(AppContext.BaseDirectory, "book-ratings.csv"),
    hasHeader: true, separatorChar: ',');
var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);
var configurations = new[] { (5, 4), (20, 4), (20, 16), (50, 16), (50, 64) };
foreach (var (iterations, rank) in configurations)
{
    var tested = RecommendationTraining.Fit(ml, split.TrainSet, iterations, rank);
    var metrics = RecommendationTraining.Evaluate(ml, tested, split.TestSet);
    Console.WriteLine(FormattableString.Invariant($"iterations={iterations}, rank={rank}: RMSE={metrics.RootMeanSquaredError:0.000}, R²={metrics.RSquared:0.000}"));
}

var output = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "BookRecommender.zip"));
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
var model = RecommendationTraining.Fit(ml, data);
ml.Model.Save(model, data.Schema, output);
Console.WriteLine($"Model: {output}");
