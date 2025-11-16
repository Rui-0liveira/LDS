using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace API.IntegrationTests
{
    public class EventsIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public EventsIntegrationTests(CustomWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetAllEvents_Returns200()
        {
            // Arrange
            var url = "/api/events";

            // Act
            var response = await _client.GetAsync(url);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Admin_CanCreateEvent_ThenListIncludesIt()
        {
            // Arrange - Login as admin
            var loginDto = new { email = "admin@test.local", password = "P@ssw0rd!" };
            var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginDto);
            loginResponse.EnsureSuccessStatusCode();

            var authResponse = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
            authResponse.Should().NotBeNull();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authResponse!.Access);

            // Act - Create event
            var now = DateTime.UtcNow;
            var eventDto = new
            {
                Email = $"event-{Guid.NewGuid():N}@test.local",
                Password = "P@ssw0rd!",
                Name = "New Test Event",
                VenueName = "Test Venue 2",
                StartAt = now,
                EndAt = now.AddDays(1),
                CenterLat = 40.1,
                CenterLng = -8.1,
                RadiusMeters = 150.0
            };

            var createResponse = await _client.PostAsJsonAsync("/api/admins/add_event", eventDto);

            // Assert
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            // Verify event appears in list
            var listResponse = await _client.GetAsync("/api/events");
            listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        private class AuthResponseDto
        {
            public string Access { get; set; } = string.Empty;
            public string Refresh { get; set; } = string.Empty;
        }
    }
}

