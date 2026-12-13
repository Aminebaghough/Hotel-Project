using HotelApp.Core.Interfaces;
using HotelApp.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelApp.Web.Controllers;

public class ChambresController : Controller
{
    private readonly IReservationService _reservationService;

    public ChambresController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    public IActionResult Index(int? capaciteMin, decimal? tarifMax)
    {
        var types = _reservationService.GetTypesChambres().AsEnumerable();

        if (capaciteMin.HasValue && capaciteMin.Value > 0)
        {
            types = types.Where(t => t.Capacite >= capaciteMin.Value);
        }

        if (tarifMax.HasValue && tarifMax.Value > 0)
        {
            types = types.Where(t => t.TarifNuit <= tarifMax.Value);
        }

        var vm = new ChambresIndexViewModel
        {
            TypesChambres = types.ToList(),
            CapaciteMin = capaciteMin,
            TarifMax = tarifMax
        };

        return View(vm);
    }

    public IActionResult Details(int id)
    {
        var typeChambre = _reservationService.GetTypeChambreById(id);
        if (typeChambre is null)
        {
            return NotFound();
        }

        return View(typeChambre);
    }
}
