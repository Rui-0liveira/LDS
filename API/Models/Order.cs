// API/Models/Order.cs
namespace API.Models;

public enum OrderStatusEnum { ONGOING, DONE, DELIVERED, CANCELED }

public class Order
{
    public Guid Id { get; set; }

    public OrderStatusEnum Status { get; set; }
    public int? QueuePosition { get; set; }
    public int? EtaMinutes { get; set; }
    public DateTime PlacedAt { get; set; }
    public string PickupCode { get; set; } = null!;
    public float TotalAmount { get; set; }
    public Guid ClientId { get; set; }     
    public Client Client { get; set; } = null!;
    public Guid StandId { get; set; }
    public Stand Stand { get; set; } = null!;
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;

    public List<OrderItem> Items { get; set; } = new();
    public Payment? Payment { get; set; }
}
