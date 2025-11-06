using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;

namespace API.Tests;

public class OrdersControllerTests
{
    private AppDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new AppDbContext(options);
    }

    private IConfiguration EmptyConfig()
    {
        var dict = new System.Collections.Generic.Dictionary<string, string?>();
        return new ConfigurationBuilder().AddInMemoryCollection(dict!).Build();
    }

    private IConfiguration ConfigWithStripeKey(string key)
    {
        var dict = new System.Collections.Generic.Dictionary<string, string?>
        {
            ["Stripe:SecretKey"] = key
        };
        return new ConfigurationBuilder().AddInMemoryCollection(dict!).Build();
    }

    private static string Sha256(string input)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hashBytes = sha256.ComputeHash(bytes);
        return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
    }

    [Fact]
    public async Task CreateOrder_HappyPath_CreatesOrder()
    {
        var context = CreateInMemoryContext(nameof(CreateOrder_HappyPath_CreatesOrder));

        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@c.com", Password = Sha256("p"), Age = 30 };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@s.com", Password = Sha256("p"), Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var product = new Product { Id = Guid.NewGuid(), Name = "P", Description = "d", Price = 5.0f, ProductType = ProductTypeEnum.FOOD, Stand = stand, StandId = stand.Id };

        context.Events.Add(ev);
        context.Clients.Add(client);
        context.Stands.Add(stand);
        context.Products.Add(product);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var dto = new OrderCreateDto
        {
            ClientId = client.Id,
            EventId = ev.Id,
            Items = new[] { new OrderItemDto { ProductId = product.Id, Quantity = 2 } },
            PickupCode = "123456",
            ClientLat = 0,
            ClientLng = 0
        };

        var result = await controller.CreateOrder(dto);
        var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(result);

        var orders = context.Orders.Include(o => o.Items).ToList();
        Assert.Single(orders);
        var order = orders.Single();
        Assert.Equal(client.Id, order.ClientId);
        Assert.Equal(stand.Id, order.StandId);
        Assert.Equal(ev.Id, order.EventId);
        Assert.Equal(2, order.Items.Single().Quantity);
        Assert.Equal(10.0f, order.TotalAmount, 2);
        Assert.Equal(6, order.PickupCode.Length);
    }

    [Fact]
    public async Task CreateOrder_ClientNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(CreateOrder_ClientNotFound_ReturnsNotFound));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@s.com", Password = Sha256("p"), Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var product = new Product { Id = Guid.NewGuid(), Name = "P", Description = "d", Price = 5.0f, ProductType = ProductTypeEnum.FOOD, Stand = stand, StandId = stand.Id };
        context.Events.Add(ev);
        context.Stands.Add(stand);
        context.Products.Add(product);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var dto = new OrderCreateDto { ClientId = Guid.NewGuid(), EventId = ev.Id, Items = new[] { new OrderItemDto { ProductId = product.Id, Quantity = 1 } }, PickupCode = "123456", ClientLat = 0, ClientLng = 0 };
        var result = await controller.CreateOrder(dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Client not found.", notFound.Value);
    }

    [Fact]
    public async Task CreateOrder_EventNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(CreateOrder_EventNotFound_ReturnsNotFound));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@c.com", Password = Sha256("p"), Age = 30 };
        context.Clients.Add(client);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var dto = new OrderCreateDto { ClientId = client.Id, EventId = Guid.NewGuid(), Items = new[] { new OrderItemDto { ProductId = Guid.NewGuid(), Quantity = 1 } }, PickupCode = "123456", ClientLat = 0, ClientLng = 0 };
        var result = await controller.CreateOrder(dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Event not found.", notFound.Value);
    }

    [Fact]
    public async Task CreateOrder_ClientOutsideGeofence_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateOrder_ClientOutsideGeofence_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 100, Center = new Location { Lat = 0, Lng = 0 } } };
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@c.com", Password = Sha256("p"), Age = 30 };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@s.com", Password = Sha256("p"), Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var product = new Product { Id = Guid.NewGuid(), Name = "P", Description = "d", Price = 5.0f, ProductType = ProductTypeEnum.FOOD, Stand = stand, StandId = stand.Id };
        context.Events.Add(ev);
        context.Clients.Add(client);
        context.Stands.Add(stand);
        context.Products.Add(product);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var dto = new OrderCreateDto { ClientId = client.Id, EventId = ev.Id, Items = new[] { new OrderItemDto { ProductId = product.Id, Quantity = 1 } }, PickupCode = "123456", ClientLat = 10.0, ClientLng = 10.0 };
        var result = await controller.CreateOrder(dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("Client is outside the event geofence.", bad.Value);
    }

    [Fact]
    public async Task CreateOrder_ProductsNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(CreateOrder_ProductsNotFound_ReturnsNotFound));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@c.com", Password = Sha256("p"), Age = 30 };
        context.Events.Add(ev);
        context.Clients.Add(client);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var dto = new OrderCreateDto { ClientId = client.Id, EventId = ev.Id, Items = new[] { new OrderItemDto { ProductId = Guid.NewGuid(), Quantity = 1 } }, PickupCode = "123456", ClientLat = 0, ClientLng = 0 };
        var result = await controller.CreateOrder(dto);
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("No products found for the provided ids.", notFound.Value);
    }

    [Fact]
    public async Task CreateOrder_MultipleStands_ReturnsBadRequest()
    {
        var context = CreateInMemoryContext(nameof(CreateOrder_MultipleStands_ReturnsBadRequest));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@c.com", Password = Sha256("p"), Age = 30 };
        var stand1 = new Stand { Id = Guid.NewGuid(), Name = "S1", Email = "s1@s.com", Password = Sha256("p"), Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var stand2 = new Stand { Id = Guid.NewGuid(), Name = "S2", Email = "s2@s.com", Password = Sha256("p"), Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var p1 = new Product { Id = Guid.NewGuid(), Name = "P1", Description = "d", Price = 5.0f, ProductType = ProductTypeEnum.FOOD, Stand = stand1, StandId = stand1.Id };
        var p2 = new Product { Id = Guid.NewGuid(), Name = "P2", Description = "d", Price = 6.0f, ProductType = ProductTypeEnum.DRINK, Stand = stand2, StandId = stand2.Id };
        context.Events.Add(ev);
        context.Clients.Add(client);
        context.Stands.AddRange(stand1, stand2);
        context.Products.AddRange(p1, p2);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var dto = new OrderCreateDto { ClientId = client.Id, EventId = ev.Id, Items = new[] { new OrderItemDto { ProductId = p1.Id, Quantity = 1 }, new OrderItemDto { ProductId = p2.Id, Quantity = 1 } }, PickupCode = "123456", ClientLat = 0, ClientLng = 0 };
        var result = await controller.CreateOrder(dto);
        var bad = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result);
        Assert.Equal("All products in an order must belong to the same stand.", bad.Value);
    }

    [Fact]
    public async Task GetOrderDetails_HappyPath_ReturnsOrder()
    {
        var context = CreateInMemoryContext(nameof(GetOrderDetails_HappyPath_ReturnsOrder));
        var ev = new Event { Id = Guid.NewGuid(), Name = "E", Email = "e@e.com", Password = Sha256("p"), VenueName = "V", StartAt = DateTime.UtcNow, EndAt = DateTime.UtcNow.AddHours(1), Geofence = new Geofence { RadiusMeters = 1000, Center = new Location { Lat = 0, Lng = 0 } } };
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@c.com", Password = Sha256("p"), Age = 30 };
        var stand = new Stand { Id = Guid.NewGuid(), Name = "S", Email = "s@s.com", Password = Sha256("p"), Status = StandStatusEnum.OPEN, Type = StandTypeEnum.OTHER, Location = new Location { Lat = 0, Lng = 0 }, Event = ev, EventId = ev.Id };
        var product = new Product { Id = Guid.NewGuid(), Name = "P", Description = "d", Price = 5.0f, ProductType = ProductTypeEnum.FOOD, Stand = stand, StandId = stand.Id };
        var order = new Order { Id = Guid.NewGuid(), ClientId = client.Id, StandId = stand.Id, EventId = ev.Id, PlacedAt = DateTime.UtcNow, Status = OrderStatusEnum.ONGOING, PickupCode = "654321", TotalAmount = 5.0f };
        var item = new OrderItem { OrderId = order.Id, Order = order, ProductId = product.Id, Product = product, Quantity = 1, LineTotal = 5.0f };
        order.Items = new System.Collections.Generic.List<OrderItem> { item };

        context.Events.Add(ev);
        context.Clients.Add(client);
        context.Stands.Add(stand);
        context.Products.Add(product);
        context.Orders.Add(order);
        context.OrderItems.Add(item);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var result = await controller.GetOrderDetails(client.Id, order.Id);
        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!);
        Assert.Single(list);
    }

    [Fact]
    public async Task GetOrderDetails_ClientNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(GetOrderDetails_ClientNotFound_ReturnsNotFound));
        var controller = new OrdersController(context, EmptyConfig());
        var result = await controller.GetOrderDetails(Guid.NewGuid(), Guid.NewGuid());
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Client not found", notFound.Value);
    }

    [Fact]
    public async Task GetOrderDetails_OrderNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(GetOrderDetails_OrderNotFound_ReturnsNotFound));
        var client = new Client { Id = Guid.NewGuid(), Name = "C", Email = "c@c.com", Password = Sha256("p"), Age = 30 };
        context.Clients.Add(client);
        context.SaveChanges();
        var controller = new OrdersController(context, EmptyConfig());
        var result = await controller.GetOrderDetails(client.Id, Guid.NewGuid());
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        Assert.Equal("Order not found", notFound.Value);
    }

    [Fact]
    public async Task Pay_OrderNotFound_ReturnsNotFound()
    {
        var context = CreateInMemoryContext(nameof(Pay_OrderNotFound_ReturnsNotFound));
        Stripe.StripeConfiguration.ApiKey = null;
        var controller = new OrdersController(context, EmptyConfig());
        var result = await controller.Pay(Guid.NewGuid(), new PayRequest { TotalAmount = 1 });
        var notFound = Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result);
        var msg1 = notFound.Value?.GetType().GetProperty("message")?.GetValue(notFound.Value)?.ToString();
        Assert.Equal("Order not found", msg1);
    }

    [Fact]
    public async Task Pay_AlreadyPaid_ReturnsConflict()
    {
        var context = CreateInMemoryContext(nameof(Pay_AlreadyPaid_ReturnsConflict));
        Stripe.StripeConfiguration.ApiKey = null;

        var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), StandId = Guid.NewGuid(), EventId = Guid.NewGuid(), PlacedAt = DateTime.UtcNow, Status = OrderStatusEnum.ONGOING, PickupCode = "111111", TotalAmount = 10.0f };
        var payment = new Payment { Id = Guid.NewGuid(), OrderId = order.Id, Amount = 10.0f, Status = PaymentStatusEnum.SUCCESSFUL, StripePaymentIntentId = "pi_123" };
        order.Payment = payment;
        context.Orders.Add(order);
        context.Payments.Add(payment);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var result = await controller.Pay(order.Id, new PayRequest { TotalAmount = 10.0f });
        var conflict = Assert.IsType<Microsoft.AspNetCore.Mvc.ConflictObjectResult>(result);
        var msg2 = conflict.Value?.GetType().GetProperty("message")?.GetValue(conflict.Value)?.ToString();
        Assert.Equal("Order already paid", msg2);
    }

    [Fact]
    public async Task Pay_TotalMismatch_ReturnsUnprocessableEntity()
    {
        var context = CreateInMemoryContext(nameof(Pay_TotalMismatch_ReturnsUnprocessableEntity));
        Stripe.StripeConfiguration.ApiKey = null;

        var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), StandId = Guid.NewGuid(), EventId = Guid.NewGuid(), PlacedAt = DateTime.UtcNow, Status = OrderStatusEnum.ONGOING, PickupCode = "111111", TotalAmount = 10.0f };
        context.Orders.Add(order);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var result = await controller.Pay(order.Id, new PayRequest { TotalAmount = 12.0f });
        var unproc = Assert.IsType<Microsoft.AspNetCore.Mvc.UnprocessableEntityObjectResult>(result);
        var msg3 = unproc.Value?.GetType().GetProperty("message")?.GetValue(unproc.Value)?.ToString();
        Assert.Equal("Total mismatch", msg3);
    }

    [Fact]
    public async Task Pay_MissingApiKey_ReturnsInternalServerError()
    {
        var context = CreateInMemoryContext(nameof(Pay_MissingApiKey_ReturnsInternalServerError));
        Stripe.StripeConfiguration.ApiKey = null;

        var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), StandId = Guid.NewGuid(), EventId = Guid.NewGuid(), PlacedAt = DateTime.UtcNow, Status = OrderStatusEnum.ONGOING, PickupCode = "111111", TotalAmount = 10.0f };
        context.Orders.Add(order);
        context.SaveChanges();

        var controller = new OrdersController(context, EmptyConfig());
        var result = await controller.Pay(order.Id, new PayRequest { TotalAmount = 10.0f });
        var obj = Assert.IsType<Microsoft.AspNetCore.Mvc.ObjectResult>(result);
        Assert.Equal(500, obj.StatusCode);
    }
}


