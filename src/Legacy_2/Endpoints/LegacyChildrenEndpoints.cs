using Microsoft.AspNetCore.Http.HttpResults;

namespace giraf_core_v2.Legacy_2;


public static class LegacyChildrenEndpoints
{
    public static void MapLegacyChildrenEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("legacy/foodplanner/api/Children");
        //group.MapGet("/GetAllChldrenClasses", ); //Kræver teacher authorization
        //group.MapGet("/GetChildrenByParentToken", );
        //group.MapGet("/GetChildFromChildId/{id}", ); //Kræver teacher authorization
        //group.MapGet("/GetParentsByChildId/{childId}", ); //Ligger på "blockedEndpoint"-branch //Mangler endpoint fra Core //FP skal lige finde ud af hvad der skal retuneres
        //group.MapGet("/GetTeachersByChildId/{childId}", ); //Kræver teacher authorization
        //group.MapGet("/GetChildrenByTeacherId/{teacherId}", ); //Kræver teacher authorization

        //group.MapPost("/AddParentToChild/{childId}/parents/{userId}",);
        //group.MapPost("/AddTeacherToChild/{childId}/teachers/{userId}",); //Kræver teacher authorization

        group.MapDelete("/RemoveParentFromChild/{childId}/parents/{userId}", RemoveParentFromChild);
        //group.MapDelete("/RemoveTeacherFromChild/{childId}/teachers/{userId}",); //Kræver teacher authorization
    }

    private static async Task<Results<NoContent, NotFound>> RemoveParentFromChild(NonCitizenService nonCitizenService, int childId, int userId)
    {
        bool success = await nonCitizenService.DeleteGuardianshipAsync(userId, new RequestGuardianshipDTO { CitizenId = childId });
        return success ? TypedResults.NoContent() : TypedResults.NotFound();
    }
}