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


    //------------------------ Testes Edit Stand Info -----------------------------------\\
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

    //--------------------------- Testes Create New Product ----------------------------\\

    [Fact]
    public async Task CreateProductHappyPath()
    {
        var context = CreateInMemoryContext(nameof(CreateProductHappyPath));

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
        var dto = new ProductCreateDto
        {
            Name = "beer",
            Description = "A refreshing beverage",
            Price = 5.99F,
            ProductType = ProductTypeEnum.ALCOHOL
        };

        var result = await controller.CreateProduct(stand.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;

        var productsForStand = context.Products.Where(p => p.StandId == stand.Id).ToList();
        Assert.Single(productsForStand);

        var product = productsForStand.Single();
        Assert.Equal("beer", product.Name);
        Assert.Equal("A refreshing beverage", product.Description);
        Assert.Equal(5.99, product.Price, 2);
        Assert.Equal(ProductTypeEnum.ALCOHOL, product.ProductType);
        Assert.Equal(stand.Id, product.StandId);
    }

    [Fact]
    public async Task CreateProductStandNotFound()
    {
        var context = CreateInMemoryContext(nameof(CreateProductStandNotFound));

        var controller = new StandsController(context, null!);
        var dto = new ProductCreateDto
        {
            Name = "beer",
            Description = "A refreshing beverage",
            Price = 5.99F,
            ProductType = ProductTypeEnum.ALCOHOL
        };

        var result = await controller.CreateProduct(Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    [Fact]
    public async Task CreateProduct_NameIsRequired_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_NameIsRequired_ShouldReturnBadRequest));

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
        var dto = new ProductCreateDto
        {
            Name = "",
            Description = "desc",
            Price = 1.0f,
            ProductType = ProductTypeEnum.FOOD
        };

        controller.ModelState.AddModelError("Name", "Name is required.");

        var result = await controller.CreateProduct(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task CreateProduct_NameTooShort_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_NameTooShort_ShouldReturnBadRequest));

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
        var dto = new ProductCreateDto
        {
            Name = "A",
            Description = "desc",
            Price = 1.0f,
            ProductType = ProductTypeEnum.FOOD
        };

        controller.ModelState.AddModelError("Name", "Name must be between 2 and 256 characters.");

        var result = await controller.CreateProduct(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task CreateProduct_DescriptionTooLong_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_DescriptionTooLong_ShouldReturnBadRequest));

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
        var longDesc = new string('x', 1001);
        var dto = new ProductCreateDto
        {
            Name = "Valid Name",
            Description = longDesc,
            Price = 1.0f,
            ProductType = ProductTypeEnum.FOOD
        };

        controller.ModelState.AddModelError("Description", "Description must not exceed 1000 characters.");

        var result = await controller.CreateProduct(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task CreateProduct_PriceOutOfRange_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_PriceOutOfRange_ShouldReturnBadRequest));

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
        var dto = new ProductCreateDto
        {
            Name = "Valid Name",
            Description = "Valid desc",
            Price = 0.0f,
            ProductType = ProductTypeEnum.FOOD
        };

        controller.ModelState.AddModelError("Price", "Price must be between 0.01 and 10,000.");

        var result = await controller.CreateProduct(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task CreateProduct_ProductTypeInvalid_ShouldReturnBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_ProductTypeInvalid_ShouldReturnBadRequest));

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
        var dto = new ProductCreateDto
        {
            Name = "Valid Name",
            Description = "Valid desc",
            Price = 1.0f,
            ProductType = ProductTypeEnum.FOOD
        };

        controller.ModelState.AddModelError("ProductType", "Invalid product type.");

        var result = await controller.CreateProduct(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task CreateProduct_MultipleModelErrors_ShouldReturnBadRequestWithAllErrors()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_MultipleModelErrors_ShouldReturnBadRequestWithAllErrors));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event Multi", VenueName = "Venue", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = new StandsController(context, null!);
        var dto = new ProductCreateDto
        {
            Name = "A",
            Description = "",
            Price = -5.0f,
            ProductType = ProductTypeEnum.FOOD
        };

        controller.ModelState.AddModelError("Name", "Name must be between 2 and 256 characters.");
        controller.ModelState.AddModelError("Description", "Description is required.");
        controller.ModelState.AddModelError("Price", "Price must be between 0.01 and 10,000.");

        var result = await controller.CreateProduct(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);

        var errors = Assert.IsType<SerializableError>(badRequest.Value);

        Assert.True(errors.ContainsKey("Name"));
        Assert.True(errors.ContainsKey("Description"));
        Assert.True(errors.ContainsKey("Price"));
    }

    //--------------- Testes ver Menu ------------------------\\
    [Fact]
    public async Task ViewStandMenuHappyPath()
    {
        var context = CreateInMemoryContext(nameof(CreateProduct_MultipleModelErrors_ShouldReturnBadRequestWithAllErrors));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event Multi", VenueName = "Venue", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = new StandsController(context, null!);
        var dto = new ProductCreateDto { Name = "beer", Description = "A refreshing beverage", Price = 5.99F, ProductType = ProductTypeEnum.ALCOHOL };

        var product = await controller.CreateProduct(stand.Id, dto);
        var createOk = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(product);

        var viewResult = await controller.ViewStandMenu(stand.Id);

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(viewResult);
        var value = ok.Value;

        var products = Assert.IsAssignableFrom<IEnumerable<object>>(value);
        var productList = products.ToList();
        Assert.Single(productList);

        var productObj = productList.Single();
        var prodType = productObj.GetType();

        var idProp = prodType.GetProperty("Id");
        var nameProp = prodType.GetProperty("Name");
        var priceProp = prodType.GetProperty("Price");

        Assert.NotNull(idProp);
        Assert.NotNull(nameProp);
        Assert.NotNull(priceProp);

        var returnedName = nameProp.GetValue(productObj) as string;
        var returnedPriceObj = priceProp.GetValue(productObj);
        var returnedPrice = Convert.ToDouble(returnedPriceObj);

        Assert.Equal(dto.Name, returnedName);
        Assert.Equal((double)dto.Price, returnedPrice, 2);
    }

//---------------------- Testes Change Stand Status ---------------------\\
    [Fact]
    public async Task OpenOrCloseBodyHappyPathChangesStatus()
    {
        var context = CreateInMemoryContext(nameof(OpenOrCloseBodyHappyPathChangesStatus));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new StandUpdateStatusDto { Status = StandStatusEnum.CLOSED };

        var result = await controller.OpenOrCloseBody(stand.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var obj = ok.Value!;

        Assert.Equal(stand.Id, GetGuidProp(obj, "Id"));
        Assert.Equal("S1", GetStringProp(obj, "Name"));
        var current = obj.GetType().GetProperty("CurrentStatus")!.GetValue(obj)!.ToString();
        Assert.Equal(StandStatusEnum.CLOSED.ToString(), current);
    }

    [Fact]
    public async Task OpenOrCloseBodyStandNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(OpenOrCloseBodyStandNotFound_ReturnsNotFound));
        var controller = CreateStandController(context);
        var dto = new StandUpdateStatusDto { Status = StandStatusEnum.CLOSED };

        var result = await controller.OpenOrCloseBody(Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found.", notFound.Value);
    }

//--------------------- Testes Change Order Status -----------------------\\
    [Fact]
    public async Task OpenOrCloseBodyInvalidModelState_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(OpenOrCloseBodyInvalidModelState_ReturnsBadRequest));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new StandUpdateStatusDto { Status = StandStatusEnum.CLOSED };
        controller.ModelState.AddModelError("Status", "Invalid status");

        var result = await controller.OpenOrCloseBody(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    [Fact]
    public async Task ChangeOrderStatusHappyPath_UpdatesOrderAndReturnsOk()
    {
        var context = CreateInMemoryContext(nameof(ChangeOrderStatusHappyPath_UpdatesOrderAndReturnsOk));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        var order = new Order { Id = Guid.NewGuid(), Status = OrderStatusEnum.ONGOING, Stand = stand, StandId = stand.Id, ClientId = Guid.NewGuid(), PickupCode = "123", PlacedAt = DateTime.UtcNow, TotalAmount = 10.0f, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.Orders.Add(order);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new ChangeOrderStatusDto { Status = OrderStatusEnum.DONE };

        var result = await controller.ChangeOrderStatus(stand.Id, order.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var returned = Assert.IsType<Order>(ok.Value);

        Assert.Equal(order.Id, returned.Id);
        Assert.Equal(OrderStatusEnum.DONE, returned.Status);
    }

    [Fact]
    public async Task ChangeOrderStatusOrderNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(ChangeOrderStatusOrderNotFound_ReturnsNotFound));
        var controller = CreateStandController(context);
        var dto = new ChangeOrderStatusDto { Status = OrderStatusEnum.DONE };

        var result = await controller.ChangeOrderStatus(Guid.NewGuid(), Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Order not found in this stand", notFound.Value);
    }

    [Fact]
    public async Task ChangeOrderStatusInvalidModelState_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(ChangeOrderStatusInvalidModelState_ReturnsBadRequest));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        var order = new Order { Id = Guid.NewGuid(), Status = OrderStatusEnum.ONGOING, Stand = stand, StandId = stand.Id, ClientId = Guid.NewGuid(), PickupCode = "123", PlacedAt = DateTime.UtcNow, TotalAmount = 10.0f, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.Orders.Add(order);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new ChangeOrderStatusDto { Status = OrderStatusEnum.DONE };
        controller.ModelState.AddModelError("Status", "Invalid status");

        var result = await controller.ChangeOrderStatus(stand.Id, order.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    //---------------------- Testes CreateNewFeedPost ---------------------\\

    [Fact]
    public async Task CreateNewFeedPostHappyPath_CreatesPost()
    {
        var context = CreateInMemoryContext(nameof(CreateNewFeedPostHappyPath_CreatesPost));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new CreateFeedPostDto { Text = "Hello world" };

        var result = await controller.CreateNewFeedPost(stand.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var post = Assert.IsType<FeedPost>(ok.Value);

        Assert.Equal("Hello world", post.Text);
        Assert.Equal(stand.Id, post.StandId);
        Assert.True(post.CreatedAt <= DateTime.UtcNow);
    }

    [Fact]
    public async Task CreateNewFeedPostStandNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(CreateNewFeedPostStandNotFound_ReturnsNotFound));
        var controller = CreateStandController(context);
        var dto = new CreateFeedPostDto { Text = "Hello" };

        var result = await controller.CreateNewFeedPost(Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    [Fact]
    public async Task CreateNewFeedPostInvalidModelState_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateNewFeedPostInvalidModelState_ReturnsBadRequest));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new CreateFeedPostDto { Text = "Hello" };
        controller.ModelState.AddModelError("Text", "Text is required");

        var result = await controller.CreateNewFeedPost(stand.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    //---------------------- Testes EditPostFromFeed ---------------------\\

    [Fact]
    public async Task EditPostFromFeedHappyPath_UpdatesText()
    {
        var context = CreateInMemoryContext(nameof(EditPostFromFeedHappyPath_UpdatesText));

        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };

        var post = new FeedPost { Id = Guid.NewGuid(), Text = "Old", CreatedAt = DateTime.UtcNow.AddMinutes(-10), Stand = stand, StandId = stand.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.FeedPosts.Add(post);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new CreateFeedPostDto { Text = "New text" };

        var result = await controller.EditPostFromFeed(stand.Id, post.Id, dto);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var returned = Assert.IsType<FeedPost>(ok.Value);

        Assert.Equal(post.Id, returned.Id);
        Assert.Equal("New text", returned.Text);
    }

    [Fact]
    public async Task EditPostFromFeedStandNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(EditPostFromFeedStandNotFound_ReturnsNotFound));
        var controller = CreateStandController(context);
        var dto = new CreateFeedPostDto { Text = "X" };

        var result = await controller.EditPostFromFeed(Guid.NewGuid(), Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    [Fact]
    public async Task EditPostFromFeedPostNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(EditPostFromFeedPostNotFound_ReturnsNotFound));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new CreateFeedPostDto { Text = "X" };

        var result = await controller.EditPostFromFeed(stand.Id, Guid.NewGuid(), dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Post not found in this stand", notFound.Value);
    }

    [Fact]
    public async Task EditPostFromFeedInvalidModelState_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(EditPostFromFeedInvalidModelState_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        var post = new FeedPost { Id = Guid.NewGuid(), Text = "Old", CreatedAt = DateTime.UtcNow.AddMinutes(-10), Stand = stand, StandId = stand.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.FeedPosts.Add(post);
        context.SaveChanges();

        var controller = CreateStandController(context);
        var dto = new CreateFeedPostDto { Text = "New" };
        controller.ModelState.AddModelError("Text", "Invalid");

        var result = await controller.EditPostFromFeed(stand.Id, post.Id, dto);
        var badRequest = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.IsType<SerializableError>(badRequest.Value);
    }

    //---------------------- Testes DeletePostFromFeed ---------------------\\

    [Fact]
    public async Task DeletePostFromFeedHappyPath_DeletesPost()
    {
        var context = CreateInMemoryContext(nameof(DeletePostFromFeedHappyPath_DeletesPost));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        var post = new FeedPost { Id = Guid.NewGuid(), Text = "To delete", CreatedAt = DateTime.UtcNow, Stand = stand, StandId = stand.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.FeedPosts.Add(post);
        context.SaveChanges();

        var controller = CreateStandController(context);

        var result = await controller.DeletePostFromFeed(stand.Id, post.Id);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        Assert.Equal("Delete successfull", ok.Value);

        var exists = context.FeedPosts.Any(fp => fp.Id == post.Id);
        Assert.False(exists);
    }

    [Fact]
    public async Task DeletePostFromFeedStandNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(DeletePostFromFeedStandNotFound_ReturnsNotFound));
        var controller = CreateStandController(context);

        var result = await controller.DeletePostFromFeed(Guid.NewGuid(), Guid.NewGuid());
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    [Fact]
    public async Task DeletePostFromFeedPostNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(DeletePostFromFeedPostNotFound_ReturnsNotFound));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = CreateStandController(context);

        var result = await controller.DeletePostFromFeed(stand.Id, Guid.NewGuid());
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Post not found", notFound.Value);
    }

    //---------------------- Testes GetFeedFromStand ---------------------\\

    [Fact]
    public async Task GetFeedFromStand_HappyPath_ReturnsPosts()
    {
        var context = CreateInMemoryContext(nameof(GetFeedFromStand_HappyPath_ReturnsPosts));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        var post = new FeedPost { Id = Guid.NewGuid(), Text = "P1", CreatedAt = DateTime.UtcNow, Stand = stand, StandId = stand.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.FeedPosts.Add(post);
        context.SaveChanges();

        var controller = CreateStandController(context);

        var result = await controller.GetFeedFromStand(stand.Id);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value);
        Assert.Single(list);
    }

    [Fact]
    public async Task GetFeedFromStandStandNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(GetFeedFromStandStandNotFound_ReturnsNotFound));
        var controller = CreateStandController(context);

        var result = await controller.GetFeedFromStand(Guid.NewGuid());
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    //---------------------- Testes ListAllStandRatings ---------------------\\

    [Fact]
    public async Task ListAllStandRatingsHappyPath_ReturnsRatings()
    {
        var context = CreateInMemoryContext(nameof(ListAllStandRatingsHappyPath_ReturnsRatings));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        var rating = new Rating { Score = 5, Body = "Great", UserId = Guid.NewGuid(), Stand = stand, StandId = stand.Id };

        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.Ratings.Add(rating);
        context.SaveChanges();

        var controller = CreateStandController(context);

        var result = await controller.ListAllStandRatings(stand.Id);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value);
        Assert.Single(list);
    }

    [Fact]
    public async Task ListAllStandRatingsStandNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(ListAllStandRatingsStandNotFound_ReturnsNotFound));
        var controller = CreateStandController(context);

        var result = await controller.ListAllStandRatings(Guid.NewGuid());
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Stand not found", notFound.Value);
    }

    [Fact]
    public async Task ListAllStandRatingsNoRatings_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(ListAllStandRatingsNoRatings_ReturnsNotFound));
        var ev = new Event { Id = Guid.NewGuid(), Email = "e@e.com", Password = "p", Name = "Event", VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 50, Center = new Location { Lat = 0f, Lng = 0f } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@e.com", Password = "p", Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 1f, Lng = 1f }, Event = ev, EventId = ev.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.SaveChanges();

        var controller = CreateStandController(context);

        var result = await controller.ListAllStandRatings(stand.Id);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Ratings not found", notFound.Value);
    }


}

