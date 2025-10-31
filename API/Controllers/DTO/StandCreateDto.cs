namespace API.Models;

public class StandCreateDto
{
    public StandTypeEnum Type { get; set; }

    public double Location_Lat { get; set; }
    public double Location_Lng { get; set; }

    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
}
