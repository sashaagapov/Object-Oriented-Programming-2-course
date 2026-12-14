namespace AutoPartsWarehouse.Models;

/// <summary>Модель автомобіля; з запчастинами пов’язана зв’язком «багато до багатьох» (сумісність).</summary>
public class VehicleModel
{
    public int Id { get; set; }

    public string Brand { get; set; } = string.Empty;

    public string ModelName { get; set; } = string.Empty;

    public int ProductionYear { get; set; }
    public ICollection<AutoPart> AutoParts { get; set; }
    = new List<AutoPart>();
}
