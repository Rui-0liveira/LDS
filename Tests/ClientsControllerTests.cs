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
}
