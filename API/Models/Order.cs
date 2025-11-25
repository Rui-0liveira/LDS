namespace API.Models;

/// <summary>
/// Order status enumeration
/// </summary>
public enum OrderStatusEnum { AWAITING_PAYMENT, ONGOING, DONE, DELIVERED, CANCELED }

/// <summary>
/// Order model
/// </summary>
public class Order
{
    /// <summary>
    /// Order identifier
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Order status
    /// </summary>
    public OrderStatusEnum Status { get; set; }

    /// <summary>
    /// Order queue position
    /// </summary>
    public int? QueuePosition { get; set; }

    /// <summary>
    /// Estimated time of arrival in minutes
    /// </summary>
    public int? EtaMinutes { get; set; }

    /// <summary>
    /// Order placement date and time
    /// </summary>
    public DateTime PlacedAt { get; set; }

    /// <summary>
    /// Pickup code for the order
    /// </summary>
    public string PickupCode { get; set; } = null!;

    /// <summary>
    /// Total amount for the order
    /// </summary>
    public float TotalAmount { get; set; }

    /// <summary>
    /// Associated Client identifier
    /// </summary>
    public Guid ClientId { get; set; }

    /// <summary>
    /// Associated Client
    /// </summary>  
    public Client Client { get; set; } = null!;
    
    /// <summary>
    /// Associated Stand identifier
    /// </summary>
    public Guid StandId { get; set; }

    /// <summary>
    /// Associated Stand
    /// </summary>
    public Stand Stand { get; set; } = null!;

    /// <summary>
    /// Associated Event identifier
    /// </summary>
    public Guid EventId { get; set; }

    /// <summary>
    /// Associated Event
    /// </summary>
    public Event Event { get; set; } = null!;

    /// <summary>
    /// Products in the order
    /// </summary>
    public List<OrderItem> Items { get; set; } = new();

    /// <summary>
    /// Payment details for the order
    /// </summary>
    public Payment? Payment { get; set; }
}
