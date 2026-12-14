using Microsoft.AspNetCore.Identity;

namespace AutoPartsWarehouse.Models;

/// <summary>Користувач застосунку: стандартний IdentityUser з відображуваним іменем.</summary>
public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}

/// <summary>Назви ролей; Staff — рядок для [Authorize], який пускає менеджера й комірника.</summary>
public static class WarehouseRoles
{
    public const string Administrator = "Administrator";
    public const string Manager = "Manager";
    public const string WarehouseWorker = "WarehouseWorker";
    public const string Staff = Manager + "," + WarehouseWorker;
}
