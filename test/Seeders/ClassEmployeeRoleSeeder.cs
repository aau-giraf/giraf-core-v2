namespace giraf_core_v2.Tests.Seeders;

internal record ClassEmployeeRoleOptions(int ClassId = -9999, int EmployeeRoleId = -9999);

internal class ClassEmployeeRoleSeeder : Seeder<ClassEmployeeRole, ClassEmployeeRoleOptions>
{
    public override async Task<ClassEmployeeRole> SeedAsync(
        AppDbContext db,
        int seed,
        ClassEmployeeRoleOptions? options = null)
    {
        var classEmployeeRole = Create(seed, options);

        db.Set<ClassEmployeeRole>().Add(classEmployeeRole);
        await db.SaveChangesAsync();

        return classEmployeeRole;
    }

    public override async Task<List<ClassEmployeeRole>> SeedManyAsync(
        AppDbContext db,
        int seed,
        int count,
        List<ClassEmployeeRoleOptions>? options = null)
    {
        var classEmployeeRoles = CreateMany(seed, count, options);

        db.Set<ClassEmployeeRole>().AddRange(classEmployeeRoles);
        await db.SaveChangesAsync();

        return classEmployeeRoles;
    }

    public override Faker<ClassEmployeeRole> CreateFaker(
        int seed,
        ClassEmployeeRoleOptions? options = null)
    {
        return new Faker<ClassEmployeeRole>()
            .UseSeed(seed)
            .RuleFor(
                classEmployeeRole => classEmployeeRole.ClassId,
                f => options is not null && options.ClassId > 0
                    ? options.ClassId
                    : f.Random.Int(1, Int32.MaxValue))
            .RuleFor(
                classEmployeeRole => classEmployeeRole.EmployeeRoleId,
                f => options is not null && options.EmployeeRoleId > 0
                    ? options.EmployeeRoleId
                    : f.Random.Int(1, Int32.MaxValue));
    }
}
