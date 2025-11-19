using API.Data;
using API.Models;
using API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Text.Json.Serialization;
using Stripe;
using Microsoft.OpenApi.Models;

// Clear default claim type mappings to preserve original JWT claim types
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

var builder = WebApplication.CreateBuilder(args);

// In normal runs we use PostgreSQL; in integration tests we set the environment to 'IntegrationTests'
// and avoid registering the PostgreSQL provider so tests can swap in an in-memory provider.
if (!builder.Environment.IsEnvironment("IntegrationTests"))
{
    builder.Services.AddDbContext<AppDbContext>(opt =>
        opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
}

// bind jwt settings
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

builder.Services.AddSingleton(jwtSettings);
builder.Services.AddScoped<JwtService>();

// Add HttpContextAccessor for authorization handlers
builder.Services.AddHttpContextAccessor();

// Add authorization handlers
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, API.Authorization.AdminIdMatchHandler>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        RoleClaimType = "role",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key))
    };
});

builder.Services.AddAuthorization(options =>
{
    // Require all users to be authenticated by default
    options.DefaultPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // Policy for Event endpoints - requires Event role and matching eventId
    options.AddPolicy("EventOwner", policy =>
        policy.Requirements.Add(new API.Authorization.AdminIdMatchRequirement("eventId")));

    // Policy for Stand endpoints - requires Stand role and matching standId
    options.AddPolicy("StandOwner", policy =>
        policy.Requirements.Add(new API.Authorization.AdminIdMatchRequirement("standId")));

    // Policy for Admin-only endpoints
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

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

builder.Services.AddSignalR();

builder.Services.Configure<ApiBehaviorOptions>(o =>
{
    o.SuppressInferBindingSourcesForParameters = true;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API - LDS Group 19",
        Version = "v1",
        Description = "BackEnd API for event and stand management.",
        Contact = new OpenApiContact { Name = "Rodrigo Lopes", Email = "8210191@estg.ipp.pt" },
        License = new OpenApiLicense { Name = "ESTG" }
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (System.IO.File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Insira o token JWT como: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement()
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            new string[] { }
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular",
        policy => policy
            .WithOrigins("http://localhost:4200")
            .WithOrigins("http://localhost:8080")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});


var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1");
    c.RoutePrefix = "docs";
});

app.UseCors("AllowAngular");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new { status = "API up" })).AllowAnonymous();

app.MapHub<API.Hubs.NotificationsHub>("/hubs/notifications");

app.Run();

// Expose the Program class for integration tests (WebApplicationFactory needs a public type)
public partial class Program { }
