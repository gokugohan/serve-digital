using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using ServeDigital.Infrastructure.Identity;
using ServeDigital.Infrastructure.Persistence;

namespace ServeDigital.IntegrationTests;

/// <summary>
/// Shared <see cref="WebApplicationFactory{TEntryPoint}"/> for all integration tests.
/// Uses the real PostgreSQL database (port 5433) so auth and persistence are genuinely tested.
///
/// <para>
/// Each test class that needs an authenticated user calls
/// <see cref="CreateOfficerClientAsync"/> or <see cref="CreateAdminClientAsync"/>.
/// The client handles cookie storage automatically.
/// </para>
/// </summary>
public class ServeDigitalFactory : WebApplicationFactory<Program>
{
    // Test user credentials — created once per factory lifetime
    public const string OfficerEmail = "officer@test.serve.tl";
    public const string OfficerPassword = "Officer1234";
    public const string AdminEmail = "admin@test.serve.tl";
    public const string AdminPassword = "Admin1234";
    public const string SupervisorEmail = "supervisor@test.serve.tl";
    public const string SupervisorPassword = "Supervisor1234";
    public const string ApplicantEmail = "applicant@test.serve.tl";
    public const string ApplicantPassword = "Applicant1234";

    private static bool _seeded;
    private static readonly SemaphoreSlim _seedLock = new(1, 1);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Use the real DB — no in-memory substitution.
        // The test database is the same as the dev database (port 5433).
    }

    /// <summary>
    /// Ensures the test users exist in the DB. Idempotent — safe to call multiple times.
    /// </summary>
    public async Task EnsureSeededAsync()
    {
        await _seedLock.WaitAsync();
        try
        {
            if (_seeded) return;

            using var scope = Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await CreateUserWithRoleAsync(userManager, OfficerEmail, OfficerPassword, "RegistrationOfficer");
            await CreateUserWithRoleAsync(userManager, AdminEmail, AdminPassword, "Administrator");
            await CreateUserWithRoleAsync(userManager, SupervisorEmail, SupervisorPassword, "Supervisor");
            await CreateUserWithRoleAsync(userManager, ApplicantEmail, ApplicantPassword, "Applicant");

            _seeded = true;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    private static async Task CreateUserWithRoleAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string role)
    {
        var existing = await userManager.FindByEmailAsync(email) ?? await userManager.FindByNameAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, role))
            {
                await userManager.AddToRoleAsync(existing, role);
            }
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = $"Test {role}",
            IsActive = true,
            EmailConfirmed = true,
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == "DuplicateUserName" || e.Code == "DuplicateEmail"))
            {
                var fallbackUser = await userManager.FindByEmailAsync(email) ?? await userManager.FindByNameAsync(email);
                if (fallbackUser != null && !await userManager.IsInRoleAsync(fallbackUser, role))
                {
                    await userManager.AddToRoleAsync(fallbackUser, role);
                }
                return;
            }

            throw new InvalidOperationException(
                $"Failed to create test user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, role);
    }

    /// <summary>
    /// Returns an HttpClient pre-authenticated as a RegistrationOfficer.
    /// </summary>
    public async Task<HttpClient> CreateOfficerClientAsync()
    {
        await EnsureSeededAsync();
        return await LoginAsync(OfficerEmail, OfficerPassword);
    }

    /// <summary>
    /// Returns an HttpClient pre-authenticated as an Administrator.
    /// </summary>
    public async Task<HttpClient> CreateAdminClientAsync()
    {
        await EnsureSeededAsync();
        return await LoginAsync(AdminEmail, AdminPassword);
    }

    /// <summary>
    /// Returns an HttpClient pre-authenticated as a Supervisor.
    /// </summary>
    public async Task<HttpClient> CreateSupervisorClientAsync()
    {
        await EnsureSeededAsync();
        return await LoginAsync(SupervisorEmail, SupervisorPassword);
    }

    /// <summary>
    /// Returns an HttpClient pre-authenticated as an Applicant.
    /// </summary>
    public async Task<HttpClient> CreateApplicantClientAsync()
    {
        await EnsureSeededAsync();
        return await LoginAsync(ApplicantEmail, ApplicantPassword);
    }

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        // UseCookies = true so the client stores the session cookie returned by /login
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email,
            password,
        });

        response.EnsureSuccessStatusCode();
        return client;
    }
}
