using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.Models;
using API.Hubs;
using Microsoft.AspNetCore.SignalR;


namespace API.Controllers;

/// <summary>
/// Controller responsible for stand owner operations and public stand discovery.
/// </summary>
/// <remarks>
/// Exposes endpoints for:
/// - Public discovery: list stands, view stand menu, view products and feed posts (anonymous access),
/// - Stand owner operations (requires the <c>StandOwner</c> policy): edit stand info, create products, open/close stand, manage orders, and manage feed posts,
/// - Real-time notifications: order status changes are broadcast via SignalR (<see cref="NotificationsHub"/>).
///
/// Base route: /api/stands  
/// Authorization: The controller requires the <c>StandOwner</c> policy by default. Individual read endpoints are explicitly allowed anonymous access where appropriate.
///
/// Important production notes:
/// - Do not return or expose password hashes in any responses. Password changes should be applied via a dedicated secure endpoint that validates current password and stores a modern hash (bcrypt/argon2).
/// - Use UTC timestamps (<c>DateTime.UtcNow</c>) for created/updated times.
/// - Validate and sanitize feed/post content to avoid XSS or abusive text in notifications.
/// - Prefer returning explicit DTOs for requests and responses to ensure stable Swagger schemas (avoid anonymous objects in responses).
/// - SignalR: consider broadcasting only minimal data required by clients and include authorization checks before sending sensitive notifications.
/// - Logging: replace ad-hoc Console writes with structured logging (ILogger) and include correlation ids for tracing.
/// - Concurrency: protect state-changing endpoints with optimistic concurrency or database transactions where appropriate.
/// - Rate-limit and validate endpoints that trigger broadcasts to avoid notification floods.
///
/// See each action for specific HTTP response codes and example payloads.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "StandOwner")]
public class StandsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IHubContext<NotificationsHub> _hubContext;

    [ActivatorUtilitiesConstructor]
    public StandsController(AppDbContext context, IHubContext<NotificationsHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    // Backwards-compatible constructor for tests or simple construction where hub notifications are not needed
    public StandsController(AppDbContext context) : this(context, new API.Hubs.NoopHubContext<NotificationsHub>()) { }

    //------------------------Endpoints---------------------------
    /// <summary>
    /// Get all stands and their respective information.
    /// </summary>
    /// <remarks>
    /// Returns a list of all stands with event and location info.
    /// 
    /// TODO: Add eventId query parameter to filter stands by event on the backend.
    /// Currently, clients must filter by eventName after receiving all stands.
    /// Example: GET /api/stands?eventId={guid}
    /// </remarks>
    /// <returns>
    /// <c>200 OK</c> with a list of stands.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpGet]
    [AllowAnonymous]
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

    /// <summary>
    /// Edit stand information.
    /// </summary>
    /// <param name="standId">ID of the stand to edit.</param>
    /// <param name="dto">Object containing the updated stand data.</param>
    /// <returns>
    /// <c>200 OK</c> with updated stand info.  
    /// <c>400 Bad Request</c> if validation fails.  
    /// <c>404 Not Found</c> if the stand does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("{standId}/edit_info")]
    public async Task<IActionResult> EditInfo([FromRoute] Guid standId, [FromBody] StandEditDto dto)
    {
        var stand = await _context.Stands.Include(s => s.Event).FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound("Stand not found");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!string.IsNullOrWhiteSpace(dto.Name))
            stand.Name = dto.Name;

        if (!string.IsNullOrEmpty(dto.Password))
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(dto.Password);
            var hashBytes = sha256.ComputeHash(bytes);
            var hashedPassword = BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
            stand.Password = hashedPassword;
        }

        if (dto.Type.HasValue)
            stand.Type = dto.Type.Value;

        await _context.SaveChangesAsync();

        var result = new
        {
            stand.Id,
            stand.Name,
            stand.Email,
            stand.Type,
        };

        return Ok(result);
    }

    /// <summary>
    /// Create a new product for the stand.
    /// </summary>
    /// <param name="standId">ID of the stand creating the product.</param>
    /// <param name="dto">Object containing the product details.</param>
    /// <returns>
    /// <c>200 OK</c> with created product data.  
    /// <c>400 Bad Request</c> if validation fails.  
    /// <c>404 Not Found</c> if the stand does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("{standId}/create_product")]
    public async Task<IActionResult> CreateProduct([FromRoute] Guid standId, [FromBody] ProductCreateDto dto)
    {
        var stand = await _context.Stands.FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound("Stand not found");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            IsActive = true,
            ProductType = dto.ProductType,
            StandId = standId
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        var result = new
        {
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.IsActive,
            product.ProductType,
            product.StandId
        };

        return Ok(result);
    }

    /// <summary>
    /// Change the active status of a product (activate/deactivate).
    /// </summary>
    /// <param name="standId">ID of the stand that owns the product.</param>
    /// <param name="productId">ID of the product to update.</param>
    /// <returns>
    /// <c>200 OK</c> with updated product info.  
    /// <c>404 Not Found</c> if the stand or product does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPut("{standId}/change_product_status/{productId}")]
    public async Task<IActionResult> ChangeProductStatus([FromRoute] Guid standId, [FromRoute] Guid productId)
    {
        var stand = await _context.Stands.FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound("Stand not found");

        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId && p.StandId == standId);
        if (product == null)
            return NotFound("Product not found in this stand");

        product.IsActive = !product.IsActive;
        await _context.SaveChangesAsync();

        var result = new
        {
            product.Id,
            product.Name,
            product.Price,
            product.IsActive,
        };

        return Ok(result);
    }

    /// <summary>
    /// View the menu (products) of a stand.
    /// </summary>
    /// <param name="standId">ID of the stand whose menu will be returned.</param>
    /// <returns>
    /// <c>200 OK</c> with list of products.  
    /// <c>404 Not Found</c> if the stand does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{standId}/view_stand_menu")]
    [AllowAnonymous]
    public async Task<IActionResult> ViewStandMenu([FromRoute] Guid standId)
    {
        var exists = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);
        if (!exists)
            return NotFound("Stand not found");

        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.StandId == standId)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Price,
                p.IsActive,
                p.ProductType
            })
            .ToListAsync();

        return Ok(products);
    }

    /// <summary>
    /// Get product details by ID for the specified stand.
    /// </summary>
    /// <remarks>
    /// Returns the product information if it exists under the specified stand.
    /// </remarks>
    /// <param name="standId">ID of the stand that owns the product.</param>
    /// <param name="productId">ID of the product to retrieve.</param>
    /// <returns>A list containing the product details, or a 404 error if not found.</returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{standId}/view_product/{productId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductById([FromRoute] Guid standId, [FromRoute] Guid productId)
    {
        var stand = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);
        if (!stand)
            return NotFound("Stand not found");

        var product = await _context.Products.AsNoTracking()
            .Where(p => p.Id == productId && p.StandId == standId)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.Price,
                p.ProductType,
                p.IsActive
            }).ToListAsync();

        if (product == null)
            return NotFound("Product not found");

        return Ok(product);
    }

    /// <summary>
    /// Update product information.
    /// </summary>
    /// <param name="standId">ID of the stand that owns the product.</param>
    /// <param name="productId">ID of the product to update.</param>
    /// <param name="dto">Object containing the updated product data.</param>
    /// <returns>
    /// <c>200 OK</c> if the product was updated successfully.
    /// <c>404 Not Found</c> if the stand or product does not exist.
    /// <c>400 Bad Request</c> if the provided data is invalid.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPut("{standId}/update_product_info/{productId}")]
    public async Task<IActionResult> UpdateProductInfo([FromRoute] Guid standId, [FromRoute] Guid productId, [FromBody] ProductUpdateDto dto)
    {
        var stand = await _context.Stands.FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound("Stand not found");

        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId && p.StandId == standId);
        if (product == null)
            return NotFound("Product not found");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!string.IsNullOrWhiteSpace(dto.Name))
            product.Name = dto.Name;

        if (!string.IsNullOrWhiteSpace(dto.Description))
            product.Description = dto.Description;

        if (dto.Price > 0)
            product.Price = dto.Price;

        if (dto.ProductType != ProductTypeEnum.OTHER)
            product.ProductType = dto.ProductType;

        await _context.SaveChangesAsync();

        return Ok(product);
    }

    /// <summary>
    /// Updates the status of a stand (open or closed).
    /// </summary>
    /// <remarks>
    /// This is an internal helper method used by public endpoints to
    /// change the stand's current status. 
    ///
    /// If the stand already has the desired status, the method returns 
    /// <c>200 OK</c> with both previous and current status shown as the same.
    /// </remarks>
    /// <param name="standId">The unique identifier of the stand.</param>
    /// <param name="targetStatus">The desired stand status (OPEN or CLOSED).</param>
    /// <returns>
    /// Returns:
    /// <list type="bullet">
    /// <item><description><c>404 Not Found</c> if the stand does not exist.</description></item>
    /// <item><description><c>200 OK</c> with previous and current status information.</description></item>
    /// </list>
    /// </returns>
    private async Task<IActionResult> ChangeStandStatusAsync(Guid standId, StandStatusEnum targetStatus)
    {
        var stand = await _context.Stands.FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound("Stand not found.");

        if (stand.Status == targetStatus)
        {
            return Ok(new { stand.Id, stand.Name, PreviousStatus = stand.Status, CurrentStatus = stand.Status });
        }

        var previous = stand.Status;
        stand.Status = targetStatus;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            stand.Id,
            stand.Name,
            PreviousStatus = previous,
            CurrentStatus = stand.Status
        });
    }


    /// <summary>
    /// Opens or closes a stand.
    /// </summary>
    /// <remarks>
    /// Allows a stand owner to change the stand status by sending the desired status in the request body.
    /// </remarks>
    /// <param name="standId">ID of the stand to update.</param>
    /// <param name="dto">Object containing the new status (OPEN or CLOSED).</param>
    /// <returns>
    /// <c>200 OK</c> if the status was changed (or already had that status).  
    /// <c>400 Bad Request</c> if the request body is invalid.  
    /// <c>404 Not Found</c> if the stand does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("{standId}/open_close")]
    public async Task<IActionResult> OpenOrCloseBody([FromRoute] Guid standId, [FromBody] StandUpdateStatusDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return await ChangeStandStatusAsync(standId, dto.Status);
    }

    /// <summary>
    /// Change the status of an order and send a notification.
    /// </summary>
    /// <remarks>
    /// Updates the order status and notifies clients in real-time via SignalR.
    /// </remarks>
    /// <param name="standId">ID of the stand the order belongs to.</param>
    /// <param name="orderId">ID of the order to update.</param>
    /// <param name="dto">Object containing the new order status.</param>
    /// <returns>
    /// <c>200 OK</c> if the status was updated.  
    /// <c>400 Bad Request</c> if the request body is invalid.  
    /// <c>404 Not Found</c> if the order does not exist in this stand.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("{standId}/change_status/{orderId}")]
    public async Task<IActionResult> ChangeOrderStatus([FromRoute] Guid standId, [FromRoute] Guid orderId, [FromBody] ChangeOrderStatusDto dto)
    {
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.StandId == standId);
        if (order == null)
            return NotFound("Order not found in this stand");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        order.Status = dto.Status;
        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
        {
            orderId = order.Id,
            newStatus = order.Status.ToString(),
            message = $"O pedido #{order.Id} mudou para {order.Status}",
            timestamp = DateTime.UtcNow
        });

        Console.WriteLine($"[NOTIFICAÇÃO] Pedido #{order.Id} mudou para {order.Status}");

        return Ok(order);
    }

    /// <summary>
    /// List all active (ongoing or done) orders for a stand.
    /// </summary>
    /// <param name="standId">ID of the stand.</param>
    /// <returns>
    /// <c>200 OK</c> with grouped orders. <c>404 Not Found</c> if the stand does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{standId}/active_orders")]
    public async Task<IActionResult> GetActiveOrders([FromRoute] Guid standId)
    {
        var standExists = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);
        if (!standExists)
            return NotFound("Stand not found");

        var orders = await _context.Orders
            .AsNoTracking()
            .Where(o => o.StandId == standId && (o.Status == OrderStatusEnum.ONGOING || o.Status == OrderStatusEnum.DONE))
            .OrderBy(o => o.PlacedAt)
            .Select(o => new
            {
                o.Id,
                o.Status,
                o.PlacedAt,
                o.TotalAmount,
                o.PickupCode,
                o.QueuePosition,
                o.EtaMinutes,
                ClientName = o.Client != null ? o.Client.Name : null,
                Items = o.Items.Select(i => new
                {
                    i.ProductId,
                    ProductName = i.Product != null ? i.Product.Name : null,
                    i.Quantity,
                    i.LineTotal
                }).ToList()
            })
            .ToListAsync();

        var response = new
        {
            ongoing = orders.Where(o => o.Status == OrderStatusEnum.ONGOING).ToList(),
            done = orders.Where(o => o.Status == OrderStatusEnum.DONE).ToList()
        };

        return Ok(response);
    }

    /// <summary>
    /// Create a new post in the stand's feed.
    /// </summary>
    /// <param name="standId">ID of the stand creating the post.</param>
    /// <param name="dto">Object containing the post text.</param>
    /// <returns>
    /// <c>200 OK</c> with created post.  
    /// <c>400 Bad Request</c> if validation fails.  
    /// <c>404 Not Found</c> if the stand does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("{standId}/make_post")]
    public async Task<IActionResult> CreateNewFeedPost([FromRoute] Guid standId, [FromBody] CreateFeedPostDto dto)
    {
        var stand = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);
        if (!stand)
            return NotFound("Stand not found");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var post = new FeedPost
        {
            Id = Guid.NewGuid(),
            Text = dto.Text,
            CreatedAt = DateTime.UtcNow,
            StandId = standId
        };

        _context.FeedPosts.Add(post);
        await _context.SaveChangesAsync();

        return Ok(post);
    }

    /// <summary>
    /// Edit a post in the stand's feed.
    /// </summary>
    /// <param name="standId">ID of the stand that owns the post.</param>
    /// <param name="postId">ID of the post to edit.</param>
    /// <param name="dto">Object containing the updated text.</param>
    /// <returns>
    /// <c>200 OK</c> if updated successfully.  
    /// <c>400 Bad Request</c> if validation fails.  
    /// <c>404 Not Found</c> if the stand or post does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("{standId}/edit_post/{postId}")]
    public async Task<IActionResult> EditPostFromFeed([FromRoute] Guid standId, [FromRoute] Guid postId, [FromBody] CreateFeedPostDto dto)
    {
        var stand = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);
        if (!stand)
            return NotFound("Stand not found");

        var post = await _context.FeedPosts.FirstOrDefaultAsync(fp => fp.Id == postId && fp.StandId == standId);
        if (post == null)
            return NotFound("Post not found in this stand");

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!string.IsNullOrEmpty(dto.Text))
            post.Text = dto.Text;

        post.CreatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(post);
    }

    /// <summary>
    /// Delete a post from the stand's feed.
    /// </summary>
    /// <param name="standId">ID of the stand.</param>
    /// <param name="postId">ID of the post to delete.</param>
    /// <returns>
    /// <c>200 OK</c> if deleted successfully.  
    /// <c>404 Not Found</c> if the stand or post does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpDelete("{standId}/delete_post/{postId}")]
    public async Task<IActionResult> DeletePostFromFeed([FromRoute] Guid standId, [FromRoute] Guid postId)
    {
        var stand = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);
        if (!stand)
            return NotFound("Stand not found");

        var post = await _context.FeedPosts.FirstOrDefaultAsync(fp => fp.Id == postId && fp.StandId == standId);
        if (post == null)
            return NotFound("Post not found");

        _context.FeedPosts.Remove(post);
        await _context.SaveChangesAsync();

        return Ok("Delete successfull");
    }

    /// <summary>
    /// Get all feed posts from a stand.
    /// </summary>
    /// <param name="standId">ID of the stand.</param>
    /// <returns>
    /// <c>200 OK</c> a list of posts.  
    /// <c>404 Not Found</c> if the stand or no posts exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("view_feed/{standId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetFeedFromStand([FromRoute] Guid standId)
    {
        var stand = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);
        if (!stand)
            return NotFound("Stand not found");

        var posts = await _context.FeedPosts.AsNoTracking()
            .Where(fp => fp.StandId == standId)
            .Select(fp => new
            {
                fp.Id,
                fp.Text,
                fp.CreatedAt,
                StandId = fp.StandId
            }).ToListAsync();

        if (posts == null)
            return NotFound("Posts not found");

        return Ok(posts);
    }

    /// <summary>
    /// List all ratings for a stand.
    /// </summary>
    /// <param name="standId">ID of the stand.</param>
    /// <returns>
    /// <c>200 OK</c> a list of ratings.  
    /// <c>404 Not Found</c> if the stand or no ratings exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{standId}/list_all_stand_ratings")]
    [AllowAnonymous]
    public async Task<IActionResult> ListAllStandRatings([FromRoute] Guid standId)
    {
        var stand = await _context.Stands.FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound("Stand not found");

        var ratings = await _context.Ratings.AsNoTracking()
            .Where(r => r.StandId == standId)
            .Select(r => new
            {
                r.Score,
                r.Body
            }).ToListAsync();

        if (ratings.Count == 0)
            return NotFound("Ratings not found");

        return Ok(ratings);
    }

    /// <summary>
    /// Retrieve metrics for a specific stand.
    /// </summary>
    /// <remarks>
    /// Returns aggregated information about the stand such as total number of orders,
    /// total revenue from delivered orders, and the best selling product (by
    /// quantity sold and revenue). The method executes queries sequentially to
    /// avoid concurrent operations on the same <c>DbContext</c> instance.
    /// </remarks>
    /// <param name="standId">ID of the stand to collect metrics for.</param>
    /// <returns>
    /// <c>200 OK</c> with a JSON payload containing orders count, total revenue and best seller info.
    /// <c>404 Not Found</c> if the stand does not exist.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{standId}/metrics")]
    public async Task<IActionResult> GetStandMetrics([FromRoute] Guid standId)
    {
        var standExists = await _context.Stands.AsNoTracking().AnyAsync(s => s.Id == standId);

        if (!standExists)
            return NotFound("Stand not found");

        var ordersQuery = _context.Orders.AsNoTracking().Where(o => o.StandId == standId);

        var deliveredOrdersQuery = ordersQuery.Where(o => o.Status == OrderStatusEnum.DELIVERED);

        // Note: do not run multiple EF Core queries concurrently on the same DbContext
        // because DbContext is not thread-safe. Execute sequentially to avoid
        // "A second operation was started on this context instance" exceptions.
        var ordersCount = await ordersQuery.CountAsync();

        var totalRevenueNullable = await deliveredOrdersQuery.Select(o => (double?)o.TotalAmount).SumAsync();

        var bestSellerResult = await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.StandId == standId && oi.Order.Status == OrderStatusEnum.DELIVERED)
            .GroupBy(oi => new { oi.ProductId, oi.Product.Name })
            .Select(g => new
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.Name,
                QuantitySold = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => (double)x.LineTotal)
            })
            .OrderByDescending(x => x.QuantitySold)
            .ThenByDescending(x => x.Revenue)
            .FirstOrDefaultAsync();

        var metrics = new StandMetricsDto
        {
            OrdersCount = ordersCount,
            TotalRevenue = totalRevenueNullable ?? 0.0,
            BestSeller = bestSellerResult == null
                ? null
                : new BestSellerDto
                {
                    ProductId = bestSellerResult.ProductId,
                    ProductName = bestSellerResult.ProductName,
                    QuantitySold = bestSellerResult.QuantitySold,
                    Revenue = bestSellerResult.Revenue
                }
        };

        return Ok(metrics);
    }

}
