using Biblioteca.Services;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Controllers;

public class RecommendationsController(RecommendationService recommendations) : Controller
{
    public async Task<IActionResult> Index(int userId = 5, CancellationToken ct = default)
    {
        if (userId < 1)
            return BadRequest();
        ViewData["UserId"] = userId;
        return View(await recommendations.RecommendAsync(userId, 5, ct));
    }
}
