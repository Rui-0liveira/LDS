using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;
using Microsoft.IdentityModel.Tokens;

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

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] ClientCreateDto dto)
    {
        var existingClient = await _context.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Email == dto.Email);

        if (existingClient != null)
            return Conflict("Email is already in use.");

        if (dto.Email.Length > 25)
        {
            return BadRequest("Email must not exceed 25 characters.");
        }
        if (dto.Name.Length > 50)
        {
            return BadRequest("Name must not exceed 50 characters.");
        }
        if (dto.Password.Length > 25)
        {
            return BadRequest("Password must not exceed 25 characters.");
        }

        if (!int.TryParse(dto.Age, out var parsedAge))
        {
            return BadRequest("Age must be a valid integer.");
        }

        var client = new Client
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Email = dto.Email,
            Age = parsedAge,
            Password = dto.Password
        };

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = client.Id }, new
        {
            client.Id,
            client.Name,
            client.Email,
            client.Password,
            client.Age
        });
    }

    [HttpPost("{clientId}/open_ticket")]
    public async Task<IActionResult> OpenTicket([FromRoute] Guid clientId, [FromBody] TicketCretateDto dto)
    {
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == clientId);
        if (client == null)
            return NotFound();

        if (dto.OpenMessage.Length > 250)
            return BadRequest("The opnening message must not exceed 250 characteres");

        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Status = TicketStatusEnum.OPEN,
            CreatedAt = DateTime.Now,
            OpenMessage = dto.OpenMessage,
            TicketType = dto.TicketType,
            ClientId = clientId,
            CreatedById = dto.CreatedById
        };

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();

        return Ok(ticket);
    }

    [HttpGet("{clientId}/list_all_tickets")]
    public async Task<IActionResult> GetAllClietTickets([FromRoute] Guid clientId)
    {
        var client = await _context.Clients.AsNoTracking().AnyAsync(c => c.Id == clientId);
        if (!client)
            return NotFound();

        var tickets = await _context.Tickets
            .AsNoTracking()
            .Where(t => t.ClientId == clientId)
            .Select(t => new
            {
                t.Id,
                t.CreatedAt,
                t.TicketType,
                t.Status,
            }).ToListAsync();

        return Ok(tickets);
    }

    [HttpGet("{clientId}/view_ticket/{ticketId}")]
    public async Task<IActionResult> GetTicketById([FromRoute] Guid clientId, [FromRoute] Guid ticketId)
    {
        var client = await _context.Clients.AsNoTracking().AnyAsync(c => c.Id == clientId);
        if (!client)
            return NotFound();

        var ticket = await _context.Tickets.AsNoTracking()
            .Where(t => t.Id == ticketId && t.ClientId == clientId)
            .Select(t => new
            {
                t.Id,
                t.CreatedAt,
                t.OpenMessage,
                t.TicketType,
                t.Status,
                CloseByName = t.ClosedBy != null ? t.ClosedBy.Name : null,
                t.ClosedAt,
                t.CloseMessage
            }).FirstOrDefaultAsync();

        if (ticket == null)
            return NotFound();
        
        return Ok(ticket);
    }

}
