using Microsoft.AspNetCore.Http.HttpResults;
namespace giraf_core_v2.Tests.Services;

public class ImageServiceTest(ITestOutputHelper output) : TestBase(output)
{
    private readonly ImageSeeder _imageSeeder = new();
    private readonly UserSeeder _userSeeder = new();
    private readonly OrganizationSeeder _organizationSeeder = new();
    private readonly ClassSeeder _classSeeder = new();
    private readonly EmployeeRoleSeeder _employeeRoleSeeder = new();
    private readonly ClassEmployeeRoleSeeder _classEmployeeRoleSeeder = new();

    private static ClaimsPrincipal CreatePrincipal(int? userId, params RoleType[] roles)
    {
        var claims = new List<Claim>();
        if (userId.HasValue)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role.ToString())));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    [Fact]
    public async Task GetImagesAsync_SuperAdmin_ReturnsForbiddenProblem()
    {
        await using var db = CreateDbContext();

        var currentUser = CreatePrincipal(null, RoleType.SuperAdmin);
        var result = await new ImageService(db).GetImagesAsync(currentUser);

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.StatusCode);
        Assert.Equal("Super Admins cannot access images!", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task GetImagesAsync_Admin_ReturnsOrganizationImagesWithoutCitizenScope()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var seededAdmin = await _userSeeder.SeedAsync(
            db,
            Seed,
            new UserOptions(Type: UserType.NonCitizen));
        var admin = (NonCitizen)seededAdmin.User;

        db.EmployeeRoles.Add(new EmployeeRole
        {
            NonCitizenId = admin.Id,
            OrganizationId = organization.Id,
            Role = RoleType.Admin
        });

        var imagePath = Path.GetTempFileName();
        try
        {
            await File.WriteAllBytesAsync(imagePath, [4, 5, 6]);

            List<ImageOptions> imageOptions = [
                new(ClassId: null, CitizenId: null, OrganizationId: organization.Id, Path: imagePath),
                new(ClassId: null, CitizenId: 42, OrganizationId: organization.Id, Path: imagePath)
            ];

            var images = await _imageSeeder.SeedManyAsync(db, Seed, count: 2, imageOptions);

            images[0].TitleEn = "Included";
            await db.SaveChangesAsync();

            var currentUser = CreatePrincipal(admin.Id, RoleType.Admin);
            var result = await new ImageService(db).GetImagesAsync(currentUser);

            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;
            Assert.NotNull(response);
            var image = Assert.Single(response);
            Assert.Equal("Included", image.TitleEn);
            Assert.Equal(Convert.ToBase64String([4, 5, 6]), image.Base64File);
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesAsync_Employee_ReturnsAssignedClassAndGlobalImages()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);

        var assignedClass = await _classSeeder.SeedAsync(db, Seed, new ClassOptions(OrganizationId: organization.Id));
        var otherClass = await _classSeeder.SeedAsync(db, Seed + 1, new ClassOptions(OrganizationId: organization.Id));

        var seededEmployee = await _userSeeder.SeedAsync(db, Seed, new UserOptions(Type: UserType.NonCitizen));
        var employee = (NonCitizen)seededEmployee.User;

        var employeeRole = await _employeeRoleSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id, NonCitizenId: employee.Id, EmployeeRole: RoleType.Employee));
        await _classEmployeeRoleSeeder.SeedAsync(db, Seed, new(ClassId: assignedClass.Id, EmployeeRoleId: employeeRole.Id));

        var imagePath = Path.GetTempFileName();
        try
        {
            var images = await _imageSeeder.SeedManyAsync(db, Seed, 4,
            [
                new(ClassId: assignedClass.Id, OrganizationId: organization.Id, CitizenId: null, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: null, Path: imagePath),
                new(ClassId: otherClass.Id, OrganizationId: organization.Id, CitizenId: null, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: 1, Path: imagePath),
            ]);
            images[0].TitleEn = "Assigned class";
            images[1].TitleEn = "Global";
            images[2].TitleEn = "Other class";
            images[3].TitleEn = "Citizen";
            await db.SaveChangesAsync();

            var currentUser = CreatePrincipal(employee.Id, RoleType.Employee);
            var result = await new ImageService(db).GetImagesAsync(currentUser);

            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;
            Assert.NotNull(response);
            // Alphabetical order
            Assert.Equal(["Assigned class", "Global"], response.Select(image => image.TitleEn!).OrderBy(title => title).ToArray());
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesAsync_Guardian_ReturnsCitizensClassAndOrganizationImages()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var schoolClass = await _classSeeder.SeedAsync(db, Seed, new ClassOptions(OrganizationId: organization.Id));
        var citizen1 = await _userSeeder.SeedAsync(db, Seed, new UserOptions(Type: UserType.Citizen, ClassId: schoolClass.Id));
        var citizen2 = await _userSeeder.SeedAsync(db, Seed + 1, new UserOptions(Type: UserType.Citizen, ClassId: schoolClass.Id));
        var guardian = await _userSeeder.SeedAsync(db, Seed, new UserOptions(Type: UserType.NonCitizen));

        db.Guardianships.Add(new Guardianship
        {
            CitizenId = citizen1.User.Id,
            GuardianId = guardian.User.Id,
            GuardianType = GuardianType.Primary
        });

        db.Guardianships.Add(new Guardianship
        {
            CitizenId = citizen2.User.Id,
            GuardianId = guardian.User.Id,
            GuardianType = GuardianType.Primary
        });

        var imagePath = Path.GetTempFileName();
        try
        {
            var images = await _imageSeeder.SeedManyAsync(db, Seed, 5,
            [
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: citizen1.User.Id, Path: imagePath),
                new(ClassId: schoolClass.Id, OrganizationId: organization.Id, CitizenId: null, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: citizen1.User.Id + 100, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: citizen2.User.Id, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: null, Path: imagePath)
            ]);
            images[0].TitleEn = "Citizen1";
            images[1].TitleEn = "Class";
            images[2].TitleEn = "Other citizen";
            images[3].TitleEn = "Citizen2";
            images[4].TitleEn = "Organization";

            await db.SaveChangesAsync();

            var currentUser = CreatePrincipal(guardian.User.Id);
            var result = await new ImageService(db).GetImagesAsync(currentUser);

            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;
            Assert.NotNull(response);
            Assert.Equal(
                ["Citizen1", "Citizen2", "Class", "Organization"],
                response.Select(image => image.TitleEn!).OrderBy(title => title).ToArray());
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesAsync_Citizen_ReturnsCitizenClassAndOrganizationImages()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var schoolClass = await _classSeeder.SeedAsync(db, Seed, new ClassOptions(OrganizationId: organization.Id));
        var citizen = await _userSeeder.SeedAsync(db, Seed, new UserOptions(Type: UserType.Citizen, ClassId: schoolClass.Id));

        var imagePath = Path.GetTempFileName();
        try
        {
            var images = await _imageSeeder.SeedManyAsync(db, Seed, 4,
            [
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: citizen.User.Id, Path: imagePath),
                new(ClassId: schoolClass.Id, OrganizationId: organization.Id, CitizenId: null, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: citizen.User.Id + 100, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: null, Path: imagePath)
            ]);
            images[0].TitleEn = "Citizen1";
            images[1].TitleEn = "Class";
            images[2].TitleEn = "Other citizen";
            images[3].TitleEn = "Organization";

            await db.SaveChangesAsync();

            var currentUser = CreatePrincipal(citizen.User.Id);
            var result = await new ImageService(db).GetImagesAsync(currentUser);

            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;
            Assert.NotNull(response);
            Assert.Equal(
                ["Citizen1", "Class", "Organization"],
                response.Select(image => image.TitleEn!).OrderBy(title => title).ToArray());
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesAsync_MissingUserId_ReturnsUnauthorizedProblem()
    {
        await using var db = CreateDbContext();

        var result = await new ImageService(db).GetImagesAsync(CreatePrincipal(null));

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
        Assert.Equal("The authenticated user's ID is missing or invalid.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task GetImagesAsync_InvalidUserId_ReturnsUnauthorizedProblem()
    {
        await using var db = CreateDbContext();
        var currentUser = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-an-integer")],
            "test"));

        var result = await new ImageService(db).GetImagesAsync(currentUser);

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
        Assert.Equal("The authenticated user's ID is missing or invalid.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task GetImagesAsync_UserDoesNotExist_ReturnsNotFoundProblem()
    {
        await using var db = CreateDbContext();
        var currentUser = CreatePrincipal(Seed);

        var result = await new ImageService(db).GetImagesAsync(currentUser);

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.Equal($"No user account was found for the authenticated user ID: {Seed}.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task GetImageByTicketId_ImageExists_ReturnsImage()
    {
        await using var db = CreateDbContext();

        var imageBytes = new byte[] { 1, 2, 3, 4 };
        var imagePath = Path.GetTempFileName();
        const string ticketId = "existing-image";

        try
        {
            await File.WriteAllBytesAsync(imagePath, imageBytes);

            var image = await _imageSeeder.SeedAsync(
                db,
                Seed,
                new(ClassId: null, OrganizationId: 1, CitizenId: null, OriginApp: OriginApp.Foodplanner, Path: imagePath));
            image.TicketId = ticketId;
            image.TitleDa = "Dansk titel";
            image.TitleEn = "English title";
            await db.SaveChangesAsync();

            var service = new ImageService(db);

            var result = await service.GetImageByTicketIdAsync(
                ticketId,
                new ClaimsPrincipal(new ClaimsIdentity()));

            var response = Assert.IsType<Ok<ImageResponseDTO>>(result.Result).Value;
            Assert.NotNull(response);
            Assert.Equal(image.Id, response.ImageId);
            Assert.Equal(image.TitleDa, response.TitleDa);
            Assert.Equal(image.TitleEn, response.TitleEn);
            Assert.Equal(Convert.ToBase64String(imageBytes), response.Base64File);
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImageByTicketId_ImageDoesNotExist_ReturnsNotFound()
    {
        await using var db = CreateDbContext();
        var service = new ImageService(db);

        var result = await service.GetImageByTicketIdAsync(
            "missing-image",
            new ClaimsPrincipal(new ClaimsIdentity()));

        var notFound = Assert.IsType<NotFound<string>>(result.Result);
        Assert.Equal("Image could not be found based in ID: missing-image", notFound.Value);
    }

    [Fact]
    public async Task GetImageByTicketId_UserDoesNotHaveAccess_ReturnsForbidden()
    {
        await using var db = CreateDbContext();
        var seededCitizens = await _userSeeder.SeedManyAsync(
            db,
            Seed,
            2,
            [new(Type: UserType.Citizen), new(Type: UserType.Citizen)]);
        var requestingCitizen = seededCitizens[0].User;
        var imageOwner = seededCitizens[1].User;

        var inaccessibleImage = await _imageSeeder.SeedAsync(
            db,
            Seed,
            new(ClassId: null, OrganizationId: 1, CitizenId: imageOwner.Id, Path: "unused-image-file"));
        inaccessibleImage.TicketId = "inaccessible-image";
        await db.SaveChangesAsync();

        var currentUser = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, requestingCitizen.Id.ToString())],
            "test"));
        var service = new ImageService(db);

        var result = await service.GetImageByTicketIdAsync("inaccessible-image", currentUser);

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.StatusCode);
        Assert.Equal($"User ID: {requestingCitizen.Id} does not have access to this image!", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task GetImageByTicketId_NonCitizenHasGuardianshipAndClassRole_ReturnsRelatedImages()
    {
        await using var db = CreateDbContext();

        // Set up the organization and class the non-citizen will be assigned to.
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var schoolClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
        var seededNonCitizen = await _userSeeder.SeedAsync(
            db,
            Seed,
            new UserOptions(Type: UserType.NonCitizen)
        );
        var nonCitizen = (NonCitizen)seededNonCitizen.User;

        // Link the non-citizen to the class through EmployeeRole and ClassEmployeeRole.
        var employeeRole = new EmployeeRole
        {
            NonCitizenId = nonCitizen.Id,
            OrganizationId = organization.Id,
            Role = RoleType.Employee
        };
        db.EmployeeRoles.Add(employeeRole);
        await db.SaveChangesAsync();

        db.Set<ClassEmployeeRole>().Add(new ClassEmployeeRole
        {
            ClassId = schoolClass.Id,
            EmployeeRoleId = employeeRole.Id
        });

        // Also give the non-citizen guardianship over a citizen in the class.
        var guardianCitizen = await _userSeeder.SeedAsync(
            db,
            Seed,
            new UserOptions(ClassId: schoolClass.Id)
        );
        db.Guardianships.Add(new Guardianship
        {
            CitizenId = guardianCitizen.User.Id,
            GuardianId = nonCitizen.Id,
            GuardianType = GuardianType.Primary
        });

        // Use one temporary file for images with citizen, class, and organization scopes.
        var imagePath = Path.GetTempFileName();
        try
        {
            var images = await _imageSeeder.SeedManyAsync(db, Seed, 3,
            [
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: guardianCitizen.User.Id, Path: imagePath),
                new(ClassId: schoolClass.Id, OrganizationId: organization.Id, CitizenId: null, Path: imagePath),
                new(ClassId: null, OrganizationId: organization.Id, CitizenId: null, Path: imagePath)
            ]);
            images[0].TicketId = "guardian-citizen-image";
            images[1].TicketId = "assigned-class-image";
            images[2].TicketId = "assigned-organization-image";
            await db.SaveChangesAsync();

            // The request user's ID comes from the same claim used by image access checks.
            var currentUser = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, nonCitizen.Id.ToString())],
                "test"
            ));
            var service = new ImageService(db);

            // The user should be allowed through either the guardianship or class assignment.
            foreach (var ticketId in new[]
                     {
                         "guardian-citizen-image",
                         "assigned-class-image",
                         "assigned-organization-image"
                     })
            {
                var result = await service.GetImageByTicketIdAsync(ticketId, currentUser);
                Assert.IsType<Ok<ImageResponseDTO>>(result.Result);
            }
        }
        finally
        {
            // Remove the temporary file even if an assertion fails.
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesByCitizenIdAsync_returnsTheListOfImages()
    {
        await using var db = CreateDbContext();
        var citizen = await _userSeeder.SeedAsync(db, Seed);
        var imagePath = Path.GetTempFileName();
        List<ImageOptions> options = [
            new(ClassId: null, CitizenId: citizen.User.Id, Path: imagePath),
            new(ClassId: null, CitizenId: citizen.User.Id, Path: imagePath),
            new(ClassId: null, CitizenId: citizen.User.Id, Path: imagePath)
        ];
        var images = await _imageSeeder.SeedManyAsync(db, seed: Seed, count: 3, options);
        ClaimsPrincipal claim = CreatePrincipal(citizen.User.Id);
        try
        {
            var service = new ImageService(db);
            var result = await service.GetImagesByCitizenIdAsync(citizen.User.Id, claim);
            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;

            Assert.NotNull(response);
            Assert.Equal(3, response.Count);
            Assert.Equal(
                images.Select(x => x.Id).OrderBy(id => id),
                response.Select(i => i.ImageId).OrderBy(id => id)
            );
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesByCitizenId_CitizenDoesNotExist_ReturnsNull()
    {
        await using var db = CreateDbContext();
        var service = new ImageService(db);

        var result = await service.GetImagesByCitizenIdAsync(42, CreatePrincipal(42));

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
    }

    [Fact]
    public async Task GetImagesByCitizenId_MultipleCitizensExist_ReturnsRelatedImages()
    {
        await using var db = CreateDbContext();
        var citizens = await _userSeeder.SeedManyAsync(db, Seed, 2);
        var citizen1 = citizens[0];
        var citizen2 = citizens[1];
        var imagePath = Path.GetTempFileName();

        List<ImageOptions> opt1 = [
            new(ClassId: null, CitizenId: citizen1.User.Id, Path: imagePath),
            new(ClassId: null, CitizenId: citizen1.User.Id, Path: imagePath),
            new(ClassId: null, CitizenId: citizen1.User.Id, Path: imagePath)
        ];

        List<ImageOptions> opt2 = [
            new(ClassId: null, CitizenId: citizen2.User.Id, Path: imagePath),
            new(ClassId: null, CitizenId: citizen2.User.Id, Path: imagePath),
            new(ClassId: null, CitizenId: citizen2.User.Id, Path: imagePath)
        ];

        var seededImages = await _imageSeeder.SeedManyAsync(db, Seed, count: 3, opt1);
        var irrelevantImages = await _imageSeeder.SeedManyAsync(db, Seed, count: 3, opt2);

        try
        {
            var service = new ImageService(db);
            var result = await service.GetImagesByCitizenIdAsync(
                citizen1.User.Id,
                CreatePrincipal(citizen1.User.Id)
            );
            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;

            Assert.NotNull(response);
            Assert.Equal(3, response.Count);
            Assert.Equal(
                seededImages.Select(x => x.Id).OrderBy(id => id),
                response.Select(i => i.ImageId).OrderBy(id => id)
            );
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesByCitizenId_CitizenHasNoImages_ReturnsEmptyList()
    {
        await using var db = CreateDbContext();
        var citizen = await _userSeeder.SeedAsync(db, seed: Seed);
        var service = new ImageService(db);

        var result = await service.GetImagesByCitizenIdAsync(
            citizen.User.Id,
            CreatePrincipal(citizen.User.Id)
        );
        var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;

        Assert.NotNull(response);
        Assert.Empty(response);
    }

    [Fact]
    public async Task GetImagesByClassIdAsync_ClassFound_HasNoImages()
    {
        await using var db = CreateDbContext();
        var schoolClass = await _classSeeder.SeedAsync(db, seed: Seed);
        var citizen = await _userSeeder.SeedAsync(
            db,
            Seed,
            new UserOptions(ClassId: schoolClass.Id)
        );
        var service = new ImageService(db);

        var result = await service.GetImagesByClassIdAsync(
            schoolClass.Id,
            CreatePrincipal(citizen.User.Id)
        );
        var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;

        Assert.NotNull(response);
        Assert.Empty(response);
    }

    [Fact]
    public async Task GetImagesByClassIdAsync_returnsTheListOfImages()
    {
        await using var db = CreateDbContext();
        var schoolClass = await _classSeeder.SeedAsync(db, Seed);
        var citizen = await _userSeeder.SeedAsync(
            db,
            Seed,
            new UserOptions(ClassId: schoolClass.Id)
        );
        var imagePath = Path.GetTempFileName();
        List<ImageOptions> opt = [
            new(ClassId: schoolClass.Id, CitizenId: null, Path: imagePath),
            new(ClassId: schoolClass.Id, CitizenId: null, Path: imagePath),
            new(ClassId: schoolClass.Id, CitizenId: null, Path: imagePath)
        ];
        var images = await _imageSeeder.SeedManyAsync(db, seed: Seed, count: 3, opt);

        try
        {
            var service = new ImageService(db);
            var result = await service.GetImagesByClassIdAsync(
                schoolClass.Id,
                CreatePrincipal(citizen.User.Id)
            );
            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;

            Assert.NotNull(response);
            Assert.Equal(3, response.Count);
            Assert.Equal(
                images.Select(x => x.Id).OrderBy(id => id),
                response.Select(i => i.ImageId).OrderBy(id => id)
            );
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesByClassIdAsync_ClassNotFound_ReturnsNull()
    {
        await using var db = CreateDbContext();
        var service = new ImageService(db);

        var result = await service.GetImagesByClassIdAsync(42, CreatePrincipal(42));

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
    }

    [Fact]
    public async Task GetImagesByClassIdAsync_ReturnsOnlyImagesRelatedToClass()
    {
        await using var db = CreateDbContext();
        var classes = await _classSeeder.SeedManyAsync(db, Seed, 2);
        var class1 = classes[0];
        var class2 = classes[1];
        var citizen = await _userSeeder.SeedAsync(
            db,
            Seed,
            new UserOptions(ClassId: class1.Id)
        );
        var imagePath = Path.GetTempFileName();

        List<ImageOptions> opt1 = [
            new(ClassId: class1.Id, CitizenId: null, Path: imagePath),
            new(ClassId: class1.Id, CitizenId: null, Path: imagePath),
            new(ClassId: class1.Id, CitizenId: null, Path: imagePath)
        ];

        List<ImageOptions> opt2 = [
            new(ClassId: class2.Id, CitizenId: null, Path: imagePath),
            new(ClassId: class2.Id, CitizenId: null, Path: imagePath),
            new(ClassId: class2.Id, CitizenId: null, Path: imagePath)
        ];

        var seededImages = await _imageSeeder.SeedManyAsync(db, Seed, count: 3, opt1);
        var irrelevantImages = await _imageSeeder.SeedManyAsync(db, Seed, count: 3, opt2);

        try
        {
            var service = new ImageService(db);
            var result = await service.GetImagesByClassIdAsync(
                class1.Id,
                CreatePrincipal(citizen.User.Id)
            );
            var response = Assert.IsType<Ok<List<ImageResponseDTO>>>(result.Result).Value;

            Assert.NotNull(response);
            Assert.Equal(3, response.Count);
            Assert.Equal(
                seededImages.Select(x => x.Id).OrderBy(id => id),
                response.Select(i => i.ImageId).OrderBy(id => id)
            );
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesByOrganizationIdAsync_OrganizationFound_HasNoImages()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, seed: Seed);
        var service = new ImageService(db);

        var result = await service.GetImagesByOrganizationIdAsync(organization.Id);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetImagesByOrganizationIdAsync_returnsTheListOfImages()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var imagePath = Path.GetTempFileName();
        List<ImageOptions> opt = [
            new(ClassId: null, CitizenId: null, OrganizationId: organization.Id, Path: imagePath),
            new(ClassId: null, CitizenId: null, OrganizationId: organization.Id, Path: imagePath),
            new(ClassId: null, CitizenId: null, OrganizationId: organization.Id, Path: imagePath)
        ];
        var images = await _imageSeeder.SeedManyAsync(db, seed: Seed, count: 3, opt);

        try
        {
            var service = new ImageService(db);
            var result = await service.GetImagesByOrganizationIdAsync(organization.Id);

            Assert.NotNull(result);
            Assert.Equal(3, result!.Count);
            Assert.Equal(
                images.Select(x => x.Id).OrderBy(id => id),
                result.Select(i => i.ImageId).OrderBy(id => id)
            );
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task GetImagesByOrganizationIdAsync_OrganizationNotFound_ReturnsNull()
    {
        await using var db = CreateDbContext();
        var service = new ImageService(db);

        var result = await service.GetImagesByOrganizationIdAsync(42);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetImagesByOrganizationIdAsync_ReturnsOnlyImagesRelatedToOrganization()
    {
        await using var db = CreateDbContext();
        var organizations = await _organizationSeeder.SeedManyAsync(db, Seed, 2);
        var organization1 = organizations[0];
        var organization2 = organizations[1];
        var imagePath = Path.GetTempFileName();

        List<ImageOptions> opt1 = [
            new(ClassId: null, CitizenId: null, OrganizationId: organization1.Id, Path: imagePath),
            new(ClassId: null, CitizenId: null, OrganizationId: organization1.Id, Path: imagePath),
            new(ClassId: null, CitizenId: null, OrganizationId: organization1.Id, Path: imagePath)
        ];

        List<ImageOptions> opt2 = [
            new(ClassId: null, CitizenId: null, OrganizationId: organization2.Id, Path: imagePath),
            new(ClassId: null, CitizenId: null, OrganizationId: organization2.Id, Path: imagePath),
            new(ClassId: null, CitizenId: null, OrganizationId: organization2.Id, Path: imagePath)
        ];

        var seededImages = await _imageSeeder.SeedManyAsync(db, Seed, count: 3, opt1);
        var irrelevantImages = await _imageSeeder.SeedManyAsync(db, Seed, count: 3, opt2);

        try
        {
            var service = new ImageService(db);
            var result = await service.GetImagesByOrganizationIdAsync(organization1.Id);

            Assert.NotNull(result);
            Assert.Equal(3, result!.Count);
            Assert.Equal(
                seededImages.Select(x => x.Id).OrderBy(id => id),
                result.Select(i => i.ImageId).OrderBy(id => id)
            );
        }
        finally
        {
            File.Delete(imagePath);
        }
    }


    [Fact]
    public async Task DeleteImage_ImageExists_DeletesImage()
    {
        await using var db = CreateDbContext();

        var image = await _imageSeeder.SeedAsync(
            db,
            Seed,
            new ImageOptions(OriginApp: OriginApp.Foodplanner)
        );
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        try
        {
            image.Path = Path.Combine(dir, Path.GetFileName(image.Path));
            await db.SaveChangesAsync();
            File.WriteAllBytes(image.Path, []);
            var service = new ImageService(db);

            Assert.Equal(
                ImageDeleteResult.Deleted,
                await service.DeleteImageAsync(image.Id, CreatePrincipal(null, RoleType.SuperAdmin))
            );
            Assert.Null(await db.Images.SingleOrDefaultAsync(i => i.Id == image.Id));
            Assert.False(File.Exists(image.Path));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteImage_MultipleImagesExist_DeletesRequestedImage()
    {
        await using var db = CreateDbContext();

        var images = await _imageSeeder.SeedManyAsync(db, Seed, 2);
        var image1 = images[0];
        var image2 = images[1];

        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);

        try
        {
            image1.Path = Path.Combine(dir, Path.GetFileName(image1.Path));  // Makes the paths more controlled (Only the filename from seeder in our own folder)
            image2.Path = Path.Combine(dir, Path.GetFileName(image2.Path));
            await db.SaveChangesAsync();

            File.WriteAllBytes(image1.Path, []); // // opens and close the file
            File.WriteAllBytes(image2.Path, []);

            var service = new ImageService(db);

            Assert.Equal(
                ImageDeleteResult.Deleted,
                await service.DeleteImageAsync(image1.Id, CreatePrincipal(null, RoleType.SuperAdmin))
            );

            Assert.Null(await db.Images.SingleOrDefaultAsync(i => i.Id == image1.Id));
            Assert.False(File.Exists(image1.Path));

            Assert.NotNull(await db.Images.SingleOrDefaultAsync(i => i.Id == image2.Id));
            Assert.True(File.Exists(image2.Path));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteImage_ImageDoesNotExist_ReturnsFalse()
    {
        await using var db = CreateDbContext();
        var service = new ImageService(db);
        var nonExistingImageId = 9999;

        var result = await service.DeleteImageAsync(
            nonExistingImageId,
            CreatePrincipal(null, RoleType.SuperAdmin)
        );

        Assert.Equal(ImageDeleteResult.NotFound, result);
    }

    [Fact]
    public async Task DeleteImage_AdminCanOnlyDeleteNonFoodplannerImagesInTheirOrganization()
    {
        await using var db = CreateDbContext();
        var organizations = await _organizationSeeder.SeedManyAsync(db, Seed, 2);
        var adminSeed = await _userSeeder.SeedAsync(
            db,
            Seed,
            new UserOptions(Type: UserType.NonCitizen)
        );
        var admin = (NonCitizen)adminSeed.User;
        db.EmployeeRoles.Add(new EmployeeRole
        {
            NonCitizenId = admin.Id,
            OrganizationId = organizations[0].Id,
            Role = RoleType.Admin
        });
        await db.SaveChangesAsync();

        var images = await _imageSeeder.SeedManyAsync(db, Seed, 3,
        [
            new(OrganizationId: organizations[0].Id, ClassId: null, CitizenId: null),
            new(OrganizationId: organizations[1].Id, ClassId: null, CitizenId: null),
            new(OrganizationId: organizations[0].Id, ClassId: null, CitizenId: null, OriginApp: OriginApp.Foodplanner)
        ]);
        var service = new ImageService(db);
        var currentUser = CreatePrincipal(admin.Id, RoleType.Admin);

        Assert.Equal(
            ImageDeleteResult.Deleted,
            await service.DeleteImageAsync(images[0].Id, currentUser)
        );
        Assert.Equal(
            ImageDeleteResult.Forbidden,
            await service.DeleteImageAsync(images[1].Id, currentUser)
        );
        Assert.Equal(
            ImageDeleteResult.Forbidden,
            await service.DeleteImageAsync(images[2].Id, currentUser)
        );

        Assert.Null(await db.Images.FindAsync(images[0].Id));
        Assert.NotNull(await db.Images.FindAsync(images[1].Id));
        Assert.NotNull(await db.Images.FindAsync(images[2].Id));
    }


    [Fact]
    public async Task CreateImages_OrganizationIdIsSet_CreatesImage()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: organization.Id, ClassId: null, CitizenId: null));
        var service = new ImageService(db);
        var created = await service.CreateImageAsync(request);
        string? createdPath = null;
        try
        {
            Assert.NotNull(created);
            Assert.Equal(request.TitleEn, created!.TitleEn);
            Assert.Equal(request.OrganizationId, created.OrganizationId);
            Assert.Equal(request.CitizenId, created.CitizenId);
            Assert.Equal(request.ClassId, created.ClassId);
            Assert.NotEmpty(created.Base64File);
            var stored = await db.Images.SingleOrDefaultAsync(i => i.Id == created.ImageId);
            Assert.NotNull(stored);
            createdPath = stored!.Path;
            Assert.Equal(Path.GetExtension(request.FileName), Path.GetExtension(stored.Path));
            Assert.True(File.Exists(stored.Path));
        }
        finally
        {
            if (createdPath is not null && File.Exists(createdPath))
            {
                File.Delete(createdPath);
            }
        }
    }

    [Fact]
    public async Task CreateGeneratedImages_TicketIdIsSet_ReturnsCreatedImageResponse()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: organization.Id, ClassId: null, CitizenId: null));
        var generatedRequest = new PostGeneratedImageRequestDTO
        {
            TitleEn = request.TitleEn,
            TitleDa = request.TitleDa,
            FileData = request.FileData,
            FileName = request.FileName,
            OriginApp = request.OriginApp,
            OrganizationId = request.OrganizationId,
            CitizenId = request.CitizenId,
            ClassId = request.ClassId,
            TicketId = "generated-image-ticket"
        };
        var service = new ImageService(db);
        var created = await service.CreateGeneratedImagesAsync(generatedRequest);
        string? createdPath = null;

        try
        {
            Assert.NotNull(created);
            Assert.Equal(generatedRequest.TitleEn, created!.TitleEn);
            Assert.Equal(organization.Id, created.OrganizationId);
            Assert.NotEmpty(created.Base64File);

            var stored = await db.Images.SingleAsync(i => i.Id == created.ImageId);
            createdPath = stored.Path;
            Assert.Equal(generatedRequest.TicketId, stored.TicketId);
        }
        finally
        {
            if (createdPath is not null && File.Exists(createdPath))
            {
                File.Delete(createdPath);
            }
        }
    }

    [Fact]
    public async Task CreateImages_OrganizationIdIsSet_StoresRequestedImage()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: organization.Id, ClassId: null, CitizenId: null));
        var service = new ImageService(db);
        var created = await service.CreateImageAsync(request);
        string? createdPath = null;
        try
        {
            Assert.NotNull(created);
            var allImages = await db.Images.ToListAsync();
            var stored = Assert.Single(allImages);
            Assert.Equal(created!.ImageId, stored.Id);
            Assert.Equal(request.TitleEn, stored.TitleEn);
            Assert.Equal(request.OrganizationId, stored.OrganizationId);
            Assert.Equal(request.CitizenId, stored.CitizenId);
            Assert.Equal(request.ClassId, stored.ClassId);

            createdPath = stored.Path;
            Assert.True(File.Exists(stored.Path));
        }
        finally
        {
            if (createdPath is not null && File.Exists(createdPath))
            {
                File.Delete(createdPath);
            }
        }
    }


    [Fact]
    public async Task CreateImages_CitizenIdIsSet_UsesCitizenOrganization()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var schoolClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
        var citizen = await _userSeeder.SeedAsync(db, Seed, new(ClassId: schoolClass.Id));
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: null, ClassId: null, CitizenId: citizen.User.Id));

        var service = new ImageService(db);
        var created = await service.CreateImageAsync(request);
        string? createdPath = null;
        try
        {
            Assert.NotNull(created);
            Assert.Equal(request.TitleEn, created!.TitleEn);
            Assert.Equal(citizen.User.Id, created.CitizenId);
            Assert.Null(created.ClassId);
            Assert.Equal(organization.Id, created.OrganizationId);

            var stored = await db.Images.SingleOrDefaultAsync(i => i.Id == created.ImageId);
            Assert.NotNull(stored);
            createdPath = stored!.Path;
            Assert.Equal(Path.GetExtension(request.FileName), Path.GetExtension(stored.Path));
            Assert.True(File.Exists(stored.Path));
            Assert.Null(stored.ClassId);
            Assert.Equal(citizen.User.Id, stored.CitizenId);
            Assert.Equal(schoolClass.OrganizationId, stored.OrganizationId);
        }
        finally
        {
            if (createdPath is not null && File.Exists(createdPath))
            {
                File.Delete(createdPath);
            }
        }
    }

    [Fact]
    public async Task FindOrganizationAsync_PicksOrganizationOfRequestedCitizen_WhenSeveralCitizensExist()
    {
        await using var db = CreateDbContext();

        // Two citizens, each in their own class and organization
        var organizations = await _organizationSeeder.SeedManyAsync(db, Seed, 2);
        var classes = await _classSeeder.SeedManyAsync(db, Seed, 2,
        [
            new(OrganizationId: organizations[0].Id),
                new(OrganizationId: organizations[1].Id),
            ]);
        var citizens = await _userSeeder.SeedManyAsync(db, Seed, 2,
        [
            new(ClassId: classes[0].Id),
                new(ClassId: classes[1].Id),
            ]);

        // The image belongs to the second citizen, so "the first citizen in the table" would be wrong
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: null, ClassId: null, CitizenId: citizens[1].User.Id));

        var service = new ImageService(db);
        var created = await service.CreateImageAsync(request);
        string? createdPath = null;
        try
        {
            Assert.NotNull(created);
            Assert.Equal(citizens[1].User.Id, created!.CitizenId);
            Assert.Equal(organizations[1].Id, created.OrganizationId);
            Assert.NotEqual(organizations[0].Id, created.OrganizationId);
            createdPath = (await db.Images.SingleAsync(i => i.Id == created.ImageId)).Path;
        }
        finally
        {
            if (createdPath is not null && File.Exists(createdPath))
            {
                File.Delete(createdPath);
            }
        }
    }

    [Fact]
    public async Task CreateImages_ClassIdIsSet_CreatesImage()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var schoolClass = await _classSeeder.SeedAsync(db, Seed, new(OrganizationId: organization.Id));
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: null, CitizenId: null, ClassId: schoolClass.Id));

        var service = new ImageService(db);
        var created = await service.CreateImageAsync(request);
        string? createdPath = null;
        try
        {
            Assert.NotNull(created);
            Assert.Equal(request.TitleEn, created!.TitleEn);
            Assert.Null(created.CitizenId);
            Assert.Equal(schoolClass.Id, created.ClassId);
            Assert.Equal(organization.Id, created.OrganizationId);

            var stored = await db.Images.SingleOrDefaultAsync(i => i.Id == created.ImageId);
            Assert.NotNull(stored);
            createdPath = stored!.Path;
            Assert.Equal(Path.GetExtension(request.FileName), Path.GetExtension(stored.Path));
            Assert.True(File.Exists(stored.Path));
            Assert.Equal(schoolClass.Id, stored.ClassId);
            Assert.Null(stored.CitizenId);
            Assert.Equal(organization.Id, stored.OrganizationId);
        }
        finally
        {
            if (createdPath is not null && File.Exists(createdPath))
            {
                File.Delete(createdPath);
            }
        }
    }

    [Fact]
    public async Task CreateImages_ImageIsCreated_CanBeReadAndDeleted()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: organization.Id, ClassId: null, CitizenId: null));
        var service = new ImageService(db);
        string? path = null;

        try
        {
            // POST
            var created = await service.CreateImageAsync(request);

            Assert.NotNull(created);
            path = (await db.Images.SingleAsync(i => i.Id == created.ImageId)).Path;
            Assert.True(File.Exists(path));

            db.ChangeTracker.Clear();

            // GET by OrganizationId
            var fetched = await service.GetImagesByOrganizationIdAsync(organization.Id);

            Assert.NotNull(fetched);
            Assert.Equal(created.ImageId, fetched[0].ImageId); // since the DB is in memory we know it is the first
            Assert.Equal(request.TitleEn, fetched[0].TitleEn);
            Assert.Equal(request.TitleDa, fetched[0].TitleDa);
            db.ChangeTracker.Clear();

            // DELETE
            Assert.Equal(
                ImageDeleteResult.Deleted,
                await service.DeleteImageAsync(created.ImageId, CreatePrincipal(null, RoleType.SuperAdmin))
            );

            db.ChangeTracker.Clear();

            // GET after DELETE
            var imagesAfterDelete = await service.GetImagesByOrganizationIdAsync(organization.Id);

            Assert.NotNull(imagesAfterDelete);
            Assert.Empty(imagesAfterDelete);
            Assert.Empty(await db.Images.ToListAsync());
            Assert.False(File.Exists(path));
        }
        finally
        {
            if (path is not null && File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    // ---------- Danish letters (æøå) and emoji ---------- \\

    [Fact]
    public async Task CreateImages_TitlesAndFileNameContainDanishLettersAndEmoji_StoresTitlesAndAsciiFileName()
    {
        await using var db = CreateDbContext();
        var organization = await _organizationSeeder.SeedAsync(db, Seed);
        var request = _imageSeeder.CreateRequestBody(Seed, new(OrganizationId: organization.Id, ClassId: null, CitizenId: null));
        request.TitleDa = "Rødgrød med fløde 🍓";
        request.TitleEn = "Red berry pudding with cream 🍓";
        request.FileName = "rødgrød med fløde 🍓.png";
        var service = new ImageService(db);
        var created = await service.CreateImageAsync(request);
        string? createdPath = null;

        try
        {
            Assert.NotNull(created);
            Assert.Equal(request.TitleDa, created.TitleDa);
            Assert.Equal(request.TitleEn, created.TitleEn);

            var stored = await db.Images.SingleAsync(i => i.Id == created.ImageId);
            createdPath = stored.Path;
            Assert.Equal(request.TitleDa, stored.TitleDa);
            Assert.Equal(request.TitleEn, stored.TitleEn);

            // The file is saved under a new GUID, so only the extension is taken from the uploaded file name.
            Assert.Equal(".png", Path.GetExtension(stored.Path));
            Assert.True(Path.GetFileName(stored.Path).All(char.IsAscii));
            Assert.True(File.Exists(stored.Path));
        }
        finally
        {
            if (createdPath is not null && File.Exists(createdPath))
            {
                File.Delete(createdPath);
            }
        }
    }
}