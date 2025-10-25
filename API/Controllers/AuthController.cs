using System;
using System.Linq;
using System.Threading.Tasks;
using API.Data;
using API.Models;
using API.Services;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _ctx;
    private readonly JwtService _jwt;

    public AuthController(AppDbContext ctx, JwtService jwt)
    {
        _ctx = ctx;
        _jwt = jwt;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            return Unauthorized();

        // try admin
        var admin = _ctx.Admins.FirstOrDefault(a => a.Email == dto.Email && a.Password == dto.Password);
        if (admin != null)
        {
            return await IssueTokens(admin.Id, "Admin", admin.Email);
        }

        var client = _ctx.Clients.FirstOrDefault(c => c.Email == dto.Email && c.Password == dto.Password);
        if (client != null)
        {
            return await IssueTokens(client.Id, "Client", client.Email);
        }

        var stand = _ctx.Stands.FirstOrDefault(s => s.Email == dto.Email && s.Password == dto.Password);
        if (stand != null)
        {
            return await IssueTokens(stand.Id, "Stand", stand.Email);
        }

        return Unauthorized();
    }

    private async Task<IActionResult> IssueTokens(Guid userId, string userType, string email)
    {
        var access = _jwt.GenerateAccessToken(userId, userType, email);
        var refresh = _jwt.GenerateRefreshToken();

        var rt = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = refresh,
            UserId = userId,
            UserType = userType,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            Revoked = false
        };

        _ctx.RefreshTokens.Add(rt);
        await _ctx.SaveChangesAsync();

        return Ok(new AuthResponseDto { Access = access, Refresh = refresh });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] AuthResponseDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Refresh))
            return BadRequest();

        var existing = _ctx.RefreshTokens.FirstOrDefault(r => r.Token == dto.Refresh);
        if (existing == null || existing.Revoked || existing.ExpiresAt <= DateTime.UtcNow)
            return Unauthorized();

        // revoke old
        existing.Revoked = true;

        var access = _jwt.GenerateAccessToken(existing.UserId, existing.UserType ?? "", "");
        var newRefresh = _jwt.GenerateRefreshToken();

        var newRt = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = newRefresh,
            UserId = existing.UserId,
            UserType = existing.UserType,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            Revoked = false
        };

        _ctx.RefreshTokens.Add(newRt);
        await _ctx.SaveChangesAsync();

        return Ok(new AuthResponseDto { Access = access, Refresh = newRefresh });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] AuthResponseDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Refresh))
            return BadRequest();

        var existing = _ctx.RefreshTokens.FirstOrDefault(r => r.Token == dto.Refresh);
        if (existing == null)
            return NoContent();

        existing.Revoked = true;
        await _ctx.SaveChangesAsync();

        return NoContent();
    }
}
