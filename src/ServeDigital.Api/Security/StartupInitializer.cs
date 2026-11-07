using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ServeDigital.Infrastructure.Identity;
using ServeDigital.Infrastructure.Persistence;

namespace ServeDigital.Api.Security;

/// <summary>
/// Optional deploy-time bootstrap, driven by configuration so it is off by default
/// (tests and EF tooling are unaffected):
/// <list type="bullet">
///   <item><c>Database:AutoMigrate=true</c> applies pending EF Core migrations at startup.</item>
///   <item><c>Bootstrap:AdminEmail</c> + <c>Bootstrap:AdminPassword</c> create the first Administrator,
///   only when no Administrator exists yet. Remove the password variable afterwards.</item>
/// </list>
/// </summary>
public static class StartupInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        if (config.GetValue<bool>("Database:AutoMigrate"))
        {
            logger.LogInformation("Applying database migrations");
            await sp.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
        }

        var email = config["Bootstrap:AdminEmail"];
        var password = config["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        if ((await users.GetUsersInRoleAsync("Administrator")).Count > 0) return;

        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = config["Bootstrap:AdminDisplayName"] ?? "Administrator",
            };
            var created = await users.CreateAsync(admin, password);
            if (!created.Succeeded)
            {
                logger.LogError("Bootstrap admin not created: {Errors}",
                    string.Join("; ", created.Errors.Select(e => e.Code)));
                return;
            }
        }

        var added = await users.AddToRoleAsync(admin, "Administrator");
        if (added.Succeeded)
            logger.LogWarning("Bootstrap Administrator '{Email}' created. Remove Bootstrap__AdminPassword now.", email);
        else
            logger.LogError("Bootstrap admin role not assigned: {Errors}",
                string.Join("; ", added.Errors.Select(e => e.Code)));
    }
}
