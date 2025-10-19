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
}
