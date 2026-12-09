using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace giraf_core_v2.Services;

public enum ImageDeleteResult
{
    Deleted,
    NotFound,
    Forbidden
}

public class ImageService(AppDbContext db)
{
    private readonly AppDbContext _db = db;

    private static List<ImageResponseDTO> ConvertImagesToResponseDTOs(List<Image> images)
    {
        List<ImageResponseDTO> imagesDTO = [];
        foreach (Image image in images)
        {
            imagesDTO.Add(new ImageResponseDTO
            {
                ImageId = image.Id,
                TitleDa = image.TitleDa,
                TitleEn = image.TitleEn,
                Base64File = Convert.ToBase64String(File.ReadAllBytes(image.Path))
            });
        }

        return imagesDTO;
    }

    private static ImageResponseDTO ConvertImageToResponseDTO(Image image)
    {
        return new ImageResponseDTO
        {
            ImageId = image.Id,
            TitleDa = image.TitleDa,
            TitleEn = image.TitleEn,
            Base64File = Convert.ToBase64String(File.ReadAllBytes(image.Path))
        };
    }

    public async Task<Results<Ok<List<ImageResponseDTO>>, ProblemHttpResult>> GetImagesAsync(ClaimsPrincipal currentUser)
    {
        List<Image> images;
        var userId = 0;

        if (!JwtConverter.IsInRole(currentUser, RoleType.SuperAdmin))
        {
            var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out userId))
            {
                return TypedResults.Problem(
                    detail: "The authenticated user's ID is missing or invalid.",
                    title: "Invalid user identity",
                    statusCode: StatusCodes.Status401Unauthorized
                );
            }

            if (!await _db.Users.AnyAsync(u => u.Id == userId))
            {
                return TypedResults.Problem(
                    detail: $"No user account was found for the authenticated user ID: {userId}.",
                    title: "User account not found",
                    statusCode: StatusCodes.Status404NotFound
                );
            }
        }

        if (JwtConverter.IsInRole(currentUser, RoleType.SuperAdmin))
        {
            images = await _db.Images
                .AsNoTracking()
                .Where(i => i.CitizenId == null) // Admins only have access to iamges that are not created by a citizen
                .ToListAsync();
        }
        else if (JwtConverter.IsInRole(currentUser, RoleType.Admin))
        {
            images = await _db.EmployeeRoles
                .AsNoTracking()
                .Where(er => er.NonCitizenId == userId
                    && er.Role == RoleType.Admin
                    && er.Organization != null)
                .SelectMany(er => er.Organization!.Images) // gets images in the organization where Admin is admin
                .Where(i => i.CitizenId == null) // Admins only have access to iamges that are not created by a citizen
                .ToListAsync();
        }
        else if (JwtConverter.IsInRole(currentUser, RoleType.Employee))
        {
            images = await _db.EmployeeRoles
                .AsNoTracking()
                .Where(er => er.NonCitizenId == userId
                    && er.Role == RoleType.Employee
                    && er.Organization != null)
                .SelectMany(er => er.Organization!.Images
                    .Where(i => er.ClassRoles.Any(cr => cr.ClassId == i.ClassId)
                            || (i.ClassId == null && i.CitizenId == null))) // If both are not set it means that is a picture relevant for all of Giraf
                .ToListAsync();
        }
        else
        {
            List<int> citizenIds = [userId];

            if (!await _db.Citizens.AnyAsync(c => c.Id == userId))
            {
                citizenIds = await _db.Guardianships // A guardian possibly have multiple citizens
                                .Where(g => g.GuardianId == userId)
                                .Select(g => g.CitizenId)
                                .ToListAsync();
            }

            images = await _db.Citizens
                .AsNoTracking()
                .Where(c => citizenIds.Contains(c.Id)
                        && c.Class != null
                        && c.Class.Organization != null)
                // all images with with a Class or citizen specified also points to the organization that the citizen/class is in
                .SelectMany(c => c.Class!.Organization!.Images
                    .Where(i => (i.CitizenId.HasValue && citizenIds.Contains(i.CitizenId.Value))
                        || i.ClassId == c.ClassId
                        || (i.CitizenId == null && i.ClassId == null)))
                .Distinct()
                .ToListAsync();
        }

        return TypedResults.Ok(ConvertImagesToResponseDTOs(images));
    }

    public async Task<Results<Ok<ImageResponseDTO>, NotFound<string>, ProblemHttpResult>> GetImageByTicketIdAsync(string ticketId, ClaimsPrincipal currentUser)
    {
        var image = await _db.Images.FirstOrDefaultAsync(i => i.TicketId == ticketId);

        if (image == null)
            return TypedResults.NotFound($"Image could not be found based in ID: {ticketId}");

        var accessResult = await CheckImageAccess(currentUser, image);

        return accessResult.Result is ProblemHttpResult problem ? problem : TypedResults.Ok(ConvertImageToResponseDTO(image));
    }

    public async Task<Results<Ok<List<ImageResponseDTO>>, ProblemHttpResult>> GetImagesByCitizenIdAsync(int citizenId, ClaimsPrincipal currentUser)
    {
        bool citizenExists = await _db.Citizens.AnyAsync(c => c.Id == citizenId);

        if (!citizenExists) return TypedResults.Problem(
            detail: $"Citizen ID: {citizenId} does not exist in the database!",
            statusCode: StatusCodes.Status404NotFound
        );

        int userId = JwtConverter.ConvertClaimToUserId(currentUser);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null) return TypedResults.Problem(
            detail: $"Signed in user is not in the database! User ID: {userId}",
            statusCode: StatusCodes.Status404NotFound
        ); ;

        List<Image> images = [];

        if (user is Citizen citizen)
        {
            images = await _db.Images.AsNoTracking()
                                             .Where(i => i.CitizenId == citizenId)
                                             .ToListAsync();

        }
        else if (user is NonCitizen nonCitizen)
        {
            List<int> accessibleCitizenIds = await _db.Guardianships.AsNoTracking()
                                                                    .Where(g => g.GuardianId == nonCitizen.Id)
                                                                    .Select(g => g.CitizenId)
                                                                    .ToListAsync();

            if (accessibleCitizenIds.Count == 0) return TypedResults.Problem(
                detail: $"Signed in user is not in any guardianships! User ID: {userId}",
                statusCode: StatusCodes.Status404NotFound
            );

            // include all images where citizen id is not null and it matches.
            images = await _db.Images
                .AsNoTracking()
                .Where(i => i.CitizenId.HasValue && accessibleCitizenIds.Contains(i.CitizenId.Value))
                .ToListAsync();
        }
        else
        {
            return TypedResults.Problem(
                detail: "User not a valid subclass of 'User' in the database!",
                statusCode: StatusCodes.Status500InternalServerError
            );
        }

        return TypedResults.Ok(ConvertImagesToResponseDTOs(images));
    }

    public async Task<Results<Ok<List<ImageResponseDTO>>, ProblemHttpResult>> GetImagesByClassIdAsync(int classId, ClaimsPrincipal currentUser)
    {
        bool classExists = await _db.Classes.AnyAsync(c => c.Id == classId);

        if (!classExists) return TypedResults.Problem(
            detail: $"Class ID: {classId} does not exist in the database!",
            statusCode: StatusCodes.Status404NotFound
        );

        int userId = JwtConverter.ConvertClaimToUserId(currentUser);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);

        if (user is null) return TypedResults.Problem(
            detail: $"User ID: {userId} does not exist in the database!",
            statusCode: StatusCodes.Status404NotFound
        );

        List<Image> images = [];

        if (user is Citizen citizen)
        {
            if (citizen.ClassId != classId) return TypedResults.Problem(
                detail: $"User ID: {userId} is not in the supplied class. Class ID: {classId}!",
                statusCode: StatusCodes.Status403Forbidden
            ); ;

            images = await _db.Images.AsNoTracking().Where(i => i.ClassId == classId).ToListAsync();
        }
        else if (user is NonCitizen nonCitizen)
        {
            var nonCitizenDetails = await LoadNonCitizenAccessDetailsAsync(nonCitizen);
            if (nonCitizenDetails is null) return TypedResults.Problem(
                detail: $"User ID: {userId} is not in any guardianship nor employee role!",
                statusCode: StatusCodes.Status404NotFound
            );

            bool hasAccess = nonCitizenDetails.Guardianships.Any(g => g.Citizen?.ClassId == classId)
                            || nonCitizenDetails.EmployeeRoles.SelectMany(r => r.ClassRoles).Any(cr => cr.ClassId == classId);

            if (!hasAccess) return TypedResults.Problem(
                detail: $"User ID: {userId} does not have access to requested class' images! Class ID: {classId}",
                statusCode: StatusCodes.Status403Forbidden
            );

            images = await _db.Images.AsNoTracking().Where(i => i.ClassId == classId).ToListAsync();
        }
        else
        {
            return TypedResults.Problem(
                detail: "User not a valid subclass of 'User' in the database!",
                statusCode: StatusCodes.Status500InternalServerError
            );
        }


        return TypedResults.Ok(ConvertImagesToResponseDTOs(images));
    }

    public async Task<List<ImageResponseDTO>?> GetImagesByOrganizationIdAsync(int organizationId)
    {
        var organizationExists = await _db.Organizations.AnyAsync(o => o.Id == organizationId);
        if (!organizationExists) return null;

        List<Image> images = await _db.Images.AsNoTracking()
                                             .Where(i => i.CitizenId == null && i.OrganizationId == organizationId)
                                             .ToListAsync();

        return ConvertImagesToResponseDTOs(images);
    }

    public async Task<ImageDeleteResult> DeleteImageAsync(int imageId, ClaimsPrincipal currentUser)
    {
        var removedImage = await _db.Images.FindAsync(imageId);
        if (removedImage is null) return ImageDeleteResult.NotFound;

        if (!JwtConverter.IsInRole(currentUser, RoleType.SuperAdmin))
        {
            if (removedImage.OriginApp == OriginApp.Foodplanner
                || !JwtConverter.IsInRole(currentUser, RoleType.Admin))
                return ImageDeleteResult.Forbidden;

            var userId = JwtConverter.ConvertClaimToUserId(currentUser);
            var hasOrganizationAccess = await _db.EmployeeRoles.AnyAsync(role =>
                role.NonCitizenId == userId
                && role.Role == RoleType.Admin
                && role.OrganizationId == removedImage.OrganizationId);

            if (!hasOrganizationAccess)
                return ImageDeleteResult.Forbidden;
        }

        _db.Images.Remove(removedImage);
        File.Delete(removedImage.Path);
        await _db.SaveChangesAsync();
        return ImageDeleteResult.Deleted;
    }

    private async Task<Organization?> FindOrganizationAsync(int? citizenId, int? classId)
    {
        if (citizenId == null)
        {
            var schoolClass = await _db.Classes
            .AsNoTracking()
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => c.Id == classId);

            return schoolClass?.Organization;
        }
        else
        {
            var citizen = await _db.Citizens
            .AsNoTracking()
            .Include(c => c.Class)
            .ThenInclude(c => c!.Organization)
            .FirstOrDefaultAsync(c => c.Id == citizenId);

            return citizen?.Class?.Organization;
        }
    }

    public Task<CreateImageResponseDTO?> CreateGeneratedImagesAsync(PostGeneratedImageRequestDTO imageRequest)
    {
        return CreateImageAsync(imageRequest, imageRequest.TicketId);
    }

    public Task<CreateImageResponseDTO?> CreateImageAsync(PostImageRequestDTO imageRequest)
    {
        return CreateImageAsync(imageRequest, null);
    }

    private async Task<CreateImageResponseDTO?> CreateImageAsync(PostImageRequestDTO imageRequest, string? ticketId)
    {
        var organization = imageRequest.OrganizationId is int organizationId
            ? await _db.Organizations.FindAsync(organizationId)
            : await FindOrganizationAsync(imageRequest.CitizenId, imageRequest.ClassId);

        if (organization is null) return null;

        var stringPath = await StoreImageAsync(imageRequest.FileData, imageRequest.FileName);
        var image = new Image
        {
            TitleEn = imageRequest.TitleEn,
            TitleDa = imageRequest.TitleDa,
            Path = stringPath,
            CitizenId = imageRequest.CitizenId,
            ClassId = imageRequest.ClassId,
            OrganizationId = organization.Id,
            TicketId = ticketId,
            OriginApp = imageRequest.OriginApp,
        };

        _db.Images.Add(image);
        await _db.SaveChangesAsync();

        return new CreateImageResponseDTO
        {
            ImageId = image.Id,
            TitleDa = image.TitleDa,
            TitleEn = image.TitleEn,
            Base64File = Convert.ToBase64String(File.ReadAllBytes(image.Path)),
            OrganizationId = image.OrganizationId,
            CitizenId = image.CitizenId ?? null,
            ClassId = image.ClassId ?? null,
            CreatedAt = image.CreatedAt,
            OriginApp = image.OriginApp
        };
    }

    // stores image on core machine
    private static async Task<string> StoreImageAsync(byte[] fileData, string fileName)
    {
        const string folder = "images";
        Directory.CreateDirectory(folder); // only creates if it doesn't exist

        // gives a unique ID and keeps the extension
        string path = Path.Combine(folder, $"{Guid.NewGuid()}{Path.GetExtension(fileName)}");
        await File.WriteAllBytesAsync(path, fileData);

        return path;
    }

    private async Task<Results<Ok, ProblemHttpResult>> CheckImageAccess(ClaimsPrincipal currentUser, Image image)
    {
        // Foodplanner is visible to everyone.
        if (image.OriginApp == OriginApp.Foodplanner) return TypedResults.Ok();

        var userIdClaim = currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (userIdClaim is null)
            return TypedResults.Problem(
                detail: "The user's ID could not be found from the JWT",
                statusCode: StatusCodes.Status404NotFound
            );

        var userId = int.Parse(userIdClaim);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return TypedResults.Problem(
                detail: $"Supplied user ID could not be found. User ID: {userId}",
                statusCode: StatusCodes.Status404NotFound
            );
        }

        List<int> allowedCitizenIds = [];
        List<int> allowedClassIds = [];
        List<int> allowedOrganizationIds = [];

        if (user is Citizen citizen)
        {
            // if supplied user id is citizen, use as is.
            allowedCitizenIds.Add(citizen.Id);

            // required since lazy loading is not enabled.
            var citizenDetails = await _db.Citizens
                .AsNoTracking()
                .Where(c => c.Id == citizen.Id)
                .Include(c => c.Class)
                .FirstOrDefaultAsync();

            if (citizenDetails?.Class is not null)
            {
                allowedClassIds.Add(citizenDetails.Class.Id);
                allowedOrganizationIds.Add(citizenDetails.Class.OrganizationId);
            }
        }
        else if (user is NonCitizen nonCitizen)
        {
            var nonCitizenDetails = await LoadNonCitizenAccessDetailsAsync(nonCitizen);

            if (nonCitizenDetails is not null)
            {
                foreach (var guardianship in nonCitizenDetails.Guardianships)
                {
                    allowedCitizenIds.Add(guardianship.CitizenId);

                    var citizenClass = guardianship.Citizen?.Class;
                    if (citizenClass is not null)
                    {
                        allowedClassIds.Add(citizenClass.Id);
                        allowedOrganizationIds.Add(citizenClass.OrganizationId);
                    }
                }

                foreach (var employeeRole in nonCitizenDetails.EmployeeRoles)
                {
                    foreach (var classRole in employeeRole.ClassRoles)
                    {
                        var assignedClass = classRole.Class;
                        if (assignedClass is not null)
                        {
                            allowedClassIds.Add(assignedClass.Id);
                            allowedOrganizationIds.Add(assignedClass.OrganizationId);
                        }
                    }
                }
            }
        }

        if (allowedCitizenIds.Count == 0
            && allowedClassIds.Count == 0
            && allowedOrganizationIds.Count == 0)
            return TypedResults.Problem(
                detail: $"Supplied user ID did not result in any accessible citizens, classes, or organizations: {userId}",
                statusCode: StatusCodes.Status404NotFound
            );

        // Check the most specific access first: citizen, then class, then organization.
        if (image.CitizenId is int imageCitizenId && allowedCitizenIds.Contains(imageCitizenId))
        {
            return TypedResults.Ok();
        }

        if (image.ClassId is int imageClassId && allowedClassIds.Contains(imageClassId))
            return TypedResults.Ok();

        if (allowedOrganizationIds.Contains(image.OrganizationId))
            return TypedResults.Ok();

        return TypedResults.Problem(
            detail: $"User ID: {userId} does not have access to this image!",
            statusCode: StatusCodes.Status403Forbidden
        );
    }

    // Get a NonCitizens access based on guardianships and employee roles.
    private async Task<NonCitizen?> LoadNonCitizenAccessDetailsAsync(NonCitizen nonCitizen)
    {
        // Load each collection separately to avoid multiplying the query results.
        return await _db.NonCitizens
            .AsNoTracking()
            .AsSplitQuery()
            .Where(n => n.Id == nonCitizen.Id)
            .Include(n => n.Guardianships)
                .ThenInclude(g => g.Citizen)
                .ThenInclude(c => c!.Class)
            .Include(n => n.EmployeeRoles)
                .ThenInclude(r => r.ClassRoles)
                .ThenInclude(cr => cr.Class)
            .FirstOrDefaultAsync();
    }
}