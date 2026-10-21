using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Infrastructure.Identity;
using Xunit;

namespace ServeDigital.IntegrationTests.Security;

public class SecurityHardeningTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public SecurityHardeningTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SecurityHeaders_ArePresent_OnResponses()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // X-Content-Type-Options
        Assert.True(response.Headers.Contains("X-Content-Type-Options"));
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").First());

        // X-Frame-Options
        Assert.True(response.Headers.Contains("X-Frame-Options"));
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").First());

        // Referrer-Policy
        Assert.True(response.Headers.Contains("Referrer-Policy"));
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").First());

        // Permissions-Policy
        Assert.True(response.Headers.Contains("Permissions-Policy"));
        Assert.Contains("camera=()", response.Headers.GetValues("Permissions-Policy").First());

        // Content-Security-Policy
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").First());

        // Server and X-Powered-By headers must not be disclosed
        Assert.False(response.Headers.Contains("Server"));
        Assert.False(response.Headers.Contains("X-Powered-By"));
    }

    [Fact]
    public async Task SessionCookie_HasDefensiveSecurityFlags()
    {
        await _factory.EnsureSeededAsync();
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = ServeDigitalFactory.OfficerEmail,
            password = ServeDigitalFactory.OfficerPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var setCookieHeaders = response.Headers.GetValues("Set-Cookie").ToList();
        var sessionCookie = setCookieHeaders.FirstOrDefault(c => c.Contains("serve.session"));

        Assert.NotNull(sessionCookie);
        Assert.Contains("httponly", sessionCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", sessionCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AccountLockout_TriggersAfterMaxFailedAttempts()
    {
        await _factory.EnsureSeededAsync();

        // Create a unique user to test lockout without affecting seeded accounts
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var testEmail = $"lockout-test-{Guid.NewGuid():N}@test.serve.tl";
        var testPassword = "ValidPassword123!";
        var user = new ApplicationUser
        {
            UserName = testEmail,
            Email = testEmail,
            DisplayName = "Lockout Test User",
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, testPassword);
        Assert.True(createResult.Succeeded);

        var client = _factory.CreateClient();

        // 5 consecutive failed login attempts
        for (var i = 0; i < 5; i++)
        {
            var failedResp = await client.PostAsJsonAsync("/api/v1/auth/login", new
            {
                email = testEmail,
                password = "WrongPassword!"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, failedResp.StatusCode);
        }

        // Verify account is now locked out in database using a fresh scope
        using var checkScope = _factory.Services.CreateScope();
        var checkUserManager = checkScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var lockedUser = await checkUserManager.FindByEmailAsync(testEmail);
        Assert.NotNull(lockedUser);
        var isLocked = await checkUserManager.IsLockedOutAsync(lockedUser!);
        Assert.True(isLocked, "User should be locked out after 5 failed attempts.");

        // Attempting to log in even with the CORRECT password while locked out must return 401
        var attemptWhileLocked = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = testEmail,
            password = testPassword
        });
        Assert.Equal(HttpStatusCode.Unauthorized, attemptWhileLocked.StatusCode);
    }
}
