using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _context;

    public EventsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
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

    [HttpPost("{eventId}/create_new_stand")]
    public async Task<IActionResult> CreateStand([FromRoute]Guid eventId, [FromBody] StandCreateDto dto)
    {
        var ev = await _context.Events
            .AsNoTracking()
            .Select(e => new { e.Id, e.Name, e.Geofence })
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev == null)
            return NotFound(new { message = "Event not found" });

        if (!IsValidLatitude(dto.Location_Lat) || !IsValidLongitude(dto.Location_Lng))
            return BadRequest(new { message = "Invalid coordinates" });

        var distanceMeters = HaversineDistanceMeters(dto.Location_Lat, dto.Location_Lng, ev.Geofence.Center.Lat, ev.Geofence.Center.Lng);
        if (distanceMeters > ev.Geofence.RadiusMeters)
            return BadRequest(new { message = "Location is outside event geofence" });

        var existing = await _context.Stands
            .AsNoTracking()
            .Where(s => s.EventId == eventId && (s.Email == (dto.Email ?? "") || s.Name == dto.Name))
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            return BadRequest("A stand with that Email or Name already exists");
        }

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
            Id =  Guid.NewGuid(),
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


    [HttpPost("{eventId}/close_ticket_of_event/{ticketId}")]
    public async Task<IActionResult>CloseTicketOfEvent([FromRoute] Guid eventId, [FromRoute] Guid ticketId, [FromBody] TicketCloseDto dto)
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
