using giraf_core_v2.Legacy_2.DTOs.LegacyUserDTO;

using Microsoft.AspNetCore.Http.HttpResults;
namespace giraf_core_v2.Legacy_2;


public static class LegacyChildrenEndpoints
{
    public static void MapLegacyChildrenEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("legacy/foodplanner/api/Children");

        group.MapPost("/AddParentToChild/{citizenId}/parents/{nonCitizenId}", AddParentToChild);
        group.MapDelete("/RemoveParentFromChild/{childId}/parents/{userId}", RemoveParentFromChild);
    }

    private static async Task<Results<NoContent, BadRequest>> RemoveParentFromChild(NonCitizenService nonCitizenService, int childId, int userId)
    {
        bool success = await nonCitizenService.DeleteGuardianshipAsync(userId, new GuardianshipRequestDTO { CitizenId = childId });
        return success ? TypedResults.NoContent() : TypedResults.BadRequest();
    }


    private static async Task<Results<BadRequest, NotFound, NoContent, UnauthorizedHttpResult>> AddParentToChild(NonCitizenService nonCitizenService, int citizenId, int nonCitizenId)
    {
        var nonCitizen = await nonCitizenService.GetNonCitizenByIdAsync(nonCitizenId);
        var roles = await nonCitizenService.GetEmployeeRolesAsync(nonCitizenId);
        if (roles == null || nonCitizen == null)
        {
            return TypedResults.NotFound();
        }
        LegacyUserRole combinedRole = 0; //no role
        foreach (string role in roles.RoleOrganizationTuples)
        {
            string roleString = role.Split('|', 2)[0];
            //Tries to check if string can be parsed to enum. Is not case sensitive. Output enum in variable
            if (Enum.TryParse<LegacyUserRole>(roleString, ignoreCase: true, out LegacyUserRole parsedRole))
            {
                if (parsedRole == LegacyUserRole.Parent)
                {
                    return TypedResults.Unauthorized();
                }
                combinedRole |= parsedRole; //Combines roles with OR ex. Admin | Parent. 
            }

        }
        var child = new PostGuardianshipRequestDTO { CitizenId = citizenId, GuardianType = GuardianType.Primary };
        var guardianships = await nonCitizenService.PostGuardianshipAsync(nonCitizenId, child);
        return guardianships.Item1 switch
        {
            HttpResponseType.NotFound => TypedResults.NotFound(),
            HttpResponseType.Ok => TypedResults.NoContent(),
            _ => TypedResults.BadRequest()
        };
    }


}