using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

using Testcontainers.PostgreSql;

namespace giraf_core_v2.Tests;

// Starts the real API in memory, backed by a throwaway Postgres container.
public class GirafApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // A fresh Postgres in Docker, created for the test run and deleted afterwards.
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17")
        .Build();

    // Runs before Program.cs builds the app.
    // Replaces "defaultConnection" so the app talks to the container, never a real database.
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:defaultConnection", _db.GetConnectionString());
    }

    // xUnit calls this before the first test in the class: start the container, then check the migrations.
    // If a check throws, every test in the class fails with its message, before any test runs.
    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_db.GetConnectionString())
            .Options;
        await using var db = new AppDbContext(options);

        MigrationChecks.EnsureNewestDesignerMatchesSnapshot(db);
        await MigrationChecks.ApplyMigrationsOneByOneAsync(db);
    }

    // xUnit calls this after the last test in the class: stop and delete the container.
    public new Task DisposeAsync() => _db.DisposeAsync().AsTask();

    // Gives the test a DbContext against the container, so it can insert its own data.
    public async Task<T> ArrangeAsync<T>(Func<AppDbContext, Task<T>> arrange)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await arrange(db);
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.ExecuteSqlRawAsync(
            """
        TRUNCATE TABLE
            "Guardianship",
            "Image",
            "EmployeeRole",
            "Citizen",
            "NonCitizen",
            "User",
            "Class",
            "Organization"
        RESTART IDENTITY CASCADE;
        """);
    }
}