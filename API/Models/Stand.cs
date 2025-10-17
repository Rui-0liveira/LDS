namespace API.Models;

public enum StandStatusEnum { OPEN, CLOSED, RUSH_HOUR, PAID }

public enum StandTypeEnum {FOOD_TRUCK, DRINKING_STAND, OTHER}

public class Stand : User
{
    public StandStatusEnum Status { get; set; }
    public float? Grade { get; set; }
    public StandTypeEnum Type { get; set; }
    public float? AverageDeliveryTime { get; set; }

    public Location Location { get; set; } = new();
    
    public Guid EventId { get; set; }
    public required Event Event { get; set; } = null!;

    public List<Product> Products { get; set; } = new();
    public List<FeedPost> Feed { get; set; } = new();
    public List<Rating> Ratings { get; set; } = new();
}