using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Controllers;

public class OrdersController(LibraryContext db) : Controller
{
    private IQueryable<OrderRow> Rows(IQueryable<Order> source) => source.AsNoTracking().Select(order =>
        new OrderRow(order.OrderID, order.Customer.Name, order.Book.Title, order.OrderDate));

    public async Task<IActionResult> Index(int? customerId)
    {
        var orders = db.Order.AsQueryable();
        if (customerId is int selected)
            orders = orders.Where(order => order.CustomerID == selected);
        ViewData["Customers"] = await Customers(customerId);
        return View(await Rows(orders.OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.OrderID)).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var row = await Rows(db.Order.Where(order => order.OrderID == id)).SingleOrDefaultAsync();
        return row is null ? NotFound() : View(row);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new OrderForm();
        await Options(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderForm form)
    {
        if (!await IsValid(form))
        {
            await Options(form);
            return View(form);
        }
        db.Order.Add(new Order { CustomerID = form.CustomerID, BookID = form.BookID, OrderDate = form.OrderDate.Date });
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var order = await db.Order.FindAsync(id);
        if (order is null)
            return NotFound();
        var form = new OrderForm { OrderID = id, CustomerID = order.CustomerID, BookID = order.BookID, OrderDate = order.OrderDate };
        await Options(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OrderForm form)
    {
        if (id != form.OrderID)
            return NotFound();
        var order = await db.Order.FindAsync(id);
        if (order is null)
            return NotFound();
        if (!await IsValid(form))
        {
            await Options(form);
            return View(form);
        }
        order.CustomerID = form.CustomerID;
        order.BookID = form.BookID;
        order.OrderDate = form.OrderDate.Date;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var row = await Rows(db.Order.Where(order => order.OrderID == id)).SingleOrDefaultAsync();
        return row is null ? NotFound() : View(row);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var order = await db.Order.FindAsync(id);
        if (order is null)
            return NotFound();
        db.Order.Remove(order);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<SelectList> Customers(int? selected) => new(
        await db.Customer.AsNoTracking().OrderBy(customer => customer.Name).ToListAsync(),
        nameof(Customer.CustomerID), nameof(Customer.Name), selected);

    private async Task Options(OrderForm form)
    {
        ViewData["Customers"] = await Customers(form.CustomerID);
        ViewData["Books"] = new SelectList(await db.Book.AsNoTracking().OrderBy(book => book.Title).ToListAsync(),
            nameof(Book.ID), nameof(Book.Title), form.BookID);
    }

    private async Task<bool> IsValid(OrderForm form)
    {
        if (!ModelState.IsValid)
            return false;
        if (!await db.Customer.AnyAsync(customer => customer.CustomerID == form.CustomerID))
            ModelState.AddModelError(nameof(form.CustomerID), "Cititorul nu există.");
        if (!await db.Book.AnyAsync(book => book.ID == form.BookID))
            ModelState.AddModelError(nameof(form.BookID), "Cartea nu există.");
        return ModelState.IsValid;
    }
}
