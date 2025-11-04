namespace API.Models;

using System.ComponentModel.DataAnnotations;

public class OrderItemDto
{
    [Required(ErrorMessage = "ProductId is required.")]
    public Guid ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }
}

public class OrderCreateDto
{
    [Required(ErrorMessage = "ClientId is required.")]
    public Guid ClientId { get; set; }

    [Required(ErrorMessage = "EventId is required.")]
    public Guid EventId { get; set; }

    public Guid? StandId { get; set; }

    [Required(ErrorMessage = "At least one order item is required.")]
    [MinLength(1, ErrorMessage = "At least one order item is required.")]
    public OrderItemDto[] Items { get; set; } = Array.Empty<OrderItemDto>();

    [Required(ErrorMessage = "PickupCode is required.")]
    [StringLength(6, ErrorMessage = "PickupCode must be at most 6 characters.")]
    public string PickupCode { get; set; } = null!;

    [Range(-90, 90, ErrorMessage = "ClientLat must be between -90 and 90.")]
    public double ClientLat { get; set; }

    [Range(-180, 180, ErrorMessage = "ClientLng must be between -180 and 180.")]
    public double ClientLng { get; set; }
}
