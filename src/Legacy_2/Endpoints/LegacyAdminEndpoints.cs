using giraf_core_v2.Legacy_2.DTOs.LegacyChildrenDTO;
using giraf_core_v2.Legacy_2.DTOs.LegacyUserDTO;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace giraf_core_v2.Legacy_2;


public static class LegacyAdminEndpoints
{
    public static void MapLegacyAdminEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("legacy/foodplanner/api/admin");

        group.MapGet("/Get/{nonCitizenId}", GetNonCitizen);
        group.MapPut("/UpdateUser/{userId}", UpdateUser);
        group.MapPut("/UpdateChild", UpdateChild);
        group.MapDelete("/Delete/{nonCitizenId}", DeleteNonCitizen);
    }


    private static async Task<Results<Ok<LegacyUserDTO>, NotFound>> GetNonCitizen(NonCitizenService nonCitizenService, int nonCitizenId)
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
                combinedRole |= parsedRole; // Combines roles with logical OR: Admin | Parent. 
            }

        }
        var foodUser = new LegacyUserDTO { Id = nonCitizen.NonCitizenId, FirstName = nonCitizen.FirstName, LastName = nonCitizen.LastName, Email = nonCitizen.Email, Role = combinedRole, RoleApproved = true };
        return foodUser == null ? TypedResults.NotFound() : TypedResults.Ok(foodUser);
    }

    private static async Task<Results<BadRequest, NotFound, NoContent>> UpdateUser(
    NonCitizenService nonCitizenService, [FromBody] LegacyUpdateUserDTO? inputUser, int userId)
    {
        if (inputUser is null)
        {
            return TypedResults.BadRequest();
        }
        var coreBody = new PatchNonCitizenRequestDTO { FirstName = inputUser.FirstName, LastName = inputUser.LastName, Email = inputUser.Email };
        var coreUser = await nonCitizenService.PatchNonCitizenAsync(userId, coreBody);


        return coreUser.Item1 switch
        {
            HttpResponseType.NotFound => TypedResults.NotFound(),
            HttpResponseType.Ok => TypedResults.NoContent(),
            _ => TypedResults.BadRequest()
        };
    }

    private static async Task<Results<NoContent, NotFound>> UpdateChild(CitizenService citizenService, LegacyChildrenDTO childrenDTO)
    {
        GetCitizenResponseDTO? citizen = await citizenService.GetCitizenAsync(childrenDTO.ChildId);
        if (citizen == null) return TypedResults.NotFound();

        UpdateCitizenRequestDTO updateCitizenDTO = new()
        {
            Username = citizen.Username, // FP doesn't update username: here it gets set to same value to ensure compatability with Core service method
            FirstName = childrenDTO.FirstName,
            LastName = childrenDTO.LastName,
            ClassId = childrenDTO.ClassId
        };
        await citizenService.PatchCitizenAsync(childrenDTO.ChildId, updateCitizenDTO); // ignore return value as null case has already been handled above

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> DeleteNonCitizen(NonCitizenService nonCitizenService, int nonCitizenId)
    {
        bool success = await nonCitizenService.DeleteNonCitizenAsync(nonCitizenId);
        return success == true ? TypedResults.NoContent() : TypedResults.NotFound();
    }

}