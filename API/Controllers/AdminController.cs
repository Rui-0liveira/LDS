using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;

namespace API.Controllers;

/// <summary>
/// Administrative controller responsible for managing system-level resources.
/// </summary>
/// <remarks>
/// Provides privileged operations for system administrators, including:
/// - Managing admin accounts and client accounts,
/// - Creating, updating, and retrieving events,
/// - Viewing and closing tickets across the system.
///
/// Base route: /api/admins  
/// Authorization: All endpoints require the <c>AdminOnly</c> policy unless explicitly allowed
/// (e.g., initial bootstrap admin creation).
///
/// This controller contains sensitive administrative actions and should only be accessible
/// to authorized system operators.
///
/// Error handling: Uses <see cref="ProblemDetails"/> for 4xx and 5xx results when applicable.  
/// Refer to each action for detailed response documentation.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public class AdminsController : ControllerBase
{
    private readonly AppDbContext _context;

    public AdminsController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all admins.
    /// </summary>
    /// <returns>
    /// <c>200 OK</c> com a lista de administradores.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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
    /// <summary>
    /// Create a new event.
    /// </summary>
    /// <param name="dto">Event creation data.</param>
    /// <returns>
    /// <c>201 Created</c> com os dados do evento criado.  
    /// <c>400 Bad Request</c> se os dados forem inválidos.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("add_event")]
    public async Task<IActionResult> CreateEvent([FromBody] EventCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);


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

    /// <summary>
    /// Get all events.
    /// </summary>
    /// <returns>
    /// <c>200 OK</c> com a lista de eventos.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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

    /// <summary>
    /// Get specific event by ID.
    /// </summary>
    /// <param name="id">Event ID (UUID).</param>
    /// <returns>
    /// <c>200 OK</c> com os dados do evento.  
    /// <c>404 Not Found</c> se o evento não existir.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("get_event/{id:guid}")]
    public async Task<IActionResult> GetEvent(Guid id)
    {
        var ev = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();
        return Ok(new { ev.Id, ev.Name, ev.VenueName, ev.StartAt, ev.EndAt });
    }

    /// <summary>
    /// Update an existing event.
    /// </summary>
    /// <param name="id">Event ID (UUID).</param>
    /// <param name="dto">Updated event data.</param>
    /// <returns>
    /// <c>204 No Content</c> quando a actualização for bem sucedida.  
    /// <c>400 Bad Request</c> se a entrada for inválida.  
    /// <c>404 Not Found</c> se o evento não existir.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPut("update_event/{id:guid}")]
    public async Task<IActionResult> UpdateEvent(Guid id, [FromBody] EventCreateDto dto)
    {
        var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        if (!ModelState.IsValid)
            return BadRequest(ModelState);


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

    /// <summary>
    /// Create a new client.
    /// </summary>
    /// <param name="dto">Client creation data.</param>
    /// <returns>
    /// <c>201 Created</c> com os dados do cliente criado.  
    /// <c>400 Bad Request</c> se a validação falhar.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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

    /// <summary>
    /// Create a new admin.
    /// </summary>
    /// <param name="dto">Admin creation data.</param>
    /// <returns>
    /// <c>201 Created</c> com os dados do admin criado.  
    /// <c>400 Bad Request</c> se a validação falhar ou o papel for inválido.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("add_admin")]
    [AllowAnonymous]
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

    /// <summary>
    /// Get all open tickets.
    /// </summary>
    /// <returns>
    /// <c>200 OK</c> com a lista de tickets abertos.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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

    /// <summary>
    /// Get all closed tickets handled by a specific admin.
    /// </summary>
    /// <param name="adminId">Admin ID (UUID).</param>
    /// <returns>
    /// <c>200 OK</c> com os tickets fechados pelo admin.  
    /// <c>404 Not Found</c> se o admin não existir.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

    /// <summary>
    /// Get ticket information by ticket ID.
    /// </summary>
    /// <param name="ticketId">Ticket ID (UUID).</param>
    /// <returns>
    /// <c>200 OK</c> com a informação do ticket.  
    /// <c>404 Not Found</c> se o ticket não existir.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

    /// <summary>
    /// Close a ticket by ID.
    /// </summary>
    /// <param name="adminId">Admin ID performing the close operation.</param>
    /// <param name="ticketId">Ticket ID to close.</param>
    /// <param name="dto">Ticket closing data.</param>
    /// <returns>
    /// <c>200 OK</c> se o ticket for fechado com sucesso.  
    /// <c>400 Bad Request</c> se já estiver fechado ou dados inválidos.  
    /// <c>404 Not Found</c> se admin ou ticket não existirem.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

        return Ok(new { message = "Ticket closed successfully." });
    }
}
