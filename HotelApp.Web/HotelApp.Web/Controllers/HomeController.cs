using System.Diagnostics;
using HotelApp.Core.Interfaces;
using HotelApp.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelApp.Web.Controllers;

public class HomeController : Controller
{
    private readonly IReservationService _reservationService;

    public HomeController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    public IActionResult Index()
    {
        var model = new HomeIndexViewModel
        {
            TypesChambres = _reservationService.GetTypesChambres(),
            DateArrivee = DateTime.Today.AddDays(1),
            DateDepart = DateTime.Today.AddDays(3),
            NbPersonnes = 2
        };
        return View(model);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
