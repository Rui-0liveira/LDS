using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;
using Microsoft.Data.SqlClient;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StandsController : ControllerBase
{
    private readonly AppDbContext _context;

    public StandsController(AppDbContext context)
    {
        _context = context;
    }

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

    // POST: api/stands/{standId}/validate-pickup
    [HttpPost("{standId:guid}/validate-pickup")]
    public async Task<IActionResult> ValidatePickup([FromRoute] Guid standId, [FromBody] ValidatePickupDto dto)
    {
        // basic existence
        var order = await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == dto.OrderId);
        if (order == null) return NotFound(new { message = "Order not found." });

        // ensure the order belongs to this stand
        if (order.StandId != standId) return BadRequest(new { message = "Stand mismatch." });

        // quick check: if pickup code mismatch, reject
        if (order.PickupCode != dto.PickupCode) return BadRequest(new { message = "Invalid pickup code." });

        // atomic update: set Status = DELIVERED only if current status is DONE
        var targetStatus = OrderStatusEnum.DELIVERED.ToString();
        var requiredStatus = OrderStatusEnum.DONE.ToString();

        var rows = await _context.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE orders
            SET Status = {targetStatus}
            WHERE Id = {dto.OrderId} AND PickupCode = {dto.PickupCode} AND StandId = {standId} AND Status = {requiredStatus}
        ");

        if (rows == 1)
            return Ok(new { message = "Pickup validated." });

        // determine reason
        var fresh = await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == dto.OrderId);
        if (fresh == null) return NotFound();
        if (fresh.Status == OrderStatusEnum.DELIVERED) return BadRequest(new { message = "Order already delivered." });
        if (fresh.PickupCode != dto.PickupCode) return BadRequest(new { message = "Invalid pickup code." });
        return BadRequest(new { message = "Order state not valid for pickup." });
    }

    [HttpPut("{standId}/edit_info")]
    public async Task<IActionResult> EditInfo([FromRoute] Guid standId, [FromBody] API.Models.StandEditDto dto)
    {
        var stand = await _context.Stands.Include(s => s.Event).FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound();

        if (dto.Email != null && dto.Email.Length > 25)
            return BadRequest("Email must not exceed 25 characters.");
        if (dto.Name != null && dto.Name.Length > 50)
            return BadRequest("Name must not exceed 50 characters.");
        if (dto.Password != null && dto.Password.Length > 25)
            return BadRequest("Password must not exceed 25 characters.");

        if (!string.IsNullOrEmpty(dto.Email) && dto.Email != stand.Email)
        {
            var existing = await _context.Stands.AsNoTracking()
                .FirstOrDefaultAsync(s => s.EventId == stand.EventId && s.Email == dto.Email);
            if (existing != null)
                return Conflict("Email is already in use for this event.");
            stand.Email = dto.Email;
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
    public async Task<IActionResult> CreateProduct([FromRoute] Guid standId, [FromBody] API.Models.ProductCreateDto dto)
    {
        var stand = await _context.Stands.FirstOrDefaultAsync(s => s.Id == standId);
        if (stand == null)
            return NotFound();

        if (dto.Name.Length > 50)
            return BadRequest("Name must not exceed 50 characters.");
        if (dto.Description.Length > 100)
            return BadRequest("Description must not exceed 100 characters.");

        var existing = await _context.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.StandId == standId && p.Name == dto.Name);
        if (existing != null)
            return Conflict("A product with that name already exists for this stand.");

        var product = new API.Models.Product
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            IsActive = dto.IsActive,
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
            return NotFound();

        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.StandId == standId)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.Price,
                p.IsActive,
                p.ProductType,
                p.StandId
            })
            .ToListAsync();

        return Ok(products);
    }

    [HttpGet("{standId}/view_stand_info")]
    public async Task<IActionResult> ViewStandInfo([FromRoute] Guid standId)
    {
        var stand = await _context.Stands
            .AsNoTracking()
            .Where(s => s.Id == standId)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Type,
                s.Status
            })
            .FirstOrDefaultAsync();

        if (stand == null)
            return NotFound();

        return Ok(stand);
    }


}
