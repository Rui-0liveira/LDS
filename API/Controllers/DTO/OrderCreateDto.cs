namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for an item in an order.
/// </summary>
public class OrderItemDto
{
    /// <summary>
    /// The unique identifier of the product.
    /// </summary>
    [Required(ErrorMessage = "ProductId is required.")]
    public Guid ProductId { get; set; }

    /// <summary>
    /// The quantity of the product ordered.
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }
}

/// <summary>
/// Data Transfer Object for creating a new order.
/// </summary>
public class OrderCreateDto
{
    /// <summary>
    /// The unique identifier of the client placing the order.
    /// </summary>
    [Required(ErrorMessage = "ClientId is required.")]
    public Guid ClientId { get; set; }

    /// <summary>
    /// The unique identifier of the event for which the order is placed.
    /// </summary>
    [Required(ErrorMessage = "EventId is required.")]
    public Guid EventId { get; set; }

    /// <summary>
    /// The unique identifier of the stand for the order.
    /// </summary>
    public Guid? StandId { get; set; }

    /// <summary>
    /// The list of items in the order.
    /// </summary>
    [Required(ErrorMessage = "At least one order item is required.")]
    [MinLength(1, ErrorMessage = "At least one order item is required.")]
    public OrderItemDto[] Items { get; set; } = Array.Empty<OrderItemDto>();

    /// <summary>
    /// The pickup code for the order.
    /// </summary>
    [Required(ErrorMessage = "PickupCode is required.")]
    [StringLength(6, ErrorMessage = "PickupCode must be at most 6 characters.")]
    public string PickupCode { get; set; } = null!;

    /// <summary>
    /// The latitude of the client's location when placing the order.
    /// </summary>
    [Range(-90, 90, ErrorMessage = "ClientLat must be between -90 and 90.")]
    public double ClientLat { get; set; }

    /// <summary>
    /// The longitude of the client's location when placing the order.
    /// </summary>
    [Range(-180, 180, ErrorMessage = "ClientLng must be between -180 and 180.")]
    public double ClientLng { get; set; }
}
