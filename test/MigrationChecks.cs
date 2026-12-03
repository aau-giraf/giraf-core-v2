using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace giraf_core_v2.Tests;

// Migration checks that run before the database tests, so a broken migration fails with a clear message.
public static class MigrationChecks
{
    // The newest migration's Designer must describe the same model as the snapshot.
    // They differ when the two branches each added a migration and were merged (see PR #29).
    public static void EnsureNewestDesignerMatchesSnapshot(AppDbContext db)
    {
        var migrationsAssembly = db.GetService<IMigrationsAssembly>();
        var snapshot = migrationsAssembly.ModelSnapshot
            ?? throw new InvalidOperationException("No AppDbContextModelSnapshot found in the migrations.");

        // EF keeps migrations sorted by ID, so the last one is the newest.
        var (newestId, newestType) = migrationsAssembly.Migrations.Last();
        var designerModel = migrationsAssembly.CreateMigration(newestType, db.Database.ProviderName!).TargetModel;

        var differ = db.GetService<IMigrationsModelDiffer>();
        if (differ.HasDifferences(ToRelationalModel(db, snapshot.Model), ToRelationalModel(db, designerModel)))
        {
            throw new InvalidOperationException(
                $"The Designer of the newest migration '{newestId}' does not match AppDbContextModelSnapshot.cs. " +
                "This usually happens when two branches each added a migration and were merged. " +
                "Remove the newest migration and add it again on top of the merged code: " +
                "https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/teams");
        }
    }

    // Applies the migrations one at a time, so a failure names the migration that broke
    // instead of crashing app startup in every test.
    public static async Task ApplyMigrationsOneByOneAsync(AppDbContext db)
    {
        var migrator = db.GetService<IMigrator>();

        foreach (var migrationId in db.Database.GetMigrations())
        {
            try
            {
                await migrator.MigrateAsync(migrationId);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Migration '{migrationId}' failed to apply: {ex.Message}", ex);
            }
        }
    }

    // EF prepares a model this way before comparing it (see Migrator.HasPendingModelChanges).
    private static IRelationalModel ToRelationalModel(AppDbContext db, IModel model)
        => db.GetService<IModelRuntimeInitializer>().Initialize(model).GetRelationalModel();
}