// Base test class for tests that use an AppDbContext
namespace giraf_core_v2.Tests;

public abstract class TestBase
{
    protected int Seed { get; }

    // Create a seed for the tests
    protected TestBase(ITestOutputHelper output)
    {
        DotNetEnv.Env.TraversePath().Load();
        Seed = Random.Shared.Next();
        output.WriteLine($"Test seed: {Seed}");
    }

    // Create a database (context) fake, using EF core's in-memory provider
    protected AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    /* Use the Npgsql provider to ensure model & migration tests reflect the application's postgres-specific EF Core
     configuration - for unit tests that do not require a running database or opening a connection.*/
    protected AppDbContext CreateNpgsqlDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=test;Password=test")
            .Options;

        return new AppDbContext(options);
    }
}