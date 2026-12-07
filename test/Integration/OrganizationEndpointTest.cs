using System.Net;
using System.Net.Http.Json;

using giraf_core_v2.Tests.Integration.SharedComponents;

namespace giraf_core_v2.Tests.Integration;

public class OrganizationEndpointTest(GirafApiFactory factory, ITestOutputHelper output) : TestBase(output), IClassFixture<GirafApiFactory>
{
    private readonly OrganizationSeeder _orgSeeder = new();
    private readonly ClassSeeder _classSeeder = new();

    // An ID that is never used by any seeded entity in these tests.
    private const int NonExistingId = 111010;

    [Fact]
    public async Task GetAllOrganizations_ReturnsCorrectResult()
    {
        // Seed 3 organizations into the db
        var seededOrganizations = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedManyAsync(db, Seed, 3);
        });
        // Create an HTTP client that sends requests to the in-memory test server
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync("/organizations/");

        try
        {
            // Turn response into JSON for reading the response
            var organizationsJSON = await response.Content.ReadFromJsonAsync<List<OrganizationResponseDTO>>();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equivalent(
                seededOrganizations.Select(o => o.Id),
                organizationsJSON.Select(o => o.OrganizationId));
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }
    
    [Fact]
    public async Task GetOrganizationById_ReturnsCorrectResult()
    {
        // Seed 1 organization into the db
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });
        // Create an HTTP client that sends requests to the in-memory test server
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync($"/organizations/{seededOrganization.Id}");

        try
        {
            // Turn response into JSON for reading the response
            var organizationJSON = await response.Content.ReadFromJsonAsync<OrganizationResponseDTO>();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(seededOrganization.Id, organizationJSON!.OrganizationId);
            Assert.Equal(seededOrganization.Name, organizationJSON.Name);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetOrganizationById_ReturnsNotFound()
    {
        // Create an HTTP client that sends requests to the in-memory test server
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        // Call endpoint with a id for organization that does not exist in the DB
        var response = await client.GetAsync($"/organizations/{NonExistingId}");

        try
        {
            // The error message is returned as a JSON string
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal($"Organization with ID {NonExistingId} not found.", await response.Content.ReadFromJsonAsync<string>());
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetClassInOrganization_ReturnsCorrectResult()
    {
        // Seed an organization with a class
        var seededClass = await factory.ArrangeAsync(async db =>
        {
            var organization = await _orgSeeder.SeedAsync(db, Seed);
            return await _classSeeder.SeedAsync(db, Seed, new(OrgId: organization.Id));
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync($"/organizations/{seededClass.OrganizationId}/classes/{seededClass.Id}");

        try
        {
            var classJSON = await response.Content.ReadFromJsonAsync<ClassResponseDTO>();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(classJSON);
            Assert.Equal(seededClass.Id, classJSON.ClassId);
            Assert.Equal(seededClass.Name, classJSON.Name);
            Assert.Equal(seededClass.OrganizationId, classJSON.OrganizationId);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetClassInOrganization_ReturnsNotFound_WhenOrganizationDoesNotExist()
    {
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync($"/organizations/{NonExistingId}/classes/{NonExistingId}");

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal($"Organization with ID {NonExistingId} not found.", await response.Content.ReadFromJsonAsync<string>());
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetClassInOrganization_ReturnsNotFound_WhenClassDoesNotExist()
    {
        // Seed an organization without any classes
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync($"/organizations/{seededOrganization.Id}/classes/{NonExistingId}");

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal($"Class with ID {NonExistingId} not found.", await response.Content.ReadFromJsonAsync<string>());
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetClassInOrganization_ReturnsNotFound_WhenClassBelongsToAnotherOrganization()
    {
        // Seed two organizations and a class in the second one
        var (requestedOrganization, otherClass) = await factory.ArrangeAsync(async db =>
        {
            var organizations = await _orgSeeder.SeedManyAsync(db, Seed, 2);
            var class_ = await _classSeeder.SeedAsync(db, Seed, new(OrgId: organizations[1].Id));
            return (organizations[0], class_);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        // Ask for the class through the organization it does not belong to
        var response = await client.GetAsync($"/organizations/{requestedOrganization.Id}/classes/{otherClass.Id}");

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal($"Class with ID {otherClass.Id} not found.", await response.Content.ReadFromJsonAsync<string>());
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    // ---------- GET /organizations/{organizationId}/classes ----------

    [Fact]
    public async Task GetAllClassesInOrganization_ReturnsCorrectResult()
    {
        // Seed 3 classes in one organization and 1 class in another organization
        var (seededOrganization, seededClasses) = await factory.ArrangeAsync(async db =>
        {
            var organizations = await _orgSeeder.SeedManyAsync(db, Seed, 2);
            var classes = await _classSeeder.SeedManyAsync(db, Seed, 3,
            [
                new(OrgId: organizations[0].Id),
                new(OrgId: organizations[0].Id),
                new(OrgId: organizations[0].Id),
            ]);
            await _classSeeder.SeedAsync(db, Seed, new(OrgId: organizations[1].Id));
            return (organizations[0], classes);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync($"/organizations/{seededOrganization.Id}/classes");

        try
        {
            var classesJSON = await response.Content.ReadFromJsonAsync<List<ClassResponseDTO>>();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(classesJSON);
            // Only the classes of the requested organization are returned
            Assert.Equivalent(
                seededClasses.Select(c => c.Id),
                classesJSON.Select(c => c.ClassId),
                strict: true);
            Assert.All(classesJSON, c => Assert.Equal(seededOrganization.Id, c.OrganizationId));
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetAllClassesInOrganization_ReturnsEmptyList()
    {
        // Seed an organization without any classes
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync($"/organizations/{seededOrganization.Id}/classes");

        try
        {
            var classesJSON = await response.Content.ReadFromJsonAsync<List<ClassResponseDTO>>();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(classesJSON);
            Assert.Empty(classesJSON);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetAllClassesInOrganization_ReturnsNotFound()
    {
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.GetAsync($"/organizations/{NonExistingId}/classes");

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal($"Organization with ID {NonExistingId} not found.", await response.Content.ReadFromJsonAsync<string>());
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    // ---------- POST /organizations/{organizationId}/classes ----------

    [Fact]
    public async Task CreateClassInOrganization_ReturnsCreatedClass()
    {
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });

        CreateClassDTO requestBody = new Faker<CreateClassDTO>().UseSeed(Seed)
            .RuleFor(c => c.Name, f => f.Commerce.Department());

        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.PostAsJsonAsync($"/organizations/{seededOrganization.Id}/classes", requestBody);

        try
        {
            var classJSON = await response.Content.ReadFromJsonAsync<ClassResponseDTO>();
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.NotNull(classJSON);
            // Class names are stored in lower case
            Assert.Equal(requestBody.Name.ToLower(), classJSON.Name);
            Assert.Equal(seededOrganization.Id, classJSON.OrganizationId);
            Assert.Equal($"/organizations/{seededOrganization.Id}/classes/{classJSON.ClassId}", response.Headers.Location?.ToString());

            // The class is saved in the database
            var savedClass = await factory.ArrangeAsync(db => db.Classes.SingleOrDefaultAsync(c => c.Id == classJSON.ClassId));
            Assert.NotNull(savedClass);
            Assert.Equal(seededOrganization.Id, savedClass.OrganizationId);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task CreateClassInOrganization_ReturnsNotFound()
    {
        CreateClassDTO requestBody = new Faker<CreateClassDTO>().UseSeed(Seed)
            .RuleFor(c => c.Name, f => f.Commerce.Department());

        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.PostAsJsonAsync($"/organizations/{NonExistingId}/classes", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal($"Organization with ID {NonExistingId} not found.", await response.Content.ReadFromJsonAsync<string>());
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public async Task CreateClassInOrganization_ReturnsBadRequest(string className)
    {
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        // Name must be between 3 and 255 characters
        var response = await client.PostAsJsonAsync($"/organizations/{seededOrganization.Id}/classes", new CreateClassDTO { Name = className });

        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.False(await factory.ArrangeAsync(db => db.Classes.AnyAsync(c => c.OrganizationId == seededOrganization.Id)));
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    // ---------- POST /organizations ----------

    [Fact]
    public async Task CreateOrganization_ReturnsCreatedOrganization()
    {
        OrganizationDTO requestBody = new Faker<OrganizationDTO>().UseSeed(Seed)
            .RuleFor(o => o.Name, f => f.Company.CompanyName());

        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.PostAsJsonAsync("/organizations/", requestBody);

        try
        {
            var organizationJSON = await response.Content.ReadFromJsonAsync<OrganizationResponseDTO>();
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.NotNull(organizationJSON);
            // Organization names are stored in lower case
            Assert.Equal(requestBody.Name.ToLower(), organizationJSON.Name);
            Assert.Equal($"/organizations/{organizationJSON.OrganizationId}", response.Headers.Location?.ToString());

            // The organization is saved in the database
            var savedOrganization = await factory.ArrangeAsync(db => db.Organizations.SingleOrDefaultAsync(o => o.Id == organizationJSON.OrganizationId));
            Assert.NotNull(savedOrganization);
            Assert.Equal(requestBody.Name.ToLower(), savedOrganization.Name);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public async Task CreateOrganization_ReturnsBadRequest(string organizationName)
    {
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var organizationCountBefore = await factory.ArrangeAsync(db => db.Organizations.CountAsync());
        // Name must be between 3 and 255 characters
        var response = await client.PostAsJsonAsync("/organizations/", new OrganizationDTO { Name = organizationName });

        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(organizationCountBefore, await factory.ArrangeAsync(db => db.Organizations.CountAsync()));
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    // ---------- PATCH /organizations/{organizationId} ----------

    [Fact]
    public async Task UpdateOrganization_ReturnsUpdatedOrganization()
    {
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });

        // Offset the seed so the new name differs from the seeded one
        OrganizationDTO requestBody = new Faker<OrganizationDTO>().UseSeed(Seed + 1)
            .RuleFor(o => o.Name, f => f.Company.CompanyName());

        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.PatchAsJsonAsync($"/organizations/{seededOrganization.Id}", requestBody);

        try
        {
            var organizationJSON = await response.Content.ReadFromJsonAsync<OrganizationResponseDTO>();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(organizationJSON);
            Assert.Equal(seededOrganization.Id, organizationJSON.OrganizationId);
            // Organization names are stored in lower case
            Assert.Equal(requestBody.Name.ToLower(), organizationJSON.Name);

            // The new name is saved in the database
            var savedOrganization = await factory.ArrangeAsync(db => db.Organizations.SingleAsync(o => o.Id == seededOrganization.Id));
            Assert.Equal(requestBody.Name.ToLower(), savedOrganization.Name);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task UpdateOrganization_ReturnsNotFound()
    {
        OrganizationDTO requestBody = new Faker<OrganizationDTO>().UseSeed(Seed)
            .RuleFor(o => o.Name, f => f.Company.CompanyName());

        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.PatchAsJsonAsync($"/organizations/{NonExistingId}", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal($"Organization with ID {NonExistingId} not found.", await response.Content.ReadFromJsonAsync<string>());
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public async Task UpdateOrganization_ReturnsBadRequest(string organizationName)
    {
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        // Name must be between 3 and 255 characters
        var response = await client.PatchAsJsonAsync($"/organizations/{seededOrganization.Id}", new OrganizationDTO { Name = organizationName });

        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            // The name is unchanged in the database
            var savedOrganization = await factory.ArrangeAsync(db => db.Organizations.SingleAsync(o => o.Id == seededOrganization.Id));
            Assert.Equal(seededOrganization.Name, savedOrganization.Name);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    // ---------- DELETE /organizations/{organizationId} ----------

    [Fact]
    public async Task DeleteOrganization_ReturnsNoContent()
    {
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.DeleteAsync($"/organizations/{seededOrganization.Id}");

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            // The organization is removed from the database
            Assert.False(await factory.ArrangeAsync(db => db.Organizations.AnyAsync(o => o.Id == seededOrganization.Id)));
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task DeleteOrganization_ReturnsNoContent_WhenOrganizationDoesNotExist()
    {
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.DeleteAsync($"/organizations/{NonExistingId}");

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task DeleteClassInOrganization_ReturnsNoContent()
    {
        var seededClass = await factory.ArrangeAsync(async db =>
        {
            var organization = await _orgSeeder.SeedAsync(db, Seed);
            return await _classSeeder.SeedAsync(db, Seed, new(OrgId: organization.Id));
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.DeleteAsync($"/organizations/{seededClass.OrganizationId}/classes/{seededClass.Id}");

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            // Lookup in db and assert class does not exist
            Assert.False(await factory.ArrangeAsync(db => db.Classes.AnyAsync(c => c.Id == seededClass.Id)));
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task DeleteClassInOrganization_ReturnsNoContent_WhenClassDoesNotExist()
    {
        var seededOrganization = await factory.ArrangeAsync(async db =>
        {
            return await _orgSeeder.SeedAsync(db, Seed);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        var response = await client.DeleteAsync($"/organizations/{seededOrganization.Id}/classes/{NonExistingId}");

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task DeleteClassInOrganization_DoesNotDeleteClassInAnotherOrganization()
    {
        // Seed two organizations and a class in the second one, using a tuple of an Organization and a Class
        var (requestedOrganization, otherClass) = await factory.ArrangeAsync(async db =>
        {
            var organizations = await _orgSeeder.SeedManyAsync(db, Seed, 2);
            var class_ = await _classSeeder.SeedAsync(db, Seed, new(OrgId: organizations[1].Id));
            return (organizations[0], class_);
        });
        var (client, _) = await Authentication.CreateAuthenticatedClientCitizenAsync(factory, Seed);
        // Try to delete the class through the organization it does not belong to
        var response = await client.DeleteAsync($"/organizations/{requestedOrganization.Id}/classes/{otherClass.Id}");

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            // The class still exists
            Assert.True(await factory.ArrangeAsync(db => db.Classes.AnyAsync(c => c.Id == otherClass.Id)));
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Theory]
    [InlineData("GET", "/organizations/")]
    [InlineData("GET", "/organizations/1")]
    [InlineData("GET", "/organizations/1/classes")]
    [InlineData("GET", "/organizations/1/classes/1")]
    [InlineData("POST", "/organizations/")]
    [InlineData("POST", "/organizations/1/classes")]
    [InlineData("PATCH", "/organizations/1")]
    [InlineData("PUT", "/organizations/1/members/1/Employee")]
    [InlineData("DELETE", "/organizations/1")]
    [InlineData("DELETE", "/organizations/1/classes/1")]
    [InlineData("DELETE", "/organizations/1/members/1/Employee")]
    public async Task OrganizationEndpoints_ReturnUnauthorized_WithoutToken(string method, string url)
    {
        // A client without a JWT
        var client = factory.CreateClient();
        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}