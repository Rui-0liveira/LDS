using Microsoft.EntityFrameworkCore;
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


app.Run();
