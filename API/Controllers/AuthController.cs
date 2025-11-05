using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.Models;
using API.Services;

namespace API.Controllers;

/// <summary>
/// Controller for authentication.
/// </summary>
[ApiController]
[Route("auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _ctx;
    private readonly JwtService _jwt;

    public AuthController(AppDbContext ctx, JwtService jwt)
    {
        _ctx = ctx;
        _jwt = jwt;
    }

    /// <summary>
    /// Login endpoint to authenticate users and issue JWT tokens.
    /// </summary>
    /// <param name="dto"></param>
    /// <returns></returns>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            return Unauthorized();

        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(dto.Password);
        var hashBytes = sha256.ComputeHash(bytes);
        var hashedPassword = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

        // try admin
        var admin = _ctx.Admins.FirstOrDefault(a => a.Email == dto.Email && a.Password == hashedPassword);
        if (admin != null)
        {
            return await IssueTokens(admin.Id, "Admin", admin.Email);
        }

        var client = _ctx.Clients.FirstOrDefault(c => c.Email == dto.Email && c.Password == hashedPassword);
        if (client != null)
        {
            return await IssueTokens(client.Id, "Client", client.Email);
        }

        var stand = _ctx.Stands.FirstOrDefault(s => s.Email == dto.Email && s.Password == hashedPassword);
        if (stand != null)
        {
            return await IssueTokens(stand.Id, "Stand", stand.Email);
        }


        var events = _ctx.Events.FirstOrDefault(e => e.Email == dto.Email && e.Password == hashedPassword);
        if (events != null)
        {
            return await IssueTokens(events.Id, "Event", events.Email);
        }

        return Unauthorized();
    }

    /// <summary>
    /// Issue JWT access and refresh tokens.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="userType"></param>
    /// <param name="email"></param>
    /// <returns></returns>
    private async Task<IActionResult> IssueTokens(Guid userId, string userType, string email)
    {
        var roles = new System.Collections.Generic.List<string>();
        string? idAdmin = null;
        if (!string.IsNullOrWhiteSpace(userType)) roles.Add(userType);

        if (userType == "Stand" || userType == "Admin" || userType == "Event")
        {
            idAdmin = userId.ToString();
        }


        var access = _jwt.GenerateAccessToken(userId, roles, email, idAdmin);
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

    /// <summary>
    /// Refresh JWT tokens.
    /// </summary>
    /// <param name="dto"></param>
    /// <returns></returns>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] AuthResponseDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Refresh))
            return BadRequest();

        var existing = _ctx.RefreshTokens.FirstOrDefault(r => r.Token == dto.Refresh);
        if (existing == null || existing.Revoked || existing.ExpiresAt <= DateTime.UtcNow)
            return Unauthorized();

        existing.Revoked = true;

        var roles = new System.Collections.Generic.List<string>();
        string? idAdmin = null;
        if (!string.IsNullOrWhiteSpace(existing.UserType)) roles.Add(existing.UserType!);

        if (existing.UserType == "Stand" || existing.UserType == "Admin" || existing.UserType == "Event")
        {
            idAdmin = existing.UserId.ToString();
        }

        var access = _jwt.GenerateAccessToken(existing.UserId, roles, "", idAdmin);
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

    /// <summary>
    /// Logout and revoke refresh token.
    /// </summary>
    /// <param name="dto"></param>
    /// <returns></returns>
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
