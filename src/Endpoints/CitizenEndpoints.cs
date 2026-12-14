using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
namespace giraf_core_v2.Endpoints;

public static class CitizenEndpoints
{
    public static void MapCitizenEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/citizens");

        group.MapGet("/{citizenId}", GetCitizenAsync).RequireAuthorization();
        group.MapPost("", CreateCitizenAsync).RequireRoles(RoleType.Admin, RoleType.SuperAdmin);
        group.MapPatch("/{citizenId}", UpdateCitizenAsync).RequireGuardianships(GuardianType.Primary, GuardianType.Entrusted); // Er dette rigtigt
        group.MapDelete("/{citizenId}", DeleteCitizenAsync).RequireRoles(RoleType.Admin);
    }

    private static async Task<Results<Ok<GetCitizenResponseDTO>, NotFound>> GetCitizenAsync(int citizenId, CitizenService citizenService)
    {
        var citizen = await citizenService.GetCitizenAsync(citizenId);

        return citizen != null ? TypedResults.Ok(citizen) : TypedResults.NotFound();
    }

    private static async Task<Results<Created<GetCitizenResponseDTO>, NotFound<string>>> CreateCitizenAsync(CitizenService citizenService, [FromBody] CreateCitizenRequestDTO createCitizen)
    {
        var citizen = await citizenService.CreateCitizenAsync(createCitizen);

        return citizen != null ? TypedResults.Created("/citizens", citizen) : TypedResults.NotFound($"Class ID: {createCitizen.ClassId} could not be found!");
    }

    private static async Task<Results<Ok<GetCitizenResponseDTO>, NotFound, BadRequest>> UpdateCitizenAsync(int citizenId, CitizenService citizenService, [FromBody] UpdateCitizenRequestDTO updateCitizen)
    {
        var citizen = await citizenService.PatchCitizenAsync(citizenId, updateCitizen);
        return citizen is null ? TypedResults.NotFound() : TypedResults.Ok(citizen); // NotFound beskeder til forskellige cases
    }

    private static async Task<Results<NoContent, NotFound>> DeleteCitizenAsync(int citizenId, CitizenService citizenService)
    {
        var deleted = await citizenService.DeleteCitizenAsync(citizenId);
        return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
    }
}