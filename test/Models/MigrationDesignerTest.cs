namespace giraf_core_v2.Tests.Models;

public class MigrationDesignerTest
{
    [Fact]
    public void EnsureNewestDesignerMatchesSnapshot_DesignerMatchesSnapshot_DoesNotThrow()
    {
        // Npgsql provider so the models match the app's, but no connection is opened: the check only compares models.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost")
            .Options;
        using var db = new AppDbContext(options);

        // Throws with a clear message if the newest migration's Designer is out of date.
        MigrationChecks.EnsureNewestDesignerMatchesSnapshot(db);
    }
}