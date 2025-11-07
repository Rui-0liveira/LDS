namespace API.Models;

/// <summary>
/// Order item model
/// </summary>
public class OrderItem
{
    /// <summary>
    /// Order identifier
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Associated Order
    /// </summary>
    public Order Order { get; set; } = null!;

    /// <summary>
    /// Product identifier
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Associated Product
    /// </summary>
    public Product Product { get; set; } = null!;

    /// <summary>
    /// Quantity of the product in the order
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Line total amount for this order item
    /// </summary>
    public float LineTotal { get; set; }
}
