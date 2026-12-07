using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;

namespace Biblioteca.Services;

public class RecommenderTrainer(LibraryContext db, IWebHostEnvironment environment)
{
    private static readonly SemaphoreSlim TrainingLock = new(1, 1);

    public async Task<(double Rmse, int Count)> TrainAsync(CancellationToken ct)
    {
        await TrainingLock.WaitAsync(ct);
        try
        {
            var ratings = await db.Rating.AsNoTracking().OrderBy(r => r.ID)
                .Select(r => new BookRating { UserId = r.ReaderId, BookId = r.BookID, Rating = r.Stars }).ToListAsync(ct);
            if (ratings.Select(r => r.UserId).Distinct().Take(2).Count() < 2 ||
                ratings.Select(r => r.BookId).Distinct().Take(2).Count() < 2 || ratings.Count < 20)
                throw new InvalidOperationException("Importă cel puțin 20 de evaluări de la cititori diferiți pentru cărți diferite.");

            var ml = new MLContext(seed: 1);
            var data = ml.Data.LoadFromEnumerable(ratings);
            var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);
            var evaluated = RecommendationTraining.Fit(ml, split.TrainSet);
            var test = ml.Data.FilterRowsByMissingValues(evaluated.Transform(split.TestSet), "Score");
            if (!ml.Data.CreateEnumerable<BookRatingPrediction>(test, reuseRowObject: false).Any())
                throw new InvalidOperationException("Setul de test nu conține perechi pentru care modelul poate prezice un scor.");
            var metrics = ml.Regression.Evaluate(test);

            var path = Path.Combine(environment.ContentRootPath, "MLModels", "BookRecommender.zip");
            var next = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            try
            {
                ml.Model.Save(RecommendationTraining.Fit(ml, data), data.Schema, next);
                File.Move(next, path, overwrite: true);
            }
            finally { File.Delete(next); }
            return (metrics.RootMeanSquaredError, ratings.Count);
        }
        finally { TrainingLock.Release(); }
    }
}
