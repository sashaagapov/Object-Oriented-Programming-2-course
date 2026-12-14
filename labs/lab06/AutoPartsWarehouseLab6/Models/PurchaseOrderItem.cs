using System.ComponentModel.DataAnnotations;

namespace AutoPartsWarehouse.Models;

/// <summary>Позиція замовлення: запчастина й кількість (щонайменше 1).</summary>
public class PurchaseOrderItem
{
    public int Id { get; set; }

    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int AutoPartId { get; set; }
    public AutoPart AutoPart { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Кількість повинна бути більшою за 0.")]
    public int Quantity { get; set; }
}
