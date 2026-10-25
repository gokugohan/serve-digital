using System.Net;
using System.Net.Http.Json;
using ServeDigital.Api.Controllers;
using Xunit;

namespace ServeDigital.IntegrationTests.Users;

public class UsersControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public UsersControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetUsers_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_AsApplicant_Returns403()
    {
        var client = await _factory.CreateApplicantClientAsync();

        var response = await client.GetAsync("/api/v1/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_ByRole_ReturnsOnlyUsersInThatRole()
    {
        var client = await _factory.CreateSupervisorClientAsync();

        var users = await client.GetFromJsonAsync<List<UserDirectoryEntryDto>>(
            "/api/v1/users?role=RegistrationOfficer");

        Assert.NotNull(users);
        Assert.Contains(users, u => u.Email == ServeDigitalFactory.OfficerEmail);
        Assert.All(users, u => Assert.Contains("RegistrationOfficer", u.Roles));
    }

    [Fact]
    public async Task GetUsers_ByIds_ReturnsRequestedUsersWithoutCredentials()
    {
        var client = await _factory.CreateOfficerClientAsync();
        var all = await client.GetFromJsonAsync<List<UserDirectoryEntryDto>>("/api/v1/users");
        var admin = Assert.Single(all!, u => u.Email == ServeDigitalFactory.AdminEmail);

        var response = await client.GetAsync($"/api/v1/users?ids={admin.Id}");
        var body = await response.Content.ReadAsStringAsync();
        var users = await response.Content.ReadFromJsonAsync<List<UserDirectoryEntryDto>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var single = Assert.Single(users!);
        Assert.Equal(admin.Id, single.Id);
        Assert.Contains("Administrator", single.Roles);
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("securityStamp", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetUsers_WithInvalidId_Returns400()
    {
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/users?ids=not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
