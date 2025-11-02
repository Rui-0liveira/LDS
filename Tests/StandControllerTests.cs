using System;
using System.Threading;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;                 // Para List<>
using System.ComponentModel.DataAnnotations;     // Para ValidationContext e ValidationResult
using System.Linq;                                // Para .Any() e .First()
using Microsoft.AspNetCore.Mvc;                  // Para BadRequestObjectResult e SerializableError


namespace API.Tests;

public class StandControllerTests
{
    private AppDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new AppDbContext(options);
    }

    private class TestAppDbContext : AppDbContext
    {
        public int SaveChangesAsyncCallCount { get; private set; } = 0;

        public TestAppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesAsyncCallCount++;
            return base.SaveChangesAsync(cancellationToken);
        }
    }

    private TestAppDbContext CreateSpyContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    private static string GetStringProp(object obj, string propName)
    {
        var prop = obj.GetType().GetProperty(propName);
        return (string?)prop?.GetValue(obj) ?? string.Empty;
    }

    private static Guid GetGuidProp(object obj, string propName)
    {
        var prop = obj.GetType().GetProperty(propName);
        return (Guid)prop!.GetValue(obj)!;
    }

    private StandsController CreateStandController(AppDbContext context)
    {
        var mockHub = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubContext<API.Hubs.NotificationsHub>>();
        var clientsMock = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubClients>();
        clientsMock.Setup(c => c.All).Returns(Moq.Mock.Of<Microsoft.AspNetCore.SignalR.IClientProxy>());
        mockHub.SetupGet(h => h.Clients).Returns(clientsMock.Object);
        return new StandsController(context, mockHub.Object);
    }


    [Fact]
    public async Task EditStandNameHappyPath()
    {
        var context = CreateInMemoryContext(nameof(EditStandNameHappyPath));

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Email = "e@e.com",
            Password = "p",
            Name = "Event Multi",
            VenueName = "Venue",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1),
            Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } }
        };

        var stand1 = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "S1",
            Email = "s1@e.com",
            Password = "p",
            Status = StandStatusEnum.OPEN,
            Type = StandTypeEnum.OTHER,
            Location = new Location { Lat = 1f, Lng = 1f },
            Event = ev,
            EventId = ev.Id
        };

        context.Events.Add(ev);
        context.Stands.Add(stand1);
        context.SaveChanges();
        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Name = "Updated Stand Name",
        };

        var result = await controller.EditInfo(stand1.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal("Updated Stand Name", GetStringProp(obj, "Name"));
    }

    [Fact]
    public async Task EditStandEmailHappyPath()
    {
        var context = CreateInMemoryContext(nameof(EditStandEmailHappyPath));
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Email = "e@e.com",
            Password = "p",
            Name = "Event Multi",
            VenueName = "Venue",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1),
            Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } }
        };

        var stand1 = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "S1",
            Email = "s1@e.com",
            Password = "p",
            Status = StandStatusEnum.OPEN,
            Type = StandTypeEnum.OTHER,
            Location = new Location { Lat = 1f, Lng = 1f },
            Event = ev,
            EventId = ev.Id
        };

        context.Events.Add(ev);
        context.Stands.Add(stand1);
        context.SaveChanges();
        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Email = "sre@g.com",
        };

        var result = await controller.EditInfo(stand1.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal("sre@g.com", GetStringProp(obj, "Email"));
    }

    [Fact]
    public async Task EditStandInfoStandNotFound()
    {
        var context = CreateInMemoryContext(nameof(EditStandInfoStandNotFound));
        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Name = "Updated Stand Name",
        };

        var result = await controller.EditInfo(Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    [Fact]
    public async Task EditStandNameInvalidTooShort_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(EditStandNameInvalidTooShort_ShouldReturnBadRequest));

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Email = "e@e.com",
            Password = "p",
            Name = "Event Multi",
            VenueName = "Venue",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1),
            Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } }
        };

        var stand1 = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "S1",
            Email = "s1@e.com",
            Password = "p",
            Status = StandStatusEnum.OPEN,
            Type = StandTypeEnum.OTHER,
            Location = new Location { Lat = 1f, Lng = 1f },
            Event = ev,
            EventId = ev.Id
        };

        context.Events.Add(ev);
        context.Stands.Add(stand1);
        context.SaveChanges();

        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Name = "A"
        };

        controller.ModelState.AddModelError("Name", "Name must be between 2 and 256 characters.");

        var result = await controller.EditInfo(stand1.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task EditStandEmailInvalidFormat_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(EditStandEmailInvalidFormat_ShouldReturnBadRequest));

       var ev = new Event
        {
            Id = Guid.NewGuid(),
            Email = "e@e.com",
            Password = "p",
            Name = "Event Multi",
            VenueName = "Venue",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1),
            Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } }
        };

        var stand1 = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "S1",
            Email = "s1@e.com",
            Password = "p",
            Status = StandStatusEnum.OPEN,
            Type = StandTypeEnum.OTHER,
            Location = new Location { Lat = 1f, Lng = 1f },
            Event = ev,
            EventId = ev.Id
        };
        
        context.Events.Add(ev);
        context.Stands.Add(stand1);
        context.SaveChanges();

        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Email = "not-an-email"
        };

        controller.ModelState.AddModelError("Email", "Invalid email format.");

        var result = await controller.EditInfo(stand1.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task EditStandPasswordTooShort_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(EditStandPasswordTooShort_ShouldReturnBadRequest));

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Email = "e@e.com",
            Password = "p",
            Name = "Event Multi",
            VenueName = "Venue",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1),
            Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } }
        };

        var stand = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "S1",
            Email = "s1@e.com",
            Password = "p",
            Status = StandStatusEnum.OPEN,
            Type = StandTypeEnum.OTHER,
            Location = new Location { Lat = 1f, Lng = 1f },
            Event = ev,
            EventId = ev.Id
        };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Password = "123"
        };

        controller.ModelState.AddModelError("Password", "Password must be between 6 and 256 characters.");

        var result = await controller.EditInfo(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }
    
    

}
