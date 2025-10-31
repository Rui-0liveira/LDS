namespace API.Models;

public class OrderItemDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

public class OrderCreateDto
{
    public Guid ClientId { get; set; }
    public Guid EventId { get; set; }
    public Guid? StandId { get; set; }
    public OrderItemDto[] Items { get; set; } = Array.Empty<OrderItemDto>();

    public string PickupCode { get; set; }= null!;
    public double ClientLat { get; set; }
    public double ClientLng { get; set; }
}
