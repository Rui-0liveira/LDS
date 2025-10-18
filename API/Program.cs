using System;
using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using API.Data;
using API.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();


app.MapGet("/", () => "API up");

app.MapGet("/events", async (AppDbContext db) =>
    await db.Events.AsNoTracking().ToListAsync());

app.MapPost("/events", async (AppDbContext db, Event ev) =>
{
    ev.Id = ev.Id == Guid.Empty ? Guid.NewGuid() : ev.Id;
    db.Events.Add(ev);
    await db.SaveChangesAsync();
    return Results.Created($"/events/{ev.Id}", ev);
});

app.MapGet("/events/{eventId:guid}/stand", async (AppDbContext db, Guid eventId) =>
    await db.Stands
            .Where(s => s.EventId == eventId)
            .AsNoTracking()
            .ToListAsync());

// Apply EF migrations on startup with retries (useful inside containers where DB may not be ready yet)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var db = services.GetRequiredService<AppDbContext>();

    const int maxRetries = 12;
    var delayMs = 2000;
    var migrated = false;

    for (var attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            logger.LogInformation("Applying migrations (attempt {Attempt}/{Max})...", attempt, maxRetries);
            db.Database.Migrate();
            migrated = true;
            logger.LogInformation("Database migrations applied successfully.");
            break;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Attempt {Attempt} - database not ready yet, retrying in {Delay}ms...", attempt, delayMs);
            Thread.Sleep(delayMs);
            delayMs = Math.Min(30000, delayMs * 2); // exponential backoff up to 30s
        }
    }

    if (!migrated)
    {
        logger.LogError("Could not apply database migrations after multiple attempts.");
        throw new InvalidOperationException("Database migrations failed.");
    }
}

app.Run();
