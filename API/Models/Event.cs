using System;
namespace API.Models;

/// <summary>
/// Event model
/// </summary>
public class Event : User
{
    /// <summary>
    /// Event name
    /// </summary>
    public string VenueName { get; set; } = null!;

    /// <summary>
    /// Event start date and time
    /// </summary>
    public DateTime StartAt { get; set; }

    /// <summary>
    /// Event end date and time
    /// </summary>
    public DateTime EndAt { get; set; }

    /// <summary>
    /// Event geofence
    /// </summary>
    public required Geofence Geofence { get; set; }

    /// <summary>
    /// Event stands
    /// </summary>
    public List<Stand> Stands { get; set; } = new();
}
