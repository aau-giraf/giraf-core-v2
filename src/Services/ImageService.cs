using System.Security.Claims;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace giraf_core_v2.Services;

public class ImageService(AppDbContext db)
{
    private readonly AppDbContext _db = db;

    private List<ImageResponseDTO>? ConvertImagesToDTO(List<Image> images)
    {
        if (images is null)
        {
            return null;
        }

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

    public async Task<Results<FileContentHttpResult, NotFound, ForbidHttpResult>> GetImageById(
        int id,
        ClaimsPrincipal user,
        IWebHostEnvironment environment)
    {
        var image = await _db.Images.FindAsync(id);

        if (image == null)
            return TypedResults.NotFound();

        //         var organizationId = user.FindFirst("OrganizationId")?.Value;
        //
        //         if (!int.TryParse(organizationId, out var orgId))
        //             return TypedResults.Forbid();
        //
        //         if (image.OrganizationId != orgId)
        //             return TypedResults.Forbid();

        var filePath = Path.Combine(
            environment.ContentRootPath,
            "images",
            image.Path
        );

        if (!File.Exists(filePath))
            return TypedResults.NotFound();

        var imageBytes = await File.ReadAllBytesAsync(filePath);

        return TypedResults.File(
            imageBytes,
            "image/png"
        );
    }

    public async Task<List<ImageResponseDTO>?> GetImagesByCitizenIdAsync(int cit_id)
    {
        var citizen = await _db.Citizens.FindAsync(citizenId);

        if (citizen is null)
        {
            return null;
        }

        List<Image> images = await _db.Images.AsNoTracking()
                                             .Where(i => i.CitizenId == cit_id)
                                             .ToListAsync();

        return ConvertImagesToDTO(images);
    }

    public async Task<List<ImageResponseDTO>?> GetImagesByClassIdAsync(int classId)
    {
        var class_ = await _db.Classes.FindAsync(classId);
        if (class_ is null)
        {
            return null;
        }

        List<Image> images = await _db.Images.AsNoTracking().Where(i => i.ClassId == classId).ToListAsync();

        return ConvertImagesToDTO(images);
    }

    public async Task<List<ImageResponseDTO>?> GetImagesByOrganizationIdAsync(int organizationId)
    {
        var organization = await _db.Organizations.FindAsync(organizationId);
        if (organization is null)
        {
            return null;
        }

        List<Image> images = await _db.Images.AsNoTracking().Where(i => i.OrganizationId == organizationId).ToListAsync();

        return ConvertImagesToDTO(images);
    }

    public async Task<bool> DeleteImageAsync(int imageId)
    {
        var removedImage = await _db.Images.FindAsync(imageId);
        if (removedImage is null) return false;

        _db.Images.Remove(removedImage);
        File.Delete(removedImage.Path);
        await _db.SaveChangesAsync();
        return true;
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

    public async Task<CreateImageResponseDTO?> CreateGeneratedImagesAsync(PostGeneratedImageRequestDTO imageRequest)
    {
        var stringPath = await StoreImageAsync(imageRequest.File);

        var organization = imageRequest.OrganizationId != null ? await _db.Organizations.FindAsync(imageRequest.OrganizationId) : await FindOrganizationAsync(imageRequest.CitizenId, imageRequest.ClassId);
        if (organization == null)
        { // If it is not possible to connect the request to an org return null
            return null;
        }

        var image = new Image
        {
            TitleEn = imageRequest.TitleEn,
            TitleDa = imageRequest.TitleDa,
            Path = stringPath,
            CitizenId = imageRequest.CitizenId,
            ClassId = imageRequest.ClassId,
            OrganizationId = organization!.Id,
            TicketId = imageRequest.TicketId,
            OriginApp = imageRequest.OriginApp,
        };

        _db.Images.Add(image);
        await _db.SaveChangesAsync();

        image = await _db.Images.FindAsync(image.Id);

        return image is null ? null : new CreateImageResponseDTO
        {
            ImageId = image.Id,
            TitleDa = image.TitleDa,
            TitleEn = image.TitleEn,
            Base64File = Convert.ToBase64String(File.ReadAllBytes(image.Path)),
            OrganizationId = image.OrganizationId,
            CitizenId = image.CitizenId ?? null,
            ClassId = image.ClassId ?? null,
            Path = image.Path,
            CreatedAt = image.CreatedAt,
            OriginApp = image.OriginApp
        };
    }

    public async Task<Image?> CreateImagesAsync(PostImageRequestDTO imageRequest)
    {
        var stringPath = await StoreImageAsync(imageRequest.File);

        var organization = imageRequest.OrganizationId != null ? await _db.Organizations.FindAsync(imageRequest.OrganizationId) : await FindOrganizationAsync(imageRequest.CitizenId, imageRequest.ClassId);
        if (organization == null)
        { // If it is not possible to connect the request to an org return null
            return null;
        }

        var image = new Image
        {
            TitleEn = imageRequest.TitleEn,
            TitleDa = imageRequest.TitleDa,
            Path = stringPath,
            CitizenId = imageRequest.CitizenId,
            ClassId = imageRequest.ClassId,
            OrganizationId = organization!.Id,
            OriginApp = imageRequest.OriginApp,
        };

        _db.Images.Add(image);
        await _db.SaveChangesAsync();

        return await GetImageByIdAsync(image.Id);
    }

    // Service for foodplanner/vta to call after they have generated an image using the AI-backend
    public async Task<IsImageDoneResponseDTO> IsImageDoneAsync(string ticketId)
    {
        // Lookup the image in the db using the TicketId
        var image = await _db.Images
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.TicketId == ticketId);

        // If the lookup returns null its not yet created
        if (image == null)
        {
            // Return image status pending
            return new IsImageDoneResponseDTO { Status = ImageStatus.Pending, TicketId = ticketId };
        }

        // Else return the DTO with the given instance that VTA/Foodplanner can use
        var requestDTO = new IsImageDoneResponseDTO() { TicketId = ticketId, TitleEn = image.TitleEn, TitleDa = image.TitleDa, Status = ImageStatus.Done, ImageId = image.Id };

        return requestDTO;
    }

    // stores image on core machine
    private static async Task<string> StoreImageAsync(IFormFile file)
    {
        const string folder = "images";
        Directory.CreateDirectory(folder);

        // gives a unique ID and keeps the extension
        string path = Path.Combine("images", $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}");

        await using var stream = File.Create(path);
        await file.CopyToAsync(stream);

        return path;
    }
}