using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace giraf_core_v2.Endpoints;

public static class OrganizationEndpoints
{
    public static void MapOrganizationEndpoints(this WebApplication application)
    {
        var group = application.MapGroup("/organizations");

        group.MapGet("/", GetAllOrganizationsAsync).RequireRoles(RoleType.SuperAdmin);

        group.MapGet("/{organizationId:int}", GetOrganizationByIdAsync).RequireRoles(RoleType.SuperAdmin);

        group.MapGet("/{organizationId:int}/classes/{classId:int}", GetClassInOrganizationAsync).RequireRoles(RoleType.Employee, RoleType.Admin, RoleType.SuperAdmin);

        group.MapGet("/{organizationId:int}/classes", GetAllClassesInOrganizationAsync).RequireRoles(RoleType.Employee, RoleType.Admin, RoleType.SuperAdmin);

        group.MapPost("/{organizationId:int}/classes", CreateClassInOrganizationAsync).RequireRoles(RoleType.Admin, RoleType.SuperAdmin);

        group.MapPost("/", CreateOrganizationAsync).RequireRoles(RoleType.SuperAdmin);

        group.MapPatch("/{organizationId:int}", UpdateOrganizationAsync).RequireRoles(RoleType.Admin, RoleType.SuperAdmin);

        group.MapDelete("/{organizationId:int}", DeleteOrganizationAsync).RequireRoles(RoleType.SuperAdmin);

        group.MapDelete("/{organizationId:int}/classes/{classId:int}", DeleteClassInOrganizationAsync).RequireRoles(RoleType.Admin, RoleType.SuperAdmin);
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

    private static async Task<Results<Ok<GetClassResponseDTO>, NotFound<string>, InternalServerError>> GetClassInOrganizationAsync(int organizationId, int classId, OrganizationService organizationService)
    {
        (OrganizationServiceResult, GetClassResponseDTO?) response = await organizationService.GetClassInOrganizationAsync(organizationId, classId);

        return response switch
        {
            (OrganizationServiceResult.OrganizationNotFound, null) => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
            (OrganizationServiceResult.ClassNotFound, null) => TypedResults.NotFound($"Class with ID {classId} not found."),
            (OrganizationServiceResult.Success, GetClassResponseDTO GetClassResponseDTO) => TypedResults.Ok(GetClassResponseDTO),
            _ => TypedResults.InternalServerError(),
        };
    }

    private static async Task<Results<Ok<List<GetClassResponseDTO>>, NotFound<string>>> GetAllClassesInOrganizationAsync(int organizationId, OrganizationService organizationService)
    {
        (OrganizationServiceResult result, List<GetClassResponseDTO> classResponseDtoList) response = await organizationService.GetAllClassesInOrganizationAsync(organizationId);

        return response.result == OrganizationServiceResult.OrganizationNotFound ? TypedResults.NotFound($"Organization with ID {organizationId} not found.") : TypedResults.Ok(response.classResponseDtoList);
    }

    private static async Task<Results<Created<GetClassResponseDTO>, NotFound<string>, Conflict<string>, InternalServerError>> CreateClassInOrganizationAsync([FromBody] CreateClassRequestDTO createClassRequestDto, int organizationId, OrganizationService organizationService)
    {
        (OrganizationServiceResult, GetClassResponseDTO?) response = await organizationService.CreateClassInOrganizationAsync(createClassRequestDto, organizationId);

        return response switch
        {
            (OrganizationServiceResult.OrganizationNotFound, null) => TypedResults.NotFound($"Organization with ID {organizationId} not found."),
            (OrganizationServiceResult.Success, GetClassResponseDTO GetClassResponseDTO) => TypedResults.Created($"/organizations/{organizationId}/classes/{GetClassResponseDTO.ClassId}", GetClassResponseDTO),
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
}