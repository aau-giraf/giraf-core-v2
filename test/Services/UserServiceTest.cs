using Microsoft.IdentityModel.JsonWebTokens;

namespace giraf_core_v2.Tests.Services;

public class UserServiceTest(ITestOutputHelper output) : TestBase(output)
{
    private readonly UserSeeder _userSeeder = new();
    private readonly OrganizationSeeder _organizationSeeder = new();
    private readonly EmployeeRoleSeeder _employeeRoleSeeder = new();
    private readonly ClassSeeder _classSeeder = new();

    // TODO: add sanitization tests, once sanitization has been made.
    [Fact]
    public async Task UpdateCurrentUser_UserExists_UpdatesUser()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);

        var user = seededUser.User;

        // save origianl data, because user cannot be a constant entity.
        int originalUserId = user.Id;
        string ogFirstname = user.FirstName;
        string ogLastname = user.LastName;
        string ogUsername = user.Username;

        // generate a different user with another name.
        var otherUser = _userSeeder.Create(Seed);


        var service = new UserService(db);

        user = await service.UpdateCurrentUserAsync(
            user.Id,
            new UpdateUserRequestDTO
            {
                FirstName = otherUser.User.FirstName
            });

        Assert.Equal(originalUserId, user!.Id);
        Assert.Equal(otherUser.User.FirstName, user!.FirstName);
        Assert.Equal(ogLastname, user!.LastName);
        Assert.Equal(ogUsername, user!.Username);

    }

    [Fact]
    public async Task UpdateCurrentUser_UserDoesNotExist_ReturnsNull()
    {
        await using var db = CreateDbContext();

        int id = 1;


        var service = new UserService(db);

        var user = await service.UpdateCurrentUserAsync(
            id,
            new UpdateUserRequestDTO
            {
                FirstName = ":)"
            });

        Assert.Null(user);

    }

    [Fact]
    public async Task UpdateCurrentUser_AllFieldsProvided_UpdatesAllFields()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);

        var user = seededUser.User;

        // save origianl data, because user cannot be a constant entity.
        int originalUserId = user.Id;
        string ogFirstname = user.FirstName;
        string ogLastname = user.LastName;
        string ogUsername = user.Username;

        // generate different user with another seed
        User faker = new Faker<NonCitizen>().UseSeed(Seed)
                                    .RuleFor(u => u.FirstName, f => f.Name.FirstName())
                                    .RuleFor(u => u.LastName, f => f.Name.LastName())
                                    .RuleFor(u => u.Username, f => f.Internet.UserName());


        var service = new UserService(db);

        user = await service.UpdateCurrentUserAsync(
            user.Id,
            new UpdateUserRequestDTO
            {
                FirstName = faker.FirstName,
                LastName = faker.LastName,
                Username = faker.Username,
            });

        Assert.Equal(originalUserId, user!.Id);
        Assert.Equal(faker.FirstName, user!.FirstName);
        Assert.Equal(faker.LastName, user!.LastName);
        Assert.Equal(faker.Username, user!.Username);

    }

    [Fact]
    public async Task UpdateCurrentUser_MultipleUsersExist_UpdatesRequestedUser()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2);
        var user1 = seededUsers[0].User;
        var user2 = seededUsers[1].User;

        Assert.NotNull(user1);
        Assert.NotNull(user2);

        string newUsername = "NewCrazyUser-NameThatTotallyWontBeInBogusDB123xD!!()ADN";

        var service = new UserService(db);

        user1 = await service.UpdateCurrentUserAsync(
            user1.Id,
            new UpdateUserRequestDTO
            {
                Username = newUsername
            });

        Assert.NotEqual(user1!.Id, user2!.Id);
        Assert.NotEqual(user1!.Username, user2!.Username);

    }

    [Fact]
    public async Task DeleteCurrentUser_UserExists_DeletesUser()
    {
        await using var db = CreateDbContext();

        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var schoolClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));

        // The admin is a non-citizen with the Admin role, the target is a citizen in a class of the same organization.
        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2,
            [
                new(Type: UserType.NonCitizen),
                new(Type: UserType.Citizen, ClassId: schoolClass.Id)
            ]);
        var admin = seededUsers[0].User;
        var citizen = seededUsers[1].User;

        await _employeeRoleSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id, NonCitizenId: admin.Id, EmployeeRole: RoleType.Admin));

        var service = new UserService(db);

        Assert.Equal(UserServiceResult.Succes, await service.DeleteCurrentUserAsync(admin.Id, citizen.Id));

        var deletedUser = await db.Users.SingleOrDefaultAsync(u => u.Id == citizen.Id);
        Assert.Null(deletedUser);
    }

    [Fact]
    public async Task DeleteCurrentUser_MultipleUsersExist_DeletesRequestedUser()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 3,
            [
                new(Type: UserType.NonCitizen),
                new(Type: UserType.NonCitizen),
                new(Type: UserType.NonCitizen)
            ]);
        var admin = seededUsers[0].User;
        var user1 = seededUsers[1].User;
        var user2 = seededUsers[2].User;

        var organization = await _organizationSeeder.SeedAsync(db, Seed);

        await _employeeRoleSeeder.SeedManyAsync(db, Seed, 3,
          [
              new(OrganizationId: organization.Id, NonCitizenId: admin.Id, EmployeeRole: RoleType.Admin),
              new(OrganizationId: organization.Id, NonCitizenId: user1.Id, EmployeeRole: RoleType.Employee),
              new(OrganizationId: organization.Id, NonCitizenId: user2.Id, EmployeeRole: RoleType.Employee),
          ]);

        var service = new UserService(db);

        // An admin can not delete itself, so the admin deletes another user in the organization.
        Assert.Equal(UserServiceResult.Succes, await service.DeleteCurrentUserAsync(admin.Id, user1.Id));

        Assert.Null(await db.Users.SingleOrDefaultAsync(u => u.Id == user1.Id));
        Assert.NotNull(await db.Users.SingleOrDefaultAsync(u => u.Id == user2.Id));
        Assert.NotNull(await db.Users.SingleOrDefaultAsync(u => u.Id == admin.Id));
    }

    [Fact]
    public async Task DeleteCurrentUser_UserDoesNotExist_ReturnsForbidden()
    {
        await using var db = CreateDbContext();

        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        var admin = seededUser.User;

        await _employeeRoleSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id, NonCitizenId: admin.Id, EmployeeRole: RoleType.Admin));

        int nonExistingId = admin.Id + 100;

        var service = new UserService(db);

        // A non-existing user belongs to no organization, so the admin check fails before the lookup
        Assert.Equal(UserServiceResult.Forbidden, await service.DeleteCurrentUserAsync(admin.Id, nonExistingId));
    }

    [Fact]
    public async Task GetCurrentUser_UserDoesNotExist_ReturnsNull()
    {
        await using var db = CreateDbContext();

        int id = 1;

        var service = new UserService(db);

        var user = await service.GetCurrentUserAsync(id);

        Assert.Null(user);
    }

    [Fact]
    public async Task GetCurrentUser_UserExists_ReturnsUser()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        var user = seededUser.User;

        var service = new UserService(db);

        var fetchedUser = await service.GetCurrentUserAsync(user.Id);

        Assert.Equal(fetchedUser!.Id, user.Id);
        Assert.Equal(fetchedUser!.FirstName, user.FirstName);
        Assert.Equal(fetchedUser!.LastName, user.LastName);
        Assert.Equal(fetchedUser!.UserName, user.Username);

    }

    [Fact]
    public async Task GetCurrentUser_MultipleUsersExist_ReturnsRequestedUser()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2);
        var user1 = seededUsers[0].User;
        var user2 = seededUsers[1].User;

        Assert.NotNull(user1);
        Assert.NotNull(user2);

        var service = new UserService(db);

        var fetchedUser = await service.GetCurrentUserAsync(user2.Id);

        Assert.NotNull(fetchedUser);
        Assert.Equal(user2.Id, fetchedUser.Id);
        Assert.NotEqual(user1.Id, fetchedUser.Id);
    }

    [Fact]
    public async Task UpdateUserPassword_UserDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        var user = seededUser.User;
        var password = seededUser.PlainPassword;

        Assert.NotNull(user);

        // create a non-exsting id
        int missingUserId = user.Id + 2;
        string newPassword = "HestePeter2*2=4";

        var service = new UserService(db);

        int result = await service.UpdateUserPasswordAsync(
            missingUserId,
            new UpdatePasswordRequestDTO
            {
                OldPassword = password,
                NewPassword = newPassword
            });

        Assert.Equal(0, result);

        var afterCallUser = await db.Users.SingleAsync(u => u.Id == user.Id);
        Assert.True(BCrypt.Net.BCrypt.Verify(password, afterCallUser.Password));
        Assert.False(BCrypt.Net.BCrypt.Verify(newPassword, afterCallUser.Password));
    }

    [Fact]
    public async Task UpdateUserPassword_PasswordIsWrong_ReturnsUnauthorized()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        var user = seededUser.User;

        Assert.NotNull(user);

        string password = seededUser.PlainPassword;
        string newPassword = "HestePeter2*2=4";
        var service = new UserService(db);

        int result = await service.UpdateUserPasswordAsync(
            user.Id,
            new UpdatePasswordRequestDTO
            {
                OldPassword = password + "incorrect-password",
                NewPassword = newPassword
            });

        Assert.Equal(1, result);

        
        var afterCallUser = await db.Users.SingleAsync(u => u.Id == user.Id);
        Assert.True(BCrypt.Net.BCrypt.Verify(password, afterCallUser.Password));
        Assert.False(BCrypt.Net.BCrypt.Verify(newPassword, afterCallUser.Password));
    }

    [Fact]
    public async Task UpdateUserPassword_PasswordIsCorrect_UpdatesPassword()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        var user = seededUser.User;
        var password = seededUser.PlainPassword;

        Assert.NotNull(user);

        string newPassword = "HestePeter2*2=4";
        var service = new UserService(db);

        int result = await service.UpdateUserPasswordAsync(
            user.Id,
            new UpdatePasswordRequestDTO
            {
                OldPassword = password,
                NewPassword = newPassword
            });

        Assert.Equal(2, result);

        user = await db.Users.FindAsync(user.Id);
        Assert.NotNull(user);

        Assert.True(BCrypt.Net.BCrypt.Verify(newPassword, user!.Password));
    }

    [Fact]
    public async Task UpdateUserPassword_MultipleUsersExist_UpdatesRequestedUser()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2);
        var user1 = seededUsers[0].User;
        var user2 = seededUsers[1].User;
        var password = seededUsers[0].PlainPassword;

        Assert.NotNull(user1);
        Assert.NotNull(user2);

        string newPassword = "HestePeter2*2=4";
        var service = new UserService(db);

        int result = await service.UpdateUserPasswordAsync(
            user1.Id,
            new UpdatePasswordRequestDTO
            {
                OldPassword = password,
                NewPassword = newPassword
            });

        Assert.Equal(2, result);


        Assert.False(BCrypt.Net.BCrypt.Verify(newPassword, user2!.Password));
    }

    [Fact]
    public async Task Login_CredentialsAreCorrect_ReturnsLoginResponse()
    {
        await using var db = CreateDbContext();

        var userInformation = await _userSeeder.SeedAsync(db, Seed);

        Assert.NotNull(userInformation.User);
        Assert.NotNull(userInformation.PlainPassword);

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = userInformation.User.Username,
                Password = userInformation.PlainPassword
            });

        Assert.NotNull(result);
        Assert.Equal(userInformation.User.FirstName, result.FirstName);
        Assert.Equal(userInformation.User.LastName, result.LastName);
        Assert.Equal(userInformation.User.Username, result.Username);
        Assert.NotEmpty(result.Jwt);
    }

    [Fact]
    public async Task Login_PasswordIsIncorrect_ReturnsNull()
    {
        await using var db = CreateDbContext();

        var userInformation = await _userSeeder.SeedAsync(db, Seed);

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = userInformation.User.Username,
                Password = userInformation.PlainPassword + "incorrect-password"
            });

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_UsernameIsIncorrect_ReturnsNull()
    {
        await using var db = CreateDbContext();

        var userInformation = await _userSeeder.SeedAsync(db, Seed);

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = userInformation.User.Username + "wrong-name",
                Password = userInformation.PlainPassword
            });

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_CredentialsAreCorrect_ReturnsValidJwt()
    {
        await using var db = CreateDbContext();

        var userInformation = await _userSeeder.SeedAsync(db, Seed);

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = userInformation.User.Username,
                Password = userInformation.PlainPassword
            });

        // Verify result contains a JWT.
        Assert.NotNull(result);
        Assert.NotEmpty(result.Jwt);

        // Validate JWT using environment variables.
        var tokenHandler = new JsonWebTokenHandler();

        var validationResult = await tokenHandler.ValidateTokenAsync(
            result.Jwt,
            TokenParameters.Get());

        Assert.True(
            validationResult.IsValid,
            validationResult.Exception?.ToString());
    }

    [Fact]
    public async Task UpdateUserEmailAsync_UpdatesEmail()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var user = (NonCitizen)seededUser.User;

        string newEmail = "new@test.dk";

        var service = new UserService(db);

        var result = await service.UpdateUserEmailAsync(
            user.Id,
            new UpdateUserEmailDTO
            {
                OldEmail = user.Email,
                NewEmail = newEmail,
                Password = seededUser.PlainPassword
            });

        Assert.Equal(UserServiceResult.Succes, result);

        var updatedUser = await db.Users.OfType<NonCitizen>().SingleAsync(u => u.Id == user.Id);
        Assert.Equal(newEmail, updatedUser.Email);
    }

    [Fact]
    public async Task UpdateUserEmailAsync_CitizenCannotHaveEmail()
    {
        await using var db = CreateDbContext();


        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var schoolClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
        var seededCitizen = await _userSeeder.SeedAsync(db, Seed, new(ClassId: schoolClass.Id));
        var citizen = Assert.IsType<Citizen>(seededCitizen.User);

        var service = new UserService(db);

        var result = await service.UpdateUserEmailAsync(
            citizen.Id,
            new UpdateUserEmailDTO
            {
                OldEmail = "old@test.dk",
                NewEmail = "new@test.dk",
                Password = "HestePeter2*2=4"
            });

        Assert.Equal(UserServiceResult.EmailNotAllowedForCitizen, result);
    }

    [Fact]
    public async Task UpdateUserEmailAsync_ReturnsNotFoundOnNonExistingUser()
    {
        await using var db = CreateDbContext();

        int id = 100;

        var service = new UserService(db);

        var result = await service.UpdateUserEmailAsync(
            id,
            new UpdateUserEmailDTO
            {
                OldEmail = "old@test.dk",
                NewEmail = "new@test.dk",
                Password = "HestePeter2*2=4"
            });

        Assert.Equal(UserServiceResult.NotFound, result);
    }

    [Fact]
    public async Task UpdateUserEmailAsync_DoesNothingOnWrongPassword()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var user = (NonCitizen)seededUser.User;
        string ogEmail = user.Email;

        var service = new UserService(db);

        var result = await service.UpdateUserEmailAsync(
            user.Id,
            new UpdateUserEmailDTO
            {
                OldEmail = ogEmail,
                NewEmail = "new@test.dk",
                Password = seededUser.PlainPassword + "incorrect-password"
            });

        Assert.Equal(UserServiceResult.WrongPassword, result);

        var afterCallUser = await db.Users.OfType<NonCitizen>().SingleAsync(u => u.Id == user.Id);
        Assert.Equal(ogEmail, afterCallUser.Email);
    }

    [Fact]
    public async Task UpdateUserEmailAsync_DoesNothingOnWrongOldEmail()
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed, new(Type: UserType.NonCitizen));
        var user = (NonCitizen)seededUser.User;
        string ogEmail = user.Email;

        var service = new UserService(db);

        var result = await service.UpdateUserEmailAsync(
            user.Id,
            new UpdateUserEmailDTO
            {
                OldEmail = "wrong" + ogEmail,
                NewEmail = "new@test.dk",
                Password = seededUser.PlainPassword
            });

        Assert.Equal(UserServiceResult.WrongOldEmail, result);

        var afterCallUser = await db.Users.OfType<NonCitizen>().SingleAsync(u => u.Id == user.Id);
        Assert.Equal(ogEmail, afterCallUser.Email);
    }

    [Fact]
    public async Task UpdateUserEmailAsync_DoesNothingWhenEmailIsTaken()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.NonCitizen)]);
        var user1 = (NonCitizen)seededUsers[0].User;
        var user2 = (NonCitizen)seededUsers[1].User;
        string ogEmail = user1.Email;

        var service = new UserService(db);

        var result = await service.UpdateUserEmailAsync(
            user1.Id,
            new UpdateUserEmailDTO
            {
                OldEmail = ogEmail,
                NewEmail = user2.Email, // already taken by user2
                Password = seededUsers[0].PlainPassword
            });

        Assert.Equal(UserServiceResult.EmailTaken, result);

        var afterCallUser = await db.Users.OfType<NonCitizen>().SingleAsync(u => u.Id == user1.Id);
        Assert.Equal(ogEmail, afterCallUser.Email);
    }

    [Fact]
    public async Task UpdateUserEmailAsync_UpdatesCorrectUser()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2, [new(Type: UserType.NonCitizen), new(Type: UserType.NonCitizen)]);
        var user1 = (NonCitizen)seededUsers[0].User;
        var user2 = (NonCitizen)seededUsers[1].User;
        string ogEmailUser2 = user2.Email;

        var service = new UserService(db);

        var result = await service.UpdateUserEmailAsync(
            user1.Id,
            new UpdateUserEmailDTO
            {
                OldEmail = user1.Email,
                NewEmail = "new@test.dk",
                Password = seededUsers[0].PlainPassword
            });

        Assert.Equal(UserServiceResult.Succes, result);

        var otherUser = await db.Users.OfType<NonCitizen>().SingleAsync(u => u.Id == user2.Id);
        Assert.Equal(ogEmailUser2, otherUser.Email);
    }
}