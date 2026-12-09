using System.Reflection;

namespace Bridle.Application.Common.Authorization;

/// <summary>
/// Every permission code, as <c>area.action</c>. An endpoint requires exactly one of them through
/// <c>[HasPermission]</c>. Add a nested class per feature; <see cref="All"/> picks new codes up automatically and the
/// seeded administrator role receives them.
/// </summary>
public static class Permissions
{
    public static class Notes
    {
        public const string Read = "notes.read";
        public const string Write = "notes.write";
        public const string Delete = "notes.delete";
    }

    public static class Users
    {
        public const string Read = "users.read";
        public const string Write = "users.write";
    }

    public static class Roles
    {
        public const string Read = "roles.read";
        public const string Write = "roles.write";
    }

    public static class Audit
    {
        public const string Read = "audit.read";
    }

    /// <summary>Every code declared above, found by reflection so a new constant cannot be forgotten.</summary>
    public static IReadOnlyList<string> All { get; } = typeof(Permissions)
        .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
        .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
        .Where(field => field is { IsLiteral: true, IsInitOnly: false } && field.FieldType == typeof(string))
        .Select(field => (string)field.GetRawConstantValue()!)
        .Order(StringComparer.Ordinal)
        .ToArray();
}
