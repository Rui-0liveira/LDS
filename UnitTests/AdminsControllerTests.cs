using System;
using System.Linq;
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
    public class AdminsControllerTests
    {
        private AppDbContext CreateInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;

            return new AppDbContext(options);
        }

        private static class TestData
        {
            public static Admin CreateTestAdmin(string name = "Test Admin", string email = "admin@test.com", AdminRoleEnum role = AdminRoleEnum.APP)
            {
                return new Admin
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    Email = email,
                    Password = "hashedpassword123",
                    Role = role
                };
            }

            public static Event CreateTestEvent(string name = "Test Event")
            {
                return new Event
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    Email = "event@test.com",
                    Password = "hashedpassword123",
                    VenueName = "Test Venue",
                    StartAt = DateTime.UtcNow.AddDays(1),
                    EndAt = DateTime.UtcNow.AddDays(2),
                    Geofence = new Geofence
                    {
                        Center = new Location { Lat = 41.1621376, Lng = -8.6219311 },
                        RadiusMeters = 100
                    }
                };
            }

            public static Client CreateTestClient(string name = "Test Client", string email = "client@test.com")
            {
                return new Client
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    Email = email,
                    Password = "hashedpassword123",
                    Age = 25
                };
            }

            public static Ticket CreateTestTicket(Guid? closedById = null, string? closeMessage = null)
            {
                return new Ticket
                {
                    Id = Guid.NewGuid(),
                    CreatedAt = DateTime.UtcNow,
                    OpenMessage = "Test ticket",
                    TicketType = TicketTypeEnum.APP,
                    Status = closedById.HasValue ? TicketStatusEnum.CLOSED : TicketStatusEnum.OPEN,
                    ClosedById = closedById,
                    CloseMessage = closeMessage,
                    ClosedAt = closedById.HasValue ? DateTime.UtcNow : null
                };
            }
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

        [Fact]
        public async Task GetAll_WithNoAdmins_ReturnsEmptyList()
        {
            var context = CreateInMemoryContext(nameof(GetAll_WithNoAdmins_ReturnsEmptyList));
            var controller = new AdminsController(context);

            var result = await controller.GetAll();

            var okResult = Assert.IsType<OkObjectResult>(result);
            var admins = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value);
            Assert.Empty(admins);
        }

        [Fact]
        public async Task GetAll_WithAdmins_ReturnsAllAdmins()
        {
            var context = CreateInMemoryContext(nameof(GetAll_WithAdmins_ReturnsAllAdmins));
            var admin1 = TestData.CreateTestAdmin("Admin 1", "admin1@test.com", AdminRoleEnum.APP);
            var admin2 = TestData.CreateTestAdmin("Admin 2", "admin2@test.com", AdminRoleEnum.EVENT);

            context.Admins.AddRange(admin1, admin2);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);

            var result = await controller.GetAll();

            var okResult = Assert.IsType<OkObjectResult>(result);
            var admins = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value);
            Assert.Equal(2, admins.Count());
        }

        [Fact]
        public async Task CreateAdmin_ValidData_Returns201Created()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_ValidData_Returns201Created));
            var controller = new AdminsController(context);
            var dto = new AdminCreateDto
            {
                Name = "New Admin",
                Email = "newadmin@test.com",
                Password = "password123",
                Role = "APP"
            };

            var result = await controller.CreateAdmin(dto);

            var createdResult = Assert.IsType<CreatedResult>(result);
            Assert.Equal(201, createdResult.StatusCode);

            var admin = await context.Admins.FirstOrDefaultAsync(a => a.Email == dto.Email);
            Assert.NotNull(admin);
            Assert.Equal(dto.Name, admin.Name);
            Assert.Equal(AdminRoleEnum.APP, admin.Role);
        }

        [Fact]
        public async Task CreateAdmin_MissingName_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_MissingName_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new AdminCreateDto { Name = "", Email = "admin@test.com", Password = "password123", Role = "APP" };

            controller.ModelState.AddModelError("Name", "Name is required.");

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_MissingEmail_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_MissingEmail_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new AdminCreateDto { Name = "Admin", Email = "", Password = "password123", Role = "APP" };

            controller.ModelState.AddModelError("Email", "Email is required.");

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_MissingPassword_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_MissingPassword_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new AdminCreateDto { Name = "Admin", Email = "admin@test.com", Password = "", Role = "APP" };

            controller.ModelState.AddModelError("Password", "Password is required.");

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_MissingRole_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_MissingRole_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new AdminCreateDto { Name = "Admin", Email = "admin@test.com", Password = "password123", Role = "" };

            controller.ModelState.AddModelError("Role", "Role is required.");

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_InvalidEmailFormat_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_InvalidEmailFormat_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new AdminCreateDto { Name = "Admin", Email = "notanemail", Password = "password123", Role = "APP" };

            controller.ModelState.AddModelError("Email", "Invalid email format.");

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_InvalidRole_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_InvalidRole_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new AdminCreateDto { Name = "Admin", Email = "admin@test.com", Password = "password123", Role = "INVALID" };

            controller.ModelState.AddModelError("Role", "Role must be 'APP' or 'EVENT'.");

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_DuplicateEmail_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateAdmin_DuplicateEmail_ReturnsBadRequest));
            var existingAdmin = TestData.CreateTestAdmin();
            context.Admins.Add(existingAdmin);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);
            var dto = new AdminCreateDto
            {
                Name = "New Admin",
                Email = existingAdmin.Email,
                Password = "password123",
                Role = "APP"
            };

            controller.ModelState.AddModelError("Email", "Email already in use.");

            var result = await controller.CreateAdmin(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_MissingName_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateClient_MissingName_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new ClientCreateDto { Name = "", Email = "client@test.com", Password = "password123", Age = 25 };

            controller.ModelState.AddModelError("Name", "Name is required.");

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_MissingEmail_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateClient_MissingEmail_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new ClientCreateDto { Name = "Client", Email = "", Password = "password123", Age = 25 };

            controller.ModelState.AddModelError("Email", "Email is required.");

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_MissingPassword_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateClient_MissingPassword_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new ClientCreateDto { Name = "Client", Email = "client@test.com", Password = "", Age = 25 };

            controller.ModelState.AddModelError("Password", "Password is required.");

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_MissingAge_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateClient_MissingAge_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new ClientCreateDto { Name = "Client", Email = "client@test.com", Password = "password123", Age = 0 };

            controller.ModelState.AddModelError("Age", "Age is required.");

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_InvalidEmailFormat_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateClient_InvalidEmailFormat_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new ClientCreateDto { Name = "Client", Email = "notanemail", Password = "password123", Age = 25 };

            controller.ModelState.AddModelError("Email", "Invalid email format.");

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_AgeOutOfRange_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateClient_AgeOutOfRange_ReturnsBadRequest));
            var controller = new AdminsController(context);
            var dto = new ClientCreateDto { Name = "Client", Email = "client@test.com", Password = "password123", Age = -1 };

            controller.ModelState.AddModelError("Age", "Age must be between 12 and 100.");

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_DuplicateEmail_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CreateClient_DuplicateEmail_ReturnsBadRequest));
            var existingClient = TestData.CreateTestClient();
            context.Clients.Add(existingClient);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);
            var dto = new ClientCreateDto
            {
                Name = "New Client",
                Email = existingClient.Email,
                Password = "password123",
                Age = 25
            };
            
            controller.ModelState.AddModelError("Email", "Email already in use.");

            var result = await controller.CreateClient(dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task GetAllOpenTickets_WithOpenTickets_ReturnsTicketsList()
        {
            var context = CreateInMemoryContext(nameof(GetAllOpenTickets_WithOpenTickets_ReturnsTicketsList));
            var ticket = TestData.CreateTestTicket();
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);
            var result = await controller.GetAllOpenTickets();

            var okResult = Assert.IsType<OkObjectResult>(result);
            var tickets = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value);
            Assert.Single(tickets);
        }

        [Fact]
        public async Task GetAllOpenTickets_WithNoTickets_ReturnsEmptyList()
        {
            var context = CreateInMemoryContext(nameof(GetAllOpenTickets_WithNoTickets_ReturnsEmptyList));
            var controller = new AdminsController(context);

            var result = await controller.GetAllOpenTickets();

            var okResult = Assert.IsType<OkObjectResult>(result);
            var tickets = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value);
            Assert.Empty(tickets);
        }

        [Fact]
        public async Task GetAllOpenTickets_OnlyReturnsOpenTickets()
        {
            var context = CreateInMemoryContext(nameof(GetAllOpenTickets_OnlyReturnsOpenTickets));
            var closedTicket = TestData.CreateTestTicket(Guid.NewGuid(), "Resolved");
            context.Tickets.Add(closedTicket);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);
            var result = await controller.GetAllOpenTickets();

            var okResult = Assert.IsType<OkObjectResult>(result);
            var tickets = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value);
            Assert.Empty(tickets);
        }

        [Fact]
        public async Task CloseTicketById_ValidData_ReturnsOk()
        {
            var context = CreateInMemoryContext(nameof(CloseTicketById_ValidData_ReturnsOk));
            var admin = TestData.CreateTestAdmin();
            var ticket = TestData.CreateTestTicket();
            
            context.Admins.Add(admin);
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);
            var dto = new TicketCloseDto { CloseMessage = "Issue resolved" };

            var result = await controller.CloseTicketById(admin.Id, ticket.Id, dto);

            var okResult = Assert.IsType<OkObjectResult>(result);
            var closedTicket = await context.Tickets.FirstOrDefaultAsync(t => t.Id == ticket.Id);
            Assert.NotNull(closedTicket);
            Assert.Equal(TicketStatusEnum.CLOSED, closedTicket.Status);
            Assert.Equal(dto.CloseMessage, closedTicket.CloseMessage);
        }

        [Fact]
        public async Task CloseTicketById_NonexistentAdmin_ReturnsNotFound()
        {
            var context = CreateInMemoryContext(nameof(CloseTicketById_NonexistentAdmin_ReturnsNotFound));
            var ticket = TestData.CreateTestTicket();
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);
            var dto = new TicketCloseDto { CloseMessage = "Issue resolved" };

            var result = await controller.CloseTicketById(Guid.NewGuid(), ticket.Id, dto);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task CloseTicketById_AlreadyClosedTicket_ReturnsBadRequest()
        {
            var context = CreateInMemoryContext(nameof(CloseTicketById_AlreadyClosedTicket_ReturnsBadRequest));
            var admin = TestData.CreateTestAdmin();
            var ticket = TestData.CreateTestTicket(admin.Id, "Previously closed");

            context.Admins.Add(admin);
            context.Tickets.Add(ticket);
            await context.SaveChangesAsync();

            var controller = new AdminsController(context);
            var dto = new TicketCloseDto { CloseMessage = "New resolution" };

            var result = await controller.CloseTicketById(admin.Id, ticket.Id, dto);

            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}
