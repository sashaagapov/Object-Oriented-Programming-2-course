using AutoPartsWarehouse.Models;

namespace AutoPartsWarehouse.ViewModels;

/// <summary>Звіт про видачі за період: історія операцій і підсумки по запчастинах.</summary>
public class IssuedByPeriodViewModel
{
    public List<PartIssue> Issues { get; set; } = new();
    public List<IssuedPartSummary> Summary { get; set; } = new();
}

/// <summary>Підсумок по запчастині; Net — видано мінус повернуто.</summary>
public class IssuedPartSummary
{
    public string PartName { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public int TotalIssued { get; set; }
    public int TotalReturned { get; set; }
    public int Net => TotalIssued - TotalReturned;
}
