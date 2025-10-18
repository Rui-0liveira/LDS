// API/Models/Geofence.cs
namespace API.Models;

public class Geofence
{
    public Location Center { get; set; } = new();
    public double RadiusMeters { get; set; }
}
