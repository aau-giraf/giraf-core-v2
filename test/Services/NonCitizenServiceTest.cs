namespace giraf_core_v2.Tests.Services;

public class NonCitizenServiceTest(ITestOutputHelper output) : TestBase(output)
{
    private readonly UserSeeder _userSeeder = new();
    private readonly OrganizationSeeder _organizationSeeder = new();
    private readonly EmployeeRoleSeeder _employeeRoleSeeder = new();
    private readonly GuardianshipSeeder _guardianshipSeeder = new();

    // ---------- /nonCitizens ---------- \\

    [Fact]
    public async Task GetNonCitizenById_NonCitizenExists_ReturnsNonCitizen()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        UserOptions options = new(Type: UserType.NonCitizen);
        var nonCitizenSeeder = await _userSeeder.SeedAsync(db, Seed, options);
        var nonCitizen = Assert.IsType<NonCitizen>(nonCitizenSeeder.User); ;

        var service = new NonCitizenService(db);

        //----- ACT -----\\
        var fetchedNonCitizen = await service.GetNonCitizenByIdAsync(nonCitizen.Id);

        //----- ASSERT -----\\

        Assert.Equal(nonCitizen.Id, fetchedNonCitizen!.NonCitizenId);
        Assert.Equal(nonCitizen.FirstName, fetchedNonCitizen!.FirstName);
        Assert.Equal(nonCitizen.LastName, fetchedNonCitizen!.LastName);
        Assert.Equal(nonCitizen.Username, fetchedNonCitizen!.Username);
        Assert.Equal(nonCitizen.Email, fetchedNonCitizen!.Email);
    }


    [Fact]
    public async Task PatchNonCitizen_NonCitizenExists_UpdatesNonCitizen()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        List<UserOptions> options = [new(Type: UserType.NonCitizen), new(Type: UserType.NonCitizen)];
        var seededNonCitizens = await _userSeeder.SeedManyAsync(db, Seed, 2, options);

        var nonCitizen = Assert.IsType<NonCitizen>(seededNonCitizens[0].User);
        var ogPassword = seededNonCitizens[0].PlainPassword;

        NonCitizen differentNonCitizen = Assert.IsType<NonCitizen>(seededNonCitizens[1].User);
        string differentNonCitizenPassword = seededNonCitizens[1].PlainPassword;

        string newEmail = new Bogus.Faker().Internet.Email();

        var service = new NonCitizenService(db);

        //----- ACT -----\\
        var fetchedNonCitizen = await service.PatchNonCitizenAsync(
            nonCitizen.Id,
            new PatchNonCitizenRequestDTO
            {
                FirstName = differentNonCitizen.FirstName,
                LastName = differentNonCitizen.LastName,
                Username = differentNonCitizen.Username,
                Email = newEmail,
                OldPassword = ogPassword,
                NewPassword = differentNonCitizenPassword,
            });

        //----- ASSERT -----\\
        Assert.NotNull(fetchedNonCitizen.Item2);
        Assert.Equal(nonCitizen.Id, fetchedNonCitizen.Item2!.NonCitizenId);
        Assert.Equal(differentNonCitizen.FirstName, fetchedNonCitizen.Item2.FirstName);
        Assert.Equal(differentNonCitizen.LastName, fetchedNonCitizen.Item2.LastName);
        Assert.Equal(differentNonCitizen.Username, fetchedNonCitizen.Item2.Username);
        Assert.Equal(newEmail, fetchedNonCitizen.Item2.Email);
        // EFCore makes seededNonCitizens a reference, so no need to fetch again after update.
        Assert.True(BCrypt.Net.BCrypt.Verify(
            differentNonCitizenPassword,
            seededNonCitizens[0].User.Password));
    }


    [Fact]
    public async Task DeleteNonCitizen_NonCitizenExists_DeletesNonCitizen()
    {
        await using var db = CreateDbContext();

        List<UserOptions> options = [new(Type: UserType.NonCitizen), new(Type: UserType.NonCitizen)];
        var nonCitizensSeeder = await _userSeeder.SeedManyAsync(db, Seed, 2, options);
        var nonCitizen1 = Assert.IsType<NonCitizen>(nonCitizensSeeder[0].User);
        var nonCitizen2 = Assert.IsType<NonCitizen>(nonCitizensSeeder[1].User);

        Assert.NotNull(nonCitizen1);
        Assert.NotNull(nonCitizen2);

        var service = new NonCitizenService(db);

        Assert.True(await service.DeleteNonCitizenAsync(nonCitizen1.Id));

        var deletedNonCitizen = await db.NonCitizens
            .SingleOrDefaultAsync(nc => nc.Id == nonCitizen1.Id);

        Assert.Null(deletedNonCitizen);

        // Make sure the other nonCitizen was not accidentally deleted
        var remainingNonCitizens = await db.NonCitizens
            .SingleOrDefaultAsync(nc => nc.Id == nonCitizen2.Id);

        Assert.NotNull(remainingNonCitizens);
    }

    [Fact]
    public async Task PostNonCitizen_EmailIsUnique_CreatesNonCitizen()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var service = new NonCitizenService(db);

        // Faker nonCitizen
        NonCitizen nonCitizenFaker = new Faker<NonCitizen>().UseSeed(Seed)
                                    .RuleFor(nc => nc.FirstName, f => f.Name.FirstName())
                                    .RuleFor(nc => nc.LastName, f => f.Name.LastName())
                                    .RuleFor(nc => nc.Username, f => f.Internet.UserName())
                                    .RuleFor(nc => nc.Email, f => f.Internet.Email())
                                    .RuleFor(nc => nc.Password, f => BCrypt.Net.BCrypt.HashPassword(f.Internet.Password(), 12));

        //----- ACT -----\\
        var fetchedNonCitizen = await service.PostNonCitizenAsync(
            new PostNonCitizenRequestDTO
            {
                FirstName = nonCitizenFaker.FirstName,
                LastName = nonCitizenFaker.LastName,
                Username = nonCitizenFaker.Username,
                Email = nonCitizenFaker.Email,
                Password = nonCitizenFaker.Password,
            });

        //----- ASSERT -----\\
        Assert.NotNull(fetchedNonCitizen.Item2);
        Assert.Equal(nonCitizenFaker.FirstName, fetchedNonCitizen!.Item2!.FirstName);
        Assert.Equal(nonCitizenFaker.LastName, fetchedNonCitizen!.Item2!.LastName);
        Assert.Equal(nonCitizenFaker.Username, fetchedNonCitizen!.Item2!.Username);
        Assert.Equal(nonCitizenFaker.Email, fetchedNonCitizen!.Item2!.Email);
    }

    // ---------- /employeeRoles ---------- \\

    [Fact]
    public async Task GetEmployeeRoles_NonCitizenExists_ReturnsEmployeeRoles()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        UserOptions userOptions = new(Type: UserType.NonCitizen);
        var nonCitizenSeeder = await _userSeeder.SeedAsync(db, Seed, userOptions);
        var nonCitizen = Assert.IsType<NonCitizen>(nonCitizenSeeder.User);

        var organizations = await _organizationSeeder.SeedManyAsync(db, Seed, 2);
        var organization1 = organizations[0];
        var organization2 = organizations[1];

        List<EmployeeRoleOptions> employeeRoleOptions = [new(organization1.Id, nonCitizen.Id), new(organization2.Id, nonCitizen.Id)];
        var employeeRoles = await _employeeRoleSeeder.SeedManyAsync(db, Seed, 2, employeeRoleOptions);

        var service = new NonCitizenService(db);

        //----- ACT -----\\
        var fetchedEmployeeRoles = await service.GetEmployeeRolesAsync(nonCitizen.Id);

        //----- ASSERT -----\\
        Assert.Equal(nonCitizen.EmployeeRoles.Count, fetchedEmployeeRoles!.RoleOrganizationTuples.Count);
        foreach (var employeeRole in nonCitizen.EmployeeRoles)
        {
            var roleString = employeeRole.Role.ToString();
            var orgString = employeeRole.OrganizationId.ToString();
            var roleOrganizationString = roleString + "|" + orgString;
            Assert.Contains(roleOrganizationString, fetchedEmployeeRoles.RoleOrganizationTuples);
        }
    }

    [Fact]
    public async Task DeleteEmployeeRole_EmployeeRoleExists_DeletesEmployeeRole()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        UserOptions userOptions = new(Type: UserType.NonCitizen);
        var nonCitizenSeeder = await _userSeeder.SeedAsync(db, Seed, userOptions);
        var nonCitizen = Assert.IsType<NonCitizen>(nonCitizenSeeder.User);

        var organizations = await _organizationSeeder.SeedManyAsync(db, Seed, 3);
        var organization1 = organizations[0];
        var organization2 = organizations[1];
        var organization3 = organizations[2];

        List<EmployeeRoleOptions> employeeRoleOptions = [new(organization1.Id, nonCitizen.Id), new(organization2.Id, nonCitizen.Id), new(organization3.Id, nonCitizen.Id)];
        var employeeRoles = await _employeeRoleSeeder.SeedManyAsync(db, Seed, 3, employeeRoleOptions);
        var employeeRole1 = employeeRoles[0];
        var employeeRole2 = employeeRoles[1];
        var employeeRole3 = employeeRoles[2];

        List<(RoleType, int)> originalEmployeeRoles = [];

        foreach (var employeeRole in employeeRoles)
        {
            originalEmployeeRoles.Add((employeeRole.Role, employeeRole.OrganizationId));
        }

        var service = new NonCitizenService(db);

        Assert.True(await service.DeleteEmployeeRoleAsync(nonCitizen.Id, new NonCitizenEmployeeRoleRequestDTO
        {
            Role = employeeRole1.Role,
            OrganizationId = employeeRole1.OrganizationId
        }));

        var deletedEmployeeRole = await db.EmployeeRoles
            .SingleOrDefaultAsync(employeeRole => employeeRole.NonCitizenId == nonCitizen.Id && employeeRole.Role == employeeRole1.Role && employeeRole.OrganizationId == employeeRole1.OrganizationId);

        Assert.Null(deletedEmployeeRole);

        // Make sure the other employeeRoles was not accidentally deleted
        var remainingEmployeeRoles = await db.EmployeeRoles.ToListAsync();
        Assert.Equal(2, remainingEmployeeRoles.Count);
        Assert.NotNull(remainingEmployeeRoles);
        foreach (var remainingEmployeeRole in remainingEmployeeRoles)
        {
            Assert.Contains((remainingEmployeeRole.Role, remainingEmployeeRole.OrganizationId), originalEmployeeRoles);
        }
    }


    [Fact]
    public async Task PostEmployeeRole_EmployeeRoleDoesNotExist_CreatesEmployeeRole()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        UserOptions uOpt = new(Type: UserType.NonCitizen);
        var nonCitizenSeeder = await _userSeeder.SeedAsync(db, Seed, uOpt);
        var nonCitizen = Assert.IsType<NonCitizen>(nonCitizenSeeder.User);

        var organizations = await _organizationSeeder.SeedManyAsync(db, Seed, 3);
        var organization1 = organizations[0];
        var organization2 = organizations[1];
        var organization3 = organizations[2];

        List<EmployeeRoleOptions> employeeRoleOptions = [new(organization1.Id, nonCitizen.Id), new(organization2.Id, nonCitizen.Id)];
        var employeeRoles = await _employeeRoleSeeder.SeedManyAsync(db, Seed, 3, employeeRoleOptions);

        // Faker employeeRole
        EmployeeRole employeeRoleFaker = new Faker<EmployeeRole>().UseSeed(Seed)
                                    .RuleFor(urf => urf.NonCitizenId, f => nonCitizen.Id)
                                    .RuleFor(urf => urf.Role, f => f.PickRandom<RoleType>())
                                    .RuleFor(urf => urf.OrganizationId, organization3.Id);

        //----- ACT -----\\
        var service = new NonCitizenService(db);

        var fetchedEmployeeRoles = await service.PostEmployeeRoleAsync(nonCitizen.Id, new NonCitizenEmployeeRoleRequestDTO
        {
            Role = employeeRoleFaker.Role,
            OrganizationId = employeeRoleFaker.OrganizationId
        });

        //----- ASSERT -----\\
        Assert.NotNull(fetchedEmployeeRoles.Item2);
        Assert.Equal(3, fetchedEmployeeRoles.Item2!.RoleOrganizationTuples.Count);

        var roleString = employeeRoleFaker.Role.ToString();
        var orgString = employeeRoleFaker.OrganizationId.ToString();
        var roleOrganizationString = roleString + "|" + orgString;

        Assert.Contains(roleOrganizationString, fetchedEmployeeRoles.Item2.RoleOrganizationTuples);
        foreach (var employeeRole in employeeRoles)
        {
            var roleString1 = employeeRole.Role.ToString();
            var orgString1 = employeeRole.OrganizationId.ToString();
            var roleOrganizationString1 = roleString + "|" + orgString;
            Assert.Contains(roleOrganizationString1, fetchedEmployeeRoles.Item2.RoleOrganizationTuples);
        }
    }

    // ---------- /guardianships ---------- \\

    [Fact]
    public async Task GetGuardianships_NonCitizenExists_ReturnsGuardianships()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var nonCitizenSeeder = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var nonCitizen = Assert.IsType<NonCitizen>(nonCitizenSeeder.User);


        var citizen1 = await _userSeeder.SeedAsync(db, Seed);
        var citizen2 = await _userSeeder.SeedAsync(db, Seed);

        List<GuardianshipOptions> guardOpt = [new(citizen1.User.Id, nonCitizen.Id), new(citizen2.User.Id, nonCitizen.Id)];
        var guardianships = await _guardianshipSeeder.SeedManyAsync(db, Seed, 3, guardOpt);
        var guardianship1 = guardianships[0];
        var guardianship2 = guardianships[1];

        var service = new NonCitizenService(db);

        //----- ACT -----\\
        var fetchedGuardianships = await service.GetGuardianshipsAsync(nonCitizen.Id);

        //----- ASSERT -----\\
        Assert.Equal(nonCitizen.Guardianships.Count, fetchedGuardianships!.CitizenIds.Count);
        foreach (var guardianship in nonCitizen.Guardianships)
        {
            Assert.Contains(guardianship.CitizenId, fetchedGuardianships.CitizenIds);
        }
    }

    [Fact]
    public async Task DeleteGuardianship_GuardianshipExists_DeletesGuardianship()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var nonCitizenSeeder = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var nonCitizen = Assert.IsType<NonCitizen>(nonCitizenSeeder.User);

        var citizen1 = await _userSeeder.SeedAsync(db, Seed);
        var citizen2 = await _userSeeder.SeedAsync(db, Seed);
        var citizen3 = await _userSeeder.SeedAsync(db, Seed);


        List<GuardianshipOptions> options = [new(citizen1.User.Id, nonCitizen.Id), new(citizen2.User.Id, nonCitizen.Id), new(citizen3.User.Id, nonCitizen.Id)];
        var guardianships = await _guardianshipSeeder.SeedManyAsync(db, Seed, 3, options);
        var guardianship1 = guardianships[0];
        var guardianship2 = guardianships[1];
        var guardianship3 = guardianships[2];

        List<(int, int)> ogGuardianships = [];

        foreach (var guardianship in guardianships)
        {
            ogGuardianships.Add((guardianship.CitizenId, guardianship.GuardianId));
        }

        // Format guardianship to Request format
        (int, int, GuardianType) citizenNonCitizenTuple = (guardianship1.CitizenId, guardianship1.GuardianId, guardianship1.GuardianType);

        var service = new NonCitizenService(db);

        Assert.True(await service.DeleteGuardianshipAsync(nonCitizen.Id, new GuardianshipRequestDTO
        {
            CitizenId = citizenNonCitizenTuple.Item1,
        }));

        var deletedGuardianship = await db.Guardianships
            .SingleOrDefaultAsync(gs => gs.CitizenId == citizenNonCitizenTuple.Item1 && gs.GuardianId == citizenNonCitizenTuple.Item2);

        Assert.Null(deletedGuardianship);

        // Make sure the other employeeRoles was not accidentally deleted
        var remainingGuardianships = await db.Guardianships.ToListAsync();
        Assert.Equal(2, remainingGuardianships.Count);
        Assert.NotNull(remainingGuardianships);
        foreach (var remainingGuardianship in remainingGuardianships)
        {
            Assert.Contains((remainingGuardianship.CitizenId, remainingGuardianship.GuardianId), ogGuardianships);
        }
    }

    [Fact]
    public async Task PostGuardianship_GuardianshipDoesNotExist_CreatesGuardianship()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var nonCitizenSeeder = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var nonCitizen = Assert.IsType<NonCitizen>(nonCitizenSeeder.User);

        var citizen1 = await _userSeeder.SeedAsync(db, Seed);
        var citizen2 = await _userSeeder.SeedAsync(db, Seed);
        var citizen3 = await _userSeeder.SeedAsync(db, Seed);

        List<GuardianshipOptions> options = [new(citizen1.User.Id, nonCitizen.Id), new(citizen2.User.Id, nonCitizen.Id)];
        var guardianships = await _guardianshipSeeder.SeedManyAsync(db, Seed, 2, options);

        // Faker guardianship
        Guardianship guardianshipFaker = new Faker<Guardianship>().UseSeed(Seed)
                                    .RuleFor(gs => gs.GuardianId, f => nonCitizen.Id)
                                    .RuleFor(gs => gs.CitizenId, f => citizen3.User.Id);

        //----- ACT -----\\
        var service = new NonCitizenService(db);

        var fetchedGuardianships = await service.PostGuardianshipAsync(nonCitizen.Id, new PostGuardianshipRequestDTO
        {
            CitizenId = citizen3.User.Id,
            GuardianType = guardianshipFaker.GuardianType
        });

        //----- ASSERT -----\\
        Assert.NotNull(fetchedGuardianships.Item2);
        Assert.Equal(3, fetchedGuardianships.Item2!.CitizenIds.Count);
        Assert.Contains(guardianshipFaker.CitizenId, fetchedGuardianships.Item2.CitizenIds);
        foreach (var guardianship in guardianships)
        {
            Assert.Contains(guardianship.CitizenId, fetchedGuardianships.Item2.CitizenIds);
        }
    }

    // ---------- /nonCitizens on invalid inputs ---------- \\
    [Fact]
    public async Task PatchNonCitizen_OldPasswordIsWrong_ReturnsUnauthorized()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var seededNoncitizen = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var nonCitizen = Assert.IsType<NonCitizen>(seededNoncitizen.User);
        var ogPassword = seededNoncitizen.PlainPassword;

        // New password
        string newPassword = "fjkewkf21w121";

        // Generate different nonCitizen with another seed
        NonCitizen nonCitizenFaker = new Faker<NonCitizen>().UseSeed(Seed)
                                    .RuleFor(nc => nc.Password, f => BCrypt.Net.BCrypt.HashPassword(newPassword, 12));

        var service = new NonCitizenService(db);

        //----- ACT -----\\
        var fetchedNonCitizen = await service.PatchNonCitizenAsync(
            nonCitizen.Id,
            new PatchNonCitizenRequestDTO
            {
                OldPassword = ogPassword + "udsw",
                NewPassword = nonCitizenFaker.Password,
            });

        //----- ASSERT -----\\
        Assert.Null(fetchedNonCitizen.Item2);
        Assert.True(BCrypt.Net.BCrypt.Verify(newPassword, nonCitizenFaker.Password));
        Assert.Equal(HttpResponseType.Unauthorized.ToString(), fetchedNonCitizen.Item1.ToString());
    }

    [Fact]
    public async Task PostNonCitizen_EmailIsNotUnique_ReturnsConflict()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var seededNoncitizen = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var nonCitizen = Assert.IsType<NonCitizen>(seededNoncitizen.User);
        var ogPassword = seededNoncitizen.PlainPassword;

        var service = new NonCitizenService(db);

        // Faker nonCitizen
        NonCitizen nonCitizenFaker = new Faker<NonCitizen>().UseSeed(Seed)
                                    .RuleFor(nc => nc.FirstName, f => f.Name.FirstName())
                                    .RuleFor(nc => nc.LastName, f => f.Name.LastName())
                                    .RuleFor(nc => nc.Username, f => f.Internet.UserName())
                                    .RuleFor(nc => nc.Email, f => nonCitizen.Email)
                                    .RuleFor(nc => nc.Password, f => BCrypt.Net.BCrypt.HashPassword(f.Internet.Password(), 12));

        //----- ACT -----\\
        var fetchedNonCitizen = await service.PostNonCitizenAsync(
            new PostNonCitizenRequestDTO
            {
                FirstName = nonCitizenFaker.FirstName,
                LastName = nonCitizenFaker.LastName,
                Username = nonCitizenFaker.Username,
                Email = nonCitizenFaker.Email,
                Password = nonCitizenFaker.Password,
            });

        //----- ASSERT -----\\
        Assert.Null(fetchedNonCitizen.Item2);
        Assert.Equal(HttpResponseType.Conflict.ToString(), fetchedNonCitizen.Item1.ToString());
    }

    // ---------- /nonCitizens/employeeRoles on invalid inputs ---------- \\

    [Fact]
    public async Task PostEmployeeRole_OrganizationDoesNotExist_ReturnsNotFound()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var seededNoncitizen = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var nonCitizen = Assert.IsType<NonCitizen>(seededNoncitizen.User);

        // No organizations yet -> So new employeeRole is forced to fail.

        // Faker employeeRole
        EmployeeRole employeeRoleFaker = new Faker<EmployeeRole>().UseSeed(Seed)
                                    .RuleFor(urf => urf.NonCitizenId, f => nonCitizen.Id)
                                    .RuleFor(urf => urf.Role, f => f.PickRandom<RoleType>())
                                    .RuleFor(urf => urf.OrganizationId, f => f.Random.Int(1, 1000));

        //----- ACT -----\\
        var service = new NonCitizenService(db);

        var fetchedEmployeeRoles = await service.PostEmployeeRoleAsync(nonCitizen.Id, new NonCitizenEmployeeRoleRequestDTO
        {
            Role = employeeRoleFaker.Role,
            OrganizationId = employeeRoleFaker.OrganizationId
        });

        //----- ASSERT -----\\
        Assert.Null(fetchedEmployeeRoles.Item2);
        Assert.Equal(HttpResponseType.NotFound.ToString(), fetchedEmployeeRoles.Item1.ToString());
    }

    // ---------- /nonCitizens/guardianships on invalid inputs ---------- \\

    [Fact]
    public async Task PostGuardianship_GuardianshipExists_ReturnsConflict()
    {
        //----- ARRANGE -----\\
        await using var db = CreateDbContext();

        var seededNoncitizen = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var nonCitizen = Assert.IsType<NonCitizen>(seededNoncitizen.User);

        var citizen1 = await _userSeeder.SeedAsync(db, Seed);
        var citizen2 = await _userSeeder.SeedAsync(db, Seed);
        var citizen3 = await _userSeeder.SeedAsync(db, Seed);

        List<GuardianshipOptions> options = [new(citizen1.User.Id, nonCitizen.Id), new(citizen2.User.Id, nonCitizen.Id)];
        var guardianships = await _guardianshipSeeder.SeedManyAsync(db, Seed, 2, options);

        // Faker guardianship
        Guardianship guardianshipFaker = new Faker<Guardianship>().UseSeed(Seed)
                                    .RuleFor(gs => gs.GuardianId, f => nonCitizen.Id)
                                    .RuleFor(gs => gs.CitizenId, f => citizen2.User.Id);

        //----- ACT -----\\
        var service = new NonCitizenService(db);

        var fetchedGuardianships = await service.PostGuardianshipAsync(nonCitizen.Id, new PostGuardianshipRequestDTO
        {
            CitizenId = citizen2.User.Id,
            GuardianType = guardianshipFaker.GuardianType,
        });

        //----- ASSERT -----\\
        Assert.Null(fetchedGuardianships.Item2);
        Assert.Equal(HttpResponseType.Conflict.ToString(), fetchedGuardianships.Item1.ToString());
    }

}