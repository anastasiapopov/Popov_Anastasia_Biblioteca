using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;

namespace Biblioteca.Services;

public record RecommendationResult(int BookId, string Title, float Score, bool Fallback);

public enum FallbackRule { MostRatings = 1, HighestAverage, HighestAverageWithMinimum }

public class RecommendationService(LibraryContext db, PredictionEnginePool<BookRating, BookRatingPrediction> pool)
{
    public const int MinRatings = 8;
    public const string ModelName = "BookRecommender";

    public Task<List<RecommendationResult>> RecommendAsync(int readerId, int top, CancellationToken ct = default) =>
        RecommendAsync(readerId, top, FallbackRule.HighestAverageWithMinimum, ct);

    public async Task<List<RecommendationResult>> RecommendAsync(int readerId, int top, FallbackRule rule, CancellationToken ct = default)
    {
        var limit = Math.Clamp(top <= 0 ? 5 : top, 1, 20);
        var rated = await db.Rating.Where(r => r.ReaderId == readerId).Select(r => r.BookID).Distinct().ToListAsync(ct);
        if (rated.Count > 0)
        {
            var candidates = await db.Book.AsNoTracking().Where(book => !rated.Contains(book.ID))
                .Select(book => new { book.ID, book.Title }).ToListAsync(ct);
            var results = candidates.Select(book => new RecommendationResult(book.ID, book.Title,
                pool.Predict(ModelName, new BookRating { UserId = readerId, BookId = book.ID }).Score, false))
                .Where(book => float.IsFinite(book.Score)).OrderByDescending(book => book.Score).ThenBy(book => book.BookId)
                .Take(limit).ToList();
            if (results.Count > 0)
                return results;
        }

        var scores = db.Rating.AsNoTracking().Where(r => !rated.Contains(r.BookID))
            .GroupBy(r => new { r.BookID, r.Book.Title })
            .Select(g => new { g.Key.BookID, g.Key.Title, Count = g.Count(), Average = g.Average(r => r.Stars) });
        if (rule == FallbackRule.HighestAverageWithMinimum)
            scores = scores.Where(score => score.Count >= MinRatings);
        var sorted = rule == FallbackRule.MostRatings
            ? scores.OrderByDescending(score => score.Count).ThenByDescending(score => score.Average)
            : scores.OrderByDescending(score => score.Average).ThenByDescending(score => score.Count);
        var popular = await sorted.ThenBy(score => score.BookID).Take(limit).ToListAsync(ct);
        return popular.Select(score => new RecommendationResult(score.BookID, score.Title,
            rule == FallbackRule.MostRatings ? score.Count : (float)score.Average, true)).ToList();
    }
}
