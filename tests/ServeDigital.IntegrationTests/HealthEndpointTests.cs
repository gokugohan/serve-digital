using Microsoft.AspNetCore.Mvc.Testing;

namespace ServeDigital.IntegrationTests;

/// <summary>
/// Integration tests for the API health endpoints.
/// Verifies M1 acceptance criteria: API starts and health endpoints respond.
/// </summary>
public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_Endpoint_Returns_Success()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Health_Ready_Endpoint_Returns_Success()
    {
        // Act
        var response = await _client.GetAsync("/health/ready");

        // Assert — may be unhealthy if DB is not available in test, but should not 500
        Assert.True(
            response.IsSuccessStatusCode ||
            response.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable,
            $"Unexpected status code: {response.StatusCode}");
    }

    [Fact]
    public async Task Api_V1_Health_Returns_Json_With_Status()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/health");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("status", content);
        Assert.Contains("application", content);
        Assert.Contains("database", content);
    }
}
