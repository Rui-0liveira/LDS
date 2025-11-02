using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace API.Tests;

public class EventsControllerTests
{
    private AppDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new AppDbContext(options);
    }

    // [Fact]
    // public async Task Stands_GetAll_ReturnsAllStandsForEvent()
    // {
    //     var context = CreateInMemoryContext(nameof(Stands_GetAll_ReturnsAllStandsForEvent));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 100, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.FOOD_TRUCK, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var result = await controller.GetAll();

    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    //     var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
    //     Assert.Equal(2, arr.Length);
    // }

    // [Fact]
    // public async Task CreateStand_HappyPath()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateStand_HappyPath));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p",Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0.0f, Lng = 0.0f } } };
    //     context.Events.Add(ev);
    //     await context.SaveChangesAsync();

    //     var controller = new EventsController(context);

    //     var dto = new StandCreateDto
    //     {
    //         Name = "NewStand",
    //         Email = "ns@e.com",
    //         Password = "p",
    //         Type = StandTypeEnum.OTHER,
    //         Location_Lat = 0.0,
    //         Location_Lng = 0.0
    //     };

    //     var res = await controller.CreateStand(ev.Id, dto);
    //     var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(res);
    //     Assert.NotNull(created.Value);
    // }

    // [Fact]
    // public async Task CreateStand_EventNotFound_ReturnsNotFound()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateStand_EventNotFound_ReturnsNotFound));
    //     var controller = new EventsController(context);
    //     var dto = new StandCreateDto { Name = "X", Email = "x@e.com", Password = "p", Type = StandTypeEnum.OTHER, Location_Lat = 0, Location_Lng = 0 };
    //     var res = await controller.CreateStand(Guid.NewGuid(), dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    // }
}
