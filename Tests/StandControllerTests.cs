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
    public async Task GetAll_ReturnsMultipleStands()
    {
        var context = CreateInMemoryContext(nameof(GetAll_ReturnsMultipleStands));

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

        var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.DRINKING_STAND, Location = new Location { Lat = 2f, Lng = 2f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.AddRange(stand1, stand2);
        await context.SaveChangesAsync();

    var controller = new StandsController(context, null!);

        var result = await controller.GetAll();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
        var arr = enumerable.Cast<object>().ToArray();
        Assert.Equal(2, arr.Length);
    }

    // [Fact]
    // public async Task EditInfo_UpdateName_Returns200()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_UpdateName_Returns200));

    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E1", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "Old", Email = "a@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);

    // var dto = new StandEditDto { Name = "NewName" };

    // var result = await controller.EditInfo(stand.Id, dto);

    // var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    // var obj = ok.Value!;
    // Assert.Equal("NewName", GetStringProp(obj, "Name"));
    // }


    [Fact]
    public void EditStandNameHappyPath()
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

        var result = controller.EditInfo(stand1.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal("Updated Stand Name", GetStringProp(obj, "Name"));
    }

    [Fact]
    public void EditStandEmailHappyPath()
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
            Email = "Updated Stand Email",
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal("Updated Stand Email", GetStringProp(obj, "Email"));
    }

    [Fact]
    public void EditStandPasswordHappyPath()
    {
        var context = CreateInMemoryContext(nameof(EditStandPasswordHappyPath));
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
            Password = "Updated Stand Password",
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal("Updated Stand Password", GetStringProp(obj, "Password"));
    }

    [Fact]
    public void EditStandTypeHappyPath()
    {
        var context = CreateInMemoryContext(nameof(EditStandTypeHappyPath));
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
            Type = StandTypeEnum.FOOD_TRUCK,
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal(StandTypeEnum.FOOD_TRUCK, GetEnumProp(obj, "Type"));
    }

    [Fact]
    public void EditStandInfoStandNotFound()
    {
        var context = CreateInMemoryContext(nameof(EditStandInfoStandNotFound));
        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Name = "Updated Stand Name",
        };

        var result = controller.EditInfo(Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    [Fact]
    public void EditStandInfoInvalidDtoBodyNameTooShort()
    {
        var context = CreateInMemoryContext(nameof(EditStandInfoInvalidDtoBodyNameTooShort));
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
            Name = "A",
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Invalid stand name", badRequest.Value);
    }

    [Fact]
    public void EditStandInfoInvalidDtoBodyEmailTooShort()
    {
        var context = CreateInMemoryContext(nameof(EditStandInfoInvalidDtoBodyEmailTooShort));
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
            Email = "A",
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Invalid stand email", badRequest.Value);
    }

    [Fact]
    public void EditStandInfoInvalidDtoBodyEmailNotUnique()
    {
        var context = CreateInMemoryContext(nameof(EditStandInfoInvalidDtoBodyEmailNotUnique));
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

        var stand2 = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "S2",
            Email = "s2@e.com",
            Password = "r",
            Status = StandStatusEnum.OPEN,
            Type = StandTypeEnum.OTHER,
            Location = new Location { Lat = 2f, Lng = 2f },
            Event = ev,
            EventId = ev.Id
        };

        context.Events.Add(ev);
        context.Stands.Add(stand1);
        context.Stands.Add(stand2);
        context.SaveChanges();
        var controller = new StandsController(context, null!);
        var dto = new StandEditDto
        {
            Email = "s2@e.com",
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Invalid stand email", badRequest.Value);
    }

    [Fact]
    public void EditStandInfoInvalidDtoBodyPasswordTooShort()
    {
        var context = CreateInMemoryContext(nameof(EditStandInfoInvalidDtoBodyPasswordTooShort));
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
            Password = "AER",
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Invalid stand password", badRequest.Value);
    }

    [Fact]
    public void EditStandInfoInvalidDtoBodyNonExistentType()
    {
        var context = CreateInMemoryContext(nameof(EditStandInfoInvalidDtoBodyNonExistentType));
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
            Type = StandTypeEnum.FOOD_STAND,
        };

        var result = controller.EditInfo(stand1.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Invalid stand password", badRequest.Value);
    }
    

}
