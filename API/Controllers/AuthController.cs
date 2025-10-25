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
        // build roles and IDAdmin according to rules:
        // - always include the base userType (Admin/Client/Stand)
        // - if Admin with AdminRoleEnum.EVENT also add "EventAdmin"
        // - IDAdmin is null except for Stand (stand.Id) and EventAdmin (EventId)
        var roles = new System.Collections.Generic.List<string>();
        string? idAdmin = null;
        if (!string.IsNullOrWhiteSpace(userType)) roles.Add(userType);

        if (userType == "Stand")
        {
            // for Stand, IDAdmin should be the stand id
            idAdmin = userId.ToString();
        }

        if (userType == "Admin")
        {
            // check if this admin is an Event admin
            var adminEntity = _ctx.Admins.FirstOrDefault(a => a.Id == userId);
            if (adminEntity != null)
            {
                // Admin has an internal Role enum (APP or EVENT) -> if EVENT add EventAdmin role
                if (adminEntity.Role.ToString().Equals("EVENT", StringComparison.OrdinalIgnoreCase))
                {
                    roles.Add("EventAdmin");

                    // try to find an EventId for this admin in event_admins
                    var ea = _ctx.EventAdmins.FirstOrDefault(e => e.UserId == userId);
                    if (ea != null)
                    {
                        idAdmin = ea.EventId.ToString();
                    }
                }
            }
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

        // build roles and IDAdmin similar to IssueTokens
        var roles = new System.Collections.Generic.List<string>();
        string? idAdmin = null;
        if (!string.IsNullOrWhiteSpace(existing.UserType)) roles.Add(existing.UserType!);

        if (existing.UserType == "Stand")
        {
            idAdmin = existing.UserId.ToString();
        }

        if (existing.UserType == "Admin")
        {
            var adminEntity = _ctx.Admins.FirstOrDefault(a => a.Id == existing.UserId);
            if (adminEntity != null && adminEntity.Role.ToString().Equals("EVENT", StringComparison.OrdinalIgnoreCase))
            {
                roles.Add("EventAdmin");
                var ea = _ctx.EventAdmins.FirstOrDefault(e => e.UserId == existing.UserId);
                if (ea != null)
                {
                    idAdmin = ea.EventId.ToString();
                }
            }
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
