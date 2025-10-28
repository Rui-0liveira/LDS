using System;
using System.Threading;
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

    var controller = CreateStandController(context);

        var result = await controller.GetAll();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
        var arr = enumerable.Cast<object>().ToArray();
        Assert.Equal(2, arr.Length);
    }

    [Fact]
    public async Task EditInfo_UpdateName_Returns200()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_UpdateName_Returns200));

        var ev = new Event { Id = Guid.NewGuid(), Name = "E1", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "Old", Email = "a@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

    var controller = CreateStandController(context);

    var dto = new StandEditDto { Name = "NewName" };

    var result = await controller.EditInfo(stand.Id, dto);

    var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    var obj = ok.Value!;
    Assert.Equal("NewName", GetStringProp(obj, "Name"));
    }

    [Fact]
    public async Task EditInfo_Email25Chars_Returns200()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_Email25Chars_Returns200));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E2", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "old@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

    var controller = CreateStandController(context);

    var email = new string('a', 19) + "@x.com"; // total 25
    Assert.Equal(25, email.Length);

    var dto = new StandEditDto { Email = email };
    var result = await controller.EditInfo(stand.Id, dto);
    var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    var obj = ok.Value!;
    Assert.Equal(email, GetStringProp(obj, "Email"));
    }

    [Fact]
    public async Task EditInfo_EmailUsedDifferentEvent_Returns200()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_EmailUsedDifferentEvent_Returns200));

        var ev1 = new Event { Id = Guid.NewGuid(), Name = "E1", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var ev2 = new Event { Id = Guid.NewGuid(), Name = "E2", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };

        var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "shared@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev1, EventId = ev1.Id };
        var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "unique@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev2, EventId = ev2.Id };

        context.Events.AddRange(ev1, ev2);
        context.Stands.AddRange(stand1, stand2);
        await context.SaveChangesAsync();

    var controller = CreateStandController(context);

    var dto = new StandEditDto { Email = "shared@e.com" };
    var result = await controller.EditInfo(stand2.Id, dto);
    var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    var obj = ok.Value!;
    Assert.Equal("shared@e.com", GetStringProp(obj, "Email"));
    }

    [Fact]
    public async Task EditInfo_EmptyDto_NoOp_Returns200()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_EmptyDto_NoOp_Returns200));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

    var controller = CreateStandController(context);
        var dto = new StandEditDto();

    var result = await controller.EditInfo(stand.Id, dto);
    var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    var obj = ok.Value!;
    Assert.Equal(stand.Name, GetStringProp(obj, "Name"));
    Assert.Equal(stand.Email, GetStringProp(obj, "Email"));
    }

    [Fact]
    public async Task EditInfo_Email26Chars_Returns400()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_Email26Chars_Returns400));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

    var mockHub = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubContext<API.Hubs.NotificationsHub>>();
    var clientsMock = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubClients>();
    clientsMock.Setup(c => c.All).Returns(Moq.Mock.Of<Microsoft.AspNetCore.SignalR.IClientProxy>());
    mockHub.SetupGet(h => h.Clients).Returns(clientsMock.Object);
    var controller = new StandsController(context, mockHub.Object);
    var email = new string('a', 20) + "@x.com"; 
    Assert.Equal(26, email.Length);
        var dto = new StandEditDto { Email = email };

        var result = await controller.EditInfo(stand.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task EditInfo_Name51Chars_Returns400()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_Name51Chars_Returns400));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

    var mockHub = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubContext<API.Hubs.NotificationsHub>>();
    var clientsMock = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubClients>();
    clientsMock.Setup(c => c.All).Returns(Moq.Mock.Of<Microsoft.AspNetCore.SignalR.IClientProxy>());
    mockHub.SetupGet(h => h.Clients).Returns(clientsMock.Object);
    var controller = new StandsController(context, mockHub.Object);
        var dto = new StandEditDto { Name = new string('n', 51) };

        var result = await controller.EditInfo(stand.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task EditInfo_Password26Chars_Returns400()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_Password26Chars_Returns400));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

    var mockHub = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubContext<API.Hubs.NotificationsHub>>();
    var clientsMock = new Moq.Mock<Microsoft.AspNetCore.SignalR.IHubClients>();
    clientsMock.Setup(c => c.All).Returns(Moq.Mock.Of<Microsoft.AspNetCore.SignalR.IClientProxy>());
    mockHub.SetupGet(h => h.Clients).Returns(clientsMock.Object);
    var controller = new StandsController(context, mockHub.Object);
        var dto = new StandEditDto { Password = new string('p', 26) };

        var result = await controller.EditInfo(stand.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task EditInfo_EmailUsedSameEvent_Returns409()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_EmailUsedSameEvent_Returns409));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "used@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "other@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.AddRange(stand1, stand2);
        await context.SaveChangesAsync();

    var controller = CreateStandController(context);
        var dto = new StandEditDto { Email = "used@e.com" };
        var result = await controller.EditInfo(stand2.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
    }

    [Fact]
    public async Task EditInfo_StandNotFound_Returns404()
    {
        var context = CreateInMemoryContext(nameof(EditInfo_StandNotFound_Returns404));
    var controller = CreateStandController(context);

        var result = await controller.EditInfo(Guid.NewGuid(), new StandEditDto { Name = "X" });
        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
    }

    [Fact]
    public async Task CreateProduct_Valid_Returns201AndLocation()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_Valid_Returns201AndLocation));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);

        var dto = new ProductCreateDto { Name = "Prod", Description = "Desc", Price = 1.5f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
        var result = await controller.CreateProduct(stand.Id, dto);
    var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(result);
    var createdVal = created.Value!;
    var id = GetGuidProp(createdVal, "Id");
    Assert.Equal($"/api/stands/{stand.Id}/products/{id}", created.Location);
    }

    [Fact]
    public async Task CreateProduct_Name50Allowed_Returns201()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_Name50Allowed_Returns201));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var name = new string('n', 50);
        var dto = new ProductCreateDto { Name = name, Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER };
        var result = await controller.CreateProduct(stand.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(result);
    }

    [Fact]
    public async Task CreateProduct_SameNameDifferentStand_Returns201()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_SameNameDifferentStand_Returns201));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.AddRange(stand1, stand2);
        await context.SaveChangesAsync();

        context.Products.Add(new Product { Id = Guid.NewGuid(), Name = "Shared", Description = "x", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER, StandId = stand1.Id });
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new ProductCreateDto { Name = "Shared", Description = "d", Price = 2f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
        var result = await controller.CreateProduct(stand2.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(result);
    }

    [Fact]
    public async Task CreateProduct_Name51_Returns400()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_Name51_Returns400));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new ProductCreateDto { Name = new string('n', 51), Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER };
        var result = await controller.CreateProduct(stand.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateProduct_Description101_Returns400()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_Description101_Returns400));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new ProductCreateDto { Name = "n", Description = new string('d', 101), Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER };
        var result = await controller.CreateProduct(stand.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateProduct_DuplicateInSameStand_Returns409()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_DuplicateInSameStand_Returns409));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        context.Products.Add(new Product { Id = Guid.NewGuid(), Name = "Dup", Description = "x", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER, StandId = stand.Id });
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new ProductCreateDto { Name = "Dup", Description = "d", Price = 2f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
        var result = await controller.CreateProduct(stand.Id, dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
    }

    [Fact]
    public async Task CreateProduct_StandNotFound_Returns404()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_StandNotFound_Returns404));
        var controller = new StandsController(context);
        var dto = new ProductCreateDto { Name = "n", Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
        var result = await controller.CreateProduct(Guid.NewGuid(), dto);
        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
    }

    [Fact]
    public async Task CreateProduct_NameNull_Throws500()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_NameNull_Throws500));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new ProductCreateDto { Name = null!, Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    await Assert.ThrowsAsync<System.NullReferenceException>(async () => await controller.CreateProduct(stand.Id, dto));
    }

    [Fact]
    public async Task CreateProduct_DescriptionNull_Throws500()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_DescriptionNull_Throws500));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new ProductCreateDto { Name = "n", Description = null!, Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    await Assert.ThrowsAsync<System.NullReferenceException>(async () => await controller.CreateProduct(stand.Id, dto));
    }

    [Fact]
    public async Task ViewStandMenu_StandNotFound_Returns404()
    {
        var context = CreateInMemoryContext(nameof(ViewStandMenu_StandNotFound_Returns404));
        var controller = new StandsController(context);

        var result = await controller.ViewStandMenu(Guid.NewGuid());
        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
    }

    [Fact]
    public async Task ViewStandMenu_EmptyProducts_Returns200EmptyList()
    {
        var context = CreateInMemoryContext(nameof(ViewStandMenu_EmptyProducts_Returns200EmptyList));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var result = await controller.ViewStandMenu(stand.Id);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
        var arr = enumerable.Cast<object>().ToArray();
        Assert.Empty(arr);
    }

    [Fact]
    public async Task ViewStandMenu_WithProducts_FiltersByStandIdAndShapeIncludesFields()
    {
        var context = CreateInMemoryContext(nameof(ViewStandMenu_WithProducts_FiltersByStandIdAndShapeIncludesFields));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.DRINKING_STAND, Location = new Location { Lat = 2f, Lng = 2f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.AddRange(stand1, stand2);

        var p1 = new Product { Id = Guid.NewGuid(), Name = "A", Description = "d1", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD, StandId = stand1.Id };
        var p2 = new Product { Id = Guid.NewGuid(), Name = "B", Description = "d2", Price = 2f, IsActive = false, ProductType = ProductTypeEnum.DRINK, StandId = stand1.Id };
        var pOther = new Product { Id = Guid.NewGuid(), Name = "X", Description = "other", Price = 9f, IsActive = true, ProductType = ProductTypeEnum.OTHER, StandId = stand2.Id };
        context.Products.AddRange(p1, p2, pOther);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var result = await controller.ViewStandMenu(stand1.Id);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
        var arr = enumerable.Cast<object>().ToArray();

        Assert.Equal(2, arr.Length);

        foreach (var item in arr)
        {
            var t = item.GetType();
            // Controller now projects: StandName, Type, Status, Id, Name, Price
            Assert.NotNull(t.GetProperty("Id"));
            Assert.NotNull(t.GetProperty("Name"));
            Assert.NotNull(t.GetProperty("Price"));
            Assert.NotNull(t.GetProperty("StandName"));
            Assert.NotNull(t.GetProperty("Type"));
            Assert.NotNull(t.GetProperty("Status"));

            // Fields that used to be returned should no longer exist in the projection
            Assert.Null(t.GetProperty("Description"));
            Assert.Null(t.GetProperty("IsActive"));
            Assert.Null(t.GetProperty("ProductType"));
            Assert.Null(t.GetProperty("StandId"));
            Assert.Null(t.GetProperty("EventId"));
        }
    }

    // Note: `ViewStandInfo` endpoint removed/changed in controller; related tests were removed.

    [Fact]
    public async Task OpenOrCloseBody_NullBody_Returns400()
    {
        var context = CreateInMemoryContext(nameof(OpenOrCloseBody_NullBody_Returns400));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var result = await controller.OpenOrCloseBody(stand.Id, null!);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Body inválido.", bad.Value);
    }

    [Fact]
    public async Task OpenOrCloseBody_InvalidStatus_Returns400()
    {
        var context = CreateInMemoryContext(nameof(OpenOrCloseBody_InvalidStatus_Returns400));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new StandUpdateStatusDto { Status = StandStatusEnum.RUSH_HOUR };
        var result = await controller.OpenOrCloseBody(stand.Id, dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Apenas OPEN e CLOSED são permitidos neste endpoint.", bad.Value);
    }

    [Fact]
    public async Task OpenOrCloseBody_StandNotFound_Returns404()
    {
        var context = CreateInMemoryContext(nameof(OpenOrCloseBody_StandNotFound_Returns404));
        var controller = new StandsController(context);
        var dto = new StandUpdateStatusDto { Status = StandStatusEnum.OPEN };
        var result = await controller.OpenOrCloseBody(Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand não encontrado.", notFound.Value);
    }

    [Fact]
    public async Task ChangeStandStatus_NoOp_SameStatus_DoesNotSave()
    {
        var context = CreateSpyContext(nameof(ChangeStandStatus_NoOp_SameStatus_DoesNotSave));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new StandUpdateStatusDto { Status = StandStatusEnum.OPEN };
        var result = await controller.OpenOrCloseBody(stand.Id, dto);

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal(stand.Id, GetGuidProp(obj, "Id"));
        Assert.Equal(stand.Name, GetStringProp(obj, "Name"));

        Assert.Equal(1, context.SaveChangesAsyncCallCount);
    }

    [Fact]
    public async Task ChangeStandStatus_SuccessfulChange_SavesAndReturnsStatuses()
    {
        var context = CreateSpyContext(nameof(ChangeStandStatus_SuccessfulChange_SavesAndReturnsStatuses));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        await context.SaveChangesAsync();

        var controller = new StandsController(context);
        var dto = new StandUpdateStatusDto { Status = StandStatusEnum.OPEN };
        var result = await controller.OpenOrCloseBody(stand.Id, dto);

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;
        Assert.Equal(stand.Id, GetGuidProp(obj, "Id"));
        Assert.Equal(stand.Name, GetStringProp(obj, "Name"));
        var prev = obj.GetType().GetProperty("PreviousStatus")!.GetValue(obj);
        var curr = obj.GetType().GetProperty("CurrentStatus")!.GetValue(obj);
        Assert.Equal(StandStatusEnum.CLOSED, prev);
        Assert.Equal(StandStatusEnum.OPEN, curr);

        Assert.Equal(2, context.SaveChangesAsyncCallCount);
    }
}
