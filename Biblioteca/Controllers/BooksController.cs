using Biblioteca.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Models;

namespace Biblioteca.Controllers;

public class BooksController(LibraryContext context, ILogger<BooksController> logger, IWebHostEnvironment environment) : Controller
{
    private readonly LibraryContext _context = context;

    // GET: BOOKS
    public async Task<IActionResult> Index(string? loading)
    {
        if (!environment.IsDevelopment() && loading is not null)
            return NotFound();
        var variant = loading?.ToUpperInvariant() ?? "D";
        if (variant is not ("A" or "B" or "C" or "D"))
            return BadRequest();
        logger.LogInformation("Loading experiment {Variant} started", variant);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var rows = await LoadRows(variant);
        logger.LogInformation("Loading experiment {Variant} finished: {Ms} ms", variant, sw.ElapsedMilliseconds);
        return View(rows);
    }

    private async Task<List<BookRow>> LoadRows(string variant)
    {
        var query = _context.Book.OrderBy(book => book.ID);
        if (variant == "D")
            return await query.AsNoTracking().Select(book => new BookRow(book.Title,
                book.Author == null ? "(gol)" : book.Author.FirstName + " " + book.Author.LastName,
                book.Orders.Count)).ToListAsync();

        var books = variant == "B"
            ? await query.Include(book => book.Author).Include(book => book.Orders).ToListAsync()
            : await query.ToListAsync();

        if (variant == "C")
            foreach (var book in books)
            {
                await _context.Entry(book).Reference(item => item.Author).LoadAsync();
                await _context.Entry(book).Collection(item => item.Orders).LoadAsync();
            }

        return books.Select(book => new BookRow(book.Title,
            book.Author?.LastName ?? "(gol)", book.Orders.Count)).ToList();
    }

    // GET: BOOKS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Book
            .Include(book => book.Genre).Include(book => book.Author)
            .FirstOrDefaultAsync(m => m.ID == id);
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // GET: BOOKS/Create
    public IActionResult Create()
    {
        PopulateChoices();
        return View();
    }

    // POST: BOOKS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,AuthorID,Year,Description,Price,GenreID")] Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Add(book);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        PopulateChoices(book.GenreID, book.AuthorID);
        return View(book);
    }

    // GET: BOOKS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Book.FindAsync(id);
        if (book == null)
        {
            return NotFound();
        }
        PopulateChoices(book.GenreID, book.AuthorID);
        return View(book);
    }

    // POST: BOOKS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("ID,Title,AuthorID,Year,Description,Price,GenreID")] Book book)
    {
        if (id != book.ID)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(book);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BookExists(book.ID))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        PopulateChoices(book.GenreID, book.AuthorID);
        return View(book);
    }

    // GET: BOOKS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Book
            .Include(book => book.Genre).Include(book => book.Author)
            .FirstOrDefaultAsync(m => m.ID == id);
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // POST: BOOKS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var book = await _context.Book.FindAsync(id);
        if (book != null)
        {
            _context.Book.Remove(book);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool BookExists(int? id)
    {
        return _context.Book.Any(e => e.ID == id);
    }

    private void PopulateChoices(int? genreId = null, int? authorId = null)
    {
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(genre => genre.Name),
            nameof(Genre.ID), nameof(Genre.Name), genreId);
        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(author => author.LastName).ThenBy(author => author.FirstName),
            nameof(Author.ID), nameof(Author.FullName), authorId);
    }
}
