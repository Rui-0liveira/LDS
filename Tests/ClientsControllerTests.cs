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

        var first = arr[0];
        var nameProp = first.GetType().GetProperty("Name");
        Assert.NotNull(nameProp?.GetValue(first));
    }

    [Fact]
    public async Task CreateOrder_Succeeds_WhenInsideGeofence()
    {
        var ctx = CreateInMemoryContext(nameof(CreateOrder_Succeeds_WhenInsideGeofence));

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = "E",
            VenueName = "V",
            StartAt = DateTime.UtcNow.AddHours(-1),
            EndAt = DateTime.UtcNow.AddHours(2),
            Geofence = new Geofence { Center = new Location { Lat = 0, Lng = 0 }, RadiusMeters = 10000 }
        };

        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var product = new Product { Id = Guid.NewGuid(), Name = "P", Description = "d", Price = 5f, IsActive = true, ProductType = ProductTypeEnum.FOOD, Stand = stand, StandId = stand.Id };
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 20 };

        ctx.Events.Add(ev);
        ctx.Stands.Add(stand);
        ctx.Products.Add(product);
        ctx.Clients.Add(client);
        await ctx.SaveChangesAsync();

        var controller = new ClientsController(ctx);

        var orderDto = new OrderCreateDto
        {
            ClientId = client.Id,
            EventId = ev.Id,
            Items = new[] { new OrderItemDto { ProductId = product.Id, Quantity = 2 } },
            ClientLat = 0,
            ClientLng = 0
        };

        var res = await controller.CreateOrder(orderDto);
        var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(res);
        var val = created.Value!;
        var idProp = val.GetType().GetProperty("Id");
        Assert.NotNull(idProp);
    }

    [Fact]
    public async Task CreateOrder_Fails_WhenOutsideGeofence()
    {
        var ctx = CreateInMemoryContext(nameof(CreateOrder_Fails_WhenOutsideGeofence));

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = "E",
            VenueName = "V",
            StartAt = DateTime.UtcNow.AddHours(-1),
            EndAt = DateTime.UtcNow.AddHours(2),
            Geofence = new Geofence { Center = new Location { Lat = 0, Lng = 0 }, RadiusMeters = 10 }
        };

        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var product = new Product { Id = Guid.NewGuid(), Name = "P", Description = "d", Price = 5f, IsActive = true, ProductType = ProductTypeEnum.FOOD, Stand = stand, StandId = stand.Id };
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 20 };

        ctx.Events.Add(ev);
        ctx.Stands.Add(stand);
        ctx.Products.Add(product);
        ctx.Clients.Add(client);
        await ctx.SaveChangesAsync();

        var controller = new ClientsController(ctx);

        var orderDto = new OrderCreateDto
        {
            ClientId = client.Id,
            EventId = ev.Id,
            Items = new[] { new OrderItemDto { ProductId = product.Id, Quantity = 1 } },
            ClientLat = 1,
            ClientLng = 1
        };

        var res = await controller.CreateOrder(orderDto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(res);
    }


    [Fact]
    public async Task Register_CreatesClient_WhenValid()
    {
        var context = CreateInMemoryContext(nameof(Register_CreatesClient_WhenValid));
        var controller = new ClientsController(context);

        var dto = new ClientCreateDto
        {
            Name = "Alice",
            Email = "alice@example.com",
            Password = "12345",
            Age = "25"
        };

        var result = await controller.Register(dto);

        Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(result);
    }

    [Fact]
    public async Task Register_ReturnsConflict_WhenEmailExists()
    {
        var context = CreateInMemoryContext(nameof(Register_ReturnsConflict_WhenEmailExists));
        context.Clients.Add(new Client { Id = Guid.NewGuid(), Name = "Bob", Email = "bob@example.com", Password = "12345", Age = 30 });
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var dto = new ClientCreateDto { Name = "Other Bob", Email = "bob@example.com", Password = "abcde", Age = "25" };

        var result = await controller.Register(dto);

        Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenEmailTooLong()
    {
        var context = CreateInMemoryContext(nameof(Register_ReturnsBadRequest_WhenEmailTooLong));
        var controller = new ClientsController(context);
        var dto = new ClientCreateDto { Name = "Test", Email = new string('a', 26) + "@x.com", Password = "123", Age = "20" };

        var result = await controller.Register(dto);

        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenInvalidAge()
    {
        var context = CreateInMemoryContext(nameof(Register_ReturnsBadRequest_WhenInvalidAge));
        var controller = new ClientsController(context);
        var dto = new ClientCreateDto { Name = "Charlie", Email = "charlie@example.com", Password = "1234", Age = "invalid" };

        var result = await controller.Register(dto);

        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenPasswordTooLong()
    {
        var context = CreateInMemoryContext(nameof(Register_ReturnsBadRequest_WhenPasswordTooLong));
        var controller = new ClientsController(context);
        var dto = new ClientCreateDto { Name = "Test", Email = "test@example.com", Password = new string('p', 26), Age = "21" };

        var result = await controller.Register(dto);

        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task OpenTicket_CreatesTicket_WhenValid()
    {
        var context = CreateInMemoryContext(nameof(OpenTicket_CreatesTicket_WhenValid));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 30 };
        context.Clients.Add(client);
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var dto = new TicketCretateDto { OpenMessage = "Help", TicketType = TicketTypeEnum.APP, CreatedById = null };

        var result = await controller.OpenTicket(client.Id, dto);

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var ticket = Assert.IsType<Ticket>(ok.Value!);
        Assert.Equal(client.Id, ticket.ClientId);
        Assert.Equal(TicketStatusEnum.OPEN, ticket.Status);
    }

    [Fact]
    public async Task OpenTicket_ClientNotFound_Returns404()
    {
        var context = CreateInMemoryContext(nameof(OpenTicket_ClientNotFound_Returns404));
        var controller = new ClientsController(context);
        var dto = new TicketCretateDto { OpenMessage = "x", TicketType = TicketTypeEnum.APP };

        var result = await controller.OpenTicket(Guid.NewGuid(), dto);

        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
    }

    [Fact]
    public async Task OpenTicket_OpenMessageTooLong_Returns400()
    {
        var context = CreateInMemoryContext(nameof(OpenTicket_OpenMessageTooLong_Returns400));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 30 };
        context.Clients.Add(client);
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var dto = new TicketCretateDto { OpenMessage = new string('x', 251), TicketType = TicketTypeEnum.APP };

        var result = await controller.OpenTicket(client.Id, dto);

        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetAllClientTickets_ReturnsTickets_ForClient()
    {
        var context = CreateInMemoryContext(nameof(GetAllClientTickets_ReturnsTickets_ForClient));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 30 };
        context.Clients.Add(client);
        context.Tickets.Add(new Ticket { Id = Guid.NewGuid(), ClientId = client.Id, Status = TicketStatusEnum.OPEN, CreatedAt = DateTime.UtcNow, OpenMessage = "a", TicketType = TicketTypeEnum.APP });
        context.Tickets.Add(new Ticket { Id = Guid.NewGuid(), ClientId = client.Id, Status = TicketStatusEnum.CLOSED, CreatedAt = DateTime.UtcNow, OpenMessage = "b", TicketType = TicketTypeEnum.EVENT });
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var result = await controller.GetAllClietTickets(client.Id);

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
        Assert.Equal(2, arr.Length);
    }

    [Fact]
    public async Task GetTicketById_ReturnsTicket_WhenExists()
    {
        var context = CreateInMemoryContext(nameof(GetTicketById_ReturnsTicket_WhenExists));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 30 };
        var ticket = new Ticket { Id = Guid.NewGuid(), ClientId = client.Id, Status = TicketStatusEnum.OPEN, CreatedAt = DateTime.UtcNow, OpenMessage = "hi", TicketType = TicketTypeEnum.APP };
        context.Clients.Add(client);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var result = await controller.GetTicketById(client.Id, ticket.Id);

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        var idProp = obj.GetType().GetProperty("Id");
        Assert.Equal(ticket.Id, (Guid)idProp!.GetValue(obj)!);
    }

    [Fact]
    public async Task GetTicketById_NotFound_WhenMissing()
    {
        var context = CreateInMemoryContext(nameof(GetTicketById_NotFound_WhenMissing));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@e.com", Password = "p", Age = 30 };
        context.Clients.Add(client);
        await context.SaveChangesAsync();

        var controller = new ClientsController(context);
        var result = await controller.GetTicketById(client.Id, Guid.NewGuid());

        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
    }
}
