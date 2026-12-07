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
    public async Task GetAllClassesInOrganization_WhenNoOrganizationExist_ReturnsNotFoundAndEmptyList()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        var (result, list) = await service.GetAllClassesInOrganizationAsync(123);

        Assert.Empty(list);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task GetAllClassesInOrganization_WhenNoClassesExist_ReturnsSuccessAndEmptyList()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        var (result, list) = await service.GetAllClassesInOrganizationAsync(123);

        Assert.Empty(list);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }

    [Fact]
    public async Task GetAllClassesInOrganization_WhenClassesDoExist_ReturnsSuccessAndListOfClasses()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        List<ClassOptions> options = [
            new(ClassName: "1.A", OrganizationId: organization.Id),
            new(ClassName: "2.B", OrganizationId: organization.Id),
            new(ClassName: "1.B", OrganizationId: organization.Id+1)
        ];

        List<Class> organizationClass = await _classSeeder.SeedManyAsync(db, Seed, 3, options);

        var service = new OrganizationService(db);

        var (result, list) = await service.GetAllClassesInOrganizationAsync(organization.Id);

        Assert.Equal(2, list.Count);
        Assert.Contains(list, c => c.Name == "1.A");
        Assert.Contains(list, c => c.Name == "2.B");
        Assert.DoesNotContain(list, c => c.Name == "1.B");
        Assert.Equal(OrganizationServiceResult.Success, result);
    }

    [Fact]
    public async Task CreateClassInOrganization_WhenOrganizationExists_CreatesClassForTheOrganization()
    {
        await using var db = CreateDbContext();

        Organization organization = await _orgSeeder.SeedAsync(db, Seed);

        var service = new OrganizationService(db);

        CreateClassDTO createClassDto = new() { Name = "5.a" };

        var (result, organizationClass) = await service.CreateClassInOrganizationAsync(createClassDto, organization.Id);

        Assert.NotNull(organizationClass);
        Assert.Equal("5.a", organizationClass.Name);
        Assert.Equal(OrganizationServiceResult.Success, result);
    }

    [Fact]
    public async Task CreateClassInOrganization_WhenOrganizationDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();

        var service = new OrganizationService(db);

        CreateClassDTO createClassDto = new() { Name = "3.B" };

        var (result, organizationClass) = await service.CreateClassInOrganizationAsync(createClassDto, 32);

        Assert.Null(organizationClass);
        Assert.Equal(OrganizationServiceResult.OrganizationNotFound, result);
    }
}