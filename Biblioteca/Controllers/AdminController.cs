using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Rag;
using Biblioteca.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

public class AdminController(LibraryContext db, RecommenderTrainer trainer, DocumentIndex index) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Ratings"] = await db.Rating.CountAsync(ct);
        ViewData["ChunkMode"] = index.ChunkMode;
        ViewData["RegulationChunkCount"] = index.RegulationChunkCount;
        ViewData["AverageChunkLength"] = index.AverageChunkLength;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> ImportRatings(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            TempData["Msg"] = "Alege un fișier CSV.";
            return RedirectToAction(nameof(Index));
        }

        var validBooks = (await db.Book.Select(book => book.ID).ToListAsync(ct)).ToHashSet();
        var known = (await db.Rating.AsNoTracking().Select(r => new { r.ReaderId, r.BookID }).ToListAsync(ct))
            .Select(r => (r.ReaderId, r.BookID)).ToHashSet();
        var ratings = new List<Rating>();
        var invalid = 0;
        var duplicates = 0;
        using var reader = new StreamReader(file.OpenReadStream());
        var header = await reader.ReadLineAsync(ct);
        if (!string.Equals(header?.Trim(), "UserId,BookId,Rating", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Msg"] = "Fișierul trebuie să aibă coloanele UserId,BookId,Rating.";
            return RedirectToAction(nameof(Index));
        }

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            var parts = line.Split(',');
            if (string.IsNullOrWhiteSpace(line))
                continue;
            if (parts.Length != 3 || !int.TryParse(parts[0], out var user) || user < 1 ||
                !int.TryParse(parts[1], out var book) || !validBooks.Contains(book) ||
                !int.TryParse(parts[2], out var stars) || stars is < 1 or > 5)
            {
                invalid++;
                continue;
            }
            if (!known.Add((user, book)))
            {
                duplicates++;
                continue;
            }
            ratings.Add(new Rating { ReaderId = user, BookID = book, Stars = stars, CreatedAt = DateTime.UtcNow });
        }

        db.Rating.AddRange(ratings);
        await db.SaveChangesAsync(ct);
        TempData["Msg"] = $"Evaluări importate: {ratings.Count}. Duplicat: {duplicates}. Invalide: {invalid}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retrain(CancellationToken ct)
    {
        try
        {
            var (rmse, count) = await trainer.TrainAsync(ct);
            TempData["Msg"] = $"Model reantrenat pe {count} evaluări. RMSE = {rmse:0.00}.";
        }
        catch (InvalidOperationException error)
        {
            TempData["Msg"] = error.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
