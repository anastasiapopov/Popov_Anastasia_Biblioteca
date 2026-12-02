namespace Biblioteca.Models;

public record AuthorBook(int ID, string Title, string Genre, decimal Price, int Orders);

public record AuthorDetails(string FullName, List<AuthorBook> Books, int TotalOrders, decimal? AveragePrice);
