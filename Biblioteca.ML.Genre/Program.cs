using Biblioteca.Models;
using Microsoft.ML;

var ml = new MLContext(seed: 1);
var data = ml.Data.LoadFromTextFile<BookText>(Path.Combine(AppContext.BaseDirectory, "book-descriptions.csv"),
    hasHeader: true, separatorChar: ',', allowQuoting: true);
var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);

IEstimator<ITransformer> Pipeline(bool lbfgs = false, bool featurize = true)
{
    IEstimator<ITransformer> pipeline = ml.Transforms.Conversion.MapValueToKey("Label", nameof(BookText.Genre));
    if (featurize)
        pipeline = pipeline.Append(ml.Transforms.Text.FeaturizeText("Features", nameof(BookText.Description)));
    pipeline = lbfgs
        ? pipeline.Append(ml.MulticlassClassification.Trainers.LbfgsMaximumEntropy("Label", "Features"))
        : pipeline.Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features"));
    return pipeline.Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));
}

void Evaluate(string name, ITransformer model, IDataView test, bool confusion = false)
{
    var metrics = ml.MulticlassClassification.Evaluate(model.Transform(test));
    Console.WriteLine(FormattableString.Invariant($"{name}: Micro={metrics.MicroAccuracy:P1}, Macro={metrics.MacroAccuracy:P1}"));
    if (confusion)
        Console.WriteLine(metrics.ConfusionMatrix.GetFormattedConfusionTable());
}

var baseline = Pipeline().Fit(split.TrainSet);
Evaluate("E1", baseline, split.TestSet, confusion: true);
Evaluate("E2", Pipeline(lbfgs: true).Fit(split.TrainSet), split.TestSet);
try { _ = Pipeline(featurize: false).Fit(split.TrainSet); }
catch (ArgumentException error) { Console.WriteLine($"E3: {error.Message}"); }
var small = ml.Data.TrainTestSplit(data, testFraction: 0.9);
Evaluate("E4", Pipeline().Fit(small.TrainSet), small.TestSet);
Evaluate("E5", baseline, split.TrainSet);

var output = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "GenreClassifier.zip"));
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
ml.Model.Save(Pipeline().Fit(data), data.Schema, output);
Console.WriteLine($"Model: {output}");
