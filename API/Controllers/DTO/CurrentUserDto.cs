namespace API.Models;
using System;

/// <summary>
/// DTO representing the currently authenticated user with type-specific optional fields.
/// </summary>
public class CurrentUserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string UserType { get; set; } = string.Empty; // Admin | Stand | Event | Client

    // Admin
    public string? Role { get; set; }

    // Event
    public string? VenueName { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }

    // Stand
    public string? StandStatus { get; set; }
    public float? Grade { get; set; }
    public string? StandType { get; set; }
    public float? AverageDeliveryTime { get; set; }
    public Guid? EventId { get; set; }
}
