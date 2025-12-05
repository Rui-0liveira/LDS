using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace API.IntegrationTests
{
    public class AuthorizationIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public AuthorizationIntegrationTests(CustomWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task ProtectedEndpoint_WithoutToken_Returns401()
        {
            // Arrange
            var protectedUrl = "/api/admins";

            // Act
            var response = await _client.GetAsync(protectedUrl);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task ProtectedEndpoint_WithValidToken_Returns200()
        {
            // Arrange
            var protectedUrl = "/api/admins";

            // Login to get token
            var loginDto = new { email = "admin@test.local", password = "P@ssw0rd!" };
            var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginDto);
            loginResponse.EnsureSuccessStatusCode();

            var authResponse = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
            authResponse.Should().NotBeNull();
            var accessToken = authResponse!.Access;

            // Act - Set authorization header
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var response = await _client.GetAsync(protectedUrl);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        private class AuthResponseDto
        {
            public string Access { get; set; } = string.Empty;
            public string Refresh { get; set; } = string.Empty;
        }
    }
}

