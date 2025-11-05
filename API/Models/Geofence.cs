namespace API.Models;

/// <summary>
/// Geofence model
/// </summary>
public class Geofence
{
    /// <summary>
    /// Geofence center location
    /// </summary>
    public Location Center { get; set; } = new();

    /// <summary>
    /// Geofence radius in meters
    /// </summary>
    public double RadiusMeters { get; set; }
}
