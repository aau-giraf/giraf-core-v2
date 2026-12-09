using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace giraf_core_v2.Endpoints;

public static class NonCitizenEndpoints
{
    public static void MapNonCitizenEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/nonCitizens");

        group.MapGet("/{nonCitizenId}", GetNonCitizenAsync);
        group.MapPatch("/{nonCitizenId}", PatchNonCitizenAsync);
        group.MapDelete("/{nonCitizenId}", DeleteNonCitizenAsync);
        group.MapPost("/", PostNonCitizenAsync);
        group.MapGet("/{nonCitizenId}/employeeRoles", GetEmployeeRolesAsync);
        group.MapDelete("/{nonCitizenId}/employeeRoles", DeleteEmployeeRoleAsync);
        group.MapPost("/{nonCitizenId}/employeeRoles", PostEmployeeRoleAsync);
        group.MapGet("/{nonCitizenId}/guardianships", GetGuardianshipsAsync);
        group.MapDelete("/{nonCitizenId}/guardianships/{citizenId}", DeleteGuardianshipAsync);
        group.MapPost("/{nonCitizenId}/guardianships", PostGuardianshipAsync);

    }

    private static async Task<Results<Ok<GetNonCitizenResponseDTO>, NotFound>> GetNonCitizenAsync(int nonCitizenId, NonCitizenService nonCitizenService)
    {
        var nonCitizen = await nonCitizenService.GetNonCitizenByIdAsync(nonCitizenId);
        return nonCitizen == null ? TypedResults.NotFound() : TypedResults.Ok(nonCitizen);
    }

    private static async Task<Results<NotFound, UnauthorizedHttpResult, BadRequest, Conflict, Ok<GetNonCitizenResponseDTO>>> PatchNonCitizenAsync(int nonCitizenId, [FromBody] PatchNonCitizenRequestDTO patchNonCitizen, NonCitizenService nonCitizenService)
    {
        var nonCitizen = await nonCitizenService.PatchNonCitizenAsync(nonCitizenId, patchNonCitizen);
        return nonCitizen.Item1 switch
        {
            HttpResponseType.NotFound => TypedResults.NotFound(),
            HttpResponseType.Conflict => TypedResults.Conflict(),
            HttpResponseType.Unauthorized => TypedResults.Unauthorized(),
            HttpResponseType.Ok => TypedResults.Ok(nonCitizen.Item2),
            _ => TypedResults.BadRequest()
        };
    }

    private static async Task<Results<NoContent, NotFound>> DeleteNonCitizenAsync(int nonCitizenId, NonCitizenService nonCitizenService)
    {
        var nonCitizen = await nonCitizenService.DeleteNonCitizenAsync(nonCitizenId);
        return nonCitizen ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<Results<Conflict, NotFound, Ok<GetNonCitizenResponseDTO>, BadRequest>> PostNonCitizenAsync([FromBody] PostNonCitizenRequestDTO postNonCitizen, NonCitizenService nonCitizenService)
    {
        var nonCitizen = await nonCitizenService.PostNonCitizenAsync(postNonCitizen);
        return nonCitizen.Item1 switch
        {
            HttpResponseType.Conflict => TypedResults.Conflict(),
            HttpResponseType.NotFound => TypedResults.NotFound(),
            HttpResponseType.Ok => TypedResults.Ok(nonCitizen.Item2),
            _ => TypedResults.BadRequest()
        };
    }

    private static async Task<Results<Ok<GetNonCitizenEmployeeRolesResponseDTO>, NotFound>> GetEmployeeRolesAsync(int nonCitizenId, NonCitizenService nonCitizenService)
    {
        var employeeRoles = await nonCitizenService.GetEmployeeRolesAsync(nonCitizenId);
        return employeeRoles == null ? TypedResults.NotFound() : TypedResults.Ok(employeeRoles);
    }

    private static async Task<Results<NoContent, NotFound>> DeleteEmployeeRoleAsync(int nonCitizenId, [FromBody] NonCitizenEmployeeRoleRequestDTO nonCitizenEmployeeRole, NonCitizenService nonCitizenService)
    {
        var employeeRoleDeleted = await nonCitizenService.DeleteEmployeeRoleAsync(nonCitizenId, nonCitizenEmployeeRole);
        return employeeRoleDeleted ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<Results<Ok<GetNonCitizenEmployeeRolesResponseDTO>, NotFound, Conflict, BadRequest>> PostEmployeeRoleAsync(int nonCitizenId, [FromBody] NonCitizenEmployeeRoleRequestDTO nonCitizenEmployeeRole, NonCitizenService nonCitizenService)
    {
        var employeeRole = await nonCitizenService.PostEmployeeRoleAsync(nonCitizenId, nonCitizenEmployeeRole);
        return employeeRole.Item1 switch
        {
            HttpResponseType.NotFound => TypedResults.NotFound(),
            HttpResponseType.Conflict => TypedResults.Conflict(),
            HttpResponseType.Ok => TypedResults.Ok(employeeRole.Item2),
            _ => TypedResults.BadRequest()
        };
    }

    // TODO: Confirm whether or not this functionality is required by the other apps and services.
    private static async Task<Results<Ok<GetGuardianshipsResponseDTO>, NotFound<string>, InternalServerError>> GetGuardianshipsAsync(int nonCitizenId, NonCitizenService nonCitizenService)
    {
        (OrganizationServiceResult, GetGuardianshipsResponseDTO?) response = await nonCitizenService.GetGuardianshipsAsync(nonCitizenId);

        return response switch
        {
            (OrganizationServiceResult.GuardianNotFound, null) => TypedResults.NotFound($"Guardian with ID {nonCitizenId} not found."),
            (OrganizationServiceResult.Success, GetGuardianshipsResponseDTO guardianships) => TypedResults.Ok(guardianships),
            _ => TypedResults.InternalServerError(),
        };
    }

    private static async Task<Results<NoContent, NotFound>> DeleteGuardianshipAsync(int nonCitizenId, int citizenId, NonCitizenService nonCitizenService)
    {
        var guardianship = await nonCitizenService.DeleteGuardianshipAsync(nonCitizenId, citizenId);

        return guardianship ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<Results<Ok<GetGuardianshipsResponseDTO>, NotFound<string>, Conflict<string>, BadRequest>> PostGuardianshipAsync(int nonCitizenId, [FromBody] PostGuardianshipRequestDTO guardianshipRequest, NonCitizenService nonCitizenService)
    {
        (OrganizationServiceResult, GetGuardianshipsResponseDTO?) response = await nonCitizenService.PostGuardianshipAsync(nonCitizenId, guardianshipRequest);

        return response switch
        {
            (OrganizationServiceResult.GuardianNotFound, null) => TypedResults.NotFound($"Guardian with ID {nonCitizenId} not found."),
            (OrganizationServiceResult.CitizenNotFound, null) => TypedResults.NotFound($"Citizen with ID {guardianshipRequest.CitizenId} not found."),
            (OrganizationServiceResult.GuardianshipAlreadyExists, null) => TypedResults.Conflict($"A guardianship between guardian with ID {nonCitizenId} and citizen with ID {guardianshipRequest.CitizenId} already exists."),
            (OrganizationServiceResult.Success, GetGuardianshipsResponseDTO guardianship) => TypedResults.Ok(guardianship),
            _ => TypedResults.BadRequest()
        };
    }
}