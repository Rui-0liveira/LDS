// API/Models/OrderItem.cs
namespace API.Models;

public class OrderItem
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
    public float LineTotal { get; set; }
}
