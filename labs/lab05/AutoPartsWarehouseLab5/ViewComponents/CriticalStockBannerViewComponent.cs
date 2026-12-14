using AutoPartsWarehouse.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsWarehouse.ViewComponents;

/// <summary>
/// Банер менеджеру про нові повідомлення комірників щодо критичного залишку (UML: «Повідомити
/// менеджера про критичний залишок»). Лічильник запитується заново на кожному показі сторінки.
/// </summary>
public class CriticalStockBannerViewComponent : ViewComponent
{
    private readonly WarehouseContext _context;

    public CriticalStockBannerViewComponent(WarehouseContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var openNotices = await _context.CriticalStockNotices
            .CountAsync(notice => notice.AcknowledgedAt == null);
        return View(openNotices);
    }
}
