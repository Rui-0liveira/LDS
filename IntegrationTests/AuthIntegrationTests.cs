using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace API.IntegrationTests
{
    public class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public AuthIntegrationTests(CustomWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Login_WithValidCredentials_Returns200AndTokens()
        {
            // Arrange
            var loginDto = new
            {
                email = "admin@test.local",
                password = "P@ssw0rd!"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginDto);

            // Assert
            response.IsSuccessStatusCode.Should().BeTrue();
            response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

            var authResponse = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
            authResponse.Should().NotBeNull();
            authResponse!.Access.Should().NotBeNullOrWhiteSpace("access token should be provided");
            authResponse!.Refresh.Should().NotBeNullOrWhiteSpace("refresh token should be provided");
        }

        [Fact]
        public async Task Login_WithInvalidCredentials_Returns401()
        {
            // Arrange
            var loginDto = new
            {
                email = "admin@test.local",
                password = "WrongPassword"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginDto);

            // Assert
            response.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Refresh_WithValidToken_ReturnsNewTokens()
        {
            var loginDto = new { email = "admin@test.local", password = "P@ssw0rd!" };
            var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginDto);
            loginResponse.EnsureSuccessStatusCode();

            var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
            tokens.Should().NotBeNull();

            var refreshResponse = await _client.PostAsJsonAsync("/api/auth/refresh", new { access = tokens!.Access, refresh = tokens.Refresh });

            refreshResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

            var refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
            refreshed.Should().NotBeNull();
            refreshed!.Refresh.Should().NotBe(tokens.Refresh);
            refreshed!.Access.Should().NotBe(tokens.Access);
        }

        [Fact]
        public async Task Refresh_WithInvalidToken_ReturnsUnauthorized()
        {
            var refreshResponse = await _client.PostAsJsonAsync("/api/auth/refresh", new { access = "invalid", refresh = Guid.NewGuid().ToString() });

            refreshResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Logout_RevokesRefreshToken()
        {
            var loginDto = new { email = "admin@test.local", password = "P@ssw0rd!" };
            var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginDto);
            loginResponse.EnsureSuccessStatusCode();

            var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
            tokens.Should().NotBeNull();

            var logoutResponse = await _client.PostAsJsonAsync("/api/auth/logout", new { access = tokens!.Access, refresh = tokens.Refresh });

            logoutResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.NoContent);

            var refreshResponse = await _client.PostAsJsonAsync("/api/auth/refresh", new { access = "stale", refresh = tokens.Refresh });

            refreshResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
        }

        private class AuthResponseDto
        {
            public string Access { get; set; } = string.Empty;
            public string Refresh { get; set; } = string.Empty;
        }
    }
}

