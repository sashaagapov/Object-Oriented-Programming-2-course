using System.ComponentModel.DataAnnotations;

namespace AutoPartsWarehouse.Models;

/// <summary>Запчастина на складі: поточний залишок і мінімальний залишок, нижче якого потрібне поповнення.</summary>
public class AutoPart
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть назву запчастини.")]
    [StringLength(100, ErrorMessage = "Назва не може перевищувати 100 символів.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть виробника.")]
    [StringLength(100, ErrorMessage = "Назва виробника не може перевищувати 100 символів.")]
    public string Manufacturer { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Кількість не може бути від’ємною.")]
    public int QuantityInStock { get; set; }

    /// <summary>Поріг критичного залишку: якщо QuantityInStock &lt;= MinimumStock, запчастину треба поповнити.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Мінімальний залишок не може бути від’ємним.")]
    public int MinimumStock { get; set; }
    // Зв’язки: позиції замовлень, сумісні моделі авто, видачі та коригування залишку.
    public ICollection<PurchaseOrderItem> OrderItems { get; set; }
    = new List<PurchaseOrderItem>();
    public ICollection<VehicleModel> VehicleModels { get; set; }
    = new List<VehicleModel>();
    public ICollection<PartIssue> PartIssues { get; set; }
    = new List<PartIssue>();
    public ICollection<StockAdjustment> StockAdjustments { get; set; }
    = new List<StockAdjustment>();
}
