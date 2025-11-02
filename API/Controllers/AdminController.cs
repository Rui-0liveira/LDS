using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminsController : ControllerBase
{
    private readonly AppDbContext _context;

    public AdminsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var admins = await _context.Admins
            .AsNoTracking()
            .Select(a => new
            {
                a.Id,
                a.Name,
                a.Email,
                a.Role
            })
            .ToListAsync();

        return Ok(admins);
    }

    // ---------- EVENT MANAGEMENT (for admins) ----------
    // POST: api/admins/add_event
    [HttpPost("add_event")]
    public async Task<IActionResult> CreateEvent([FromBody] EventCreateDto dto)
    {
        // var events = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Email == dto.Email);
        // if (events != null)
        //     return BadRequest("Email is already in use");

        // if (string.IsNullOrWhiteSpace(dto.Email) || dto.Email.Length > 256)
        //     return BadRequest("Email is required and must be <= 256 chars.");
        // if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length > 256)
        //     return BadRequest("Password is required and must be <= 256 chars.");
        // if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length > 256)
        //     return BadRequest("Name is required and must be <= 256 chars.");
        // if (string.IsNullOrWhiteSpace(dto.VenueName) || dto.VenueName.Length > 256)
        //     return BadRequest("VenueName is required and must be <= 256 chars.");
        // if (dto.EndAt <= dto.StartAt)
        //     return BadRequest("The end of the event must be after the start.");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(dto.Password);
        var hashBytes = sha256.ComputeHash(bytes);
        var hashedPassword = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

        var ev = new Event
        {
            Email = dto.Email,
            Password = hashedPassword,
            Name = dto.Name,
            VenueName = dto.VenueName,
            StartAt = dto.StartAt,
            EndAt = dto.EndAt,
            Geofence = new Geofence { Center = new Location { Lat = dto.CenterLat, Lng = dto.CenterLng }, RadiusMeters = dto.RadiusMeters }
        };

        _context.Events.Add(ev);
        await _context.SaveChangesAsync();

        var uri = $"/api/admins/events/{ev.Id}";
        return Created(uri, new { ev.Id, ev.Name, ev.VenueName, ev.StartAt, ev.EndAt });
    }

    // GET: api/admins/get_events
    [HttpGet("get_events")]
    public async Task<IActionResult> GetEvents()
    {
        var events = await _context.Events.AsNoTracking().Select(e => new
        {
            e.Id,
            e.Name,
            e.VenueName,
            e.StartAt,
            e.EndAt
        }).ToListAsync();

        return Ok(events);
    }

    // GET: api/admins/get_event/{id}
    [HttpGet("get_event/{id:guid}")]
    public async Task<IActionResult> GetEvent(Guid id)
    {
        var ev = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();
        return Ok(new { ev.Id, ev.Name, ev.VenueName, ev.StartAt, ev.EndAt });
    }

    // PUT: api/admins/update_event/{id}
    [HttpPut("update_event/{id:guid}")]
    public async Task<IActionResult> UpdateEvent(Guid id, [FromBody] EventCreateDto dto)
    {
        var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        // var events = await _context.Events.AsNoTracking().FirstOrDefaultAsync(ev => ev.Email == dto.Email);
        // if (events != null)
        //     return BadRequest("The new email is already in use");

        // if (string.IsNullOrWhiteSpace(dto.Email) || dto.Email.Length > 256)
        //     return BadRequest("Email is required and must be <= 256 chars.");
        // if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length > 256)
        //     return BadRequest("Password is required and must be <= 256 chars.");
        // if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length > 256)
        //     return BadRequest("Name is required and must be <= 256 chars.");
        // if (string.IsNullOrWhiteSpace(dto.VenueName) || dto.VenueName.Length > 256)
        //     return BadRequest("VenueName is required and must be <= 20 chars.");
        // if (dto.EndAt <= dto.StartAt)
        //     return BadRequest("The end of the event must be after the start.");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        ev.Email = dto.Email;
        ev.Password = dto.Password;
        ev.Name = dto.Name;
        ev.VenueName = dto.VenueName;
        ev.StartAt = dto.StartAt;
        ev.EndAt = dto.EndAt;
        ev.Geofence.Center.Lat = dto.CenterLat;
        ev.Geofence.Center.Lng = dto.CenterLng;
        ev.Geofence.RadiusMeters = dto.RadiusMeters;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    // endpoint para criar contas cliente
    [HttpPost("add_client")]
    public async Task<IActionResult> CreateClient([FromBody] ClientCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(dto.Password);
        var hashBytes = sha256.ComputeHash(bytes);
        var hashedPassword = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
        
        var client = new Client
        {
            Name = dto.Name,
            Email = dto.Email,
            Password = hashedPassword,
            Age = dto.Age
        };

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        var result = new
        {
            client.Id,
            client.Name,
            client.Email,
            client.Password,
            client.Age
        };

        var uri = $"/api/admins/{client.Id}";
        return Created(uri, result);

    }



    // endpoint para criar contas admin
    [HttpPost("add_admin")]
    public async Task<IActionResult> CreateAdmin([FromBody] AdminCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!Enum.TryParse<AdminRoleEnum>(dto.Role, true, out var parsedRole))
            return BadRequest("Invalid role.");

        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(dto.Password);
        var hashBytes = sha256.ComputeHash(bytes);
        var hashedPassword = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

        var admin = new Admin
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Email = dto.Email,
            Password = hashedPassword,
            Role = parsedRole
        };
        _context.Admins.Add(admin);
        await _context.SaveChangesAsync();

        var result = new
        {
            admin.Id,
            admin.Name,
            admin.Email,
            admin.Password,
            admin.Role
        };
        var uri = $"/api/admins/{admin.Id}";
        return Created(uri, result);
    }

    [HttpGet("list_all_open_tickets")]
    public async Task<IActionResult> GetAllOpenTickets()
    {
        var tickets = await _context.Tickets.AsNoTracking()
            .Where(t => t.Status == TicketStatusEnum.OPEN)
            .Select(t => new
            {
                t.Id,
                t.CreatedAt,
                t.TicketType,
                t.Status
            }).ToListAsync();

        return Ok(tickets);
    }

    [HttpGet("{adminId}/list_all_closed_tickets")]
    public async Task<IActionResult> GetAllClosedTickets([FromRoute] Guid adminId)
    {
        var admin = await _context.Admins.AsNoTracking().AnyAsync(a => a.Id == adminId);
        if (!admin)
            return NotFound();

        var tickets = await _context.Tickets.AsNoTracking()
            .Where(t => t.ClosedById == adminId && t.Status == TicketStatusEnum.CLOSED)
            .Select(t => new
            {
                t.Id,
                t.CreatedAt,
                t.TicketType,
                t.Status
            }).ToListAsync();

        return Ok(tickets);
    }

    [HttpGet("view_ticket_info/{ticketId}")]
    public async Task<IActionResult> GetTicketInfo([FromRoute] Guid ticketId)
    {
        var ticket = await _context.Tickets.AsNoTracking()
            .Where(t => t.Id == ticketId)
            .Select(t => new
            {
                t.Id,
                t.CreatedAt,
                CreatedByName = t.CreatedBy != null ? t.CreatedBy.Name : null,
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

    [HttpPost("{adminId}/close_ticket/{ticketId}")]
    public async Task<IActionResult> CloseTicketById([FromRoute] Guid adminId, [FromRoute] Guid ticketId, [FromBody] TicketCloseDto dto)
    {
        var admin = await _context.Admins.AsNoTracking().AnyAsync(a => a.Id == adminId);
        if (!admin)
            return NotFound();

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket == null)
            return NotFound();

        if (ticket.ClosedAt != null)
            return BadRequest(new { message = "Ticket already closed." });

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        ticket.ClosedById = adminId;
        ticket.ClosedAt = DateTime.Now;
        ticket.CloseMessage = dto.CloseMessage;
        ticket.Status = TicketStatusEnum.CLOSED; 

        await _context.SaveChangesAsync();
        
        return Ok(new {message = "Ticket closed successfully."});
    }
}
