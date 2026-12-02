using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Models;

public class PaginatedList<T> : List<T>
{
    private PaginatedList(IEnumerable<T> items, int pageIndex, int totalPages) : base(items)
    {
        PageIndex = pageIndex;
        TotalPages = totalPages;
    }

    public int PageIndex { get; }
    public int TotalPages { get; }
    public bool HasPreviousPage => PageIndex > 1;
    public bool HasNextPage => PageIndex < TotalPages;

    public static async Task<PaginatedList<T>> CreateAsync(IQueryable<T> query, int requestedPage, int pageSize)
    {
        var count = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(count / (double)pageSize);
        var page = Math.Clamp(requestedPage, 1, Math.Max(totalPages, 1));
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PaginatedList<T>(items, page, totalPages);
    }
}
