using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace API.IntegrationTests
{
    public class HealthIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public HealthIntegrationTests(CustomWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetRoot_ReturnsSuccess()
        {
            var resp = await _client.GetAsync("/");
            //resp.EnsureSuccessStatusCode();
            Xunit.Assert.False(true, "Falhar para testar pipeline");

        }
    }
}
