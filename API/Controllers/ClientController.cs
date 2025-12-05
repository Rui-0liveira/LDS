using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.Models;



namespace API.Controllers;

/// <summary>
/// Controller responsible for client-facing operations.
/// </summary>
/// <remarks>
/// Exposes endpoints consumed by clients, including:
/// - Retrieving client profiles and lists (authorized),
/// - Registering new clients (public),
/// - Browsing currently available events and event stands (public),
/// - Opening and listing support tickets,
/// - Rating stands and viewing orders.
///
/// Base route: /api/clients  
/// Authorization: Endpoints require the <c>Client</c> role by default. Some endpoints are explicitly allowed anonymously
/// (e.g., event discovery and client registration).
///
/// Important notes:
/// - Responses are returned as <c>application/json</c>. DTOs are preferred over exposing EF entities directly.
/// - Dates should be handled in UTC (use <c>DateTime.UtcNow</c> consistently).
/// - Sensitive fields (password hashes) MUST NOT be returned in API responses.
/// - Long-running or side-effect methods (e.g., rating aggregation) should avoid <c>async void</c> and use background jobs if needed.
/// - Inputs and outputs are documented per-action; see each action for response codes and examples.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Client")]
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ClientsController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all clients and their respective information.
    /// </summary>
    /// <returns>
    /// <c>200 OK</c> with a list of clients.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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

    /// <summary>
    /// Get all currently available events.
    /// </summary>
    /// <remarks>
    /// Returns events where the current date is between the event start and end date.
    /// </remarks>
    /// <returns>
    /// <c>200 OK</c> with available events.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpGet("get_available_events")]
    [AllowAnonymous]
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

    /// <summary>
    /// Get all stands for a specific event.
    /// </summary>
    /// <param name="eventId">The ID of the event.</param>
    /// <returns>
    /// <c>200 OK</c> with stands for the event.  
    /// <c>404 Not Found</c> if the event does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("get_event/{eventId:guid}/stands")]
    [AllowAnonymous]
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

    /// <summary>
    /// Register a new client.
    /// </summary>
    /// <param name="dto">Client registration data.</param>
    /// <returns>
    /// <c>201 Created</c> with client info.  
    /// <c>400 Bad Request</c> if validation fails.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] ClientCreateDto dto)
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
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Email = dto.Email,
            Age = dto.Age,
            Password = hashedPassword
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

    /// <summary>
    /// Open a new support ticket.
    /// </summary>
    /// <param name="clientId">Client ID creating the ticket.</param>
    /// <param name="dto">Ticket creation data.</param>
    /// <returns>
    /// <c>200 OK</c> with created ticket.  
    /// <c>404 Not Found</c> if client does not exist.  
    /// <c>400 Bad Request</c> if validation fails.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("{clientId}/open_ticket")]
    public async Task<IActionResult> OpenTicket([FromRoute] Guid clientId, [FromBody] TicketCreateDto dto)
    {
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == clientId);
        if (client == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Status = TicketStatusEnum.OPEN,
            CreatedAt = DateTime.Now,
            OpenMessage = dto.OpenMessage,
            TicketType = dto.TicketType,
            CreatedById = clientId
        };

        if (ticket.TicketType == TicketTypeEnum.EVENT)
        {
            ticket.ClosedById = dto.ClosedById;
        }

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();

        return Ok(ticket);
    }

    /// <summary>
    /// Get all tickets opened by a specific client.
    /// </summary>
    /// <param name="clientId">The client ID.</param>
    /// <returns>
    /// <c>200 OK</c> with ticket list.  
    /// <c>404 Not Found</c> if client not found or no tickets.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{clientId}/list_all_tickets")]
    public async Task<IActionResult> GetAllClientTickets([FromRoute] Guid clientId)
    {
        var client = await _context.Clients.AsNoTracking().AnyAsync(c => c.Id == clientId);
        if (!client)
            return NotFound();

        var tickets = await _context.Tickets
            .AsNoTracking()
            .Where(t => t.CreatedById == clientId)
            .Select(t => new
            {
                t.Id,
                t.CreatedAt,
                t.TicketType,
                t.Status,
            }).ToListAsync();

        if (tickets.Count == 0)
            return NotFound("No tickets found");

        return Ok(tickets);
    }

    /// <summary>
    /// Get a specific ticket by its ID.
    /// </summary>
    /// <param name="clientId">The client ID.</param>
    /// <param name="ticketId">The ticket ID.</param>
    /// <returns>
    /// <c>200 OK</c> with ticket info.  
    /// <c>404 Not Found</c> if client or ticket not found.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{clientId}/view_ticket/{ticketId}")]
    public async Task<IActionResult> GetTicketById([FromRoute] Guid clientId, [FromRoute] Guid ticketId)
    {
        var client = await _context.Clients.AsNoTracking().AnyAsync(c => c.Id == clientId);
        if (!client)
            return NotFound("Client not found");

        var ticket = await _context.Tickets.AsNoTracking()
            .Where(t => t.Id == ticketId && t.CreatedById == clientId)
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
            }).ToListAsync();

        if (ticket.Count == 0)
            return NotFound("Ticket not found");

        return Ok(ticket);
    }

    /// <summary>
    /// Rate a stand after placing an order.
    /// </summary>
    /// <param name="clientId">Client ID rating the stand.</param>
    /// <param name="standId">Stand ID being rated.</param>
    /// <param name="dto">Rating info.</param>
    /// <returns>
    /// <c>200 OK</c> with rating.  
    /// <c>404 Not Found</c> if client/stand/order not found.  
    /// <c>400 Bad Request</c> if already rated or invalid body.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("{clientId}/rate_stand/{standId}")]
    public async Task<IActionResult> RateStand([FromRoute] Guid clientId, [FromRoute] Guid standId, [FromBody] StandRatingDto dto)
    {

        var client = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clientId);
        if (client == null)
        {
            return NotFound("client not found");
        }
        var stand = await _context.Stands.AsNoTracking().FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
        {
            return NotFound("stand not found");
        }

        var hasOrder = await _context.Orders.AsTracking().FirstOrDefaultAsync(o => o.ClientId == clientId && o.StandId == standId);
        if (hasOrder == null)
        {
            return NotFound("This client doesnt have any order in this stand");
        }

        var hasrating = await _context.Ratings.AsTracking().FirstOrDefaultAsync(r => r.UserId == clientId && r.StandId == standId);
        if (hasrating != null)
        {
            return BadRequest("This client alright reviewed this stand");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var rating = new Rating
        {
            Score = dto.Score,
            Body = dto.Body,
            UserId = clientId,
            StandId = standId
        };

        _context.Add(rating);
        await _context.SaveChangesAsync();
        UpdateStandRating(standId, rating.Score);
        return Ok(rating);

    }

    /// <summary>
    /// Update the average rating of a stand.
    /// </summary>
    /// <param name="standId"></param>
    /// <param name="Score"></param>
    private async void UpdateStandRating(Guid standId, int Score)
    {
        var ratings = await _context.Ratings.AsNoTracking().Where(r => r.StandId == standId).ToListAsync();
        int sum = 0;
        int count = 0;
        foreach (var rating in ratings)
        {
            sum += rating.Score;
            count++;
        }
        float average = sum / count;
        var stand = await _context.Stands.AsNoTracking().FirstOrDefaultAsync(s => s.Id == standId);
        if (stand != null)
        {
            stand.Grade = average;
            _context.Stands.Update(stand);
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Get all ratings created by a specific client.
    /// </summary>
    /// <param name="clinetId">Client ID.</param>
    /// <returns>
    /// <c>200 OK</c> with ratings.  
    /// <c>404 Not Found</c> if client or no ratings found.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{clinetId}/list_all_client_ratings")]
    public async Task<IActionResult> ListAllClientRatings([FromRoute] Guid clinetId)
    {
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == clinetId);
        if (client == null)
            return NotFound("Client not found");

        var ratings = await _context.Ratings.AsNoTracking()
            .Where(r => r.UserId == clinetId)
            .Select(r => new
            {
                r.Stand.Name,
                r.Score,
                r.Body
            }).ToListAsync();

        if (ratings.Count == 0)
            return NotFound("Ratings not found");

        return Ok(ratings);
    }

    /// <summary>
    /// Get all orders placed by a specific client.
    /// </summary>
    /// <param name="clinetId">Client ID.</param>
    /// <returns>
    /// <c>200 OK</c> with orders.  
    /// <c>404 Not Found</c> if client or no orders.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{clinetId}/list_all_orders")]
    public async Task<IActionResult> GetAllOrdersClient([FromRoute] Guid clinetId)
    {
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == clinetId);
        if (client == null)
            return NotFound("Client not found");

        var orders = await _context.Orders.AsNoTracking()
            .Where(o => o.ClientId == clinetId)
            .Select(o => new
            {
                o.Id,
                StandName = o.Stand != null ? o.Stand.Name : null,
                ClientName = o.Client != null ? o.Client.Name : null,
                o.Status,
                o.PlacedAt
            }).ToListAsync();

        if (orders.Count == 0)
            return NotFound("Orders not found");

        return Ok(orders);
    }

    /// <summary>
    /// Get all ongoing orders for a specific client.
    /// </summary>
    /// <param name="clientId">Client ID.</param>
    /// <returns>
    /// <c>200 OK</c> with ongoing orders.  
    /// <c>404 Not Found</c> if none found or client not found.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{clientId}/get_orders_in_progress")]
    public async Task<IActionResult> GetOrdersInProgress([FromRoute] Guid clientId)
    {
        var client = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clientId);
        if (client == null)
            return NotFound("Client not found");

        var orders = await _context.Orders.AsNoTracking()
            .Where(o => o.ClientId == clientId && o.Status == OrderStatusEnum.ONGOING)
            .Select(o => new
            {
                o.Id,
                o.Stand.Name,
                o.QueuePosition,
                o.EtaMinutes
            }).ToListAsync();

        if (orders.Count == 0)
            return NotFound("There are no orders in progress");


        return Ok(orders);
    }
}
