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

    // [Fact]
    // public async Task GetAll_ReturnsMultipleStands()
    // {
    //     var context = CreateInMemoryContext(nameof(GetAll_ReturnsMultipleStands));

    //     var ev = new Event
    //     {
    //         Id = Guid.NewGuid(),
    //         Email = "e@e.com",
    //         Password = "p",
    //         Name = "Event Multi",
    //         VenueName = "Venue",
    //         StartAt = DateTime.UtcNow,
    //         EndAt = DateTime.UtcNow.AddHours(1),
    //         Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } }
    //     };

    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.DRINKING_STAND, Location = new Location { Lat = 2f, Lng = 2f }, Event = ev, EventId = ev.Id };

    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);

    //     var result = await controller.GetAll();

    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    //     var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
    //     var arr = enumerable.Cast<object>().ToArray();
    //     Assert.Equal(2, arr.Length);
    // }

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

    // [Fact]
    // public async Task EditInfo_Email25Chars_Returns200()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_Email25Chars_Returns200));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E2", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "old@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);

    // var email = new string('a', 19) + "@x.com"; // total 25
    // Assert.Equal(25, email.Length);

    // var dto = new StandEditDto { Email = email };
    // var result = await controller.EditInfo(stand.Id, dto);
    // var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    // var obj = ok.Value!;
    // Assert.Equal(email, GetStringProp(obj, "Email"));
    // }

    // [Fact]
    // public async Task EditInfo_EmailUsedDifferentEvent_Returns200()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_EmailUsedDifferentEvent_Returns200));

    //     var ev1 = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E1", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var ev2 = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E2", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };

    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "shared@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev1, EventId = ev1.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "unique@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev2, EventId = ev2.Id };

    //     context.Events.AddRange(ev1, ev2);
    //     context.Stands.AddRange(stand1, stand2);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);

    // var dto = new StandEditDto { Email = "shared@e.com" };
    // var result = await controller.EditInfo(stand2.Id, dto);
    // var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    // var obj = ok.Value!;
    // Assert.Equal("shared@e.com", GetStringProp(obj, "Email"));
    // }

    // [Fact]
    // public async Task EditInfo_EmptyDto_NoOp_Returns200()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_EmptyDto_NoOp_Returns200));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new StandEditDto();

    // var result = await controller.EditInfo(stand.Id, dto);
    // var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    // var obj = ok.Value!;
    // Assert.Equal(stand.Name, GetStringProp(obj, "Name"));
    // Assert.Equal(stand.Email, GetStringProp(obj, "Email"));
    // }

    // [Fact]
    // public async Task EditInfo_Email26Chars_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_Email26Chars_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    // var email = new string('a', 20) + "@x.com"; 
    // Assert.Equal(26, email.Length);
    //     var dto = new StandEditDto { Email = email };

    //     var result = await controller.EditInfo(stand.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    // }

    // [Fact]
    // public async Task EditInfo_Name51Chars_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_Name51Chars_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new StandEditDto { Name = new string('n', 51) };

    //     var result = await controller.EditInfo(stand.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    // }

    // [Fact]
    // public async Task EditInfo_Password26Chars_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_Password26Chars_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "Name", Email = "e@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new StandEditDto { Password = new string('p', 26) };

    //     var result = await controller.EditInfo(stand.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    // }

    // [Fact]
    // public async Task EditInfo_EmailUsedSameEvent_Returns409()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_EmailUsedSameEvent_Returns409));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "used@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "other@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new StandEditDto { Email = "used@e.com" };
    //     var result = await controller.EditInfo(stand2.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
    // }

    // [Fact]
    // public async Task EditInfo_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(EditInfo_StandNotFound_Returns404));
    // var controller = new StandsController(context, null!);

    //     var result = await controller.EditInfo(Guid.NewGuid(), new StandEditDto { Name = "X" });
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
    // }

    // [Fact]
    // public async Task CreateProduct_Valid_Returns201AndLocation()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_Valid_Returns201AndLocation));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);

    //     var dto = new ProductCreateDto { Name = "Prod", Description = "Desc", Price = 1.5f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    //     var result = await controller.CreateProduct(stand.Id, dto);
    // var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(result);
    // var createdVal = created.Value!;
    // var id = GetGuidProp(createdVal, "Id");
    // Assert.Equal($"/api/stands/{stand.Id}/products/{id}", created.Location);
    // }

    // [Fact]
    // public async Task CreateProduct_Name50Allowed_Returns201()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_Name50Allowed_Returns201));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var name = new string('n', 50);
    //     var dto = new ProductCreateDto { Name = name, Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER };
    //     var result = await controller.CreateProduct(stand.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(result);
    // }

    // [Fact]
    // public async Task CreateProduct_SameNameDifferentStand_Returns201()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_SameNameDifferentStand_Returns201));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);
    //     await context.SaveChangesAsync();

    //     context.Products.Add(new Product { Id = Guid.NewGuid(), Name = "Shared", Description = "x", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER, StandId = stand1.Id });
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new ProductCreateDto { Name = "Shared", Description = "d", Price = 2f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    //     var result = await controller.CreateProduct(stand2.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(result);
    // }

    // [Fact]
    // public async Task CreateProduct_Name51_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_Name51_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new ProductCreateDto { Name = new string('n', 51), Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER };
    //     var result = await controller.CreateProduct(stand.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    // }

    // [Fact]
    // public async Task CreateProduct_Description101_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_Description101_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new ProductCreateDto { Name = "n", Description = new string('d', 101), Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER };
    //     var result = await controller.CreateProduct(stand.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    // }

    // [Fact]
    // public async Task CreateProduct_DuplicateInSameStand_Returns409()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_DuplicateInSameStand_Returns409));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     context.Products.Add(new Product { Id = Guid.NewGuid(), Name = "Dup", Description = "x", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.OTHER, StandId = stand.Id });
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new ProductCreateDto { Name = "Dup", Description = "d", Price = 2f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    //     var result = await controller.CreateProduct(stand.Id, dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
    // }

    // [Fact]
    // public async Task CreateProduct_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_StandNotFound_Returns404));
    // var controller = new StandsController(context, null!);
    //     var dto = new ProductCreateDto { Name = "n", Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    //     var result = await controller.CreateProduct(Guid.NewGuid(), dto);
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(result);
    // }

    // [Fact]
    // public async Task CreateProduct_NameNull_Throws500()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_NameNull_Throws500));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new ProductCreateDto { Name = null!, Description = "d", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    // await Assert.ThrowsAsync<System.NullReferenceException>(async () => await controller.CreateProduct(stand.Id, dto));
    // }

    // [Fact]
    // public async Task CreateProduct_DescriptionNull_Throws500()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateProduct_DescriptionNull_Throws500));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new ProductCreateDto { Name = "n", Description = null!, Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD };
    // await Assert.ThrowsAsync<System.NullReferenceException>(async () => await controller.CreateProduct(stand.Id, dto));
    // }

    // [Fact]
    // public async Task ViewStandMenu_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(ViewStandMenu_StandNotFound_Returns404));
    // var controller = new StandsController(context, null!);

    // var result = await controller.ViewStandMenu(Guid.NewGuid());
    // var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
    // Assert.Equal("Stand not found", nf.Value);
    // }

    // [Fact]
    // public async Task ViewStandMenu_EmptyProducts_Returns200EmptyList()
    // {
    //     var context = CreateInMemoryContext(nameof(ViewStandMenu_EmptyProducts_Returns200EmptyList));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var result = await controller.ViewStandMenu(stand.Id);
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    //     var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
    //     var arr = enumerable.Cast<object>().ToArray();
    //     Assert.Empty(arr);
    // }

    // [Fact]
    // public async Task ViewStandMenu_WithProducts_FiltersByStandIdAndShapeIncludesFields()
    // {
    //     var context = CreateInMemoryContext(nameof(ViewStandMenu_WithProducts_FiltersByStandIdAndShapeIncludesFields));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.DRINKING_STAND, Location = new Location { Lat = 2f, Lng = 2f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);

    //     var p1 = new Product { Id = Guid.NewGuid(), Name = "A", Description = "d1", Price = 1f, IsActive = true, ProductType = ProductTypeEnum.FOOD, StandId = stand1.Id };
    //     var p2 = new Product { Id = Guid.NewGuid(), Name = "B", Description = "d2", Price = 2f, IsActive = false, ProductType = ProductTypeEnum.DRINK, StandId = stand1.Id };
    //     var pOther = new Product { Id = Guid.NewGuid(), Name = "X", Description = "other", Price = 9f, IsActive = true, ProductType = ProductTypeEnum.OTHER, StandId = stand2.Id };
    //     context.Products.AddRange(p1, p2, pOther);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var result = await controller.ViewStandMenu(stand1.Id);
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    //     var enumerable = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
    //     var arr = enumerable.Cast<object>().ToArray();

    //     Assert.Equal(2, arr.Length);

    //     foreach (var item in arr)
    //     {
    //         var t = item.GetType();
    //         // Controller projects Id, Name and Price only
    //         Assert.NotNull(t.GetProperty("Id"));
    //         Assert.NotNull(t.GetProperty("Name"));
    //         Assert.NotNull(t.GetProperty("Price"));

    //         // Fields that used to be returned should no longer exist in the projection
    //         Assert.Null(t.GetProperty("Description"));
    //         Assert.Null(t.GetProperty("IsActive"));
    //         Assert.Null(t.GetProperty("ProductType"));
    //         Assert.Null(t.GetProperty("StandId"));
    //         Assert.Null(t.GetProperty("EventId"));
    //     }
    // }

    // // Note: `ViewStandInfo` endpoint removed/changed in controller; related tests were removed.

    // [Fact]
    // public async Task OpenOrCloseBody_NullBody_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(OpenOrCloseBody_NullBody_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    // var result = await controller.OpenOrCloseBody(stand.Id, null!);
    // var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    // // controller returns Portuguese message
    // Assert.Equal("Body inválido.", bad.Value);
    // }

    // [Fact]
    // public async Task OpenOrCloseBody_InvalidStatus_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(OpenOrCloseBody_InvalidStatus_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new StandUpdateStatusDto { Status = StandStatusEnum.RUSH_HOUR };
    //     var result = await controller.OpenOrCloseBody(stand.Id, dto);
    //     var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
    //     Assert.Equal("Apenas OPEN e CLOSED são permitidos neste endpoint.", bad.Value);
    // }

    // [Fact]
    // public async Task OpenOrCloseBody_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(OpenOrCloseBody_StandNotFound_Returns404));
    // var controller = new StandsController(context, null!);
    //     var dto = new StandUpdateStatusDto { Status = StandStatusEnum.OPEN };
    //     var result = await controller.OpenOrCloseBody(Guid.NewGuid(), dto);
    //     var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
    //     // controller returns English message
    //     Assert.Equal("Stand not found.", notFound.Value);
    // }

    // [Fact]
    // public async Task ChangeStandStatus_NoOp_SameStatus_DoesNotSave()
    // {
    //     var context = CreateSpyContext(nameof(ChangeStandStatus_NoOp_SameStatus_DoesNotSave));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new StandUpdateStatusDto { Status = StandStatusEnum.OPEN };
    //     var result = await controller.OpenOrCloseBody(stand.Id, dto);

    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    //     var obj = ok.Value!;
    //     Assert.Equal(stand.Id, GetGuidProp(obj, "Id"));
    //     Assert.Equal(stand.Name, GetStringProp(obj, "Name"));

    // Assert.Equal(1, context.SaveChangesAsyncCallCount);
    // }

    // [Fact]
    // public async Task ChangeStandStatus_SuccessfulChange_SavesAndReturnsStatuses()
    // {
    //     var context = CreateSpyContext(nameof(ChangeStandStatus_SuccessfulChange_SavesAndReturnsStatuses));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    // var controller = new StandsController(context, null!);
    //     var dto = new StandUpdateStatusDto { Status = StandStatusEnum.OPEN };
    //     var result = await controller.OpenOrCloseBody(stand.Id, dto);

    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
    //     var obj = ok.Value!;
    //     Assert.Equal(stand.Id, GetGuidProp(obj, "Id"));
    //     Assert.Equal(stand.Name, GetStringProp(obj, "Name"));
    //     var prev = obj.GetType().GetProperty("PreviousStatus")!.GetValue(obj);
    //     var curr = obj.GetType().GetProperty("CurrentStatus")!.GetValue(obj);
    //     Assert.Equal(StandStatusEnum.CLOSED, prev);
    //     Assert.Equal(StandStatusEnum.OPEN, curr);

    //     Assert.Equal(2, context.SaveChangesAsyncCallCount);
    // }

    // // ----------- Feed / Posts tests -----------
    // [Fact]
    // public async Task CreateNewFeedPost_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateNewFeedPost_StandNotFound_Returns404));
    //     var controller = new StandsController(context, null!);

    //     var res = await controller.CreateNewFeedPost(Guid.NewGuid(), new CreateFeedPostDto { Text = "hi" });

    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Stand not found", nf.Value);
    // }

    // [Fact]
    // public async Task CreateNewFeedPost_ValidText_PersistsAndReturnsPost()
    // {
    //     var context = CreateSpyContext(nameof(CreateNewFeedPost_ValidText_PersistsAndReturnsPost));

    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var dto = new CreateFeedPostDto { Text = "Hello Feed" };

    //     var before = DateTime.UtcNow;
    //     var res = await controller.CreateNewFeedPost(stand.Id, dto);
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(res);
    //     var post = Assert.IsType<FeedPost>(ok.Value!);

    //     Assert.Equal(dto.Text, post.Text);
    //     Assert.Equal(stand.Id, post.StandId);
    //     Assert.True((DateTime.UtcNow - post.CreatedAt) < TimeSpan.FromSeconds(5));

    //     // persisted in DB
    //     var dbPost = await context.FeedPosts.FindAsync(post.Id);
    //     Assert.NotNull(dbPost);

    //     // SaveChangesAsync called exactly once
    // Assert.Equal(2, context.SaveChangesAsyncCallCount);

    //     // shape: only FeedPost properties exist
    //     var props = post.GetType().GetProperties().Select(p => p.Name).ToHashSet();
    //     var expected = new[] { "Id", "Text", "CreatedAt", "StandId", "Stand" };
    //     foreach (var e in expected) Assert.Contains(e, props);
    // }

    // [Fact]
    // public async Task CreateNewFeedPost_Text250_Allowed()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateNewFeedPost_Text250_Allowed));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var text = new string('x', 250);
    //     var res = await controller.CreateNewFeedPost(stand.Id, new CreateFeedPostDto { Text = text });
    //     Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(res);
    // }

    // [Fact]
    // public async Task CreateNewFeedPost_Text251_Returns400()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateNewFeedPost_Text251_Returns400));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var text = new string('x', 251);
    //     var res = await controller.CreateNewFeedPost(stand.Id, new CreateFeedPostDto { Text = text });

    //     var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(res);
    //     Assert.Equal("The post text must not exceed 250 characters", bad.Value);
    // }

    // [Fact]
    // public async Task CreateNewFeedPost_TextNull_ThrowsNullReference()
    // {
    //     var context = CreateInMemoryContext(nameof(CreateNewFeedPost_TextNull_ThrowsNullReference));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     await Assert.ThrowsAsync<System.NullReferenceException>(async () => await controller.CreateNewFeedPost(stand.Id, new CreateFeedPostDto { Text = null! }));
    // }

    // [Fact]
    // public async Task EditPostFromFeed_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(EditPostFromFeed_StandNotFound_Returns404));
    //     var controller = new StandsController(context, null!);

    //     var res = await controller.EditPostFromFeed(Guid.NewGuid(), Guid.NewGuid(), new CreateFeedPostDto { Text = "x" });
    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Stand not found", nf.Value);
    // }

    // [Fact]
    // public async Task EditPostFromFeed_PostNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(EditPostFromFeed_PostNotFound_Returns404));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.EditPostFromFeed(stand.Id, Guid.NewGuid(), new CreateFeedPostDto { Text = "x" });
    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Post not found", nf.Value);
    // }

    // [Fact]
    // public async Task EditPostFromFeed_UpdateText250_SucceedsAndUpdatesCreatedAt()
    // {
    //     var context = CreateSpyContext(nameof(EditPostFromFeed_UpdateText250_SucceedsAndUpdatesCreatedAt));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     var post = new FeedPost { Id = Guid.NewGuid(), Text = "old", CreatedAt = DateTime.UtcNow.AddMinutes(-10), StandId = stand.Id };
    //     context.FeedPosts.Add(post);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var newText = new string('a', 250);
    //     var res = await controller.EditPostFromFeed(stand.Id, post.Id, new CreateFeedPostDto { Text = newText });
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(res);
    //     var updated = Assert.IsType<FeedPost>(ok.Value!);

    //     Assert.Equal(newText, updated.Text);
    //     Assert.True((DateTime.UtcNow - updated.CreatedAt) < TimeSpan.FromSeconds(5));
    // Assert.Equal(2, context.SaveChangesAsyncCallCount);
    // }

    // [Fact]
    // public async Task EditPostFromFeed_Text251_Returns400WithTypo()
    // {
    //     var context = CreateInMemoryContext(nameof(EditPostFromFeed_Text251_Returns400WithTypo));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     var post = new FeedPost { Id = Guid.NewGuid(), Text = "old", CreatedAt = DateTime.UtcNow, StandId = stand.Id };
    //     context.FeedPosts.Add(post);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var text = new string('x', 251);
    //     var res = await controller.EditPostFromFeed(stand.Id, post.Id, new CreateFeedPostDto { Text = text });

    //     var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(res);
    //     Assert.Equal("The post text must not exceed 250 characteres", bad.Value);
    // }

    // [Fact]
    // public async Task EditPostFromFeed_TextNull_ThrowsNullReference()
    // {
    //     var context = CreateInMemoryContext(nameof(EditPostFromFeed_TextNull_ThrowsNullReference));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     var post = new FeedPost { Id = Guid.NewGuid(), Text = "old", CreatedAt = DateTime.UtcNow, StandId = stand.Id };
    //     context.FeedPosts.Add(post);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     await Assert.ThrowsAsync<System.NullReferenceException>(async () => await controller.EditPostFromFeed(stand.Id, post.Id, new CreateFeedPostDto { Text = null! }));
    // }

    // [Fact]
    // public async Task EditPostFromFeed_EmptyText_NoChangeButCreatedAtUpdated()
    // {
    //     var context = CreateSpyContext(nameof(EditPostFromFeed_EmptyText_NoChangeButCreatedAtUpdated));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     var post = new FeedPost { Id = Guid.NewGuid(), Text = "unchanged", CreatedAt = DateTime.UtcNow.AddDays(-1), StandId = stand.Id };
    //     context.FeedPosts.Add(post);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.EditPostFromFeed(stand.Id, post.Id, new CreateFeedPostDto { Text = "" });
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(res);
    //     var updated = Assert.IsType<FeedPost>(ok.Value!);

    //     Assert.Equal("unchanged", updated.Text);
    //     Assert.True((DateTime.UtcNow - updated.CreatedAt) < TimeSpan.FromSeconds(5));
    // Assert.Equal(2, context.SaveChangesAsyncCallCount);
    // }

    // [Fact]
    // public async Task EditPostFromFeed_PostBelongsToOtherStand_ReturnsNotFound()
    // {
    //     var context = CreateInMemoryContext(nameof(EditPostFromFeed_PostBelongsToOtherStand_ReturnsNotFound));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);
    //     var post = new FeedPost { Id = Guid.NewGuid(), Text = "x", CreatedAt = DateTime.UtcNow, StandId = stand2.Id };
    //     context.FeedPosts.Add(post);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.EditPostFromFeed(stand1.Id, post.Id, new CreateFeedPostDto { Text = "y" });
    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Post not found", nf.Value);
    // }

    // [Fact]
    // public async Task DeletePostFromFeed_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(DeletePostFromFeed_StandNotFound_Returns404));
    //     var controller = new StandsController(context, null!);

    //     var res = await controller.DeletePostFromFeed(Guid.NewGuid(), Guid.NewGuid());
    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Stand not found", nf.Value);
    // }

    // [Fact]
    // public async Task DeletePostFromFeed_PostNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(DeletePostFromFeed_PostNotFound_Returns404));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.DeletePostFromFeed(stand.Id, Guid.NewGuid());
    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Post not found", nf.Value);
    // }

    // [Fact]
    // public async Task DeletePostFromFeed_Success_RemovesAndSaves()
    // {
    //     var context = CreateSpyContext(nameof(DeletePostFromFeed_Success_RemovesAndSaves));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     var post = new FeedPost { Id = Guid.NewGuid(), Text = "x", CreatedAt = DateTime.UtcNow, StandId = stand.Id };
    //     context.FeedPosts.Add(post);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.DeletePostFromFeed(stand.Id, post.Id);
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(res);
    //     Assert.Equal("Delete successfull", ok.Value);

    //     var db = await context.FeedPosts.FindAsync(post.Id);
    //     Assert.Null(db);
    // Assert.Equal(2, context.SaveChangesAsyncCallCount);
    // }

    // [Fact]
    // public async Task DeletePostFromFeed_PostBelongsToOtherStand_NotFound()
    // {
    //     var context = CreateInMemoryContext(nameof(DeletePostFromFeed_PostBelongsToOtherStand_NotFound));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);
    //     var post = new FeedPost { Id = Guid.NewGuid(), Text = "x", CreatedAt = DateTime.UtcNow, StandId = stand2.Id };
    //     context.FeedPosts.Add(post);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.DeletePostFromFeed(stand1.Id, post.Id);
    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Post not found", nf.Value);
    // }

    // [Fact]
    // public async Task GetFeedFromStand_StandNotFound_Returns404()
    // {
    //     var context = CreateInMemoryContext(nameof(GetFeedFromStand_StandNotFound_Returns404));
    //     var controller = new StandsController(context, null!);
    //     var res = await controller.GetFeedFromStand(Guid.NewGuid());
    //     var nf = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(res);
    //     Assert.Equal("Stand not found", nf.Value);
    // }

    // [Fact]
    // public async Task GetFeedFromStand_Empty_ReturnsEmptyList()
    // {
    //     var context = CreateInMemoryContext(nameof(GetFeedFromStand_Empty_ReturnsEmptyList));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0f, Lng = 0f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.Add(stand);
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.GetFeedFromStand(stand.Id);
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(res);
    //     var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
    //     Assert.Empty(arr);
    // }

    // [Fact]
    // public async Task GetFeedFromStand_WithPosts_FiltersAndShapes()
    // {
    //     var context = CreateInMemoryContext(nameof(GetFeedFromStand_WithPosts_FiltersAndShapes));
    //     var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "E", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 10, Center = new Location { Lat = 0f, Lng = 0f } } };
    //     var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
    //     var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@e.com", Password = "p", Status = StandStatusEnum.CLOSED, Type = StandTypeEnum.DRINKING_STAND, Location = new Location { Lat = 2f, Lng = 2f }, Event = ev, EventId = ev.Id };
    //     context.Events.Add(ev);
    //     context.Stands.AddRange(stand1, stand2);
    //     context.FeedPosts.Add(new FeedPost { Id = Guid.NewGuid(), Text = "a", CreatedAt = DateTime.UtcNow, StandId = stand1.Id });
    //     context.FeedPosts.Add(new FeedPost { Id = Guid.NewGuid(), Text = "b", CreatedAt = DateTime.UtcNow, StandId = stand1.Id });
    //     context.FeedPosts.Add(new FeedPost { Id = Guid.NewGuid(), Text = "other", CreatedAt = DateTime.UtcNow, StandId = stand2.Id });
    //     await context.SaveChangesAsync();

    //     var controller = new StandsController(context, null!);
    //     var res = await controller.GetFeedFromStand(stand1.Id);
    //     var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(res);
    //     var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
    //     Assert.Equal(2, arr.Length);

    //     foreach (var item in arr)
    //     {
    //         var t = item.GetType();
    //         Assert.NotNull(t.GetProperty("Text"));
    //         Assert.NotNull(t.GetProperty("CreatedAt"));

    //         // should not contain unexpected fields
    //         Assert.Null(t.GetProperty("Id"));
    //         Assert.Null(t.GetProperty("StandId"));
    //         Assert.Null(t.GetProperty("Stand"));
    //     }
    // }
}
