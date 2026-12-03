using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Campus.Web.Data;
using Campus.Web.Models;

namespace Campus.Tests;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly bool _failRoleAssignment;
    private readonly bool _failRollback;

    public TestWebApplicationFactory(bool failRoleAssignment = false, bool failRollback = false)
    {
        _failRoleAssignment = failRoleAssignment;
        _failRollback = failRollback;
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
            if (_failRoleAssignment)
            {
                services.RemoveAll<UserManager<ApplicationUser>>();
                services.AddScoped<UserManager<ApplicationUser>>(serviceProvider => new RoleFailingUserManager(
                    serviceProvider.GetRequiredService<IUserStore<ApplicationUser>>(),
                    serviceProvider.GetRequiredService<IOptions<IdentityOptions>>(),
                    serviceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>(),
                    serviceProvider.GetServices<IUserValidator<ApplicationUser>>(),
                    serviceProvider.GetServices<IPasswordValidator<ApplicationUser>>(),
                    serviceProvider.GetRequiredService<ILookupNormalizer>(),
                    serviceProvider.GetRequiredService<IdentityErrorDescriber>(),
                    serviceProvider,
                    serviceProvider.GetRequiredService<ILogger<UserManager<ApplicationUser>>>(),
                    _failRollback));
            }
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}

internal sealed class RoleFailingUserManager(
    IUserStore<ApplicationUser> store,
    IOptions<IdentityOptions> optionsAccessor,
    IPasswordHasher<ApplicationUser> passwordHasher,
    IEnumerable<IUserValidator<ApplicationUser>> userValidators,
    IEnumerable<IPasswordValidator<ApplicationUser>> passwordValidators,
    ILookupNormalizer keyNormalizer,
    IdentityErrorDescriber errors,
    IServiceProvider services,
    ILogger<UserManager<ApplicationUser>> logger,
    bool failRollback)
    : UserManager<ApplicationUser>(store, optionsAccessor, passwordHasher, userValidators, passwordValidators,
        keyNormalizer, errors, services, logger)
{
    public override Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role) =>
        Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "RoleAssignmentFailed", Description = "Test failure." }));

    public override Task<IdentityResult> DeleteAsync(ApplicationUser user) => failRollback
        ? Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "DeleteFailed", Description = "Test failure." }))
        : base.DeleteAsync(user);
}
