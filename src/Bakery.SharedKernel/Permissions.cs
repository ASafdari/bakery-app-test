namespace Bakery.SharedKernel;

/// <summary>Permission names used as authorization policies and carried in the token's <c>permissions</c> claim.</summary>
public static class Permissions
{
    public const string ClaimType = "permissions";

    public const string CounterRead = "counter.read";
    public const string CounterWrite = "counter.write";
    public const string AdminCatalog = "admin.catalog";
    public const string AdminSchedule = "admin.schedule";
    public const string AdminSettings = "admin.settings";
    public const string AdminOrders = "admin.orders";
    public const string AdminStaff = "admin.staff";

    public static IReadOnlyList<string> All { get; } =
        [CounterRead, CounterWrite, AdminCatalog, AdminSchedule, AdminSettings, AdminOrders, AdminStaff];
}
