using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

public class GenresController(LibraryContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Genre.AsNoTracking().OrderBy(row => row.Name).ThenBy(row => row.ID).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Genre.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre input)
    {
        if (!ModelState.IsValid)
            return View(input);
        db.Genre.Add(input);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Genre.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("ID,Name")] Genre input)
    {
        if (id != input.ID)
            return NotFound();
        if (!ModelState.IsValid)
            return View(input);
        var item = await db.Genre.FindAsync(id);
        if (item is null)
            return NotFound();
        item.Name = input.Name;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Genre.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await db.Genre.FindAsync(id);
        if (item is null)
            return NotFound();
        if (await db.Genre.AnyAsync(row => row.ID == id && row.Books.Any()))
            return Conflict("Înregistrarea este folosită de alte date din catalog.");
        db.Genre.Remove(item);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
