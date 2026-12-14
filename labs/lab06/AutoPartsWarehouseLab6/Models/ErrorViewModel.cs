namespace AutoPartsWarehouse.Models;

/// <summary>Дані сторінки помилки: ідентифікатор запиту для пошуку в журналі.</summary>
public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
