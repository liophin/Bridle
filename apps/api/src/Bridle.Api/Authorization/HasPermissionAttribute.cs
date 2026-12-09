using Microsoft.AspNetCore.Authorization;

namespace Bridle.Api.Authorization;

/// <summary>
/// Requires one <c>area.action</c> permission from <c>Permissions</c>. The policy is built on demand by
/// <see cref="PermissionPolicyProvider"/>, so no registration is needed per permission.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class HasPermissionAttribute(string permission) : AuthorizeAttribute(PolicyPrefix + permission)
{
    public const string PolicyPrefix = "permission:";

    public string Permission { get; } = permission;
}
