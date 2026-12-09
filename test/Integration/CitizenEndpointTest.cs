using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using giraf_core_v2.Auth;


namespace giraf_core_v2.Tests.Integration;

public class CitizenEndpointTest(GirafApiFactory factory, ITestOutputHelper output) : TestBase(output), IClassFixture<GirafApiFactory>
{
    private readonly UserSeeder _userSeeder = new();
    private readonly ClassSeeder _classSeeder = new();
    private readonly OrganizationSeeder _organizationSeeder = new();
    private readonly EmployeeRoleSeeder _employeeRoleSeeder = new();

    //HelperFunction for auth
    private HttpClient CreateAuthenticatedClient(User user, RoleType[]? roles = null, GuardianType[]? guardianTypes = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(user, roles, guardianTypes));
        return client;
    }

    [Fact]
    public async Task GetCitizen_CitizenExists_ReturnsOk()
    {
        var (employee, citizen1, newClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var oldClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            var newClass = await _classSeeder.SeedAsync(db, Seed + 1, new(OrganizationId: organization.Id));

            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.Citizen, ClassId: oldClass.Id)]);

            return (users[0], users[1], newClass);
        });
        var client = CreateAuthenticatedClient(employee.User, [RoleType.Admin]);
        var response = await client.GetAsync($"/citizens/{citizen1.User.Id}");

        try
        {
            response.EnsureSuccessStatusCode();
            var citizen = await response.Content.ReadFromJsonAsync<GetCitizenResponseDTO>();
            Assert.NotNull(citizen);
            Assert.Equal(citizen1.User.Id, citizen.UserId);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetCitizen_CitizenDoesNotExist_ReturnsNotFound()
    {
        var (employee, citizen, newClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var oldClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            var newClass = await _classSeeder.SeedAsync(db, Seed + 1, new(OrganizationId: organization.Id));

            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.Citizen, ClassId: oldClass.Id)]);

            return (users[0], users[1], newClass);
        });

        var client = CreateAuthenticatedClient(employee.User, [RoleType.Admin]);
        var response = await client.GetAsync($"/citizens/{citizen.User.Id + 1}");

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task CreateCitizen_RequestIsValid_ReturnsCreatedCitizen()
    {
        var (seededUser, seededClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var user = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
            await _employeeRoleSeeder.SeedAsync(db, Seed, new(organization.Id, user.User.Id, RoleType.Admin));
            var @class = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            return (user, @class);
        });

        CreateCitizenRequestDTO requestBody = new Faker<CreateCitizenRequestDTO>().UseSeed(Seed)
            .RuleFor(u => u.FirstName, f => f.Person.FirstName)
            .RuleFor(u => u.LastName, f => f.Person.LastName)
            .RuleFor(u => u.ClassId, seededClass.Id)
            .RuleFor(u => u.Username, f => f.Person.UserName)
            .RuleFor(u => u.Password, f => f.Internet.Password(12, false, "", "Aggga1!"));


        var client = CreateAuthenticatedClient(seededUser.User, [RoleType.Admin]);
        var response = await client.PostAsJsonAsync("/citizens", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var citizen = await response.Content.ReadFromJsonAsync<GetCitizenResponseDTO>();
            Assert.NotNull(citizen);
            Assert.Equal(requestBody.FirstName, citizen.FirstName);
            Assert.Equal(requestBody.LastName, citizen.LastName);
            Assert.Equal(requestBody.ClassId, citizen.ClassId);
            Assert.Equal(requestBody.Username, citizen.Username);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task CreateCitizen_RequestIsInvalid_ReturnsUnauthorized()
    {
        var (seededUser, seededClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var user = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
            await _employeeRoleSeeder.SeedAsync(db, Seed, new(organization.Id, user.User.Id, RoleType.Employee));
            var @class = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            return (user, @class);
        });

        CreateCitizenRequestDTO requestBody = new Faker<CreateCitizenRequestDTO>().UseSeed(Seed)
            .RuleFor(u => u.FirstName, f => f.Person.FirstName)
            .RuleFor(u => u.LastName, f => f.Person.LastName)
            .RuleFor(u => u.ClassId, seededClass.Id + 1)
            .RuleFor(u => u.Username, f => f.Person.UserName)
            .RuleFor(u => u.Password, f => f.Random.Word());


        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/citizens", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }


    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, false, true)]
    [InlineData(true, true, true, false)]
    [InlineData(false, true, true, true)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, true, false)]
    [InlineData(false, true, false, true)]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, false, true)]
    [InlineData(false, false, false, false)]
    public async Task UpdateCitizen_CitizenExists_ReturnsOk(bool isFirstNameChanged, bool isLastNameChanged, bool isClassChanged, bool isUsernameChanged)
    {
        var (employee, citizen, newClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var oldClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            var newClass = await _classSeeder.SeedAsync(db, Seed + 1, new(OrganizationId: organization.Id));

            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.Citizen, ClassId: oldClass.Id)]);

            return (users[0], users[1], newClass);
        });


        UpdateCitizenRequestDTO requestBody = new Faker<UpdateCitizenRequestDTO>().UseSeed(Seed)
            .RuleFor(u => u.FirstName, f => isFirstNameChanged ? f.Person.FirstName : null)
            .RuleFor(u => u.LastName, f => isLastNameChanged ? f.Person.LastName : null)
            .RuleFor(u => u.ClassId, isClassChanged ? newClass.Id : null)
            .RuleFor(u => u.Username, f => isUsernameChanged ? f.Person.UserName : null);

        var client = CreateAuthenticatedClient(employee.User, guardianTypes: [GuardianType.Primary]);
        var response = await client.PatchAsJsonAsync($"/citizens/{citizen.User.Id}", requestBody);

        try
        {
            var response = await client.PatchAsJsonAsync($"/citizens/{citizen.Id}", requestBody);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var citizenJson = await response.Content.ReadFromJsonAsync<GetCitizenResponseDTO>();
            Assert.NotNull(citizenJson);

            var original = (Citizen)citizen.User;
            Assert.Equal(isFirstNameChanged ? requestBody.FirstName : original.FirstName, citizenJson.FirstName);
            Assert.Equal(isLastNameChanged ? requestBody.LastName : original.LastName, citizenJson.LastName);
            Assert.Equal(isClassChanged ? requestBody.ClassId : original.ClassId, citizenJson.ClassId);
            Assert.Equal(isUsernameChanged ? requestBody.Username : original.Username, citizenJson.Username);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task UpdateCitizen_RequestIsNull_ReturnsUnauthorized()
    {
        var (seededUser, seededClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var user = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
            await _employeeRoleSeeder.SeedAsync(db, Seed, new(organization.Id, user.User.Id, RoleType.Employee));
            var @class = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            return (user, @class);
        });

        var client = factory.CreateClient();

        var response = await client.PatchAsync($"/citizens/{seededUser.User.Id}", null);

        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }


    [Fact]
    public async Task UpdateCitizen_CitizenDoesNotExist_ReturnsNotFound()
    {
        var (employee, citizen, newClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var oldClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            var newClass = await _classSeeder.SeedAsync(db, Seed + 1, new(OrganizationId: organization.Id));

            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.Citizen, ClassId: oldClass.Id)]);

            return (users[0], users[1], newClass);
        });

        UpdateCitizenRequestDTO updateCitizen = new Faker<UpdateCitizenRequestDTO>().UseSeed(Seed)
            .RuleFor(u => u.FirstName, f => f.Person.FirstName)
            .RuleFor(u => u.LastName, f => f.Person.LastName)
            .RuleFor(u => u.ClassId, citizen.User.Id)
            .RuleFor(u => u.Username, f => f.Person.UserName);

        var client = CreateAuthenticatedClient(employee.User, guardianTypes: [GuardianType.Entrusted]);
        var response = await client.PatchAsJsonAsync($"/citizens/{citizen.User.Id + 999999}", updateCitizen);

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task UpdateCitizen_CallerHasNoGuardianship_ReturnsForbidden()
    {
        var (employee, citizen) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var @class = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));

            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.Citizen, ClassId: @class.Id)]);

            return (users[0], users[1]);
        });

        UpdateCitizenRequestDTO requestBody = new Faker<UpdateCitizenRequestDTO>().UseSeed(Seed)
            .RuleFor(u => u.FirstName, f => f.Person.FirstName);

        // Authenticated with a role, but without any guardianship claims.
        var client = CreateAuthenticatedClient(employee.User, [RoleType.Admin]);
        var response = await client.PatchAsJsonAsync($"/citizens/{citizen.User.Id}", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task DeleteCitizen_CitizenExists_ReturnsNoContent()
    {
        var (employee, citizen) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var @class = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));

            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.Citizen, ClassId: @class.Id)]);

            await _employeeRoleSeeder.SeedAsync(db, Seed, new(organization.Id, users[0].User.Id, RoleType.Admin));
            return (users[0], users[1]);
        });

        var client = CreateAuthenticatedClient(employee.User, [RoleType.Admin]);

        try
        {
            var response = await client.DeleteAsync($"/citizens/{citizen.User.Id}");
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }


    [Fact]
    public async Task DeleteCitizen_CitizenDoesNotExist_ReturnsNotFound()
    {
        var (seededUser, seededClass) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var user = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
            await _employeeRoleSeeder.SeedAsync(db, Seed, new(organization.Id, user.User.Id, RoleType.Admin));
            var @class = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
            return (user, @class);
        });

        var client = CreateAuthenticatedClient(seededUser.User, [RoleType.Admin]);
        var response = await client.DeleteAsync($"/citizens/{seededUser.User.Id + 1}");

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }
}