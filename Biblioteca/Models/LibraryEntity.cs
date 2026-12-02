namespace Biblioteca.Models;

public class Author
{
    public int ID { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string FullName => $"{FirstName} {LastName}";
    public ICollection<Book> Books { get; set; } = [];
}

public class Publisher
{
    public int ID { get; set; }
    public string Name { get; set; } = "";
    public ICollection<Book> Books { get; set; } = [];
}

public class Customer
{
    public int CustomerID { get; set; }
    public string Name { get; set; } = "";
    public string Adress { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public ICollection<Order> Orders { get; set; } = [];
}

public class Order
{
    public int OrderID { get; set; }
    public int CustomerID { get; set; }
    public int BookID { get; set; }
    public DateTime OrderDate { get; set; }
    public Customer Customer { get; set; } = null!;
    public Book Book { get; set; } = null!;
}
