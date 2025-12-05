using API.Data;
using API.Models;
using API.Hubs;
using API.Controllers.DTO;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Stripe;

namespace API.Controllers;

/// <summary>
/// Controller responsible for creating, retrieving and paying orders.
/// </summary>
/// <remarks>
/// Exposes client-facing endpoints for:
/// - Creating new orders for a single stand (items must belong to the same stand),
/// - Retrieving order details (items, totals, pickup code),
/// - Initiating payments via Stripe (creates a PaymentIntent and returns client secret).
///
/// Base route: /api/orders  
/// Authorization: Requires the <c>Client</c> role for order creation and payment endpoints; read endpoints require the client to own the resource.
/// 
/// Payment and Stripe notes:
/// - The controller creates a Stripe PaymentIntent and stores a corresponding Payment record with status lifecycle (PENDING -> SUCCESSFUL/FAILED).
/// - Ensure Stripe secret key is supplied via configuration (e.g., <c>Stripe:SecretKey</c>) or environment variable (<c>Stripe__SecretKey</c>).
/// - Use idempotency keys for PaymentIntent creation in production to avoid duplicate charges (client or server-generated).
/// - Validate amounts precisely (store and compare using integer cents or decimal types to avoid float rounding issues).
/// - Verify Stripe webhooks server-side to finalize payment state transitions (do not trust client-side confirmation alone).
///
///  Data and security:
/// - Monetary values should be stored and computed in smallest currency unit or as decimal to avoid precision loss.
/// - Do not return sensitive payment credentials; only return the PaymentIntent client secret required by the client to complete the payment flow.
/// - Use UTC timestamps for date/time fields (<c>DateTime.UtcNow</c>).
///
/// Concurrency:
/// - Ensure order creation and payment flows are idempotent and transactional where necessary (avoid race conditions updating order/payment state).
///
/// See per-action documentation for HTTP response codes and example payloads.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Client")]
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

    /// <summary>
    /// Pay for an order using Stripe.
    /// </summary>
    /// <param name="orderId">Order ID to pay.</param>
    /// <param name="payload">Payment request payload (must include total amount).</param>
    /// <returns>
    /// <c>200 OK</c> with the Stripe client secret when the payment intent was created.  
    /// <c>404 Not Found</c> if the order does not exist.  
    /// <c>409 Conflict</c> if the order is already paid.  
    /// <c>422 Unprocessable Entity</c> if the total amount does not match (validation).  
    /// <c>500 Internal Server Error</c> if Stripe API key is not configured.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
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

    /// <summary>
    /// Create a new order.
    /// </summary>
    /// <param name="dto">Order creation data (client id, event id, items, client location, etc.).</param>
    /// <returns>
    /// <c>201 Created</c> with created order summary (pickup code, items, total).  
    /// <c>400 Bad Request</c> if the request is invalid or client is outside event geofence.  
    /// <c>404 Not Found</c> if client, event or referenced products/stand are not found.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("create_order")]
    public async Task<IActionResult> CreateOrder([FromBody] OrderCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == dto.ClientId);
        if (client == null)
            return NotFound("Client not found.");

        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == dto.EventId);
        if (ev == null)
            return NotFound("Event not found.");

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

        if (client.Age < 18 && products.Any(p => p.ProductType == ProductTypeEnum.ALCOHOL))
            return BadRequest("Clients under 18 cannot order alcoholic products.");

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

        var rng = new Random();
        var pickupCode = rng.Next(0, 1000000).ToString("D6");

        var order = new Order
        {
            Id = Guid.NewGuid(),
            ClientId = dto.ClientId,
            StandId = standId,
            EventId = dto.EventId,
            PlacedAt = DateTime.UtcNow,
            Status = OrderStatusEnum.WAIT_PAY,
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

    /// <summary>
    /// Calculate the Haversine distance between two geographic points.
    /// </summary>
    /// <param name="lat1"></param>
    /// <param name="lon1"></param>
    /// <param name="lat2"></param>
    /// <param name="lon2"></param>
    /// <returns></returns>
    private static double HaversineDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        double R = 6371000;
        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    /// <summary>
    /// Get order details for a specific client and order.
    /// </summary>
    /// <param name="clientId">Client ID owning the order.</param>
    /// <param name="orderId">Order ID to retrieve.</param>
    /// <returns>
    /// <c>200 OK</c> with order details (items, totals, pickup code, etc.).  
    /// <c>404 Not Found</c> if the client or order is not found.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

    /// <summary>
    /// Simple callback endpoint to mark an order as paid (simulating Stripe webhook).
    /// </summary>
    /// <remarks>
    /// WARNING: This is a simplified, insecure endpoint for development purposes only.
    /// In production, you should validate Stripe webhook signatures properly.
    /// </remarks>
    /// <param name="orderId">Order ID to mark as paid.</param>
    /// <param name="dto">Payload containing the Stripe payment intent ID.</param>
    /// <returns>
    /// <c>200 OK</c> when the payment is successfully marked as paid.
    /// <c>404 Not Found</c> if the order does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    [HttpPost("{orderId}/payment-callback")]
    public async Task<IActionResult> PaymentCallback(Guid orderId, [FromBody] PaymentCallbackDto dto)
    {
        var order = await _db.Orders.Include(o => o.Payment).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return NotFound(new { message = "Order not found" });

        // Create or update payment record
        if (order.Payment == null)
        {
            order.Payment = new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Amount = order.TotalAmount,
                Status = PaymentStatusEnum.SUCCESSFUL,
                StripePaymentIntentId = dto.StripePaymentIntentId
            };
            _db.Payments.Add(order.Payment);
        }
        else
        {
            order.Payment.Status = PaymentStatusEnum.SUCCESSFUL;
            if (!string.IsNullOrEmpty(dto.StripePaymentIntentId))
            {
                order.Payment.StripePaymentIntentId = dto.StripePaymentIntentId;
            }
        }

        // Once payment is confirmed the order enters the ONGOING queue
        if (order.Status == OrderStatusEnum.WAIT_PAY)
        {
            order.Status = OrderStatusEnum.ONGOING;
        }

        await _db.SaveChangesAsync();

        return Ok(new { message = "Payment marked as successful", orderId = order.Id, paymentStatus = order.Payment.Status });
    }

    /// <summary>
    /// Validate a pickup code for an order at a given stand.
    /// </summary>
    /// <remarks>
    /// Stand staff can validate that a client has picked up their order by
    /// submitting the order's <c>orderId</c> and the <c>pickupCode</c> generated
    /// at order creation. If the code matches and the order belongs to the
    /// specified stand, the order status will be changed to <c>DELIVERED</c>
    /// and a notification will be broadcast via SignalR.
    /// </remarks>
    /// <param name="standId">ID of the stand where the pickup is being validated.</param>
    /// <param name="dto">Payload containing <c>orderId</c> and <c>pickupCode</c>.</param>
    /// <returns>
    /// <c>200 OK</c> with the updated order when validation succeeds.
    /// <c>400 Bad Request</c> if the code is invalid, the order was already delivered, or model validation fails.
    /// <c>404 Not Found</c> if the order is not found for the given stand.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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
