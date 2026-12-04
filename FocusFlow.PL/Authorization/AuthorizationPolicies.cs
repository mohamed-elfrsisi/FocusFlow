using FocusFlow.BLL.Security;
using Microsoft.AspNetCore.Authorization;

namespace FocusFlow.PL.Authorization;

public static class AuthorizationPolicies
{
    public const string AdminOnly = "AdminOnly";

    /// <summary>
    /// Registers "AdminOnly" plus one policy per <see cref="Permissions"/> entry.
    /// Foundation stage: every permission currently resolves to the Admin role. Finer-grained
    /// permission-to-role mapping (least privilege) is added in the authorization phase.
    /// </summary>
    public static void AddFocusFlowPolicies(this AuthorizationOptions options)
    {
        options.AddPolicy(AdminOnly, policy => policy.RequireRole(Roles.Admin));

        foreach (var permission in Permissions.All)
        {
            options.AddPolicy(permission, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(Roles.Admin));
        }
    }
}
