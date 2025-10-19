using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using API.Data;
using API.Models;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminsController : ControllerBase
{
    private readonly AppDbContext _context;

    public AdminsController(AppDbContext context)
    {
        _context = context;
    }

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

    // endpoint para criar contas cliente
    [HttpPost("add_client")]
    public async Task<IActionResult> CreateClient([FromBody] ClientCreateDto dto)
    {

        var existingClient = await _context.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Email == dto.Email);

        if (existingClient != null)
            return Conflict("Email is already in use.");

        if (dto.Email.Length > 25)
            return BadRequest("Email must not exceed 25 characters.");
        if (dto.Name.Length > 50)
            return BadRequest("Name must not exceed 50 characters.");
        if (dto.Password.Length > 25)
            return BadRequest("Password must not exceed 25 characters.");

        if (!int.TryParse(dto.Age, out var parsedAge))
            return BadRequest("Age must be a valid integer.");

        var client = new Client
        {
            Name = dto.Name,
            Email = dto.Email,
            Password = dto.Password,
            Age = parsedAge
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
    


    // endpoint para criar contas admin
    [HttpPost("add_admin")]
    public async Task<IActionResult> CreateAdmin([FromBody] AdminCreateDto dto)
    {
        var existingAdmin = await _context.Admins
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Email == dto.Email);
        if (existingAdmin != null)
            return Conflict("Email is already in use.");

        if (dto.Email.Length > 25)
            return BadRequest("Email must not exceed 25 characters.");
        if (dto.Name.Length > 50)
            return BadRequest("Name must not exceed 50 characters.");
        if (dto.Password.Length > 25)
            return BadRequest("Password must not exceed 25 characters.");
            
        if (!Enum.TryParse<AdminRoleEnum>(dto.Role, true, out var parsedRole))
            return BadRequest("Invalid role.");

        var admin = new Admin
        {
            Name = dto.Name,
            Email = dto.Email,
            Password = dto.Password,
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
}
