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
/// Authentication controller responsible for issuing and managing JWT tokens.
/// </summary>
/// <remarks>
/// Provides authentication endpoints for all supported user types (Admin, Client, Stand, Event).
///  
/// Key responsibilities:
/// - Authenticate users and validate credentials,
/// - Issue JWT access and refresh tokens,
/// - Renew expired access tokens using valid refresh tokens,
/// - Revoke refresh tokens on logout.
///
/// Base route: /auth  
/// Authentication: Anonymous access allowed (login and token refresh flow)  
///
/// Security notes:
/// - All passwords must be provided already hashed on creation; this controller only validates hashes.
/// - Refresh tokens are stored server-side and individually revocable.
/// - Multi-role handling through token claims (Admin, Client, Stand, Event).
///
/// Response format: <c>application/json</c> with <see cref="AuthResponseDto"/> when applicable.
///
/// Refer to each action for detailed return codes and usage examples.
/// </remarks>
[ApiController]
[Route("/api/auth")]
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
    /// <param name="dto">User credentials (email + password).</param>
    /// <returns>
    /// <c>200 OK</c> with access + refresh tokens (AuthResponseDto) on success.  
    /// <c>401 Unauthorized</c> if credentials are invalid.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var isMobileApp = IsFrontOfficeRequest();
  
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
            if (isMobileApp) return Forbid("Apenas Clientes podem autenticar no app móvel.");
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
            if (isMobileApp) return Forbid("Apenas Clientes podem autenticar no app móvel.");
            return await IssueTokens(stand.Id, "Stand", stand.Email);
        }


        var events = _ctx.Events.FirstOrDefault(e => e.Email == dto.Email && e.Password == hashedPassword);
        if (events != null)
        {
            if (isMobileApp) return Forbid("Apenas Clientes podem autenticar no app móvel.");
            return await IssueTokens(events.Id, "Event", events.Email);
        }

        return Unauthorized();
    }

    /// <summary>
    /// Issue JWT access and refresh tokens and persist the refresh token.
    /// </summary>
    /// <remarks>
    /// Internal helper: generates access and refresh tokens, stores the refresh token in DB,
    /// and returns an AuthResponseDto with both tokens.
    /// </remarks>
    /// <param name="userId">User id for whom tokens will be issued.</param>
    /// <param name="userType">User type (e.g. Admin, Client, Stand, Event).</param>
    /// <param name="email">User email (used in token claims).</param>
    /// <returns>ActionResult with AuthResponseDto (200 OK).</returns>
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
    /// <param name="dto">AuthResponseDto containing the refresh token.</param>
    /// <returns>
    /// <c>200 OK</c> with new access + refresh tokens (AuthResponseDto) on success.  
    /// <c>400 Bad Request</c> if the payload is invalid or missing.  
    /// <c>401 Unauthorized</c> if the refresh token is invalid, revoked or expired.
    /// </returns>
    [Produces("application/json")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] AuthResponseDto dto)
    {
        var isMobileApp = IsFrontOfficeRequest();

        if (dto == null || string.IsNullOrWhiteSpace(dto.Refresh))
            return BadRequest();

        var existing = _ctx.RefreshTokens.FirstOrDefault(r => r.Token == dto.Refresh);
        if (existing == null || existing.Revoked || existing.ExpiresAt <= DateTime.UtcNow)
            return Unauthorized();

        if (isMobileApp && existing.UserType != "Client")
            return Forbid("Apenas Clientes podem renovar tokens através do app móvel.");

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
    /// <param name="dto">AuthResponseDto containing the refresh token to revoke.</param>
    /// <returns>
    /// <c>204 No Content</c> if token was found and revoked (or already absent).  
    /// <c>400 Bad Request</c> if payload is invalid/missing.
    /// </returns>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost("logout")]
    [AllowAnonymous]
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

    /// <summary>
    /// Returns current authenticated user details based on the access token.
    /// </summary>
    /// <returns>Current user detail projection including type-specific fields.</returns>
    [Authorize]
    [HttpGet("me")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Me()
    {
        
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
        if (userIdClaim == null) return Unauthorized();
        if (!Guid.TryParse(userIdClaim.Value, out var userId)) return Unauthorized();

        // role claims contain the user type we issued on login
        var userType = User.Claims.Where(c => c.Type == "role").Select(c => c.Value)
            .FirstOrDefault(r => r == "Admin" || r == "Stand" || r == "Event" || r == "Client");
        if (string.IsNullOrWhiteSpace(userType)) return Unauthorized();

        string email = string.Empty;
        string name = string.Empty;

        // type-specific projections
        string? role = null;
        string? venueName = null; DateTime? startAt = null; DateTime? endAt = null;
        string? standStatus = null; float? grade = null; string? standType = null; float? averageDeliveryTime = null; Guid? eventId = null;

        // Using EF Core includes where needed
        switch (userType)
        {
            case "Admin":
                var admin = _ctx.Admins.FirstOrDefault(a => a.Id == userId);
                if (admin == null) return Unauthorized();
                email = admin.Email; name = admin.Name; role = admin.Role.ToString();
                break;
            case "Stand":
                var stand = _ctx.Stands.FirstOrDefault(s => s.Id == userId);
                if (stand == null) return Unauthorized();
                email = stand.Email; name = stand.Name;
                standStatus = stand.Status.ToString(); grade = stand.Grade; standType = stand.Type.ToString(); averageDeliveryTime = stand.AverageDeliveryTime; eventId = stand.EventId;
                break;
            case "Event":
                var ev = _ctx.Events.FirstOrDefault(e => e.Id == userId);
                if (ev == null) return Unauthorized();
                email = ev.Email; name = ev.Name;
                venueName = ev.VenueName; startAt = ev.StartAt; endAt = ev.EndAt;
                break;
            case "Client":
                var client = _ctx.Clients.FirstOrDefault(c => c.Id == userId);
                if (client == null) return Unauthorized();
                email = client.Email; name = client.Name;
                break;
        }

        return Ok(new CurrentUserDto
        {
            Id = userId,
            Email = email,
            Name = name,
            UserType = userType,
            Role = role,
            VenueName = venueName,
            StartAt = startAt,
            EndAt = endAt,
            StandStatus = standStatus,
            Grade = grade,
            StandType = standType,
            AverageDeliveryTime = averageDeliveryTime,
            EventId = eventId
        });
    }

    private bool IsFrontOfficeRequest()
    {
        var headers = HttpContext?.Request?.Headers;
        if (headers == null)
        {
            return false;
        }

        return headers.TryGetValue("X-Client-App", out var clientHeader)
            && string.Equals(clientHeader.ToString(), "FrontOffice", StringComparison.OrdinalIgnoreCase);
    }
}
