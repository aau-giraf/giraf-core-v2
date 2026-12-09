namespace giraf_core_v2.Auth;

public static class RoleAuthorization
{
    // Restricts an endpoint to callers whose JWT contains at least one of the given roles.
    public static TBuilder RequireRoles<TBuilder>(this TBuilder builder, params RoleType[] roles)
        where TBuilder : IEndpointConventionBuilder
    {
        if (roles.Length == 0)
            throw new ArgumentException("At least one role must be given.", nameof(roles));

        return builder.RequireAuthorization(policy =>
            policy.RequireRole(roles.Select(role => role.ToString())));
    }

    // Restricts an endpoint to callers whose JWT contains at least one of the given guardianTypes.
    public static TBuilder RequireGuardianships<TBuilder>(this TBuilder builder, params GuardianType[] guardianTypes)
        where TBuilder : IEndpointConventionBuilder
    {
        if (guardianTypes.Length == 0)
            throw new ArgumentException("At least one guardianship must be given.", nameof(guardianTypes));

        return builder.RequireAuthorization(policy =>
            policy.RequireClaim("guardian", guardianTypes.Select(guardianType => guardianType.ToString())));
    }
}