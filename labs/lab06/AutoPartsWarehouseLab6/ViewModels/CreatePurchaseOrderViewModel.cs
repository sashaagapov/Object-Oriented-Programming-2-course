using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AutoPartsWarehouse.ViewModels;

/// <summary>Форма нового замовлення: постачальник, позиції та списки для вибору.</summary>
public class CreatePurchaseOrderViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Виберіть постачальника.")]
    public int SupplierId { get; set; }

    public List<PurchaseOrderItemInput> Items { get; set; } = new();

    // Списки для випадних меню не надходять із форми, тому їх не валідуємо.
    [ValidateNever]
    public IEnumerable<SelectListItem> Suppliers { get; set; } = new List<SelectListItem>();

    [ValidateNever]
    public IEnumerable<SelectListItem> AutoParts { get; set; } = new List<SelectListItem>();
}

/// <summary>Рядок позиції у формі; поля необов’язкові, щоб порожні рядки можна було пропускати.</summary>
public class PurchaseOrderItemInput
{
    public int? AutoPartId { get; set; }
    public int? Quantity { get; set; }
}
