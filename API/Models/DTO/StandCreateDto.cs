namespace API.Models;

public class StandCreateDto
{
    public Guid? Id { get; set; }
    // Status can be provided as string (OPEN, CLOSED, RUSH_HOUR, PAID)
    public string? Status { get; set; }
    public float? Grade { get; set; }
    public StandTypeEnum Type { get; set; }
    public float? AverageDeliveryTime { get; set; }

    // flattened location fields as requested
    public double Location_Lat { get; set; }
    public double Location_Lng { get; set; }

    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
}
