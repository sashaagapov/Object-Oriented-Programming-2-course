using AutoPartsWarehouse.Models;

namespace AutoPartsWarehouse.ViewModels;

/// <summary>Рядок таблиці користувачів: обліковий запис і його роль.</summary>
public class AdminUserRow
{
    public ApplicationUser User { get; set; } = null!;
    public string Role { get; set; } = string.Empty;
}
