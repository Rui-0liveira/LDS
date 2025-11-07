using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using API.Data;
using API.Models;

namespace API.IntegrationTests
{
    public class CustomWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup> where TStartup : class
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseSetting("environment", "IntegrationTests");
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null)
                    services.Remove(descriptor);

                // Use EF Core InMemory for integration tests to avoid provider mismatches in CI
                var dbName = Guid.NewGuid().ToString();
                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseInMemoryDatabase(dbName);
                });

                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.EnsureCreated();

                // Seed minimal data for tests
                SeedDatabase(db);
            });
        }

        private static void SeedDatabase(AppDbContext db)
        {
            if (db.Admins.Any())
                return;

            // Helper para hash SHA256
            static string HashPassword(string password)
            {
                using var sha256 = System.Security.Cryptography.SHA256.Create();
                var bytes = System.Text.Encoding.UTF8.GetBytes(password);
                var hashBytes = sha256.ComputeHash(bytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }

            var hashedPassword = HashPassword("P@ssw0rd!");

            // Admin
            var admin = new Admin
            {
                Id = Guid.NewGuid(),
                Name = "Test Admin",
                Email = "admin@test.local",
                Password = hashedPassword,
                Role = AdminRoleEnum.APP
            };

            // Client
            var client = new Client
            {
                Id = Guid.NewGuid(),
                Name = "Test Client",
                Email = "client@test.local",
                Password = hashedPassword,
                Age = 30
            };

            // Event
            var evt = new Event
            {
                Id = Guid.NewGuid(),
                Name = "Test Event",
                Email = "event@test.local",
                Password = hashedPassword,
                VenueName = "Test Venue",
                StartAt = DateTime.UtcNow.AddDays(-1),
                EndAt = DateTime.UtcNow.AddDays(1),
                Geofence = new Geofence
                {
                    Center = new Location { Lat = 40.0, Lng = -8.0 },
                    RadiusMeters = 100
                }
            };

            db.Admins.Add(admin);
            db.Clients.Add(client);
            db.Events.Add(evt);
            db.SaveChanges();
        }
    }
}
