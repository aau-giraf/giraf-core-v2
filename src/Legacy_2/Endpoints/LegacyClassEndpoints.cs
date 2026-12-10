using giraf_core_v2.Legacy_2.DTOs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace giraf_core_v2.Legacy_2;

public static class LegacyClassEndpoints
{
    public static void MapLegacyClassEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/legacy/foodplanner/api/Classrooms");

        group.MapPost("/Create/{ClassroomName}", CreateClassInOrganization);
        group.MapGet("/GetAll", GetAllClassrooms);
        group.MapDelete("/Delete/{classId}", DeleteClassInOrganization);

    }

    private static async Task<Results<Created<int>, BadRequest>> CreateClassInOrganization(OrganizationService organizationservice, string ClassroomName)
    {
        var requestCreateClass = new CreateClassRequestDTO { Name = ClassroomName };
        var (result, classroom) = await organizationservice.CreateClassInOrganizationAsync(requestCreateClass, 1); //org ID is 1, because it will always be Egebakken
        return result == OrganizationServiceResult.Success ? TypedResults.Created("", 1) : TypedResults.BadRequest(); // empty uri on success
    }

    private static async Task<List<ClassroomResponseDTO>> GetAllClassrooms(OrganizationService organizationService)
    {
        // as of now, there only exists a single organization, so org_id = 1 is hardcoded.
        var (result, classrooms) = await organizationService.GetAllClassesInOrganizationAsync(1);

        return classrooms.Select(c => new ClassroomResponseDTO
        {
            ClassId = c.ClassId,
            ClassName = c.Name
        }).ToList();
    }

    private static async Task<Results<Ok<int>, BadRequest>> DeleteClassInOrganization(OrganizationService organizationService, int ClassId)
    {
        int orgId = 1; // Currently only Egebakken
        OrganizationServiceResult result;
        try
        {
            result = await organizationService.DeleteClassInOrganizationAsync(orgId, ClassId);
        }
        catch
        {
            return TypedResults.BadRequest();
        }
        return result == OrganizationServiceResult.Success ? TypedResults.Ok(1) : TypedResults.BadRequest();
    }

}