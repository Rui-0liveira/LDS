using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ClientsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var clients = await _context.Clients
            .AsNoTracking()
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Email,
                c.Age
            })
            .ToListAsync();

        return Ok(clients);
    }
    
    // GET: api/clients/events
    [HttpGet("events")]
    public async Task<IActionResult> GetAvailableEvents()
    {
        // Consider "available" events as those where the current time is between StartAt and EndAt
        var now = DateTime.UtcNow;

        var eventsEntities = await _context.Events
            .AsNoTracking()
            .Where(e => e.StartAt <= now && e.EndAt >= now)
            .Include(e => e.Stands)
            .ToListAsync();

        var events = eventsEntities.Select(e => new
        {
            e.Id,
            e.Name,
            e.VenueName,
            e.StartAt,
            e.EndAt,
            Geofence = new
            {
                Center = new { Lat = e.Geofence.Center.Lat, Lng = e.Geofence.Center.Lng },
                RadiusMeters = e.Geofence.RadiusMeters
            },
            StandsCount = e.Stands?.Count ?? 0
        });

        return Ok(events);
    }

    // GET: api/clients/events/{eventId}/stands
    [HttpGet("events/{eventId:guid}/stands")]
    public async Task<IActionResult> GetStandsForEvent(Guid eventId)
    {
        var exists = await _context.Events.AsNoTracking().AnyAsync(e => e.Id == eventId);
        if (!exists)
            return NotFound(new { message = "Event not found." });

        var standsEntities = await _context.Stands
            .AsNoTracking()
            .Where(s => s.EventId == eventId)
            .ToListAsync();

        var stands = standsEntities.Select(s => new
        {
            s.Id,
            s.Name,
            Type = s.Type.ToString(),
            Status = s.Status.ToString(),
            s.Grade,
            s.AverageDeliveryTime,
            Location = new { Lat = s.Location.Lat, Lng = s.Location.Lng }
        });

        return Ok(stands);
    }
}
