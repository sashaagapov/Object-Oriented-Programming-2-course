namespace AutoPartsWarehouse.Models;

/// <summary>Статус замовлення постачальнику.</summary>
public enum PurchaseOrderStatus
{
    Created,
    Ordered,
    Received,
    Cancelled
}

/// <summary>Замовлення постачальнику з позиціями; анульоване замовлення не видаляється, а зберігається в історії.</summary>
public class PurchaseOrder
{
    public int Id { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.Now;

    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Created;
    // Дані анулювання: коли, ким і чому замовлення анульовано.
    public DateTime? CancelledAt { get; set; }
    public string? CancelledByUserId { get; set; }
    public string? CancellationReason { get; set; }

    public int SupplierId { get; set; }

    public Supplier Supplier { get; set; } = null!;

    public ICollection<PurchaseOrderItem> Items { get; set; }
        = new List<PurchaseOrderItem>();
}
