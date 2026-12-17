using System.Text;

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

        string updatedFirstName = $"{ogFirstname} updated";
        var service = new UserService(db);

        user = await service.UpdateCurrentUserAsync(
            user.Id,
            new UpdateUserRequestDTO
            {
                FirstName = updatedFirstName
            });

        Assert.Equal(originalUserId, user!.Id);
        Assert.Equal(updatedFirstName, user!.FirstName);
        Assert.NotEqual(ogFirstname, user.FirstName);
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

        string updatedFirstName = $"{ogFirstname} updated";
        string updatedLastName = $"{ogLastname} updated";
        string updatedUsername = $"{ogUsername}_updated";
        var service = new UserService(db);

        user = await service.UpdateCurrentUserAsync(
            user.Id,
            new UpdateUserRequestDTO
            {
                FirstName = updatedFirstName,
                LastName = updatedLastName,
                Username = updatedUsername,
            });

        Assert.Equal(originalUserId, user!.Id);
        Assert.Equal(updatedFirstName, user!.FirstName);
        Assert.Equal(updatedLastName, user!.LastName);
        Assert.Equal(updatedUsername, user!.Username);

    }

    [Fact]
    public async Task UpdateCurrentUser_MultipleUsersExist_UpdatesRequestedUser()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2);
        var user1 = seededUsers[0].User;
        var user2 = seededUsers[1].User;
        var originalUser2Username = user2.Username;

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

        Assert.Equal(newUsername, user1!.Username);
        Assert.NotEqual(user1.Id, user2!.Id);
        Assert.Equal(originalUser2Username, user2.Username);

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

        Assert.True(BCrypt.Net.BCrypt.Verify(newPassword, user1!.Password));
        Assert.False(BCrypt.Net.BCrypt.Verify(password, user1.Password));
        Assert.True(BCrypt.Net.BCrypt.Verify(seededUsers[1].PlainPassword, user2!.Password));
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

    // ---------- Danish letters (æøå) and emoji ---------- \\

    [Theory]
    [InlineData("Søren", "Kierkegård", "søren_kierkegård")]
    [InlineData("ÆØÅ", "æøå", "æøå_brugernavn")]
    [InlineData("Giraf 🦒", "Familie 👨‍👩‍👧‍👦", "giraf🦒")]
    [InlineData("Åse 👍🏽", "Ørsted ✨", "åse👍🏽ørsted")]
    public async Task UpdateCurrentUser_FieldsContainDanishLettersAndEmoji_StoresFieldsUnchanged(string firstName, string lastName, string username)
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        var service = new UserService(db);

        var updated = await service.UpdateCurrentUserAsync(
            seededUser.User.Id,
            new UpdateUserRequestDTO
            {
                FirstName = firstName,
                LastName = lastName,
                Username = username,
            });

        Assert.NotNull(updated);

        // Read the user again, so the assertions check what was saved and not only the tracked entity.
        db.ChangeTracker.Clear();
        var saved = await db.Users.SingleAsync(u => u.Id == seededUser.User.Id);

        Assert.Equal(firstName, saved.FirstName);
        Assert.Equal(lastName, saved.LastName);
        Assert.Equal(username, saved.Username);
    }

    [Fact]
    public async Task UpdateCurrentUser_UsernameWithDanishLettersAndEmojiIsTaken_KeepsOriginalUsername()
    {
        await using var db = CreateDbContext();

        var seededUsers = await _userSeeder.SeedManyAsync(db, Seed, 2);
        var user = seededUsers[0].User;
        var otherUser = seededUsers[1].User;
        string originalUsername = user.Username;

        otherUser.Username = "bjørn🐻";
        await db.SaveChangesAsync();

        var service = new UserService(db);

        var updated = await service.UpdateCurrentUserAsync(
            user.Id,
            new UpdateUserRequestDTO { Username = "bjørn🐻" });

        Assert.NotNull(updated);
        Assert.Equal(originalUsername, updated.Username);
    }

    [Theory]
    [InlineData("rødgrødmedfløde", "🦒🦒🦒🦒🦒🦒")]
    [InlineData("ÆØÅæøå123", "hemmeligt👨‍👩‍👧‍👦")]
    [InlineData("🔒🔑🔒🔑", "blåbærgrød!")]
    public async Task UpdateUserPassword_PasswordsContainDanishLettersAndEmoji_UpdatesPassword(string oldPassword, string newPassword)
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed, new(Password: oldPassword));
        var service = new UserService(db);

        int result = await service.UpdateUserPasswordAsync(
            seededUser.User.Id,
            new UpdatePasswordRequestDTO
            {
                OldPassword = oldPassword,
                NewPassword = newPassword
            });

        Assert.Equal(2, result);
        Assert.True(BCrypt.Net.BCrypt.Verify(newPassword, seededUser.User.Password));
        Assert.False(BCrypt.Net.BCrypt.Verify(oldPassword, seededUser.User.Password));
    }

    [Theory]
    [InlineData("søren", "kødpålæg123")]
    [InlineData("åse_ørsted", "ÆØÅæøå!#")]
    [InlineData("giraf🦒", "🦒🦒🦒🦒🦒🦒")]
    [InlineData("familie👨‍👩‍👧‍👦", "hemmeligt👨‍👩‍👧‍👦")]
    public async Task Login_CredentialsContainDanishLettersAndEmoji_ReturnsLoginResponse(string username, string password)
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed, new(Password: password));
        seededUser.User.Username = username;
        await db.SaveChangesAsync();

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = username,
                Password = password
            });

        Assert.NotNull(result);
        Assert.Equal(username, result.Username);
    }

    // Login lowercases the typed username, and "Æ", "Ø" and "Å" lowercase to "æ", "ø" and "å".
    [Theory]
    [InlineData("søren", "SØREN")]
    [InlineData("åse", "ÅSE")]
    [InlineData("æble", "ÆBLE")]
    [InlineData("bjørn🐻", "BJØRN🐻")]
    public async Task Login_UsernameIsTypedWithUppercaseDanishLetters_ReturnsLoginResponse(string storedUsername, string typedUsername)
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        seededUser.User.Username = storedUsername;
        await db.SaveChangesAsync();

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = typedUsername,
                Password = seededUser.PlainPassword
            });

        Assert.NotNull(result);
        Assert.Equal(storedUsername, result.Username);
    }

    // Documents current behaviour: usernames are compared without Unicode normalization.
    // "å" can be written as one character (U+00E5) or as "a" followed by a combining ring (U+0061 U+030A).
    // Both look the same, but the second form does not match a username saved in the first form.
    // If login starts normalizing usernames (string.Normalize), change this test to expect a login response.
    [Fact]
    public async Task Login_UsernameIsTypedWithDecomposedDanishLetter_ReturnsNull()
    {
        await using var db = CreateDbContext();

        const string composedUsername = "åse"; // "åse"
        const string decomposedUsername = "åse"; // "åse", written as "a" + combining ring above
        Assert.Equal(composedUsername, decomposedUsername.Normalize(NormalizationForm.FormC));

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        seededUser.User.Username = composedUsername;
        await db.SaveChangesAsync();

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = decomposedUsername,
                Password = seededUser.PlainPassword
            });

        Assert.Null(result);
    }

    // Documents a limitation of BCrypt: only the first 72 bytes of the UTF-8 encoded password are used.
    // An ASCII letter is 1 byte, but "æ", "ø" and "å" are 2 bytes and most emoji are 4 bytes.
    // So 36 Danish letters or 18 emoji fill all 72 bytes, and anything typed after them is ignored.
    // The password DTOs allow up to 255 UTF-16 characters, which can be far more than 72 bytes.
    [Theory]
    [InlineData("ø", 36)]
    [InlineData("🦒", 18)]
    public async Task Login_PasswordDiffersOnlyAfterFirst72Bytes_ReturnsLoginResponse(string character, int count)
    {
        await using var db = CreateDbContext();

        string sharedPrefix = string.Concat(Enumerable.Repeat(character, count));
        Assert.Equal(72, Encoding.UTF8.GetByteCount(sharedPrefix));

        var seededUser = await _userSeeder.SeedAsync(db, Seed, new(Password: sharedPrefix + "rigtig"));
        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = seededUser.User.Username,
                Password = sharedPrefix + "forkert"
            });

        Assert.NotNull(result);
    }

    [Theory]
    [InlineData("Åse Ærø Østergård")]
    [InlineData("Giraf 🦒")]
    [InlineData("👨‍👩‍👧‍👦")]
    public async Task Login_FirstNameContainsDanishLettersAndEmoji_JwtNameClaimMatchesFirstName(string firstName)
    {
        await using var db = CreateDbContext();

        var seededUser = await _userSeeder.SeedAsync(db, Seed);
        seededUser.User.FirstName = firstName;
        await db.SaveChangesAsync();

        var service = new UserService(db);

        LoginResponseDTO? result = await service.LoginAsync(
            new LoginRequestDTO
            {
                Username = seededUser.User.Username,
                Password = seededUser.PlainPassword
            });

        Assert.NotNull(result);
        Assert.Equal(firstName, result.FirstName);

        var tokenHandler = new JsonWebTokenHandler();

        var validationResult = await tokenHandler.ValidateTokenAsync(result.Jwt, TokenParameters.Get());
        Assert.True(validationResult.IsValid, validationResult.Exception?.ToString());

        var token = tokenHandler.ReadJsonWebToken(result.Jwt);
        Assert.Equal(firstName, token.GetPayloadValue<string>(JwtRegisteredClaimNames.Name));
    }
}