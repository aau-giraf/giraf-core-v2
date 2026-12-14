using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using giraf_core_v2.Auth;

namespace giraf_core_v2.Tests.Integration;

public class UserEndpointTest(GirafApiFactory factory, ITestOutputHelper output) : TestBase(output), IClassFixture<GirafApiFactory>
{

    private readonly UserSeeder _userSeeder = new();
    private readonly OrganizationSeeder _organizationSeeder = new();
    private readonly EmployeeRoleSeeder _employeeRoleSeeder = new();
    private readonly ClassSeeder _classSeeder = new();

    [Fact]
    public async Task GetCurrentUser_ReturnsCorrectResult()
    {
        var (seededUser, organization) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var user = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
            await _employeeRoleSeeder.SeedAsync(db, Seed, new(organization.Id, user.User.Id, RoleType.Employee));
            return (user, organization);
        });
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(seededUser.User, [RoleType.Employee]));
        var response = await client.GetAsync("/users/me");

        try
        {
            response.EnsureSuccessStatusCode();
            var user = await response.Content.ReadFromJsonAsync<GetCurrentUserDTO>();
            Assert.NotNull(user);
            Assert.Equal(seededUser.User.Id, user.Id);
            Assert.Equal(seededUser.User.FirstName, user.FirstName);
            Assert.Equal(seededUser.User.LastName, user.LastName);
            Assert.Equal(seededUser.User.Username, user.UserName);
            Assert.Equal([organization.Id], user.OrganizationIds);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync(); //Resets the DB for each test
        }
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/users/me");

        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task UpdateCurrentUser_ReturnsUpdatedUser()
    {
        var seededUser = await factory.ArrangeAsync(async db => await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen)));

        UpdateUserRequestDTO requestBody = new Faker<UpdateUserRequestDTO>().UseSeed(Seed)
            .RuleFor(u => u.FirstName, f => f.Person.FirstName)
            .RuleFor(u => u.LastName, f => f.Person.LastName)
            .RuleFor(u => u.Username, f => f.Person.UserName + Seed);

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(seededUser.User, []));

        var response = await client.PatchAsJsonAsync("/users/me", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var user = await response.Content.ReadFromJsonAsync<JsonElement>(); // The endpoint returns the user model
            Assert.Equal(requestBody.FirstName, user.GetProperty("firstName").GetString());
            Assert.Equal(requestBody.LastName, user.GetProperty("lastName").GetString());
            Assert.Equal(requestBody.Username, user.GetProperty("username").GetString());
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task UpdateCurrentUser_ReturnsBadRequest()
    {
        var seededUser = await factory.ArrangeAsync(async db => await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen)));

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(seededUser.User, []));

        var response = await client.PatchAsync("/users/me", null);

        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task UpdateUserPassword_ReturnsNoContent()
    {
        var seededUser = await factory.ArrangeAsync(async db => await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen)));

        UpdatePasswordRequestDTO requestBody = new()
        {
            OldPassword = seededUser.PlainPassword,
            NewPassword = "NewPassword123!"
        };

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(seededUser.User, []));

        var response = await client.PutAsJsonAsync("/users/me/password", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            var storedPasswordHash = await factory.ArrangeAsync(db =>
                db.Users
                    .Where(user => user.Id == seededUser.User.Id)
                    .Select(user => user.Password)
                    .SingleAsync());
            Assert.True(BCrypt.Net.BCrypt.Verify(requestBody.NewPassword, storedPasswordHash));
            Assert.False(BCrypt.Net.BCrypt.Verify(seededUser.PlainPassword, storedPasswordHash));
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task UpdateUserPassword_ReturnsUnauthorized()
    {
        var seededUser = await factory.ArrangeAsync(async db => await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen)));

        UpdatePasswordRequestDTO requestBody = new()
        {
            OldPassword = seededUser.PlainPassword + "wrong",
            NewPassword = "NewPassword123!"
        };

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(seededUser.User, []));

        var response = await client.PutAsJsonAsync("/users/me/password", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task DeleteUser_ReturnsCorrectResult()
    {
        var (admin, user) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.NonCitizen)]);

            await _employeeRoleSeeder.SeedManyAsync(db, Seed, 2,
              [
                  new(OrganizationId: organization.Id, NonCitizenId: users[0].User.Id, EmployeeRole: RoleType.Admin),
                  new(OrganizationId: organization.Id, NonCitizenId: users[1].User.Id, EmployeeRole: RoleType.Employee),
              ]);
            return (users[0].User, users[1].User);
        });
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(admin, [RoleType.Admin]));
        var response = await client.DeleteAsync($"/users/{user.Id}");

        try
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.False(await factory.ArrangeAsync(db =>
                db.Users.AnyAsync(existingUser => existingUser.Id == user.Id)));
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task DeleteUser_ReturnsForbidden()
    {
        var (employee, user) = await factory.ArrangeAsync(async db =>
        {
            var organization = await _organizationSeeder.SeedAsync(db, Seed);
            var users = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.NonCitizen)]);
            await _employeeRoleSeeder.SeedManyAsync(db, Seed, 2,
              [
                  new(OrganizationId: organization.Id, NonCitizenId: users[0].User.Id, EmployeeRole: RoleType.Admin),
                  new(OrganizationId: organization.Id, NonCitizenId: users[1].User.Id, EmployeeRole: RoleType.Employee),
              ]);
            // The employee (not the admin) tries to delete the admin.
            return (users[1].User, users[0].User);
        });
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(employee, [RoleType.Employee]));
        var response = await client.DeleteAsync($"/users/{user.Id}");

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
    public async Task DeleteUser_ReturnsBadRequest()
    {
        var seededUser = await factory.ArrangeAsync(async db => await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen)));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new TokenProvider().Create(seededUser.User, [RoleType.Admin]));
        var response = await client.DeleteAsync($"/users/{seededUser.User.Id}");

        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task Login_ReturnsCorrectResult()
    {
        var seededUser = await factory.ArrangeAsync(async db =>
        {
            var user = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
            user.User.Username = user.User.Username.ToLower(); // Login lowercases the username before lookup
            await db.SaveChangesAsync();
            return user;
        });

        LoginRequestDTO requestBody = new()
        {
            Username = seededUser.User.Username,
            Password = seededUser.PlainPassword
        };

        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/users/login", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            // The endpoint returns LoginResultResponseDTO; the JWT is set as a cookie, not in the body.
            var user = await response.Content.ReadFromJsonAsync<LoginResultResponseDTO>();
            Assert.NotNull(user);
            Assert.Equal(seededUser.User.FirstName, user.FirstName);
            Assert.Equal(seededUser.User.LastName, user.LastName);
            Assert.Equal(seededUser.User.Username, user.Username);

            // check jwt cookie and its security attributes.
            var jwtCookie = Assert.Single(
                response.Headers.GetValues("Set-Cookie"),
                cookie => cookie.StartsWith("jwt=", StringComparison.Ordinal));
            var normalizedCookie = jwtCookie.ToLowerInvariant();
            Assert.Contains("; httponly", normalizedCookie);
            Assert.Contains("; secure", normalizedCookie);
            Assert.Contains("samesite=lax", normalizedCookie);
            Assert.Contains("path=/", normalizedCookie);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized()
    {
        var seededUser = await factory.ArrangeAsync(async db =>
        {
            var user = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
            user.User.Username = user.User.Username.ToLower();
            await db.SaveChangesAsync();
            return user;
        });

        LoginRequestDTO requestBody = new()
        {
            Username = seededUser.User.Username,
            Password = seededUser.PlainPassword + "wrong"
        };

        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/users/login", requestBody);

        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await factory.ResetDatabaseAsync();
        }
    }
}