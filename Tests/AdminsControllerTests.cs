using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using API.Data;
using API.Models;
using API.Controllers;

namespace API.Tests;

public class AdminsControllerTests
{
    private AppDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetAll_ReturnsAdmins()
    {
        var context = CreateInMemoryContext(nameof(GetAll_ReturnsAdmins));
        var admin = new Admin { Id = Guid.NewGuid(), Name = "A", Email = "a@e.com", Password = "p", Role = AdminRoleEnum.APP };
        context.Admins.Add(admin);
        await context.SaveChangesAsync();

        var controller = new AdminsController(context);
        var result = await controller.GetAll();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var arr = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value!).Cast<object>().ToArray();
        Assert.Single(arr);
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
