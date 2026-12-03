using giraf_core_v2.Legacy_2.DTOs.LegacyChildrenDTO;
using giraf_core_v2.Legacy_2.DTOs.LegacyUserDTO;

using Microsoft.AspNetCore.Http.HttpResults;

namespace giraf_core_v2.Legacy_2;


public static class LegacyChildrenEndpoints
{
    public static void MapLegacyChildrenEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("legacy/foodplanner/api/Children");
        //group.MapGet("/GetAllChldrenClasses", ); //Kræver teacher authorization
        group.MapGet("/GetChildrenByParentToken", GetChildrenByParentToken);
        //group.MapGet("/GetChildFromChildId/{id}", ); //Kræver teacher authorization
        //group.MapGet("/GetParentsByChildId/{childId}", ); //Ligger på "blockedEndpoint"-branch //Mangler endpoint fra Core //FP skal lige finde ud af hvad der skal retuneres
        //group.MapGet("/GetTeachersByChildId/{childId}", ); //Kræver teacher authorization
        //group.MapGet("/GetChildrenByTeacherId/{teacherId}", ); //Kræver teacher authorization

        group.MapPost("/AddParentToChild/{citizenId}/parents/{nonCitizenId}",AddParentToChild);
        //group.MapPost("/AddTeacherToChild/{childId}/teachers/{userId}",); //Kræver teacher authorization

        group.MapDelete("/RemoveParentFromChild/{childId}/parents/{userId}", RemoveParentFromChild);
        //group.MapDelete("/RemoveTeacherFromChild/{childId}/teachers/{userId}",); //Kræver teacher authorization
    }

    private static async Task<Results<NoContent, NotFound>> RemoveParentFromChild(NonCitizenService nonCitizenService, int childId, int userId)
    {
        bool success = await nonCitizenService.DeleteGuardianshipAsync(userId, new RequestGuardianshipDTO { CitizenId = childId });
        return success ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    // STUB (not final): ignores the Authorization header and always returns the children of a hardcoded parent.
    // Anyone can call it and see that parent's children, so it must not reach a deployment with real data.
    // TODO: read the parent ID from a validated token once the legacy endpoints have authentication.
    private static async Task<Ok<List<LegacyChildrenDTO>>> GetChildrenByParentToken(NonCitizenService nonCitizenService, CitizenService citizenService)
    {
        const int parentId = 3; // STUB: Sofie in the dev seed

        var guardianships = await nonCitizenService.GetGuardianshipsAsync(parentId);
        List<LegacyChildrenDTO> children = [];
        foreach (int citizenId in guardianships?.CitizenIds ?? [])
        {
            var citizen = await citizenService.GetCitizenAsync(citizenId);
            if (citizen is null) continue;

            children.Add(new LegacyChildrenDTO
            {
                ChildId = citizen.UserId,
                FirstName = citizen.FirstName ?? "",
                LastName = citizen.LastName ?? "",
                ParentId = parentId,
                ClassId = citizen.ClassId
            });
        }
        return TypedResults.Ok(children);
    }

    private static async Task<Results<BadRequest, NotFound, NoContent, UnauthorizedHttpResult>> AddParentToChild(NonCitizenService nonCitizenService, int citizenId, int nonCitizenId)
    {
        var nonCitizen = await nonCitizenService.GetNonCitizenByIdAsync(nonCitizenId);
        var roles = await nonCitizenService.GetUserRolesAsync(nonCitizenId);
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
                if(parsedRole == LegacyUserRole.Parent)
                {
                    return TypedResults.Unauthorized();
                }
                combinedRole |= parsedRole; //Combines roles with OR ex. Admin | Parent. 
            }

        }
        var child =new RequestGuardianshipDTO  {CitizenId = citizenId};
        var guardianships = await nonCitizenService.PostGuardianshipAsync(nonCitizenId, child);
        return guardianships.Item1 switch
        {
            HttpReponseType.NotFound => TypedResults.NotFound(),
            HttpReponseType.Ok => TypedResults.NoContent(),
            _ => TypedResults.BadRequest()
        };
    }



}