using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.Models;
using API.Hubs;
using Microsoft.AspNetCore.SignalR;


namespace API.Controllers;

/// <summary>
/// Controller for managing stands.
/// </summary>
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
    /// <returns></returns>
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
    /// <param name="standId"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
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
            stand.Password = dto.Password;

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
    /// <param name="standId"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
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
    /// View stand menu (list of products).
    /// </summary>
    /// <param name="standId"></param>
    /// <returns></returns>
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
            })
            .ToListAsync();

        return Ok(products);
    }

    /// <summary>
    /// Get product details by ID.
    /// </summary>
    /// <param name="standId"></param>
    /// <param name="productId"></param>
    /// <returns></returns>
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
    /// Change stand status (open/close).
    /// </summary>
    /// <param name="standId"></param>
    /// <param name="targetStatus"></param>
    /// <returns></returns>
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
    /// Open or close the stand.
    /// </summary>
    /// <param name="standId"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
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
    /// Change order status and send notification.
    /// </summary>
    /// <param name="standId"></param>
    /// <param name="orderId"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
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
    /// Create a new post in the stand's feed.
    /// </summary>
    /// <param name="standId"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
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
    /// <param name="standId"></param>
    /// <param name="postId"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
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
    /// <param name="standId"></param>
    /// <param name="postId"></param>
    /// <returns></returns>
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
    /// Get feed posts from a stand.
    /// </summary>
    /// <param name="standId"></param>
    /// <returns></returns>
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
                fp.Text,
                fp.CreatedAt
            }).ToListAsync();

        if (posts == null)
            return NotFound("Posts not found");

        return Ok(posts);
    }

    /// <summary>
    /// List all ratings for a stand.
    /// </summary>
    /// <param name="standId"></param>
    /// <returns></returns>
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

}
