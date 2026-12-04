using System.Security.Claims;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace giraf_core_v2.Endpoints;


public static class ImageEndpoints
{
    public static void MapImageEndpoints(this WebApplication application)
    {
        var group = application.MapGroup("/images");

        group.MapGet("/{imageId}", GetImageById);
        group.MapGet("/Citizen/{cit_id}", GetImagesByCitizenId);
        group.MapGet("/Organization/{organizationId}", GetImagesByOrganizationId);
        group.MapGet("/Class/{classId}", GetImagesByClassId);
        group.MapPost("/", PostImage).DisableAntiforgery(); // needed for us to sent a Form via Postman/bruno
        group.MapDelete("/{image_id}", DeleteImage);
    }

    private static async Task<Results<
        FileContentHttpResult,
        NotFound,
        ForbidHttpResult
    >> GetImageById(
        int imageId,
        ClaimsPrincipal userJwt,
        IWebHostEnvironment environment,
        ImageService imageService)
    {
        return await imageService.GetImageById(
            imageId,
            userJwt,
            environment
        );
    }

    // GET images with a specific Citizen id and returns a list with all images
    private static async Task<Results<Ok<List<ImageResponseDTO>>, NotFound>> GetImagesByCitizenId(int cit_id, ImageService imageService)
    {
        var images = await imageService.GetImagesByCitizenIdAsync(citizenId);
        return images is null ? TypedResults.NotFound() : TypedResults.Ok(images);
    }

    private static async Task<Results<Ok<List<ImageResponseDTO>>, NotFound>> GetImagesByClassId(int classId, ImageService imageService)
    {
        var images = await imageService.GetImagesByClassIdAsync(classId);
        return images is null ? TypedResults.NotFound() : TypedResults.Ok(images);
    }

    private static async Task<Results<Ok<List<ImageResponseDTO>>, NotFound>> GetImagesByOrganizationId(int organizationId, ImageService imageService)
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

    // POST image
    // Needs to be from form for us to upload pictures
    private static async Task<Results<Created<Image>, BadRequest>> PostImageAsync([FromForm] PostImageRequestDTO? imageRequest, ImageService imageService)
    {
        if (imageRequest is null)
        {
            return TypedResults.BadRequest();
        }

        var image = await imageService.CreateImagesAsync(imageRequest);
        return image == null ? TypedResults.BadRequest() : TypedResults.Created($"/images/{image.Title}", image);
    }

    // This endpoint is similar to the "PostImage" yet there are some differences like this has to get a TicketId in the body
    private static async Task<Results<Created<Image>, BadRequest<string>>> PostGeneratedImageAsync([FromForm] PostGeneratedImageRequestDTO imageRequest, ImageService imageService)
    {
        // An AI-generated image must belong to a ticket, otherwise the client can never find it
        if (string.IsNullOrWhiteSpace(imageRequest.TicketId))
        {
            return TypedResults.BadRequest("TicketId is required");
        }

        // Call the service with the imageRequest (DTO)
        var image = await imageService.CreateGeneratedImagesAsync(imageRequest);

        return image is null
            ? TypedResults.BadRequest("Could not find an organization for the image")
            : TypedResults.Created($"/images/{image.Id}", image);
    }

    private static async Task<Ok<IsImageDoneResponseDTO>> IsImageDoneAsync(string ticketId, ImageService imageService)
    {
        var req = await imageService.IsImageDoneAsync(ticketId);

        return TypedResults.Ok(req);
    }
}