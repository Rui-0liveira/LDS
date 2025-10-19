using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;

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

        // ----------------------- ADMINS -----------------------

        [Fact]
        public async Task GetAll_ReturnsAdminsCountOne()
        {
            var ctx = CreateInMemoryContext(nameof(GetAll_ReturnsAdminsCountOne));
            ctx.Admins.Add(new Admin
            {
                Id = Guid.NewGuid(),
                Name = "Admin A",
                Email = "admin@e.com",
                Password = "p",
                Role = AdminRoleEnum.APP
            });
            await ctx.SaveChangesAsync();

            var controller = new AdminsController(ctx);
            var result = await controller.GetAll();
            var ok = Assert.IsType<OkObjectResult>(result);
            var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();

            Assert.Single(arr);
        }

        [Fact]
        public async Task CreateAdmin_ReturnsStatus201()
        {
            var ctx = CreateInMemoryContext(nameof(CreateAdmin_ReturnsStatus201));
            var controller = new AdminsController(ctx);

            var dto = new AdminCreateDto
            {
                Name = "Admin",
                Email = "admin@example.com",
                Password = "pwd",
                Role = Enum.GetNames(typeof(AdminRoleEnum)).First()
            };

            var result = await controller.CreateAdmin(dto);
            var created = Assert.IsType<CreatedResult>(result);

            Assert.Equal(201, created.StatusCode);
        }

        [Fact]
        public async Task CreateAdmin_InvalidRole_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateAdmin_InvalidRole_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new AdminCreateDto
            {
                Name = "A",
                Email = "a@example.com",
                Password = "p",
                Role = "InvalidRole"
            };

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_DuplicateEmail_ReturnsConflict()
        {
            var ctx = CreateInMemoryContext(nameof(CreateAdmin_DuplicateEmail_ReturnsConflict));
            ctx.Admins.Add(new Admin
            {
                Name = "Existing",
                Email = "exists@example.com",
                Password = "p",
                Role = AdminRoleEnum.APP
            });
            await ctx.SaveChangesAsync();

            var controller = new AdminsController(ctx);
            var dto = new AdminCreateDto
            {
                Name = "New",
                Email = "exists@example.com",
                Password = "p",
                Role = Enum.GetNames(typeof(AdminRoleEnum)).First()
            };

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_NameTooLong_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateAdmin_NameTooLong_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new AdminCreateDto
            {
                Name = new string('X', 51),
                Email = "admin@example.com",
                Password = "pwd",
                Role = Enum.GetNames(typeof(AdminRoleEnum)).First()
            };

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_EmailTooLong_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateAdmin_EmailTooLong_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new AdminCreateDto
            {
                Name = "Admin",
                Email = new string('a', 26),
                Password = "pwd",
                Role = Enum.GetNames(typeof(AdminRoleEnum)).First()
            };

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAdmin_PasswordTooLong_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateAdmin_PasswordTooLong_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new AdminCreateDto
            {
                Name = "Admin",
                Email = "a@example.com",
                Password = new string('p', 26),
                Role = Enum.GetNames(typeof(AdminRoleEnum)).First()
            };

            var result = await controller.CreateAdmin(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        // ----------------------- CLIENTS -----------------------

        [Fact]
        public async Task CreateClient_Returns201()
        {
            var ctx = CreateInMemoryContext(nameof(CreateClient_Returns201));
            var controller = new AdminsController(ctx);

            var dto = new ClientCreateDto
            {
                Name = "Client",
                Email = "client@example.com",
                Password = "secret",
                Age = "30"
            };

            var result = await controller.CreateClient(dto);
            var created = Assert.IsType<CreatedResult>(result);
            Assert.Equal(201, created.StatusCode);
        }

        [Fact]
        public async Task CreateClient_DuplicateEmail_ReturnsConflict()
        {
            var ctx = CreateInMemoryContext(nameof(CreateClient_DuplicateEmail_ReturnsConflict));
            ctx.Clients.Add(new Client { Name = "X", Email = "dup@example.com", Password = "p", Age = 20 });
            await ctx.SaveChangesAsync();

            var controller = new AdminsController(ctx);
            var dto = new ClientCreateDto
            {
                Name = "New",
                Email = "dup@example.com",
                Password = "p",
                Age = "25"
            };

            var result = await controller.CreateClient(dto);
            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_InvalidAge_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateClient_InvalidAge_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new ClientCreateDto
            {
                Name = "C",
                Email = "c@example.com",
                Password = "p",
                Age = "notanint"
            };

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_EmailTooLong_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateClient_EmailTooLong_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new ClientCreateDto
            {
                Name = "N",
                Email = new string('a', 26),
                Password = "p",
                Age = "20"
            };

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_NameTooLong_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateClient_NameTooLong_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new ClientCreateDto
            {
                Name = new string('N', 51),
                Email = "x@example.com",
                Password = "p",
                Age = "20"
            };

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateClient_PasswordTooLong_ReturnsBadRequest()
        {
            var ctx = CreateInMemoryContext(nameof(CreateClient_PasswordTooLong_ReturnsBadRequest));
            var controller = new AdminsController(ctx);
            var dto = new ClientCreateDto
            {
                Name = "Client",
                Email = "client@example.com",
                Password = new string('x', 26),
                Age = "20"
            };

            var result = await controller.CreateClient(dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Create_Get_Update_Delete_Event_Workflow()
        {
            var context = CreateInMemoryContext(nameof(Create_Get_Update_Delete_Event_Workflow));
            var controller = new AdminsController(context);

            var dto = new EventCreateDto
            {
                Name = "My Event",
                VenueName = "Venue",
                StartAt = DateTime.UtcNow.AddHours(1),
                EndAt = DateTime.UtcNow.AddHours(2),
                CenterLat = 1,
                CenterLng = 2,
                RadiusMeters = 100
            };

            var createResult = await controller.CreateEvent(dto);
            var created = Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedResult>(createResult);
            var createdVal = created.Value!;
            var idProp = createdVal.GetType().GetProperty("Id");
            Assert.NotNull(idProp);
            Guid id = (Guid)idProp.GetValue(createdVal)!;

            // Get
            var getResult = await controller.GetEvent(id);
            var okGet = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(getResult);

            // Update
            var updateDto = new EventCreateDto { Name = "Updated Event", VenueName = "Venue", StartAt = DateTime.UtcNow.AddHours(3), EndAt = DateTime.UtcNow.AddHours(4), CenterLat = 5, CenterLng = 6, RadiusMeters = 50 };
            var putResult = await controller.UpdateEvent(id, updateDto);
            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(putResult);

            var getAfter = await controller.GetEvent(id);
            var okAfter = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(getAfter);
            var afterVal = okAfter.Value!;
            var nameProp = afterVal.GetType().GetProperty("Name");
            Assert.NotNull(nameProp);
            Assert.Equal("Updated Event", nameProp.GetValue(afterVal));

            // Delete
            var del = await controller.DeleteEvent(id);
            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(del);

            var getAfterDel = await controller.GetEvent(id);
            Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundResult>(getAfterDel);
        }
    }
}