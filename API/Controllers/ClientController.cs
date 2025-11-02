using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Mvc.Rendering;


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

    // GET: api/clients/get_available_events
    [HttpGet("get_available_events")]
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

    // GET: api/clients/get_event/{eventId}/stands
    [HttpGet("get_event/{eventId:guid}/stands")]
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

    // POST: api/clients/create_order
    // Create an order as a client; validates client is inside event geofence before creating
    [HttpPost("create_order")]
    public async Task<IActionResult> CreateOrder([FromBody] OrderCreateDto dto)
    {
        // basic existence checks
        var client = await _context.Clients.FindAsync(dto.ClientId);
        if (client == null) return NotFound(new { message = "Client not found." });

        var ev = await _context.Events.Include(e => e.Geofence).FirstOrDefaultAsync(e => e.Id == dto.EventId);
        if (ev == null) return NotFound(new { message = "Event not found." });

        // geofence validation
        var distanceMeters = HaversineDistanceMeters(ev.Geofence.Center.Lat, ev.Geofence.Center.Lng, dto.ClientLat, dto.ClientLng);
        if (distanceMeters > ev.Geofence.RadiusMeters)
            return BadRequest(new { message = "Client is outside the event geofence." });

        // determine stand: if provided use it, otherwise infer from first product
        Guid standId = Guid.Empty;
        if (dto.StandId.HasValue)
        {
            var stand = await _context.Stands.FindAsync(dto.StandId.Value);
            if (stand == null) return NotFound(new { message = "Stand not found." });
            standId = stand.Id;
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            ClientId = dto.ClientId,
            EventId = dto.EventId,
            StandId = standId,
            PlacedAt = DateTime.UtcNow,
            Status = OrderStatusEnum.ONGOING,
            PickupCode = new Random().Next(100000, 999999).ToString()
        };

        float total = 0f;
        foreach (var it in dto.Items)
        {
            var product = await _context.Products.FindAsync(it.ProductId);
            if (product == null) return NotFound(new { message = $"Product {it.ProductId} not found." });
            if (!product.IsActive) return BadRequest(new { message = $"Product {product.Name} is not active." });
            if (standId == Guid.Empty) standId = product.StandId;

            var lineTotal = product.Price * it.Quantity;
            total += lineTotal;

            order.Items.Add(new OrderItem { Order = order, ProductId = product.Id, Quantity = it.Quantity, LineTotal = lineTotal });
        }

        if (order.StandId == Guid.Empty) order.StandId = standId;
        order.TotalAmount = total;

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // simple QR payload: JSON with order id and pickup code, encoded as base64
        var qrObj = new { OrderId = order.Id, PickupCode = order.PickupCode };
        var qrJson = System.Text.Json.JsonSerializer.Serialize(qrObj);
        var qrBase64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(qrJson));

        var result = new { order.Id, order.PickupCode, Qr = qrBase64 };
        var uri = $"/api/clients/orders/{order.Id}";
        return Created(uri, result);
    }

    private static double HaversineDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        static double ToRad(double deg) => deg * Math.PI / 180.0;
        var R = 6371000.0; // earth metres
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    // POST: api/clients/register
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] ClientCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var emailExists = await _context.Clients.AnyAsync(c => c.Email == dto.Email) ||
                          await _context.Stands.AnyAsync(s => s.Email == dto.Email) ||
                          await _context.Admins.AnyAsync(a => a.Email == dto.Email) ||
                          await _context.Events.AnyAsync(e => e.Email == dto.Email);
        if (emailExists)
        {
            return BadRequest("Email already in use.");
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

        if(ticket.TicketType == TicketTypeEnum.EVENT)
        {
            ticket.ClosedById = dto.ClosedById;
        }

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();

        return Ok(ticket);
    }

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
            return NotFound ("No tickets found");

        return Ok(tickets);
    }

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

    public async void UpdateStandRating(Guid standId, int Score)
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
                StandName = o.Stand != null ? o.Stand.Name : null,
                ClientName = o.Client != null ? o.Client.Name : null,
                o.Status,
                o.PlacedAt
            }).ToListAsync();

        if (orders.Count == 0)
            return NotFound("Orders not found");

        return Ok(orders);
    }

    [HttpGet("{clientId}/view_order/{orderId}")]
    public async Task<IActionResult> GetOrderDetails([FromRoute] Guid clientId, [FromRoute] Guid orderId)
    {
        var client = await _context.Clients.AsNoTracking().AnyAsync(c => c.Id == clientId);
        if (!client)
            return NotFound("Client not found");

        var order = await _context.Orders.AsNoTracking()
            .Where(o => o.Id == orderId && o.ClientId == clientId)
            .Select(o => new
            {
                StandName = o.Stand != null ? o.Stand.Name : null,
                ClientName = o.Client != null ? o.Client.Name : null,
                o.PickupCode,
                o.Status,
                o.PlacedAt,
                o.TotalAmount,
                Items = o.Items.Select(i => new
                {
                    i.ProductId,
                    ProductName = i.Product != null ? i.Product.Name : null,
                    i.Quantity,
                    UnitPrice = i.Product != null ? i.Product.Price : 0f,
                    i.LineTotal
                }).ToList()
            }).ToListAsync();

        if (order.Count == 0)
            return NotFound("Order not found");

        return Ok(order);
    }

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
