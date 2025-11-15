namespace API.Models;

using System;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for creating a new event.
/// </summary>
public class EventCreateDto
{
    /// <summary>
    /// The email of the event organizer.
    /// </summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, ErrorMessage = "Email must be at most 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    /// <summary>
    /// The password for the event organizer account.
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, ErrorMessage = "Password must be at most 256 characters.")]
    public string Password { get; set; } = null!;

    /// <summary>
    /// The name of the event.
    /// </summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    /// <summary>
    /// The venue name of the event.
    /// </summary>
    [Required(ErrorMessage = "Venue name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Venue name must be between 2 and 256 characters.")]
    public string VenueName { get; set; } = null!;

    /// <summary>
    /// The start date and time of the event.
    /// </summary>
    [Required(ErrorMessage = "Start date is required.")]
    public DateTime StartAt { get; set; }

    /// <summary>
    /// The end date and time of the event.
    /// </summary>
    [Required(ErrorMessage = "End date is required.")]
    [DateGreaterThan("StartAt", ErrorMessage = "End date must be after start date.")]
    public DateTime EndAt { get; set; }

    /// <summary>
    /// The geographical center latitude of the event location.
    /// </summary>
    [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90.")]
    public double CenterLat { get; set; }

    /// <summary>
    /// The geographical center longitude of the event location.
    /// </summary>
    [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180.")]
    public double CenterLng { get; set; }

    /// <summary>
    /// The radius in meters defining the event's geofence.
    /// </summary>
    [Range(1, 10000, ErrorMessage = "Radius must be between 1 and 10,000 meters.")]
    public double RadiusMeters { get; set; }
}



