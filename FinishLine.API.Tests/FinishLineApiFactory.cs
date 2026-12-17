using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using FinishLine.API.Data;
using FinishLine.API.Services;

namespace FinishLine.API.Tests;

/// <summary>
/// Starts the real FinishLine API in memory for testing, swapping SQL Server for a
/// fresh in-memory database (with the seed data) so every test starts from the same state.
/// </summary>
public class FinishLineApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"FinishLineTests-{Guid.NewGuid()}";

    /// <summary>The fake blob store used by this API instance.</summary>
    public FakeBlobStorageService Blobs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove the SQL Server registration made in Program.cs
            var sqlServerRegistrations = services.Where(d =>
                    d.ServiceType == typeof(DbContextOptions<FinishLineContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration"))
                .ToList();
            foreach (var registration in sqlServerRegistrations)
                services.Remove(registration);

            services.AddDbContext<FinishLineContext>(options => options.UseInMemoryDatabase(_databaseName));

            // Replace Azure Blob Storage with an in-memory fake
            services.RemoveAll<IBlobStorageService>();
            services.AddSingleton<IBlobStorageService>(Blobs);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Create the in-memory database and load the seed data
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<FinishLineContext>().Database.EnsureCreated();

        return host;
    }
}
