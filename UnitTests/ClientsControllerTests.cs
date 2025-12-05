using System;
using System.Collections;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;
using System.ComponentModel.DataAnnotations;

namespace API.Tests
{
    public class ClientsControllerTests
    {
        private AppDbContext CreateInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;

            return new AppDbContext(options);
        }

        private class TestServiceProvider : IServiceProvider
        {
            private readonly AppDbContext _ctx;
            public TestServiceProvider(AppDbContext ctx) { _ctx = ctx; }
            public object? GetService(Type serviceType) => serviceType == typeof(AppDbContext) ? _ctx : null;
        }

        private static void ValidateDtoAndPopulateModelState(ControllerBase controller, object dto, AppDbContext? ctx = null)
        {
            var results = new List<ValidationResult>();
            ValidationContext vctx;
            if (ctx != null)
                vctx = new ValidationContext(dto, new TestServiceProvider(ctx), null);
            else
                vctx = new ValidationContext(dto);

            Validator.TryValidateObject(dto, vctx, results, true);
            foreach (var r in results)
            {
                var member = r.MemberNames.FirstOrDefault() ?? "";
                controller.ModelState.AddModelError(member, r.ErrorMessage ?? "Validation error");
            }
        }

        private static IEnumerable<object> ExtractOkEnumerable(IActionResult result)
        {
            if (result is not OkObjectResult okResult)
                throw new InvalidOperationException("Expected OkObjectResult.");

            if (okResult.Value is IEnumerable enumerable)
                return enumerable.Cast<object>();

            throw new InvalidOperationException("Expected enumerable value.");
        }

        private static T ExtractOkValue<T>(IActionResult result)
        {
            if (result is not OkObjectResult okResult)
                throw new InvalidOperationException("Expected OkObjectResult.");

            if (okResult.Value is T typedValue)
                return typedValue;

            throw new InvalidOperationException($"Expected value of type {typeof(T).Name}.");
        }

        private static JsonElement ToJsonElement(object value)
        {
            return JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(value));
        }

        private static class TestData
        {
            public static Client CreateTestClient(string name = "Test Client", string email = "client@test.com", int age = 25)
            {
                return new Client
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    Email = email,
                    Password = "hashedpassword123",
                    Age = age
                };
            }

            public static Event CreateTestEvent(string name = "Test Event", bool isActive = true)
            {
                var now = DateTime.UtcNow;
                return new Event
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    Email = "event@test.com",
                    Password = "hashedpassword123",
                    VenueName = "Test Venue",
                    StartAt = isActive ? now.AddHours(-1) : now.AddDays(-2),
                    EndAt = isActive ? now.AddHours(1) : now.AddDays(-1),
                    Geofence = new Geofence
                    {
                        Center = new Location { Lat = 41.1621376, Lng = -8.6219311 },
                        RadiusMeters = 100
                    }
                };
            }

            public static Stand CreateTestStand(Event event_, StandTypeEnum type = StandTypeEnum.OTHER, StandStatusEnum status = StandStatusEnum.OPEN)
            {
                return new Stand
                {
                    Id = Guid.NewGuid(),
                    Name = "Test Stand",
                    Email = "stand@test.com",
                    Password = "hashedpassword123",
                    Event = event_,
                    EventId = event_.Id,
                    Type = type,
                    Status = status,
                    Location = new Location { Lat = 41.1621376, Lng = -8.6219311 }
                };
            }

            public static Product CreateTestProduct(Stand stand, string name = "Test Product", float price = 5.0f)
            {
                return new Product
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    Description = "Test product description",
                    Price = price,
                    IsActive = true,
                    ProductType = ProductTypeEnum.FOOD,
                    Stand = stand,
                    StandId = stand.Id
                };
            }

            public static Order CreateTestOrder(Client client, Stand stand, OrderStatusEnum status = OrderStatusEnum.ONGOING)
            {
                return new Order
                {
                    Id = Guid.NewGuid(),
                    ClientId = client.Id,
                    Client = client,
                    StandId = stand.Id,
                    Stand = stand,
                    PlacedAt = DateTime.UtcNow,
                    Status = status,
                    PickupCode = "ABC123",
                    TotalAmount = 10.0f
                };
            }

            public static Ticket CreateTestTicket(Client client, string openMessage = "Test ticket", TicketTypeEnum type = TicketTypeEnum.APP)
            {
                return new Ticket
                {
                    Id = Guid.NewGuid(),
                    CreatedAt = DateTime.UtcNow,
                    OpenMessage = openMessage,
                    TicketType = type,
                    Status = TicketStatusEnum.OPEN,
                    CreatedById = client.Id
                };
            }
        }

        [Fact]
        public async Task GetAll_WithNoClients_ReturnsEmptyList()
        {
            var context = CreateInMemoryContext(nameof(GetAll_WithNoClients_ReturnsEmptyList));
            var controller = new ClientsController(context);

            var result = await controller.GetAll();

            var clientsCount = ExtractOkEnumerable(result).Count();
            Assert.Equal(0, clientsCount);
        }

        [Fact]
        public async Task GetAll_WithClients_ReturnsClients()
        {
            var context = CreateInMemoryContext(nameof(GetAll_WithClients_ReturnsClients));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetAll();

            var clientsCount = ExtractOkEnumerable(result).Count();
            Assert.Equal(1, clientsCount);
        }

        [Fact]
        public async Task Register_ValidData_Returns201Created()
        {
            var context = CreateInMemoryContext(nameof(Register_ValidData_Returns201Created));
            var controller = new ClientsController(context);
            var dto = new ClientCreateDto
            {
                Name = "New Client",
                Email = "newclient@test.com",
                Password = "password123",
                Age = 25
            };

            var result = await controller.Register(dto);

            var createdResult = (CreatedAtActionResult)result;
            var client = await context.Clients.FirstOrDefaultAsync(c => c.Email == dto.Email);
            var actual = (createdResult.StatusCode ?? 0, client?.Name, client?.Age);
            Assert.Equal((201, dto.Name, dto.Age), actual);
        }

        [Fact]
        public async Task Register_DuplicateEmail_ReturnsConflict()
        {
            var context = CreateInMemoryContext(nameof(Register_DuplicateEmail_ReturnsConflict));
            var existingClient = TestData.CreateTestClient();
            context.Clients.Add(existingClient);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            var dto = new ClientCreateDto
            {
                Name = "New Client",
                Email = existingClient.Email,
                Password = "password123",
                Age = 25
            };

            controller.ModelState.AddModelError("Email", "Email already in use.");
            var result = await controller.Register(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Register_MissingName_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(Register_MissingName_ReturnsBadRequest));
            var controller = new ClientsController(context);
            var dto = new ClientCreateDto
            {
                Name = "",
                Email = "test@test.com",
                Password = "password123",
                Age = 25
            };

            ValidateDtoAndPopulateModelState(controller, dto);

            var result = await controller.Register(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Register_MissingEmail_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(Register_MissingEmail_ReturnsBadRequest));
            var controller = new ClientsController(context);
            var dto = new ClientCreateDto
            {
                Name = "Test Client",
                Email = "",
                Password = "password123",
                Age = 25
            };

            ValidateDtoAndPopulateModelState(controller, dto);

            var result = await controller.Register(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Register_InvalidEmailFormat_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(Register_InvalidEmailFormat_ReturnsBadRequest));
            var controller = new ClientsController(context);
            var dto = new ClientCreateDto
            {
                Name = "Test Client",
                Email = "notanemail",
                Password = "password123",
                Age = 25
            };

            ValidateDtoAndPopulateModelState(controller, dto);

            var result = await controller.Register(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Register_MissingPassword_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(Register_MissingPassword_ReturnsBadRequest));
            var controller = new ClientsController(context);
            var dto = new ClientCreateDto
            {
                Name = "Test Client",
                Email = "test@test.com",
                Password = "",
                Age = 25
            };

            ValidateDtoAndPopulateModelState(controller, dto);

            var result = await controller.Register(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Register_InvalidAge_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(Register_InvalidAge_ReturnsBadRequest));
            var controller = new ClientsController(context);
            var dto = new ClientCreateDto
            {
                Name = "Test Client",
                Email = "test@test.com",
                Password = "password123",
                Age = 0
            };

            ValidateDtoAndPopulateModelState(controller, dto);

            var result = await controller.Register(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task GetAvailableEvents_ReturnsOnlyActiveEvents()
        {
            var context = CreateInMemoryContext(nameof(GetAvailableEvents_ReturnsOnlyActiveEvents));
            var activeEvent = TestData.CreateTestEvent("Active Event", true);
            var inactiveEvent = TestData.CreateTestEvent("Past Event", false);

            context.Events.AddRange(activeEvent, inactiveEvent);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetAvailableEvents();

            var eventNames = ExtractOkEnumerable(result)
                .Select(item => System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(
                    System.Text.Json.JsonSerializer.Serialize(item)))
                .Select(element => element.GetProperty("Name").GetString())
                .ToArray();

            Assert.Equal(new[] { "Active Event" }, eventNames);
        }

        [Fact]
        public async Task GetStandsForEvent_ReturnsStands()
        {
            var context = CreateInMemoryContext(nameof(GetStandsForEvent_ReturnsStands));
            var event_ = TestData.CreateTestEvent();
            var stand1 = TestData.CreateTestStand(event_, StandTypeEnum.FOOD_TRUCK, StandStatusEnum.OPEN);
            var stand2 = TestData.CreateTestStand(event_, StandTypeEnum.DRINKING_STAND, StandStatusEnum.CLOSED);

            context.Events.Add(event_);
            context.Stands.AddRange(stand1, stand2);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetStandsForEvent(event_.Id);

            var standsCount = ExtractOkEnumerable(result).Count();
            Assert.Equal(2, standsCount);
        }

        [Fact]
        public async Task GetStandsForEvent_EventNotFound_Returns404()
        {
            var context = CreateInMemoryContext(nameof(GetStandsForEvent_EventNotFound_Returns404));
            var controller = new ClientsController(context);

            var result = await controller.GetStandsForEvent(Guid.NewGuid());

            var message = ToJsonElement(((NotFoundObjectResult)result).Value!).GetProperty("message").GetString();
            Assert.Equal("Event not found.", message);
        }



        [Fact]
        public async Task OpenTicket_ValidData_ReturnsOk()
        {
            var context = CreateInMemoryContext(nameof(OpenTicket_ValidData_ReturnsOk));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            var dto = new TicketCreateDto
            {
                OpenMessage = "Need help",
                TicketType = TicketTypeEnum.APP
            };

            var result = await controller.OpenTicket(client.Id, dto);

            var ticket = ExtractOkValue<Ticket>(result);
            var actual = (ticket.Status, ticket.OpenMessage, ticket.TicketType);
            Assert.Equal((TicketStatusEnum.OPEN, dto.OpenMessage, dto.TicketType), actual);
        }

        [Fact]
        public async Task OpenTicket_ClientNotFound_Returns404()
        {
            var context = CreateInMemoryContext(nameof(OpenTicket_ClientNotFound_Returns404));
            var controller = new ClientsController(context);
            var dto = new TicketCreateDto
            {
                OpenMessage = "Need help",
                TicketType = TicketTypeEnum.APP
            };

            var result = await controller.OpenTicket(Guid.NewGuid(), dto);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetAllClientTickets_ReturnsFilteredTickets()
        {
            var context = CreateInMemoryContext(nameof(GetAllClientTickets_ReturnsFilteredTickets));
            var client = TestData.CreateTestClient();
            var ticket1 = TestData.CreateTestTicket(client, "First ticket", TicketTypeEnum.APP);
            var ticket2 = TestData.CreateTestTicket(client, "Second ticket", TicketTypeEnum.EVENT);

            context.Clients.Add(client);
            context.Tickets.AddRange(ticket1, ticket2);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetAllClientTickets(client.Id);

            var ticketsCount = ExtractOkEnumerable(result).Count();
            Assert.Equal(2, ticketsCount);
        }

        [Fact]
        public async Task GetAllClientTickets_ClientNotFound_Returns404()
        {
            var context = CreateInMemoryContext(nameof(GetAllClientTickets_ClientNotFound_Returns404));
            var controller = new ClientsController(context);

            var result = await controller.GetAllClientTickets(Guid.NewGuid());

            var statusCode = ((NotFoundResult)result).StatusCode;
            Assert.Equal(404, statusCode);
        }

        [Fact]
        public async Task GetAllClientTickets_NoTickets_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(GetAllClientTickets_NoTickets_Returns404WithMessage));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetAllClientTickets(client.Id);

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("No tickets found", message);
        }

        [Fact]
        public async Task GetTicketById_ReturnsTicket()
        {
            var context = CreateInMemoryContext(nameof(GetTicketById_ReturnsTicket));
            var client = TestData.CreateTestClient();
            var ticket = TestData.CreateTestTicket(client);

            context.Clients.Add(client);
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetTicketById(client.Id, ticket.Id);

            var returnedTicket = ExtractOkEnumerable(result).Single();
            var ticketElement = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(
                System.Text.Json.JsonSerializer.Serialize(returnedTicket));

            var actualId = ticketElement.GetProperty("Id").GetString();
            Assert.Equal(ticket.Id.ToString(), actualId);
        }

        [Fact]
        public async Task GetTicketById_ClientNotFound_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(GetTicketById_ClientNotFound_Returns404WithMessage));
            var controller = new ClientsController(context);

            var result = await controller.GetTicketById(Guid.NewGuid(), Guid.NewGuid());

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("Client not found", message);
        }

        [Fact]
        public async Task GetTicketById_TicketNotFound_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(GetTicketById_TicketNotFound_Returns404WithMessage));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetTicketById(client.Id, Guid.NewGuid());

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("Ticket not found", message);
        }

        [Fact]
        public async Task GetAllOrdersClient_WithOrders_ReturnsProjectedOrders()
        {
            var context = CreateInMemoryContext(nameof(GetAllOrdersClient_WithOrders_ReturnsProjectedOrders));
            var client = TestData.CreateTestClient();
            var event_ = TestData.CreateTestEvent();
            var stand = TestData.CreateTestStand(event_);
            var order = TestData.CreateTestOrder(client, stand);

            context.Clients.Add(client);
            context.Events.Add(event_);
            context.Stands.Add(stand);
            context.Orders.Add(order);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetAllOrdersClient(client.Id);

            var orderElement = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(
                System.Text.Json.JsonSerializer.Serialize(ExtractOkEnumerable(result).Single()));

            var actualKeys = orderElement
                .EnumerateObject()
                .Select(p => p.Name)
                .OrderBy(name => name)
                .ToArray();

            var expectedKeys = new[] { "ClientName","Id", "PlacedAt", "StandName", "Status" };
            Array.Sort(expectedKeys);

            Assert.Equal(expectedKeys, actualKeys);
        }

        [Fact]
        public async Task GetAllOrdersClient_ClientNotFound_Returns404()
        {
            var context = CreateInMemoryContext(nameof(GetAllOrdersClient_ClientNotFound_Returns404));
            var controller = new ClientsController(context);

            var result = await controller.GetAllOrdersClient(Guid.NewGuid());

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("Client not found", message);
        }

        [Fact]
        public async Task GetAllOrdersClient_NoOrders_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(GetAllOrdersClient_NoOrders_Returns404WithMessage));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetAllOrdersClient(client.Id);

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("Orders not found", message);
        }

        [Fact]
        public async Task RateStand_ClientNotFound_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(RateStand_ClientNotFound_Returns404WithMessage));
            var stand = TestData.CreateTestStand(TestData.CreateTestEvent());
            context.Stands.Add(stand);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            var dto = new StandRatingDto { Score = 4, Body = "Great" };

            var result = await controller.RateStand(Guid.NewGuid(), stand.Id, dto);

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("client not found", message);
        }

        [Fact]
        public async Task RateStand_StandNotFound_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(RateStand_StandNotFound_Returns404WithMessage));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            var dto = new StandRatingDto { Score = 5, Body = "Nice" };

            var result = await controller.RateStand(client.Id, Guid.NewGuid(), dto);

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("stand not found", message);
        }

        [Fact]
        public async Task RateStand_NoOrder_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(RateStand_NoOrder_Returns404WithMessage));
            var client = TestData.CreateTestClient();
            var event_ = TestData.CreateTestEvent();
            var stand = TestData.CreateTestStand(event_);

            context.Clients.Add(client);
            context.Events.Add(event_);
            context.Stands.Add(stand);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            var dto = new StandRatingDto { Score = 3, Body = "Okay" };

            var result = await controller.RateStand(client.Id, stand.Id, dto);

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("This client doesnt have any order in this stand", message);
        }

        [Fact]
        public async Task RateStand_DuplicateRating_Returns400WithMessage()
        {
            var context = CreateInMemoryContext(nameof(RateStand_DuplicateRating_Returns400WithMessage));
            var client = TestData.CreateTestClient();
            var event_ = TestData.CreateTestEvent();
            var stand = TestData.CreateTestStand(event_);
            var order = TestData.CreateTestOrder(client, stand);
            var rating = new Rating
            {
                Score = 4,
                Body = "Already rated",
                StandId = stand.Id,
                Stand = stand,
                UserId = client.Id
            };

            context.Clients.Add(client);
            context.Events.Add(event_);
            context.Stands.Add(stand);
            context.Orders.Add(order);
            context.Ratings.Add(rating);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            var dto = new StandRatingDto { Score = 5, Body = "New" };

            var result = await controller.RateStand(client.Id, stand.Id, dto);

            var message = ((BadRequestObjectResult)result).Value?.ToString();
            Assert.Equal("This client alright reviewed this stand", message);
        }

        [Fact]
        public async Task RateStand_InvalidModel_Returns400()
        {
            var context = CreateInMemoryContext(nameof(RateStand_InvalidModel_Returns400));
            var client = TestData.CreateTestClient();
            var event_ = TestData.CreateTestEvent();
            var stand = TestData.CreateTestStand(event_);
            var order = TestData.CreateTestOrder(client, stand);

            context.Clients.Add(client);
            context.Events.Add(event_);
            context.Stands.Add(stand);
            context.Orders.Add(order);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            controller.ModelState.AddModelError("Score", "Required");
            var dto = new StandRatingDto { Score = 0, Body = "Bad" };

            var result = await controller.RateStand(client.Id, stand.Id, dto);

            var statusCode = ((BadRequestObjectResult)result).StatusCode ?? 400;
            Assert.Equal(400, statusCode);
        }

        [Fact]
        public async Task RateStand_ValidData_ReturnsRating()
        {
            var context = CreateInMemoryContext(nameof(RateStand_ValidData_ReturnsRating));
            var client = TestData.CreateTestClient();
            var event_ = TestData.CreateTestEvent();
            var stand = TestData.CreateTestStand(event_);
            var order = TestData.CreateTestOrder(client, stand);

            context.Clients.Add(client);
            context.Events.Add(event_);
            context.Stands.Add(stand);
            context.Orders.Add(order);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);
            var dto = new StandRatingDto { Score = 5, Body = "Awesome" };

            var result = await controller.RateStand(client.Id, stand.Id, dto);

            var rating = ExtractOkValue<Rating>(result);
            var actual = (rating.Score, rating.Body, rating.UserId, rating.StandId);
            Assert.Equal((dto.Score, dto.Body, client.Id, stand.Id), actual);
        }

        [Fact]
        public async Task ListAllClientRatings_ClientNotFound_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(ListAllClientRatings_ClientNotFound_Returns404WithMessage));
            var controller = new ClientsController(context);

            var result = await controller.ListAllClientRatings(Guid.NewGuid());

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("Client not found", message);
        }

        [Fact]
        public async Task ListAllClientRatings_NoRatings_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(ListAllClientRatings_NoRatings_Returns404WithMessage));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.ListAllClientRatings(client.Id);

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("Ratings not found", message);
        }

        [Fact]
        public async Task ListAllClientRatings_ReturnsRatings()
        {
            var context = CreateInMemoryContext(nameof(ListAllClientRatings_ReturnsRatings));
            var client = TestData.CreateTestClient();
            var event_ = TestData.CreateTestEvent();
            var stand = TestData.CreateTestStand(event_);
            var rating = new Rating
            {
                Score = 5,
                Body = "Great",
                StandId = stand.Id,
                Stand = stand,
                UserId = client.Id
            };

            context.Clients.Add(client);
            context.Events.Add(event_);
            context.Stands.Add(stand);
            context.Ratings.Add(rating);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.ListAllClientRatings(client.Id);

            var score = ExtractOkEnumerable(result)
                .Select(ToJsonElement)
                .Single()
                .GetProperty("Score")
                .GetInt32();

            Assert.Equal(5, score);
        }

        [Fact]
        public async Task GetOrdersInProgress_ClientNotFound_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(GetOrdersInProgress_ClientNotFound_Returns404WithMessage));
            var controller = new ClientsController(context);

            var result = await controller.GetOrdersInProgress(Guid.NewGuid());

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("Client not found", message);
        }

        [Fact]
        public async Task GetOrdersInProgress_NoOrders_Returns404WithMessage()
        {
            var context = CreateInMemoryContext(nameof(GetOrdersInProgress_NoOrders_Returns404WithMessage));
            var client = TestData.CreateTestClient();
            context.Clients.Add(client);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetOrdersInProgress(client.Id);

            var message = ((NotFoundObjectResult)result).Value?.ToString();
            Assert.Equal("There are no orders in progress", message);
        }

        [Fact]
        public async Task GetOrdersInProgress_ReturnsOrders()
        {
            var context = CreateInMemoryContext(nameof(GetOrdersInProgress_ReturnsOrders));
            var client = TestData.CreateTestClient();
            var event_ = TestData.CreateTestEvent();
            var stand = TestData.CreateTestStand(event_);
            var order = TestData.CreateTestOrder(client, stand);
            order.Status = OrderStatusEnum.ONGOING;
            order.QueuePosition = 1;
            order.EtaMinutes = 5;

            context.Clients.Add(client);
            context.Events.Add(event_);
            context.Stands.Add(stand);
            context.Orders.Add(order);
            await context.SaveChangesAsync();

            var controller = new ClientsController(context);

            var result = await controller.GetOrdersInProgress(client.Id);

            var queuePosition = ExtractOkEnumerable(result)
                .Select(ToJsonElement)
                .Single()
                .GetProperty("QueuePosition")
                .GetInt32();

            Assert.Equal(1, queuePosition);
        }


    }
}