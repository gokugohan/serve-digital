using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;
using ServeDigital.Domain.Registry;
using ServeDigital.Infrastructure.Identity;
using ServeDigital.Infrastructure.Persistence;

namespace ServeDigital.IntegrationTests;

/// <summary>
/// Shared <see cref="WebApplicationFactory{TEntryPoint}"/> for all integration tests.
/// Uses the real PostgreSQL database (port 5432) so auth and persistence are genuinely tested.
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
        // The test database is the same as the dev database (port 5432).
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

    /// <summary>Creates another user with this role and signs them in, for steps that need a distinct person.</summary>
    public async Task<HttpClient> CreateUserClientAsync(string email, string role)
    {
        await EnsureSeededAsync();
        const string password = "Process1234";
        using (var scope = Services.CreateScope())
            await CreateUserWithRoleAsync(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), email, password, role);
        return await LoginAsync(email, password);
    }

    /// <summary>
    /// Returns the ID of the official class with this code (seeded from Decree-Law 83/2022),
    /// reactivating it if a test or an administrator retired it.
    /// </summary>
    public async Task<Guid> ActivityIdAsync(string code)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var activity = await db.EconomicActivities.SingleAsync(a => a.Code == code);
        if (!activity.IsActive)
        {
            activity.Reactivate();
            await db.SaveChangesAsync();
        }
        return activity.Id;
    }

    /// <summary>
    /// Gets a name certificate (CAF) for <paramref name="name"/>, as SERVE requires before a new registration:
    /// <paramref name="requester"/> asks for the name and an officer approves it.
    /// </summary>
    public async Task ReserveNameAsync(HttpClient requester, string name)
    {
        var request = await requester.PostAsJsonAsync("/api/v1/name-reservations", new { name });
        request.EnsureSuccessStatusCode();
        var id = (await request.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetString();
        var officer = await CreateOfficerClientAsync();
        (await officer.PostAsync($"/api/v1/name-reservations/{id}/approve", null)).EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Activates a new business the way SERVE does: it must carry at least one activity, then the certificate
    /// is issued and collected and the commencement declaration signed. Adds an activity first when it has none.
    /// </summary>
    public async Task<HttpResponseMessage> CommenceAsync(HttpClient staff, string recordId)
    {
        var activities = await staff.GetFromJsonAsync<System.Text.Json.JsonElement>($"/api/v1/business-records/{recordId}/activities");
        if (activities.GetArrayLength() == 0)
        {
            var activityId = await ActivityIdAsync("5611");
            (await staff.PostAsJsonAsync($"/api/v1/business-records/{recordId}/activities",
                new { economicActivityId = activityId, isPrimary = true })).EnsureSuccessStatusCode();
        }
        await EnsureNumberedAsync(Guid.Parse(recordId));
        (await staff.PostAsync($"/api/v1/business-records/{recordId}/certificates/registration", null)).EnsureSuccessStatusCode();
        return await staff.PostAsJsonAsync($"/api/v1/business-records/{recordId}/commencement", new { signedBy = "Maria Soares" });
    }

    /// <summary>Uploads a placeholder file for every document SERVE requires for this legal form.</summary>
    public static async Task AttachRequiredDocumentsAsync(
        HttpClient client,
        string caseId,
        BusinessType businessType,
        ApplicantCapacity capacity = ApplicantCapacity.Owner)
    {
        var required = DocumentRequirements.For(businessType, capacity)
            .Where(r => r.Level == RequirementLevel.Required);
        foreach (var requirement in required)
        {
            using var content = new MultipartFormDataContent();
            var file = new ByteArrayContent("%PDF-1.4 test"u8.ToArray());
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            content.Add(file, "File", $"{requirement.DocumentType}.pdf");
            content.Add(new StringContent(requirement.DocumentType.ToString()), "Title");
            content.Add(new StringContent(requirement.DocumentType.ToString()), "DocumentType");
            content.Add(new StringContent(caseId), "CaseId");
            (await client.PostAsync("/api/v1/documents", content)).EnsureSuccessStatusCode();
        }
    }

    /// <summary>
    /// Fills in the details a new registration must carry: applicant, address, activity 5611, and people whose
    /// contributions match the share capital where the legal form has one.
    /// </summary>
    public static async Task FillInApplicationAsync(HttpClient client, string caseId)
    {
        var detail = await client.GetFromJsonAsync<System.Text.Json.JsonElement>($"/api/v1/registration-cases/{caseId}");
        var type = detail.GetProperty("businessType").GetString();
        var catalog = await client.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/v1/activities");
        var restaurant = catalog.EnumerateArray().Single(a => a.GetProperty("code").GetString() == "5611").GetProperty("id").GetString();
        var owners = type switch
        {
            "SoleTrader" or "ForeignBranch" => new decimal?[] { null },
            "LimitedLiabilityCompany" => [6000m, 4000m],
            _ => [10000m],
        };
        (await client.PutAsJsonAsync($"/api/v1/registration-cases/{caseId}/application", new
        {
            legalName = detail.GetProperty("legalName").GetString(),
            businessType = type,
            applicant = new
            {
                fullName = "Ana Pereira", identificationType = "NationalId", identificationNumber = "999",
                phoneNumber = "+670 7700 0000", capacity = "Owner",
            },
            address = new { municipality = "Dili", streetAddress = "Rua 1" },
            activities = new[] { new { economicActivityId = restaurant, isPrimary = true } },
            people = owners.Select((amount, i) => new
            {
                fullName = $"Owner {i + 1}", identificationNumber = $"999{i}", role = "Owner", capitalContribution = amount,
            }),
            shareCapital = owners[0] is null ? null : owners.Sum(),
        })).EnsureSuccessStatusCode();
    }

    /// <summary>Records these tests create directly, without an application, lack the number a certificate needs.</summary>
    private async Task EnsureNumberedAsync(Guid recordId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var record = await db.BusinessRecords.Include(r => r.History).SingleAsync(r => r.Id == recordId);
        if (record.BusinessNumber is not null) return;
        var numbers = scope.ServiceProvider.GetRequiredService<ServeDigital.Application.Common.Interfaces.IBusinessNumberGenerator>();
        record.AssignBusinessNumber(await numbers.NextAsync(), Guid.NewGuid());
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Provides what the application still needs before it can be submitted: the details and missing required
    /// documents of a new registration, or one supporting document for anything else.
    /// </summary>
    public static async Task AttachDocumentsForSubmissionAsync(HttpClient client, string caseId)
    {
        var checklist = await client.GetFromJsonAsync<System.Text.Json.JsonElement>(
            $"/api/v1/registration-cases/{caseId}/document-checklist");
        var application = (await client.GetFromJsonAsync<System.Text.Json.JsonElement>(
            $"/api/v1/registration-cases/{caseId}")).GetProperty("application");
        if (application.GetProperty("missing").GetArrayLength() > 0)
            await FillInApplicationAsync(client, caseId);
        var types = checklist.GetProperty("applies").GetBoolean()
            ? checklist.GetProperty("missingRequired").EnumerateArray().Select(t => t.GetString()!).ToList()
            : [nameof(DocumentType.BoardResolution)];
        foreach (var type in types)
        {
            using var content = new MultipartFormDataContent();
            var file = new ByteArrayContent("%PDF-1.4 test"u8.ToArray());
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            content.Add(file, "File", $"{type}.pdf");
            content.Add(new StringContent(type), "Title");
            content.Add(new StringContent(type), "DocumentType");
            content.Add(new StringContent(caseId), "CaseId");
            (await client.PostAsync("/api/v1/documents", content)).EnsureSuccessStatusCode();
        }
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
