using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace giraf_core_v2.Endpoints;


public static class ImageEndpoints
{
    public static void MapImageEndpoints(this WebApplication application)
    {
        var group = application.MapGroup("/images");

        group.MapGet("/", GetImagesAsync).RequireAuthorization();
        group.MapGet("/{ticketId}", GetImageByTicketIdAsync).RequireAuthorization();
        group.MapGet("/Citizen/{citizenId}", GetImagesByCitizenIdAsync).RequireAuthorization();
        group.MapGet("/Organization/{organizationId}", GetImagesByOrganizationIdAsync).RequireAuthorization();
        group.MapGet("/Class/{classId}", GetImagesByClassIdAsync).RequireAuthorization();
        group.MapPost("/", PostImageAsync).RequireAuthorization();
        group.MapPost("/Generated", PostGeneratedImageAsync).RequireAuthorization();
        group.MapDelete("/{imageId}", DeleteImageAsync).RequireAuthorization();
    }

    private static async Task<Results<Ok<List<ImageResponseDTO>>, ProblemHttpResult>> GetImagesAsync(ClaimsPrincipal currentUser, ImageService imageService)
    {
        return await imageService.GetImagesAsync(currentUser);
    }

    private static async Task<Results<Ok<ImageResponseDTO>, NotFound<string>, ProblemHttpResult>> GetImageByTicketIdAsync(string ticketId, ClaimsPrincipal currentUser, ImageService imageService)
    {
        return await imageService.GetImageByTicketIdAsync(ticketId, currentUser);
    }

    // GET images with a specific Citizen id and returns a list with all images
    private static async Task<Results<Ok<List<ImageResponseDTO>>, NotFound>> GetImagesByCitizenIdAsync(int citizenId, ImageService imageService)
    {
        var images = await imageService.GetImagesByCitizenIdAsync(citizenId);
        return images is null ? TypedResults.NotFound() : TypedResults.Ok(images);
    }

    private static async Task<Results<Ok<List<ImageResponseDTO>>, NotFound>> GetImagesByClassIdAsync(int classId, ImageService imageService)
    {
        var images = await imageService.GetImagesByClassIdAsync(classId);
        return images is null ? TypedResults.NotFound() : TypedResults.Ok(images);
    }

    private static async Task<Results<Ok<List<ImageResponseDTO>>, NotFound>> GetImagesByOrganizationIdAsync(int organizationId, ImageService imageService)
    {
        var images = await imageService.GetImagesByOrganizationIdAsync(organizationId);
        return images is null ? TypedResults.NotFound() : TypedResults.Ok(images);
    }

    // DELETE image by ID
    private static async Task<Results<NoContent, NotFound>> DeleteImageAsync(int imageId, ImageService imageService)
    {
        var result = await imageService.DeleteImageAsync(imageId);
        return result ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<Results<Created<CreateImageResponseDTO>, BadRequest<string>>> PostImageAsync([FromBody] PostImageRequestDTO imageRequest, ImageService imageService)
    {
        var image = await imageService.CreateImageAsync(imageRequest);
        return image is null
            ? TypedResults.BadRequest("Could not find an organization connected to the requested image.")
            : TypedResults.Created($"/images/{image.ImageId}", image);
    }

    private static async Task<Results<Created<CreateImageResponseDTO>, BadRequest<string>>> PostGeneratedImageAsync([FromBody] PostGeneratedImageRequestDTO imageRequest, ImageService imageService)
    {
        // An AI-generated image must belong to a ticket, otherwise the client can never find it
        if (string.IsNullOrWhiteSpace(imageRequest.TicketId))
        {
            return TypedResults.BadRequest("TicketId is required");
        }

        // Call the service with the imageRequest (DTO)
        var image = await imageService.CreateGeneratedImagesAsync(imageRequest);

        return image is null
            ? TypedResults.BadRequest("Could not find an organization connected to the requested image.")
            : TypedResults.Created($"/images/{image.ImageId}", image);
    }

    private static async Task<Ok<IsImageDoneResponseDTO>> IsImageDoneAsync(string ticketId, ImageService imageService)
    {
        var req = await imageService.IsImageDoneAsync(ticketId);

        return TypedResults.Ok(req);
    }
}