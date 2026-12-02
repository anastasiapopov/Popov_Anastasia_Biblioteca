using System.ComponentModel.DataAnnotations;

namespace Biblioteca.Models;

public class OrderForm
{
    public int OrderID { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Alege un cititor.")]
    public int CustomerID { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Alege o carte.")]
    public int BookID { get; set; }
    [DataType(DataType.Date)]
    public DateTime OrderDate { get; set; } = DateTime.Today;
}

public record OrderRow(int ID, string Customer, string Book, DateTime Date);
