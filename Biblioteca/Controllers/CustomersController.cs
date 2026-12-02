using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

public class CustomersController(LibraryContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Customer.AsNoTracking().OrderBy(row => row.Name).ThenBy(row => row.CustomerID).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Customer.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Adress,BirthDate")] Customer input)
    {
        if (!ModelState.IsValid)
            return View(input);
        db.Customer.Add(input);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Customer.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("CustomerID,Name,Adress,BirthDate")] Customer input)
    {
        if (id != input.CustomerID)
            return NotFound();
        if (!ModelState.IsValid)
            return View(input);
        var item = await db.Customer.FindAsync(id);
        if (item is null)
            return NotFound();
        item.Name = input.Name;
        item.Adress = input.Adress;
        item.BirthDate = input.BirthDate;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Customer.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await db.Customer.FindAsync(id);
        if (item is null)
            return NotFound();
        if (await db.Customer.AnyAsync(row => row.CustomerID == id && row.Orders.Any()))
            return Conflict("Înregistrarea este folosită de alte date din catalog.");
        db.Customer.Remove(item);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
