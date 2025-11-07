namespace API.Models;

/// <summary>
/// Stand status enumeration
/// </summary>
public enum StandStatusEnum { OPEN, CLOSED, RUSH_HOUR, PAID }

/// <summary>
/// Stand type enumeration
/// </summary>
public enum StandTypeEnum { FOOD_TRUCK, DRINKING_STAND, OTHER }

/// <summary>
/// Stand model
/// </summary>
public class Stand : User
{
    /// <summary>
    /// Stand status
    /// </summary>
    public StandStatusEnum Status { get; set; }

    /// <summary>
    /// Stand grade
    /// </summary>
    public float? Grade { get; set; }

    /// <summary>
    /// Stand type
    /// </summary>
    public StandTypeEnum Type { get; set; }

    /// <summary>
    /// Average delivery time in minutes
    /// </summary>
    public float? AverageDeliveryTime { get; set; }

    /// <summary>
    /// Stand location
    /// </summary>
    public Location Location { get; set; } = new();

    /// <summary>
    /// Associated Event identifier
    /// </summary>
    public Guid EventId { get; set; }

    /// <summary>
    /// Associated Event
    /// </summary>
    public required Event Event { get; set; } = null!;

    /// <summary>
    /// Stand products
    /// </summary>
    public List<Product> Products { get; set; } = new();

    /// <summary>
    /// Stand feed posts
    /// </summary>
    public List<FeedPost> Feed { get; set; } = new();

    /// <summary>
    /// Stand ratings
    /// </summary>
    public List<Rating> Ratings { get; set; } = new();
}