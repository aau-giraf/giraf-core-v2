namespace giraf_core_v2.Tests.Models;

public class ModelConfigurationTest(ITestOutputHelper output) : TestBase(output)
{
    [Fact]
    public void HasPendingModelChanges_EFModelMatchesMigrationSnapshot_ReturnsFalse()
    {
        // Use Npgsql so the model-snapshot comparison reflects the application's actual ef core provider configuration.
        using var context = CreateNpgsqlDbContext();

        // Early, focused check for missing migrations - compared to discovering through integration test-setup migration failures.
        Assert.False(
            context.Database.HasPendingModelChanges(),
            "The EF model differs from the latest migration. Add a migration for the model changes.");
    }
}