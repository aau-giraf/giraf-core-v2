
namespace giraf_core_v2.Auth;

public static class JwtConverter
{

    public static int ConvertClaimToUserId(ClaimsPrincipal currentUser)
    {
        return int.Parse(currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? throw new Exception("User ID not found in JWT claim!"));
    }

    public static bool IsInRole(ClaimsPrincipal currentUser, RoleType roleType)
    {
        return currentUser.IsInRole(roleType.ToString());
    }

}