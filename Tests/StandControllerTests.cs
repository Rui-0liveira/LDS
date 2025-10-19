using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;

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

    [Fact]
    public async Task GetAll_ReturnsMultipleStands()
    {
        var context = CreateInMemoryContext(nameof(GetAll_ReturnsMultipleStands));

        var ev = new Event
        {
            Id = Guid.NewGuid(),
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

        var controller = new StandsController(context);

        var result = await controller.GetAll();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
        var arr = enumerable.Cast<object>().ToArray();
        Assert.Equal(2, arr.Length);
    }
}
