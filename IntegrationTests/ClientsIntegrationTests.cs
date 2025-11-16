using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using API.Data;
using API.Models;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace API.IntegrationTests
{
    public class ClientsIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly CustomWebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;

        public ClientsIntegrationTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task RegisterClient_WithValidPayload_ReturnsCreatedAndMasksPassword()
        {
            var dto = new
            {
                Name = "Integration Client",
                Email = $"client-{Guid.NewGuid():N}@test.local",
                Password = "P@ssw0rd!",
                Age = 26
            };

            var response = await _client.PostAsJsonAsync("/api/clients/register", dto);

            response.StatusCode.Should().Be(HttpStatusCode.Created);

            var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
            payload.GetProperty("email").GetString().Should().Be(dto.Email);
            payload.GetProperty("password").GetString().Should().NotBe(dto.Password);
        }

        [Fact]
        public async Task RegisterClient_WithDuplicateEmail_ReturnsBadRequest()
        {
            var dto = new
            {
                Name = "Existing Client",
                Email = "client@test.local",
                Password = "AnotherP@ssw0rd",
                Age = 30
            };

            var response = await _client.PostAsJsonAsync("/api/clients/register", dto);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetAvailableEvents_ReturnsSeededActiveEvent()
        {
            var response = await _client.GetAsync("/api/clients/get_available_events");

            response.EnsureSuccessStatusCode();

            var events = await response.Content.ReadFromJsonAsync<JsonElement>();
            events.ValueKind.Should().Be(JsonValueKind.Array);

            events.GetArrayLength().Should().BeGreaterOrEqualTo(1);
            var names = events.EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToArray();
            names.Should().Contain("Test Event");
        }

        [Fact]
        public async Task GetStandsForEvent_WithExistingStand_ReturnsStandSummary()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var evt = db.Events.First();

            var stand = new Stand
            {
                Id = Guid.NewGuid(),
                Name = "Integration Stand",
                Email = $"stand-{Guid.NewGuid():N}@test.local",
                Password = HashPassword("P@ssw0rd!"),
                Status = StandStatusEnum.OPEN,
                Type = StandTypeEnum.FOOD_TRUCK,
                Grade = 4.5f,
                EventId = evt.Id,
                Event = evt,
                Location = new Location { Lat = 40.1, Lng = -8.1 }
            };

            db.Stands.Add(stand);
            db.SaveChanges();

            var response = await _client.GetAsync($"/api/clients/get_event/{evt.Id}/stands");

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var stands = await response.Content.ReadFromJsonAsync<JsonElement>();
            stands.ValueKind.Should().Be(JsonValueKind.Array);
            stands.GetArrayLength().Should().BeGreaterOrEqualTo(1);

            var standInfo = stands
                .EnumerateArray()
                .FirstOrDefault(e => e.GetProperty("name").GetString() == "Integration Stand");

            standInfo.ValueKind.Should().Be(JsonValueKind.Object, "stand should be serialized as an object");
            standInfo.GetProperty("status").GetString().Should().Be(nameof(StandStatusEnum.OPEN));
        }

        [Fact]
        public async Task OpenTicket_WithValidToken_ReturnsTicket()
        {
            var accessToken = await AuthenticateClientAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            Guid clientId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                clientId = db.Clients.First().Id;
            }

            var dto = new
            {
                OpenMessage = "Integration ticket",
                TicketType = TicketTypeEnum.APP
            };

            var response = await _client.PostAsJsonAsync($"/api/clients/{clientId}/open_ticket", dto);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var ticket = await response.Content.ReadFromJsonAsync<JsonElement>();
            ticket.GetProperty("openMessage").GetString().Should().Be("Integration ticket");
            ticket.GetProperty("status").GetString().Should().Be(nameof(TicketStatusEnum.OPEN));

            _client.DefaultRequestHeaders.Authorization = null;
        }

        [Fact]
        public async Task OpenTicket_WithoutToken_ReturnsUnauthorized()
        {
            _client.DefaultRequestHeaders.Authorization = null;

            Guid clientId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                clientId = db.Clients.First().Id;
            }

            var dto = new
            {
                OpenMessage = "Unauthorized ticket",
                TicketType = TicketTypeEnum.APP
            };

            var response = await _client.PostAsJsonAsync($"/api/clients/{clientId}/open_ticket", dto);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        private async Task<string> AuthenticateClientAsync()
        {
            var loginDto = new { email = "client@test.local", password = "P@ssw0rd!" };
            var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginDto);
            loginResponse.EnsureSuccessStatusCode();

            var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthTokens>();
            tokens.Should().NotBeNull();
            return tokens!.Access;
        }

        private record AuthTokens(string Access, string Refresh);

        private static string HashPassword(string input)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(input);
            var hashBytes = sha256.ComputeHash(bytes);
            return BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}

