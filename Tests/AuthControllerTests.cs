using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;
using Moq;

namespace API.Tests;

public class AuthControllerTests
{
    private AppDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new AppDbContext(options);
    }

    private static string Sha256(string input)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hashBytes = sha256.ComputeHash(bytes);
        return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
    }

    [Fact]
    public async Task Login_Unauthorized_WhenMissingFields()
    {
        var context = CreateInMemoryContext(nameof(Login_Unauthorized_WhenMissingFields));
        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('k', 64), Issuer = "i", Audience = "a", AccessTokenMinutes = 5 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Login(new LoginDto { Email = "", Password = "" });

        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedResult>(result);
    }

    [Fact]
    public async Task Login_Admin_HappyPath_ReturnsTokensAndSavesRefresh()
    {
        var context = CreateInMemoryContext(nameof(Login_Admin_HappyPath_ReturnsTokensAndSavesRefresh));
        var admin = new Admin { Id = Guid.NewGuid(), Name = "A", Email = "a@a.com", Password = Sha256("p"), Role = AdminRoleEnum.APP };
        context.Admins.Add(admin);
        await context.SaveChangesAsync();

        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Login(new LoginDto { Email = admin.Email, Password = "p" });
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var dto = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(dto.Access));
        Assert.False(string.IsNullOrWhiteSpace(dto.Refresh));

        var saved = context.RefreshTokens.Single();
        Assert.Equal(admin.Id, saved.UserId);
        Assert.Equal("Admin", saved.UserType);
        Assert.False(saved.Revoked);
    }

    [Fact]
    public async Task Login_Client_HappyPath_ReturnsTokensAndSavesRefresh()
    {
        var context = CreateInMemoryContext(nameof(Login_Client_HappyPath_ReturnsTokensAndSavesRefresh));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@a.com", Password = Sha256("p"), Age = 20 };
        context.Clients.Add(client);
        await context.SaveChangesAsync();

        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Login(new LoginDto { Email = client.Email, Password = "p" });
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var dto = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(dto.Access));
        Assert.False(string.IsNullOrWhiteSpace(dto.Refresh));

        var saved = context.RefreshTokens.Single();
        Assert.Equal(client.Id, saved.UserId);
        Assert.Equal("Client", saved.UserType);
        Assert.False(saved.Revoked);
    }

    [Fact]
    public async Task Login_Stand_HappyPath_ReturnsTokensAndSavesRefresh()
    {
        var context = CreateInMemoryContext(nameof(Login_Stand_HappyPath_ReturnsTokensAndSavesRefresh));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0, Lng = 0 } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@s.com", Password = Sha256("p"), Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Login(new LoginDto { Email = stand.Email, Password = "p" });
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var dto = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(dto.Access));
        Assert.False(string.IsNullOrWhiteSpace(dto.Refresh));

        var saved = context.RefreshTokens.Single();
        Assert.Equal(stand.Id, saved.UserId);
        Assert.Equal("Stand", saved.UserType);
        Assert.False(saved.Revoked);
    }

    [Fact]
    public async Task Login_Event_HappyPath_ReturnsTokensAndSavesRefresh()
    {
        var context = CreateInMemoryContext(nameof(Login_Event_HappyPath_ReturnsTokensAndSavesRefresh));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0, Lng = 0 } } };
        context.Events.Add(ev);
        await context.SaveChangesAsync();

        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Login(new LoginDto { Email = ev.Email, Password = "p" });
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var dto = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(dto.Access));
        Assert.False(string.IsNullOrWhiteSpace(dto.Refresh));

        var saved = context.RefreshTokens.Single();
        Assert.Equal(ev.Id, saved.UserId);
        Assert.Equal("Event", saved.UserType);
        Assert.False(saved.Revoked);
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        var context = CreateInMemoryContext(nameof(Login_InvalidCredentials_ReturnsUnauthorized));
        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Login(new LoginDto { Email = "no@no.com", Password = "no" });

        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedResult>(result);
    }

    [Fact]
    public async Task Refresh_BadRequest_WhenMissingToken()
    {
        var context = CreateInMemoryContext(nameof(Refresh_BadRequest_WhenMissingToken));
        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Refresh(new AuthResponseDto { Refresh = "" , Access = "" });
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestResult>(result);
    }

    [Fact]
    public async Task Refresh_Unauthorized_WhenTokenNotFoundOrInvalid()
    {
        var context = CreateInMemoryContext(nameof(Refresh_Unauthorized_WhenTokenNotFoundOrInvalid));
        var jwt = new Mock<API.Services.JwtService>(MockBehavior.Strict, new object?[] { new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 } });
        var controller = new AuthController(context, jwt.Object);

        var result = await controller.Refresh(new AuthResponseDto { Refresh = "unknown", Access = "" });
        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedResult>(result);
    }

    [Fact]
    public async Task Refresh_HappyPath_ReturnsNewTokens_RevokesOld_AddsNew()
    {
        var context = CreateInMemoryContext(nameof(Refresh_HappyPath_ReturnsNewTokens_RevokesOld_AddsNew));
        var userId = Guid.NewGuid();
        context.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = "old-refresh",
            UserId = userId,
            UserType = "Client",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            Revoked = false
        });
        await context.SaveChangesAsync();

        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Refresh(new AuthResponseDto { Refresh = "old-refresh", Access = "" });
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var dto = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.False(string.IsNullOrWhiteSpace(dto.Access));
        Assert.False(string.IsNullOrWhiteSpace(dto.Refresh));

        var old = context.RefreshTokens.Single(r => r.Token == "old-refresh");
        Assert.True(old.Revoked);
        var newToken = context.RefreshTokens.Single(r => r.UserId == userId && !r.Revoked && r.Token != "old-refresh");
        Assert.Equal(newToken.Token, dto.Refresh);
    }

    [Fact]
    public async Task Refresh_Unauthorized_WhenExpiredOrRevoked()
    {
        var context = CreateInMemoryContext(nameof(Refresh_Unauthorized_WhenExpiredOrRevoked));
        context.RefreshTokens.Add(new RefreshToken { Id = Guid.NewGuid(), Token = "exp", UserId = Guid.NewGuid(), UserType = "Client", ExpiresAt = DateTime.UtcNow.AddDays(-1), Revoked = false });
        context.RefreshTokens.Add(new RefreshToken { Id = Guid.NewGuid(), Token = "rev", UserId = Guid.NewGuid(), UserType = "Client", ExpiresAt = DateTime.UtcNow.AddDays(1), Revoked = true });
        await context.SaveChangesAsync();

        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var r1 = await controller.Refresh(new AuthResponseDto { Refresh = "exp", Access = "" });
        var r2 = await controller.Refresh(new AuthResponseDto { Refresh = "rev", Access = "" });
        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedResult>(r1);
        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedResult>(r2);
    }

    [Fact]
    public async Task Logout_BadRequest_WhenMissingToken()
    {
        var context = CreateInMemoryContext(nameof(Logout_BadRequest_WhenMissingToken));
        var jwt = new API.Services.JwtService(new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 });
        var controller = new AuthController(context, jwt);

        var result = await controller.Logout(new AuthResponseDto { Refresh = "", Access = "" });
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestResult>(result);
    }

    [Fact]
    public async Task Logout_NoContent_WhenTokenDoesNotExist()
    {
        var context = CreateInMemoryContext(nameof(Logout_NoContent_WhenTokenDoesNotExist));
        var jwt = new Mock<API.Services.JwtService>(MockBehavior.Strict, new object?[] { new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 } });
        var controller = new AuthController(context, jwt.Object);

        var result = await controller.Logout(new AuthResponseDto { Refresh = "missing", Access = "" });
        Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
    }

    [Fact]
    public async Task Logout_HappyPath_RevokesToken_ReturnsNoContent()
    {
        var context = CreateInMemoryContext(nameof(Logout_HappyPath_RevokesToken_ReturnsNoContent));
        var token = new RefreshToken { Id = Guid.NewGuid(), Token = "r", UserId = Guid.NewGuid(), UserType = "Client", ExpiresAt = DateTime.UtcNow.AddDays(1), Revoked = false };
        context.RefreshTokens.Add(token);
        await context.SaveChangesAsync();

        var jwt = new Mock<API.Services.JwtService>(MockBehavior.Strict, new object?[] { new API.Models.JwtSettings { Key = new string('x', 64), Issuer = "iss", Audience = "aud", AccessTokenMinutes = 10 } });
        var controller = new AuthController(context, jwt.Object);

        var result = await controller.Logout(new AuthResponseDto { Refresh = "r", Access = "" });
        Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);

        var changed = context.RefreshTokens.Single(r => r.Token == "r");
        Assert.True(changed.Revoked);
    }
}


