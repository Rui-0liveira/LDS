using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;
using API.Hubs;
using API.Controllers.DTO;
using Microsoft.AspNetCore.SignalR;


namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StandsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IHubContext<NotificationsHub> _hubContext;

    public StandsController(AppDbContext context, IHubContext<NotificationsHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    // Backwards-compatible constructor for tests or simple construction where hub notifications are not needed
    public StandsController(AppDbContext context) : this(context, new API.Hubs.NoopHubContext<NotificationsHub>()) { }

    //------------------------Endpoints---------------------------
    [HttpGet]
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

    [HttpPost("{standId}/edit_info")]
    public async Task<IActionResult> EditInfo([FromRoute] Guid standId, [FromBody] StandEditDto dto)
    {
        var stand = await _context.Stands.Include(s => s.Event).FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound();

        // var validateemail = await _context.Stands.AsNoTracking().FirstOrDefaultAsync(st => st.Email == dto.Email);
        // if (validateemail != null)
        //     return BadRequest("The new email is already in use");

        // if (dto.Email != null && dto.Email.Length > 256)
        //     return BadRequest("Email must not exceed 256 characters.");
        // if (dto.Name != null && dto.Name.Length > 256)
        //     return BadRequest("Name must not exceed 256 characters.");
        // if (dto.Password != null && dto.Password.Length > 256)
        //     return BadRequest("Password must not exceed 256 characters.");

        // if (!string.IsNullOrEmpty(dto.Email) && dto.Email != stand.Email)
        // {
        //     var existing = await _context.Stands.AsNoTracking()
        //         .FirstOrDefaultAsync(s => s.EventId == stand.EventId && s.Email == dto.Email);
        //     if (existing != null)
        //         return Conflict("Email is already in use for this event.");
        //     stand.Email = dto.Email;
        // }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!string.IsNullOrEmpty(dto.Name))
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

    [HttpPost("{standId}/create_product")]
    public async Task<IActionResult> CreateProduct([FromRoute] Guid standId, [FromBody] ProductCreateDto dto)
    {
        var stand = await _context.Stands.FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound();

        // if (dto.Name.Length > 256)
        //     return BadRequest("Name must not exceed 256 characters.");
        // if (dto.Description.Length > 1000)
        //     return BadRequest("Description must not exceed 1000 characters.");

        // var existing = await _context.Products.AsNoTracking()
        //     .FirstOrDefaultAsync(p => p.StandId == standId && p.Name == dto.Name);
        // if (existing != null)
        //     return Conflict("A product with that name already exists for this stand.");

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

        var uri = $"/api/stands/{standId}/products/{product.Id}";
        return Created(uri, result);
    }

    [HttpGet("{standId}/view_stand_menu")]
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

    [HttpGet("{standId}/view_product/{productId}")]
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

    [HttpPost("{standId}/open_close")]
    public async Task<IActionResult> OpenOrCloseBody([FromRoute] Guid standId, [FromBody] StandUpdateStatusDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return await ChangeStandStatusAsync(standId, dto.Status);
    }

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

    [HttpPost("{standId}/validate_pickup")]
    public async Task<IActionResult> ValidatePickupCode([FromRoute] Guid standId, [FromBody] StandValidatePickupDto dto)
    {
        var order = await _context.Orders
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

        await _context.SaveChangesAsync();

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

    [HttpGet("view_feed/{standId}")]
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

    [HttpGet("{standId}/list_all_stand_ratings")]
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
