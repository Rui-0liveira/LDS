using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;

namespace API.Tests;

public class ClientsControllerTests
{
    private AppDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetAll_ReturnsClients()
    {
        var context = CreateInMemoryContext(nameof(GetAll_ReturnsClients));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 30 };
        context.Clients.Add(client);
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var result = await controller.GetAll();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
        Assert.Single(arr);
    }

    [Fact]
    public async Task GetAvailableEvents_ReturnsOnlyActiveEvents()
    {
        var context = CreateInMemoryContext(nameof(GetAvailableEvents_ReturnsOnlyActiveEvents));
        var now = DateTime.UtcNow;

        var active = new Event
        {
            Id = Guid.NewGuid(),
            Name = "Active Event",
            VenueName = "Venue A",
            StartAt = now.AddHours(-1),
            EndAt = now.AddHours(1),
            Geofence = new Geofence { Center = new Location { Lat = 1, Lng = 2 }, RadiusMeters = 100 }
        };

        var inactive = new Event
        {
            Id = Guid.NewGuid(),
            Name = "Past Event",
            VenueName = "Venue B",
            StartAt = now.AddDays(-2),
            EndAt = now.AddDays(-1),
            Geofence = new Geofence { Center = new Location { Lat = 3, Lng = 4 }, RadiusMeters = 50 }
        };

        context.Events.AddRange(active, inactive);
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var result = await controller.GetAvailableEvents();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
        Assert.Single(arr);

        // inspect the returned object's properties dynamically
        var returned = arr[0];
        var nameProp = returned.GetType().GetProperty("Name");
        Assert.Equal("Active Event", nameProp?.GetValue(returned));
    }

    [Fact]
    public async Task GetStandsForEvent_ReturnsStands()
    {
        var context = CreateInMemoryContext(nameof(GetStandsForEvent_ReturnsStands));

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = "Event With Stands",
            VenueName = "Venue",
            StartAt = DateTime.UtcNow.AddHours(-1),
            EndAt = DateTime.UtcNow.AddHours(2),
            Geofence = new Geofence { Center = new Location { Lat = 0, Lng = 0 }, RadiusMeters = 100 }
        };

        var stand1 = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "Stand 1",
            Email = "s1@e.com",
            Password = "p",
            EventId = ev.Id,
            Event = ev,
            Type = StandTypeEnum.FOOD_TRUCK,
            Status = StandStatusEnum.OPEN,
            Location = new Location { Lat = 10, Lng = 20 }
        };

        var stand2 = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "Stand 2",
            Email = "s2@e.com",
            Password = "p",
            EventId = ev.Id,
            Event = ev,
            Type = StandTypeEnum.DRINKING_STAND,
            Status = StandStatusEnum.CLOSED,
            Location = new Location { Lat = 11, Lng = 21 }
        };

        context.Events.Add(ev);
        context.Stands.AddRange(stand1, stand2);
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var result = await controller.GetStandsForEvent(ev.Id);

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
        Assert.Equal(2, arr.Length);

        // verify one of the stands has expected name
        var first = arr[0];
        var nameProp = first.GetType().GetProperty("Name");
        Assert.NotNull(nameProp?.GetValue(first));
    }
}
