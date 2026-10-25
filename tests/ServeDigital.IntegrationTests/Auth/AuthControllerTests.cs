using System.Net;
using System.Net.Http.Json;

namespace ServeDigital.IntegrationTests.Auth;

/// <summary>
/// Integration tests for the authentication endpoints.
/// Tests run against the real database (port 5432) to verify full auth flow.
/// </summary>
public class AuthControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public AuthControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    // ── POST /api/v1/auth/login ───────────────────────────────────────────────

    [Fact]
    public async Task Login_WithValidOfficerCredentials_Returns200AndCookie()
    {
        await _factory.EnsureSeededAsync();
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = ServeDigitalFactory.OfficerEmail,
            password = ServeDigitalFactory.OfficerPassword,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.Equal(ServeDigitalFactory.OfficerEmail, body!.Email);
        Assert.Contains("RegistrationOfficer", body.Roles);

        // Session cookie should be set
        var setCookieHeader = response.Headers.GetValues("Set-Cookie").FirstOrDefault();
        Assert.NotNull(setCookieHeader);
        Assert.Contains("serve.session", setCookieHeader);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_Returns401()
    {
        await _factory.EnsureSeededAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = ServeDigitalFactory.OfficerEmail,
            password = "WrongPassword!",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "nobody@test.serve.tl",
            password = "Anything123",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ── GET /api/v1/auth/me ───────────────────────────────────────────────────

    [Fact]
    public async Task GetMe_WhenAuthenticated_ReturnsUserInfo()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.Equal(ServeDigitalFactory.OfficerEmail, body!.Email);
    }

    [Fact]
    public async Task GetMe_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ── GET /api/v1/auth/session ──────────────────────────────────────────────

    [Fact]
    public async Task GetSession_WhenUnauthenticated_Returns200NotAuthenticated()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/session");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(body);
        Assert.False(body!.Authenticated);
        Assert.Null(body.User);
    }

    [Fact]
    public async Task GetSession_WhenAuthenticated_ReturnsUser()
    {
        var client = await _factory.CreateSupervisorClientAsync();

        var body = await client.GetFromJsonAsync<SessionResponse>("/api/v1/auth/session");

        Assert.NotNull(body);
        Assert.True(body!.Authenticated);
        Assert.Equal(ServeDigitalFactory.SupervisorEmail, body.User!.Email);
        Assert.Contains("Supervisor", body.User.Roles);
    }

    // ── POST /api/v1/auth/logout ──────────────────────────────────────────────

    [Fact]
    public async Task Logout_WhenAuthenticated_Returns200ThenMeReturns401()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var logoutResponse = await client.PostAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        // After logout the session cookie is cleared — /me should return 401
        var meResponse = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
    }

    // Helper DTO matching the API response shape
    private sealed record LoginResponse(Guid UserId, string Email, string DisplayName, List<string> Roles);
    private sealed record SessionResponse(bool Authenticated, LoginResponse? User);
}
