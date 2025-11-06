using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.Models;

namespace API.Controllers;

/// <summary>
/// Handles management of events and related resources such as stands, tickets, and geofencing.
/// </summary>
/// <remarks>
/// Provides endpoints to:
/// - Retrieve event listings (public),
/// - Create and manage stands associated with an event (authorized),
/// - Close event tickets.
///
/// Base route: /api/events  
/// Authorization: Most endpoints require the "EventOwner" policy; some (e.g., GET all events) allow anonymous access.  
/// Error model: Uses <see cref="ProblemDetails"/> for 4xx/5xx responses.  
/// Refer to each action for response details.
/// </remarks>

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "EventOwner")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _context;

    public EventsController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all events and their respective information.
    /// </summary>
    /// <remarks>
    /// Returns a list of events, including venue and geofence details.
    /// </remarks>
    /// <returns>
    /// <c>200 OK</c> with the list of events.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        var events = await _context.Events
            .AsNoTracking()
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.VenueName,
                e.StartAt,
                e.EndAt,
                CenterLat = e.Geofence.Center.Lat,
                CenterLng = e.Geofence.Center.Lng,
                e.Geofence.RadiusMeters
            })
            .ToListAsync();

        return Ok(events);
    }

    /// <summary>
    /// Create a new stand for the specified event.
    /// </summary>
    /// <param name="eventId">The ID of the event to attach the stand to.</param>
    /// <param name="dto">Object containing new stand information.</param>
    /// <returns>
    /// <c>201 Created</c> with stand data.  
    /// <c>400 Bad Request</c> if the input is invalid.  
    /// <c>409 Conflict</c> if a database constraint fails.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPost("{eventId}/create_new_stand")]
    public async Task<IActionResult> CreateStand([FromRoute] Guid eventId, [FromBody] StandCreateDto dto)
    {
        var ev = await _context.Events
            .AsNoTracking()
            .Select(e => new { e.Id, e.Name, e.Geofence })
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(dto.Password);
        var hashBytes = sha256.ComputeHash(bytes);
        var hashedPassword = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

        var stand = new Stand
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Email = dto.Email,
            Password = hashedPassword,
            Status = StandStatusEnum.CLOSED,
            Type = dto.Type,
            Location = new Location { Lat = dto.Location_Lat, Lng = dto.Location_Lng },
            EventId = eventId,
            Event = null!
        };

        _context.Stands.Add(stand);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            return Conflict(new { message = "Could not create stand due to data conflict.", detail = ex.Message });
        }

        var uri = $"/api/events/{eventId}/stands/{stand.Id}";
        return Created(uri, new { stand.Id, stand.Name, stand.Status, stand.Type, Location = stand.Location, stand.EventId });
    }

    private static bool IsValidLatitude(double lat) => lat >= -90 && lat <= 90;
    private static bool IsValidLongitude(double lng) => lng >= -180 && lng <= 180;

    // calcula distancia entre 2 cordenadas
    private static double HaversineDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000;
        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double deg) => deg * (Math.PI / 180);


    /// <summary>
    /// Close a ticket for the specified event.
    /// </summary>
    /// <param name="eventId">The ID of the event.</param>
    /// <param name="ticketId">The ID of the ticket to close.</param>
    /// <param name="dto">Object containing closing reason.</param>
    /// <returns>
    /// <c>200 OK</c> if the ticket is closed.  
    /// <c>400 Bad Request</c> if event or ticket is not found, already closed, or invalid request.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("{eventId}/close_ticket_of_event/{ticketId}")]
    public async Task<IActionResult> CloseTicketOfEvent([FromRoute] Guid eventId, [FromRoute] Guid ticketId, [FromBody] TicketCloseDto dto)
    {
        var events = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId);
        if (events == null)
            return BadRequest("Event not found");

        var ticket = await _context.Tickets.AsNoTracking()
            .Where(t => t.Id == ticketId && t.ClosedById == eventId)
            .FirstOrDefaultAsync();

        if (ticket == null)
            return BadRequest("Ticket not found");

        if (ticket.ClosedAt != null)
            return BadRequest(new { message = "Ticket already closed." });

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        ticket.ClosedAt = DateTime.UtcNow;
        ticket.CloseMessage = dto.CloseMessage;

        _context.Tickets.Update(ticket);
        await _context.SaveChangesAsync();

        return Ok();
    }
}
