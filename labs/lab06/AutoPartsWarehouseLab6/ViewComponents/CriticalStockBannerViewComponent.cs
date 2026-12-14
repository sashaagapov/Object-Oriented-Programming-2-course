using AutoPartsWarehouse.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsWarehouse.ViewComponents;

/// <summary>
/// Невелике повідомлення менеджеру про критичні залишки (UML ЛР1: «Повідомити менеджера
/// про критичний залишок»). Запитує лічильник заново на кожному показі сторінки, тому дані
/// завжди актуальні після складських операцій — окремого сповіщення чи фонової служби не
/// потрібно.
/// </summary>
public class CriticalStockBannerViewComponent : ViewComponent
{
    private readonly WarehouseContext _context;

    public CriticalStockBannerViewComponent(WarehouseContext context)
    {
        _context = context;
    }

    /// <summary>Рахує запчастини з критичним залишком (зокрема нульовим) і передає число в подання.</summary>
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var criticalCount = await _context.AutoParts
            .CountAsync(part => part.QuantityInStock <= part.MinimumStock);
        return View(criticalCount);
    }
}
