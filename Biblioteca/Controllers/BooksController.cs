using Biblioteca.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;
using Biblioteca.Models;

namespace Biblioteca.Controllers;

public class BooksController(LibraryContext context, ILogger<BooksController> logger, IWebHostEnvironment environment) : Controller
{
    private readonly LibraryContext _context = context;

    public record SuggestGenreRequest(string Description);

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult SuggestGenre([FromBody] SuggestGenreRequest? request,
        [FromServices] PredictionEnginePool<BookText, GenrePrediction> pool)
    {
        if (string.IsNullOrWhiteSpace(request?.Description) || request.Description.Length > 8000)
            return BadRequest("Descrierea trebuie să aibă între 1 și 8.000 de caractere.");
        var prediction = pool.Predict("GenreClassifier", new BookText { Description = request.Description });
        return Json(new { genre = prediction.Genre, confidence = prediction.Score.Max() });
    }

    // GET: BOOKS
    public async Task<IActionResult> Index(string? sortOrder, string? searchString, string? currentFilter,
        int? pageNumber, int? authorId, string? loading)
    {
        if (loading is not null)
            return await LoadingExperiment(loading);

        if (searchString is not null)
            pageNumber = 1;
        else
            searchString = currentFilter;

        ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
        ViewData["PriceSortParm"] = sortOrder is null or "price_desc" ? "price" : "price_desc";
        ViewData["AuthorSortParm"] = sortOrder == "author" ? "author_desc" : "author";
        ViewData["CurrentSort"] = sortOrder;
        ViewData["CurrentFilter"] = searchString;
        ViewData["CurrentAuthor"] = authorId;
        ViewData["Authors"] = await AuthorChoices(authorId);

        var books = _context.Book.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchString))
            books = books.Where(book => book.Title.Contains(searchString));
        if (authorId is int selectedAuthor)
            books = books.Where(book => book.AuthorID == selectedAuthor);

        var sorted = sortOrder switch
        {
            "title" => books.OrderBy(book => book.Title),
            "title_desc" => books.OrderByDescending(book => book.Title),
            "price" => books.OrderBy(book => book.Price),
            "author" => books.OrderBy(book => book.Author == null ? "" : book.Author.LastName)
                .ThenBy(book => book.Author == null ? "" : book.Author.FirstName),
            "author_desc" => books.OrderByDescending(book => book.Author == null ? "" : book.Author.LastName)
                .ThenByDescending(book => book.Author == null ? "" : book.Author.FirstName),
            _ => books.OrderByDescending(book => book.Price)
        };

        var rows = sorted.ThenBy(book => book.ID).Select(book => new BookListItem(book.ID, book.Title,
            book.Author == null ? "" : book.Author.FirstName + " " + book.Author.LastName,
            book.Genre == null ? "" : book.Genre.Name, book.Price, book.Orders.Count));
        const int pageSize = 9;
        return View(await PaginatedList<BookListItem>.CreateAsync(rows, pageNumber ?? 1, pageSize));
    }

    private async Task<IActionResult> LoadingExperiment(string loading)
    {
        if (!environment.IsDevelopment())
            return NotFound();
        var variant = loading.ToUpperInvariant();
        if (variant is not ("A" or "B" or "C" or "D"))
            return BadRequest();
        logger.LogInformation("Loading experiment {Variant} started", variant);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var rows = await LoadRows(variant);
        logger.LogInformation("Loading experiment {Variant} finished: {Ms} ms", variant, sw.ElapsedMilliseconds);
        return View("LoadingExperiment", rows);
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
            .Include(book => book.Genre)
            .Include(book => book.Author)
            .Include(book => book.Orders).ThenInclude(order => order.Customer)
            .AsNoTracking()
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
        return View(new BookEditViewModel
        {
            ID = book.ID, Title = book.Title, Price = book.Price,
            AuthorID = book.AuthorID, GenreID = book.GenreID
        });
    }

    // POST: BOOKS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookEditViewModel model)
    {
        if (id != model.ID)
            return NotFound();
        if (!ModelState.IsValid)
        {
            PopulateChoices(model.GenreID, model.AuthorID);
            return View(model);
        }
        var book = await _context.Book.FindAsync(id);
        if (book is null)
            return NotFound();

        book.Title = model.Title;
        book.Price = model.Price;
        book.AuthorID = model.AuthorID;
        book.GenreID = model.GenreID;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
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

    private void PopulateChoices(int? genreId = null, int? authorId = null)
    {
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(genre => genre.Name),
            nameof(Genre.ID), nameof(Genre.Name), genreId);
        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(author => author.LastName).ThenBy(author => author.FirstName),
            nameof(Author.ID), nameof(Author.FullName), authorId);
    }

    private async Task<SelectList> AuthorChoices(int? authorId) => new(
        await _context.Author.AsNoTracking().OrderBy(author => author.LastName).ThenBy(author => author.FirstName).ToListAsync(),
        nameof(Author.ID), nameof(Author.FullName), authorId);
}
