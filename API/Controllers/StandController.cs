using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StandsController : ControllerBase
{
    private readonly AppDbContext _context;

    public StandsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var stands = await _context.Stands
            .AsNoTracking()
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Email,
                s.Status,
                s.Type,
                EventName = s.Event.Name,
                LocationLat = s.Location.Lat,
                LocationLng = s.Location.Lng
            })
            .ToListAsync();

        return Ok(stands);
    }
}
