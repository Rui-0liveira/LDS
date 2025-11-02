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



    // POST: api/clients/register
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] ClientCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var client = new Client
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Email = dto.Email,
            Age = dto.Age,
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

    // POST: api/clients/create_order
    [HttpPost("create_order")]
    public async Task<IActionResult> CreateOrder([FromBody] OrderCreateDto dto)
    {
        if (dto == null || dto.Items == null || dto.Items.Length == 0)
            return BadRequest("Order must contain at least one item.");

        var client = await _context.Clients.FirstOrDefaultAsync(c => c.Id == dto.ClientId);
        if (client == null)
            return NotFound("Client not found.");

        var ev = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == dto.EventId);
        if (ev == null)
            return NotFound("Event not found.");

        // Check geofence
        double distanceMeters = HaversineDistanceMeters(dto.ClientLat, dto.ClientLng, ev.Geofence.Center.Lat, ev.Geofence.Center.Lng);
        if (distanceMeters > ev.Geofence.RadiusMeters)
            return BadRequest("Client is outside the event geofence.");

        var productIds = dto.Items.Select(i => i.ProductId).ToList();
        var products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .Include(p => p.Stand)
            .ToListAsync();

        if (products.Count == 0)
            return NotFound("No products found for the provided ids.");

        var distinctStands = products.Select(p => p.StandId).Distinct().ToList();
        if (distinctStands.Count > 1)
            return BadRequest("All products in an order must belong to the same stand.");

        var standId = distinctStands.First();
        var stand = products.First().Stand;
        if (stand == null)
            return NotFound("Stand not found for the products.");

        // Build items from dto (use provided quantities)
        var items = new List<OrderItem>();
        float totalAmount = 0f;
        foreach (var itemDto in dto.Items)
        {
            var prod = products.FirstOrDefault(p => p.Id == itemDto.ProductId);
            if (prod == null)
                return NotFound($"Product {itemDto.ProductId} not found.");

            var qty = itemDto.Quantity <= 0 ? 1 : itemDto.Quantity;
            var lineTotal = prod.Price * qty;
            totalAmount += lineTotal;
            items.Add(new OrderItem
            {
                ProductId = prod.Id,
                Quantity = qty,
                LineTotal = lineTotal
            });
        }

        // Generate 6-digit pickup code (numeric)
        var rng = new Random();
        var pickupCode = rng.Next(0, 1000000).ToString("D6");

        var order = new Order
        {
            Id = Guid.NewGuid(),
            ClientId = dto.ClientId,
            StandId = standId,
            EventId = dto.EventId,
            PlacedAt = DateTime.UtcNow,
            Status = OrderStatusEnum.ONGOING,
            PickupCode = pickupCode,
            TotalAmount = totalAmount,
            Items = items
        };

        foreach (var it in order.Items)
        {
            it.OrderId = order.Id;
            it.Order = order;
        }

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrderDetails), new { clientId = order.ClientId, orderId = order.Id }, new
        {
            order.Id,
            order.PickupCode,
            order.Status,
            order.PlacedAt,
            order.TotalAmount,
            StandName = stand.Name,
            Items = order.Items.Select(i => new { i.ProductId, i.Quantity, i.LineTotal }).ToList()
        });
    }

    private static double HaversineDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        double R = 6371000; // Earth radius in meters
        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double deg) => deg * (Math.PI / 180.0);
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
