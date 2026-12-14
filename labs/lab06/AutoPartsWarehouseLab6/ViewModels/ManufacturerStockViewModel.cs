namespace AutoPartsWarehouse.ViewModels;

/// <summary>Статистика по виробнику: кількість запчастин і скільки з них мають критичний залишок.</summary>
public class ManufacturerStockViewModel
{
    public string Manufacturer { get; set; } = string.Empty;

    public int PartCount { get; set; }

    public int CriticalPartCount { get; set; }
}
