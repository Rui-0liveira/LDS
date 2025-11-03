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

    [Fact]
    public async Task Stands_GetAll_ReturnsAllStandsForEvent()
    {
        var context = CreateInMemoryContext(nameof(Stands_GetAll_ReturnsAllStandsForEvent));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 100, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.FOOD_TRUCK, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.AddRange(stand1, stand2);
        await context.SaveChangesAsync();

        var controller = new StandsController(context, null!);
        var result = await controller.GetAll();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
        Assert.Equal(2, arr.Length);
    }

    [Fact]
    public async Task StandsGetAll_ReturnsEmptyWhenNoStands()
    {
        var context = CreateInMemoryContext(nameof(StandsGetAll_ReturnsEmptyWhenNoStands));
        var controller = new StandsController(context, null!);

        var result = await controller.GetAll();
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
        Assert.Empty(arr);
    }


    // ------------------ CreateStand tests ------------------
    [Fact]
    public async Task CreateStandHappyPath_CreatesStand()
    {
        var context = CreateInMemoryContext(nameof(CreateStandHappyPath_CreatesStand));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10000, Center = new Location { Lat = 0, Lng = 0 } } };

        context.Events.Add(ev);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new StandCreateDto { Name = "NewStand", Email = "s@e.com", Password = "secret123", Type = StandTypeEnum.OTHER, Location_Lat = 0.0, Location_Lng = 0.0 };

        var result = await controller.CreateStand(ev.Id, dto);
        var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(result);
        var value = created.Value!;

        var stands = context.Stands.Where(s => s.EventId == ev.Id).ToList();
        Assert.Single(stands);
        Assert.Equal("NewStand", stands.Single().Name);
    }

    [Fact]
    public async Task CreateStandEventNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(CreateStandEventNotFound_ReturnsNotFound));
        var controller = new EventsController(context);
        var dto = new StandCreateDto { Name = "S", Email = "s@e.com", Password = "p", Type = StandTypeEnum.OTHER, Location_Lat = 0, Location_Lng = 0 };

        var result = await controller.CreateStand(Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Contains("Event not found", notFound.Value?.ToString());
    }

    [Fact]
    public async Task CreateStandLocationOutsideGeofence_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateStandLocationOutsideGeofence_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0, Lng = 0 } } };
        context.Events.Add(ev);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new StandCreateDto { Name = "FarStand", Email = "far@e.com", Password = "p", Type = StandTypeEnum.OTHER, Location_Lat = 1.0, Location_Lng = 1.0 };

        var result = await controller.CreateStand(ev.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Contains("Location is outside event geofence", bad.Value?.ToString());
    }

    [Fact]
    public async Task CreateStandDuplicateStand_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateStandDuplicateStand_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10000, Center = new Location { Lat = 0, Lng = 0 } } };
        var existing = new Stand { Id = Guid.NewGuid(), Name = "Dup", Email = "dup@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(existing);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new StandCreateDto { Name = "Dup", Email = "dup@e.com", Password = "p", Type = StandTypeEnum.OTHER, Location_Lat = 0, Location_Lng = 0 };

        var result = await controller.CreateStand(ev.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("A stand with that Email or Name already exists", bad.Value);
    }

    [Fact]
    public async Task CreateStandInvalidModelState_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateStandInvalidModelState_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10000, Center = new Location { Lat = 0, Lng = 0 } } };
        context.Events.Add(ev);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new StandCreateDto { Name = "S", Email = "s@e.com", Password = "p", Type = StandTypeEnum.OTHER, Location_Lat = 0, Location_Lng = 0 };
        controller.ModelState.AddModelError("Name", "Name must be between 2 and 256 characters.");

        var result = await controller.CreateStand(ev.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<Microsoft.AspNetCore.Mvc.SerializableError>(bad.Value);
    }

    [Fact]
    public async Task CreateStandInvalidCoordinates_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateStandInvalidCoordinates_ReturnsBadRequest));
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Email = "e@e.com",
            Password = "p",
            Name = "E",
            VenueName = "V",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1),
            Geofence = new Geofence { RadiusMeters = 10000, Center = new Location { Lat = 0, Lng = 0 } }
        };

        context.Events.Add(ev);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new StandCreateDto { Name = "BadLat", Email = "bad@e.com", Password = "secret", Type = StandTypeEnum.OTHER, Location_Lat = 120.0, Location_Lng = 0.0 };

        var result = await controller.CreateStand(ev.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Contains("Invalid coordinates", bad.Value?.ToString());
    }

    [Fact]
    public async Task CreateStand_DuplicateEmail_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateStand_DuplicateEmail_ReturnsBadRequest));
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Email = "e@e.com",
            Password = "p",
            Name = "E",
            VenueName = "V",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1),
            Geofence = new Geofence { RadiusMeters = 10000, Center = new Location { Lat = 0, Lng = 0 } }
        };

        var existing = new Stand
        {
            Id = Guid.NewGuid(),
            Name = "OtherName",
            Email = "duplicate@e.com",
            Password = "p",
            Status = StandStatusEnum.OPEN,
            Type = StandTypeEnum.OTHER,
            Location = new Location { Lat = 0, Lng = 0 },
            Event = ev,
            EventId = ev.Id
        };

        context.Events.Add(ev);
        context.Stands.Add(existing);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new StandCreateDto
        {
            Name = "NewName",
            Email = "duplicate@e.com", 
            Password = "secret",
            Type = StandTypeEnum.OTHER,
            Location_Lat = 0,
            Location_Lng = 0
        };

        var result = await controller.CreateStand(ev.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("A stand with that Email or Name already exists", bad.Value);
    }

    // ------------------ CloseTicketOfEvent tests ------------------
    [Fact]
    public async Task CloseTicketOfEventHappyPath_ClosesTicket()
    {
        var context = CreateInMemoryContext(nameof(CloseTicketOfEventHappyPath_ClosesTicket));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var ticket = new Ticket { Id = Guid.NewGuid(), ClosedById = ev.Id, ClosedAt = null, CloseMessage = null, OpenMessage = "open" };
        context.Events.Add(ev);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();
        context.Entry(ticket).State = EntityState.Detached;

        var controller = new EventsController(context);
        var dto = new TicketCloseDto { CloseMessage = "Done" };

        var result = await controller.CloseTicketOfEvent(ev.Id, ticket.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkResult>(result);

        var changed = context.Tickets.First(t => t.Id == ticket.Id);
        Assert.NotNull(changed.ClosedAt);
        Assert.Equal("Done", changed.CloseMessage);
    }

    [Fact]
    public async Task CloseTicketOfEventEventNotFound_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CloseTicketOfEventEventNotFound_ReturnsBadRequest));
        var controller = new EventsController(context);
        var dto = new TicketCloseDto { CloseMessage = "X" };

        var result = await controller.CloseTicketOfEvent(Guid.NewGuid(), Guid.NewGuid(), dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Event not found", bad.Value);
    }

    [Fact]
    public async Task CloseTicketOfEventTicketNotFound_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CloseTicketOfEventTicketNotFound_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        context.Events.Add(ev);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new TicketCloseDto { CloseMessage = "X" };

        var result = await controller.CloseTicketOfEvent(ev.Id, Guid.NewGuid(), dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Ticket not found", bad.Value);
    }

    [Fact]
    public async Task CloseTicketOfEventAlreadyClosed_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CloseTicketOfEventAlreadyClosed_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var ticket = new Ticket { Id = Guid.NewGuid(), ClosedById = ev.Id, ClosedAt = DateTime.UtcNow.AddHours(-1), CloseMessage = "old", OpenMessage = "open" };
        context.Events.Add(ev);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();
        context.Entry(ticket).State = EntityState.Detached;

        var controller = new EventsController(context);
        var dto = new TicketCloseDto { CloseMessage = "X" };

        var result = await controller.CloseTicketOfEvent(ev.Id, ticket.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Contains("Ticket already closed.", bad.Value?.ToString());
    }

    [Fact]
    public async Task CloseTicketOfEventInvalidModelState_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CloseTicketOfEventInvalidModelState_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var ticket = new Ticket { Id = Guid.NewGuid(), ClosedById = ev.Id, ClosedAt = null, CloseMessage = null, OpenMessage = "open" };
        context.Events.Add(ev);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();
        context.Entry(ticket).State = EntityState.Detached;

        var controller = new EventsController(context);
        var dto = new TicketCloseDto { CloseMessage = "X" };
        controller.ModelState.AddModelError("CloseMessage", "Required");

        var result = await controller.CloseTicketOfEvent(ev.Id, ticket.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<Microsoft.AspNetCore.Mvc.SerializableError>(bad.Value);
    }

    [Fact]
    public async Task CloseTicketOfEventTicketBelongsToDifferentEvent_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CloseTicketOfEventTicketBelongsToDifferentEvent_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var otherEvent = new Event { Id = Guid.NewGuid(), Email = "o@e.com", Password = "p", Name = "O", VenueName = "OV", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(2), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var ticket = new Ticket { Id = Guid.NewGuid(), ClosedById = otherEvent.Id, ClosedAt = null, CloseMessage = null, OpenMessage = "open" };

        context.Events.AddRange(ev, otherEvent);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var controller = new EventsController(context);
        var dto = new TicketCloseDto { CloseMessage = "Close attempt" };

        var result = await controller.CloseTicketOfEvent(ev.Id, ticket.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Ticket not found", bad.Value);
    }


}
