using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AutoPartsWarehouse.Models;

namespace AutoPartsWarehouse.Controllers;

/// <summary>Службові сторінки: головна, конфіденційність і помилка.</summary>
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>Сторінка помилки з ідентифікатором запиту; відповідь не кешується.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
