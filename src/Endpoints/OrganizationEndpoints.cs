using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace giraf_core_v2.Endpoints;

public static class OrganizationEndpoints
{
    public static void MapOrganizationEndpoints(this WebApplication application)
    {
        var group = application.MapGroup("/organizations").RequireAuthorization();

        // TODO: Add role requirements
        group.MapGet("/", GetAllOrganizationsAsync);
        group.MapGet("/{organizationId:int}", GetOrganizationByIdAsync);
        group.MapGet("/{organizationId:int}/classes/{classId:int}", GetClassInOrganizationAsync);
        group.MapGet("/{organizationId:int}/classes", GetAllClassesInOrganizationAsync);
        group.MapPost("/{organizationId:int}/classes", CreateClassInOrganizationAsync);
        group.MapPost("/", CreateOrganizationAsync);
        // group.MapPut("/{organizationId:int}/members/{nonCitizenId:int}/{role:alpha}", AddRoleToUser); // Split into two, one for guardianships and one for teacher/emloyees
        group.MapPatch("/{organizationId:int}", UpdateOrganizationAsync);
        // group.MapDelete("/{organizationId:int}/members/{nonCitizenId:int}/{role:alpha}", DeleteRoleFromUser);
        group.MapDelete("/{organizationId:int}", DeleteOrganizationAsync);
        group.MapDelete("/{organizationId:int}/classes/{classId:int}", DeleteClassInOrganizationAsync);
        group.MapGet("/{nonCitizenId}/guardianships", GetGuardianshipsAsync);
        group.MapDelete("/{nonCitizenId}/guardianships", DeleteGuardianshipAsync); // TODO: Begge ID'er skal være samme sted, så enten i URL eller body, ikke opdelt.
        group.MapPost("/{nonCitizenId}/guardianships", PostGuardianshipAsync);
    }

    private static async Task<Ok<List<OrganizationResponseDTO>>> GetAllOrganizationsAsync(OrganizationService organizationService)
    {
        List<OrganizationResponseDTO> organizations = await organizationService.GetAllOrganizationsAsync();

        return TypedResults.Ok(organizations);
    }

    private static async Task<Results<Ok<OrganizationResponseDTO>, NotFound<string>, InternalServerError>> GetOrganizationByIdAsync(int organizationId, OrganizationService organizationService)
    {
        (OrganizationServiceResult, OrganizationResponseDTO?) response = await organizationService.GetOrganizationByIdAsync(organizationId);

        return response switch
        {
            (OrganizationServiceResult.OrganizationNotFound, null) => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
            (OrganizationServiceResult.Success, OrganizationResponseDTO organizationResponseDto) => TypedResults.Ok(organizationResponseDto),
            _ => TypedResults.InternalServerError(),
        };
    }

    private static async Task<Results<Ok<ClassResponseDTO>, NotFound<string>, InternalServerError>> GetClassInOrganizationAsync(int organizationId, int classId, OrganizationService organizationService)
    {
        (OrganizationServiceResult, ClassResponseDTO?) response = await organizationService.GetClassInOrganizationAsync(organizationId, classId);

        return response switch
        {
            (OrganizationServiceResult.OrganizationNotFound, null) => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
            (OrganizationServiceResult.ClassNotFound, null) => TypedResults.NotFound($"Class with ID {classId} not found."),
            (OrganizationServiceResult.Success, ClassResponseDTO classResponseDto) => TypedResults.Ok(classResponseDto),
            _ => TypedResults.InternalServerError(),
        };
    }

    private static async Task<Results<Ok<List<ClassResponseDTO>>, NotFound<string>>> GetAllClassesInOrganizationAsync(int organizationId, OrganizationService organizationService)
    {
        (OrganizationServiceResult result, List<ClassResponseDTO> classResponseDtoList) response = await organizationService.GetAllClassesInOrganizationAsync(organizationId);

        return response.result == OrganizationServiceResult.OrganizationNotFound ? TypedResults.NotFound($"Organization with ID {organizationId} not found.") : TypedResults.Ok(response.classResponseDtoList);
    }

    private static async Task<Results<Created<ClassResponseDTO>, NotFound<string>, Conflict<string>, InternalServerError>> CreateClassInOrganizationAsync([FromBody] CreateClassDTO createClassDto, int organizationId, OrganizationService organizationService)
    {
        (OrganizationServiceResult, ClassResponseDTO?) response = await organizationService.CreateClassInOrganizationAsync(createClassDto, organizationId);

        return response switch
        {
            (OrganizationServiceResult.OrganizationNotFound, null) => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
            (OrganizationServiceResult.Success, ClassResponseDTO classResponseDto) => TypedResults.Created($"/organizations/{organizationId}/classes/{classResponseDto.ClassId}", classResponseDto),
            _ => TypedResults.InternalServerError(),
        };
    }

    private static async Task<Results<Created<OrganizationResponseDTO>, Conflict<string>, InternalServerError>> CreateOrganizationAsync([FromBody] OrganizationDTO createOrganizationDto, OrganizationService organizationService)
    {
        (OrganizationServiceResult, OrganizationResponseDTO?) response = await organizationService.CreateOrganizationAsync(createOrganizationDto);

        return response switch
        {
            (OrganizationServiceResult.Success, OrganizationResponseDTO organizationResponseDto) => TypedResults.Created($"/organizations/{organizationResponseDto.OrganizationId}", organizationResponseDto),
            _ => TypedResults.InternalServerError(),
        };
    }

    // private static async Task<Results<NotFound<string>, Conflict<string>, Created<UserRoleResponseDTO>, InternalServerError>> AddRoleToUser(int organizationId, int nonCitizenId, RoleType role, OrganizationService organizationService)
    // {
    //     (OrganizationServiceResult, UserRoleResponseDTO?) response = await organizationService.AddRoleToUserAsync(organizationId, nonCitizenId, role);

    //     return response switch
    //     {
    //         (OrganizationServiceResult.UserNotFound, null) => TypedResults.NotFound($"User with ID {nonCitizenId} not found."),
    //         (OrganizationServiceResult.OrganizationNotFound, null) => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
    //         (OrganizationServiceResult.UserRoleAlreadyExists, null) => TypedResults.Conflict($"Target user already has the proposed role."),
    //         (OrganizationServiceResult.Success, UserRoleResponseDTO userRoleResponseDto) => TypedResults.Created($"/organizations/{organizationId}/members/{nonCitizenId}/{role}", userRoleResponseDto),
    //         _ => TypedResults.InternalServerError(),
    //     };
    // }

    // Create employee role
    // Delete employee role
    // Create guardianship
    // Delete guardianship

    private static async Task<Results<Ok<OrganizationResponseDTO>, NotFound<string>, InternalServerError>> UpdateOrganizationAsync([FromBody] OrganizationDTO updateOrganizationDto, int organizationId, OrganizationService organizationService)
    {
        (OrganizationServiceResult, OrganizationResponseDTO?) response = await organizationService.UpdateOrganizationAsync(updateOrganizationDto, organizationId);

        return response switch
        {
            (OrganizationServiceResult.OrganizationNotFound, null) => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
            (OrganizationServiceResult.Success, OrganizationResponseDTO organizationResponseDto) => TypedResults.Ok(organizationResponseDto),
            _ => TypedResults.InternalServerError(),
        };
    }

    // private static async Task<Results<NoContent, NotFound<string>, InternalServerError>> DeleteRoleFromUser(int organizationId, int nonCitizenId, RoleType role, OrganizationService organizationService)
    // {
    //     OrganizationServiceResult response = await organizationService.DeleteUserRoleAsync(organizationId, nonCitizenId, role);

    //     return response switch
    //     {
    //         OrganizationServiceResult.UserNotFound => TypedResults.NotFound($"User with ID {nonCitizenId} not found."),
    //         OrganizationServiceResult.OrganizationNotFound => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
    //         OrganizationServiceResult.UserRoleNotFound => TypedResults.NoContent(),
    //         OrganizationServiceResult.Success => TypedResults.NoContent(),
    //         _ => TypedResults.InternalServerError(),
    //     };
    // }

    private static async Task<Results<NoContent, InternalServerError>> DeleteOrganizationAsync(int organizationId, OrganizationService organizationService)
    {
        OrganizationServiceResult response = await organizationService.DeleteOrganizationAsync(organizationId);

        return response switch
        {
            OrganizationServiceResult.OrganizationNotFound => TypedResults.NoContent(),
            OrganizationServiceResult.Success => TypedResults.NoContent(),
            _ => TypedResults.InternalServerError(),
        };
    }

    private static async Task<Results<NoContent, NotFound<string>, InternalServerError>> DeleteClassInOrganizationAsync(int organizationId, int classId, OrganizationService organizationService)
    {
        OrganizationServiceResult response = await organizationService.DeleteClassInOrganizationAsync(organizationId, classId);

        return response switch
        {
            OrganizationServiceResult.OrganizationNotFound => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
            OrganizationServiceResult.ClassNotFound or
            OrganizationServiceResult.Success => TypedResults.NoContent(),
            _ => TypedResults.InternalServerError(),
        };
    }

    // TODO: spørg om de andre apps har brug for denne funtionalitet?
    private static async Task<Results<Ok<GetGuardianshipsResponseDTO>, NotFound<string>, InternalServerError>> GetGuardianshipsAsync(int nonCitizenId, OrganizationService organizationService)
    {
        (OrganizationServiceResult, GetGuardianshipsResponseDTO?) response = await organizationService.GetGuardianshipsAsync(nonCitizenId);

        return response switch
        {
            (OrganizationServiceResult.GuardianNotFound, null) => TypedResults.NotFound($"Guardian with ID {nonCitizenId} not found."),
            (OrganizationServiceResult.Success, GetGuardianshipsResponseDTO guardianships) => TypedResults.Ok(guardianships),
            _ => TypedResults.InternalServerError(),
        };
    }

    private static async Task<Results<NoContent, NotFound>> DeleteGuardianshipAsync(int nonCitizenId, [FromBody] GuardianshipRequestDTO guardianshipRequest, OrganizationService organizationService)
    {
        var guardianship = await organizationService.DeleteGuardianshipAsync(nonCitizenId, guardianshipRequest);

        return guardianship ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<Results<Ok<GetGuardianshipsResponseDTO>, NotFound<string>, Conflict<string>, BadRequest>> PostGuardianshipAsync(int nonCitizenId, [FromBody] PostGuardianshipRequestDTO guardianshipRequest, OrganizationService organizationService)
    {
        (OrganizationServiceResult, GetGuardianshipsResponseDTO?) response = await organizationService.PostGuardianshipAsync(nonCitizenId, guardianshipRequest);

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