using API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// configure Stripe API key from configuration (optional here; controller also ensures key)
var stripeKey = builder.Configuration.GetValue<string>("Stripe:SecretKey");
if (!string.IsNullOrEmpty(stripeKey))
{
    StripeConfiguration.ApiKey = stripeKey;
}

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); 
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles; 
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.Configure<ApiBehaviorOptions>(o =>
{
    o.SuppressInferBindingSourcesForParameters = true;
});

var app = builder.Build();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new { status = "API up" }));

app.Run();
