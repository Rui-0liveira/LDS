using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;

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
}
