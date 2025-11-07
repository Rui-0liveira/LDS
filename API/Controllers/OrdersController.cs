using API.Data;
using API.Models;
using API.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stripe;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly IHubContext<NotificationsHub> _hubContext;

    [ActivatorUtilitiesConstructor]
    public OrdersController(AppDbContext db, IConfiguration config, IHubContext<NotificationsHub> hubContext)
    {
        _db = db;
        _config = config;
        _hubContext = hubContext;
    }

    // Backwards-compatible constructor for tests or simple construction where hub notifications are not needed
    public OrdersController(AppDbContext db, IConfiguration config) : this(db, config, new API.Hubs.NoopHubContext<NotificationsHub>()) { }

    // POST /orders/{orderId}/pay
    [HttpPost("{orderId}/pay")]
    public async Task<IActionResult> Pay(Guid orderId, [FromBody] PayRequest payload)
    {
        var order = await _db.Orders.Include(o => o.Payment).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return NotFound(new { message = "Order not found" });

        // Already paid?
        if (order.Payment != null && order.Payment.Status == PaymentStatusEnum.SUCCESSFUL)
        {
            return Conflict(new { message = "Order already paid" });
        }

        // Validate totals (allow small float rounding tolerance)
        if (Math.Abs(order.TotalAmount - payload.TotalAmount) > 0.01f)
        {
            return UnprocessableEntity(new { message = "Total mismatch" });
        }

        // Ensure Stripe key present (try config then environment variable)
        var key = _config.GetValue<string>("Stripe:SecretKey");
        if (string.IsNullOrEmpty(key))
        {
            // ASP.NET Core maps configuration keys with ':' to env vars using '__'
            key = Environment.GetEnvironmentVariable("Stripe__SecretKey");
        }

        if (string.IsNullOrEmpty(key) && string.IsNullOrEmpty(StripeConfiguration.ApiKey))
        {
            return StatusCode(500, new { message = "Stripe API key not configured. Set Stripe:SecretKey in configuration or env var Stripe__SecretKey." });
        }

        if (!string.IsNullOrEmpty(key)) StripeConfiguration.ApiKey = key;

        var paymentIntentService = new PaymentIntentService();
        var createOptions = new PaymentIntentCreateOptions
        {
            Amount = (long)Math.Round(order.TotalAmount * 100),
            Currency = "eur",
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
            Metadata = new Dictionary<string, string> { { "orderId", order.Id.ToString() } }
        };

        var pi = await paymentIntentService.CreateAsync(createOptions);

        // create or update payment record
        var payment = order.Payment ?? new Payment { Id = Guid.NewGuid(), OrderId = order.Id };
        payment.Amount = order.TotalAmount;
        payment.Status = PaymentStatusEnum.PENDING;
        payment.StripePaymentIntentId = pi.Id;

        if (order.Payment == null)
            _db.Payments.Add(payment);

        await _db.SaveChangesAsync();

        return Ok(new { clientSecret = pi.ClientSecret });
    }

    // POST: api/orders/create_order
    [HttpPost("create_order")]
    public async Task<IActionResult> CreateOrder([FromBody] OrderCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == dto.ClientId);
        if (client == null)
            return NotFound("Client not found.");

        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == dto.EventId);

        // Check geofence
        double distanceMeters = HaversineDistanceMeters(dto.ClientLat, dto.ClientLng, ev.Geofence.Center.Lat, ev.Geofence.Center.Lng);
        if (distanceMeters > ev.Geofence.RadiusMeters)
            return BadRequest("Client is outside the event geofence.");

        var productIds = dto.Items.Select(i => i.ProductId).ToList();
        var products = await _db.Products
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

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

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

    [HttpGet("{clientId}/view_order/{orderId}")]
    public async Task<IActionResult> GetOrderDetails([FromRoute] Guid clientId, [FromRoute] Guid orderId)
    {
        var client = await _db.Clients.AsNoTracking().AnyAsync(c => c.Id == clientId);
        if (!client)
            return NotFound("Client not found");

        var order = await _db.Orders.AsNoTracking()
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
    private static double ToRadians(double deg) => deg * (Math.PI / 180.0);

    [HttpPost("{standId}/validate_pickup")]
    public async Task<IActionResult> ValidatePickupCode([FromRoute] Guid standId, [FromBody] StandValidatePickupDto dto)
    {
        var order = await _db.Orders
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId && o.StandId == standId);

        if (order == null)
            return NotFound("Order not found in this stand");

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (order.PickupCode != dto.PickupCode)
            return BadRequest("Invalid pickup code");

        if (order.Status == OrderStatusEnum.DELIVERED)
            return BadRequest("Order already delivered");

        // mark delivered and clear queue info
        order.Status = OrderStatusEnum.DELIVERED;
        order.QueuePosition = null;
        order.EtaMinutes = null;

        await _db.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
        {
            orderId = order.Id,
            newStatus = order.Status.ToString(),
            message = $"O pedido #{order.Id} foi entregue/levantado",
            timestamp = DateTime.UtcNow
        });

        // Console.WriteLine($"[NOTIFICAÇÃO] Pedido #{order.Id} foi entregue/levantado");

        return Ok(order);
    }

}
