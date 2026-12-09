namespace giraf_core_v2.Tests.Services;

public class OrganizationServiceTest(ITestOutputHelper output) : TestBase(output)
{
    private readonly OrganizationSeeder _orgSeeder = new();
    private readonly ClassSeeder _classSeeder = new();
    private readonly UserSeeder _userSeeder = new();

    [Fact]
    public async Task GetAllOrganizationsAsync_WhenThreeOrganizationsExist_ReturnsAllExistingOrganizations()
    {
        await using var db = CreateDbContext();

        List<Organization> organizations = await _orgSeeder.SeedManyAsync(db, Seed, 3);

        var service = new OrganizationService(db);

        var fetchedOrganizations = await service.GetAllOrganizationsAsync();

        List<string> fetchedOrganizationNames = [];

        foreach (OrganizationResponseDTO organization in fetchedOrganizations)
        {
            fetchedOrganizationNames.Add(organization.Name);
        }

        Assert.Equal(3, fetchedOrganizations.Count);
        Assert.Contains(organizations[0].Name, fetchedOrganizationNames);
        Assert.Contains(organizations[1].Name, fetchedOrganizationNames);
        Assert.Contains(organizations[2].Name, fetchedOrganizationNames);
    }

    [Fact]
    public async Task GetAllOrganizationsAsync_WhenNoOrganizationsExist_ReturnsEmptyList()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        var fetchedOrganizations = await service.GetAllOrganizationsAsync();

        Assert.Empty(fetchedOrganizations);
    }

    [Fact]
    public async Task GetOrganizationByIdAsync_WhenGivenExistingId_ReturnsCorrectOrganizationFromId()
    {
        await using var db = CreateDbContext();

        var organizations = await _orgSeeder.SeedManyAsync(db, Seed, 3);

        var service = new OrganizationService(db);

        var (result, dto) = await service.GetOrganizationByIdAsync(organizations[0].Id);

        Assert.NotNull(dto);
        Assert.Equal(OrganizationServiceResult.Success, result);
        Assert.Equal(organizations[0].Name, dto.Name);
    }

    [Fact]
    public async Task GetOrganizationByIdAsync_WhenNoOrganisationFound_ReturnsNullAndNotFound()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        var (result, dto) = await service.GetOrganizationByIdAsync(123);

        Assert.Null(dto);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task GetClassInOrganizationAsync_WhenClassAndOrganizationExists_ReturnsTheClassAndSuccess()
    {
        await using var db = CreateDbContext();

        Class organizationClass = await _classSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        var (result, dto) = await service.GetClassInOrganizationAsync(organizationClass.OrganizationId, organizationClass.Id);

        Assert.NotNull(dto);
        Assert.Equal(OrganizationServiceResult.Success, result);
        Assert.Equal(organizationClass.Name, dto.Name);
    }

    [Fact]
    public async Task GetClassInOrganizationAsync_WhenClassDoesNotExist_ReturnsNullAndNotFound()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        var (result, dto) = await service.GetClassInOrganizationAsync(organization.Id, 123);

        Assert.Null(dto);
        Assert.Equal(OrganizationServiceResult.ClassNotFound, result);
    }

    [Fact]
    public async Task GetClassInOrganizationAsync_WhenOrganizationDoesNotExist_ReturnsNullAndNotFound()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        var (result, dto) = await service.GetClassInOrganizationAsync(123, 123);

        Assert.Null(dto);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task GetAllClassesInOrganizationAsync_WhenNoOrganizationExist_ReturnsNotFoundAndEmptyList()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        var (result, list) = await service.GetAllClassesInOrganizationAsync(123);

        Assert.Empty(list);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task GetAllClassesInOrganizationAsync_WhenNoClassesExist_ReturnsSuccessAndEmptyList()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        var (result, list) = await service.GetAllClassesInOrganizationAsync(123);

        Assert.Empty(list);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task GetAllClassesInOrganizationAsync_WhenClassesDoExist_ReturnsSuccessAndListOfClasses()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        List<ClassOptions> options = [
            new(ClassName: "1.a", OrganizationId: organization.Id),
            new(ClassName: "2.b", OrganizationId: organization.Id),
            new(ClassName: "1.b", OrganizationId: organization.Id+1)
        ];

        List<Class> organizationClass = await _classSeeder.SeedManyAsync(db, Seed, 3, options);

        var service = new OrganizationService(db);

        var (result, list) = await service.GetAllClassesInOrganizationAsync(organization.Id);

        Assert.Equal(2, list.Count);
        Assert.Contains(list, c => c.Name == "1.a");
        Assert.Contains(list, c => c.Name == "2.b");
        Assert.DoesNotContain(list, c => c.Name == "1.b");
        Assert.Equal(OrganizationServiceResult.Success, result);
    }

    [Fact]
    public async Task CreateClassInOrganizationAsync_WhenOrganizationExists_CreatesClassForTheOrganization()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        CreateClassRequestDTO CreateClassRequestDTO = new() { Name = "5.a" };

        var (result, organizationClass) = await service.CreateClassInOrganizationAsync(CreateClassRequestDTO, organization.Id);

        Assert.NotNull(organizationClass);
        Assert.Equal("5.a", organizationClass.Name);
        Assert.Equal(OrganizationServiceResult.Success, result);
    }

    [Fact]
    public async Task CreateClassInOrganizationAsync_WhenOrganizationDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        CreateClassRequestDTO CreateClassRequestDTO = new() { Name = "3.b" };

        var (result, organizationClass) = await service.CreateClassInOrganizationAsync(CreateClassRequestDTO, 32);

        Assert.Null(organizationClass);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task CreateOrganizationAsync_WhenGivenAName_CreatesTheOrganization()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        OrganizationDTO createOrganizationDto = new() { Name = "Lundholm" };

        var (result, organization) = await service.CreateOrganizationAsync(createOrganizationDto);

        Assert.NotNull(organization);
        Assert.Equal("lundholm", organization.Name);
        Assert.Equal(OrganizationServiceResult.Success, result);
    }

    [Fact]
    public async Task CreateOrganizationAsync_WhenGivenTheSameName_CreatesMultipleOrganizations()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        OrganizationDTO createOrganizationDto = new() { Name = "Stormskolen" };

        var (result1, organization1) = await service.CreateOrganizationAsync(createOrganizationDto);
        var (result2, organization2) = await service.CreateOrganizationAsync(createOrganizationDto);

        Assert.NotNull(organization1);
        Assert.NotNull(organization2);
        Assert.Equal("stormskolen", organization1.Name);
        Assert.Equal("stormskolen", organization2.Name);
        Assert.Equal(OrganizationServiceResult.Success, result1);
        Assert.Equal(OrganizationServiceResult.Success, result2);
    }

    [Fact]
    public async Task UpdateOrganizationAsync_WhenOrganizationExists_ReturnsUpdatedOrganization()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        // TODO: Enforce lowercase at DB-level. Is it necessary when organization names are not required to be unique?
        string originalName = organization.Name.ToLower();

        var service = new OrganizationService(db);

        OrganizationDTO updateOrganizationDto = new() { Name = originalName + " Better Name" };

        var (result, updatedOrganization) = await service.UpdateOrganizationAsync(updateOrganizationDto, organization.Id);

        Assert.NotNull(updatedOrganization);
        Assert.Equal(originalName + " better name", updatedOrganization.Name);
        Assert.Equal(OrganizationServiceResult.Success, result);
    }

    [Fact]
    public async Task UpdateOrganizationAsync_WhenOrganizationDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        OrganizationDTO updateOrganizationDto = new() { Name = "Moleskolen" };

        var (result, updatedOrganization) = await service.UpdateOrganizationAsync(updateOrganizationDto, 123);

        Assert.Null(updatedOrganization);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task DeleteOrganizationAsync_WhenOrganizationDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        var result = await service.DeleteOrganizationAsync(123);

        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task DeleteOrganizationAsync_WhenOrganizationExist_ReturnsSuccess()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        var result = await service.DeleteOrganizationAsync(organization.Id);

        Assert.Equal(OrganizationServiceResult.Success, result);
        Assert.False(await db.Classes.AnyAsync(o => o.OrganizationId == organization.Id));
    }

    [Fact]
    public async Task DeleteClassInOrganizationAsync_WhenOrganizationAndClassExists_ReturnsSuccessAndDeletesClass()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        ClassOptions options = new(ClassName: "2.c", OrganizationId: organization.Id);

        Class organizationClass = await _classSeeder.SeedAsync(db, Seed, options);

        var service = new OrganizationService(db);

        var result = await service.DeleteClassInOrganizationAsync(organization.Id, organizationClass.Id);

        Assert.Equal(OrganizationServiceResult.Success, result);
        Assert.False(await db.Classes.AnyAsync(c => c.OrganizationId == organization.Id && c.Id == organizationClass.Id));
    }

    [Fact]
    public async Task DeleteClassInOrganizationAsync_WhenOrganizationDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();

        Class organizationClass = await _classSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        var result = await service.DeleteClassInOrganizationAsync(123, organizationClass.Id);

        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
        Assert.True(await db.Classes.AnyAsync(c => c.OrganizationId == organizationClass.OrganizationId && c.Id == organizationClass.Id));
    }

    [Fact]
    public async Task DeleteClassInOrganizationAsync_WhenClassDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        var result = await service.DeleteClassInOrganizationAsync(organization.Id, 123);

        Assert.Equal(OrganizationServiceResult.ClassNotFound, result);
    }
}