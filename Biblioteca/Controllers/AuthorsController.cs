using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

public class AuthorsController(LibraryContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Author.AsNoTracking().OrderBy(row => row.FirstName).ThenBy(row => row.ID).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Author.AsNoTracking().Where(author => author.ID == id)
            .Select(author => new AuthorDetails(
                author.FirstName + " " + author.LastName,
                author.Books.OrderBy(book => book.Title).ThenBy(book => book.ID)
                    .Select(book => new AuthorBook(book.ID, book.Title,
                        book.Genre == null ? "" : book.Genre.Name, book.Price, book.Orders.Count)).ToList(),
                author.Books.SelectMany(book => book.Orders).Count(),
                author.Books.Average(book => (decimal?)book.Price)))
            .SingleOrDefaultAsync();
        return item is null ? NotFound() : View(item);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FirstName,LastName")] Author input)
    {
        if (!ModelState.IsValid)
            return View(input);
        db.Author.Add(input);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Author.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("ID,FirstName,LastName")] Author input)
    {
        if (id != input.ID)
            return NotFound();
        if (!ModelState.IsValid)
            return View(input);
        var item = await db.Author.FindAsync(id);
        if (item is null)
            return NotFound();
        item.FirstName = input.FirstName;
        item.LastName = input.LastName;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Author.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await db.Author.FindAsync(id);
        if (item is null)
            return NotFound();
        if (await db.Author.AnyAsync(row => row.ID == id && row.Books.Any()))
            return Conflict("Înregistrarea este folosită de alte date din catalog.");
        db.Author.Remove(item);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
