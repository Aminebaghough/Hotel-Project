using System.Security.Claims;
using HotelApp.Core.Enums;
using HotelApp.Core.Interfaces;
using HotelApp.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelApp.Web.Controllers;

public class ReservationController : Controller
{
    private readonly IReservationService _reservationService;

    public ReservationController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    [HttpGet]
    public IActionResult Rechercher(DateTime? dateArrivee, DateTime? dateDepart, int? nbPersonnes, int? typeChambreId)
    {
        var vm = new RechercheDisponibiliteViewModel
        {
            DateArrivee = dateArrivee ?? DateTime.Today.AddDays(1),
            DateDepart = dateDepart ?? DateTime.Today.AddDays(3),
            NbPersonnes = nbPersonnes ?? 2,
            TypeChambreId = typeChambreId,
            TousLesTypes = _reservationService.GetTypesChambres()
        };

        if (dateArrivee.HasValue && dateDepart.HasValue && nbPersonnes.HasValue)
        {
            ExecuterRecherche(vm);
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Rechercher(RechercheDisponibiliteViewModel model)
    {
        model.TousLesTypes = _reservationService.GetTypesChambres();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        ExecuterRecherche(model);
        return View(model);
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpGet]
    public IActionResult Reserver(int typeChambreId, DateTime dateArrivee, DateTime dateDepart, int nbPersonnes)
    {
        var typeChambre = _reservationService.GetTypeChambreById(typeChambreId);
        if (typeChambre is null)
        {
            TempData["ErrorMessage"] = "Type de chambre introuvable.";
            return RedirectToAction(nameof(Rechercher));
        }

        var (isValid, errorMessage, resultats) = _reservationService.RechercherDisponibilite(
            dateArrivee, dateDepart, nbPersonnes, typeChambreId);

        if (!isValid || resultats.Count == 0)
        {
            TempData["ErrorMessage"] = errorMessage ?? "Aucune chambre disponible pour ce type sur cette période.";
            return RedirectToAction(nameof(Rechercher), new { dateArrivee, dateDepart, nbPersonnes, typeChambreId });
        }

        var vm = new ConfirmerReservationViewModel
        {
            TypeChambreId = typeChambreId,
            DateArrivee = dateArrivee.Date,
            DateDepart = dateDepart.Date,
            NbPersonnes = nbPersonnes,
            TypeChambre = typeChambre,
            PayerAcompte = true,
            ModePaiementSelectionne = ModePaiement.CarteBancaire
        };

        return View(vm);
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reserver(ConfirmerReservationViewModel model)
    {
        model.TypeChambre = _reservationService.GetTypeChambreById(model.TypeChambreId);
        if (!ModelState.IsValid || model.TypeChambre is null)
        {
            return View(model);
        }

        var clientId = GetCurrentClientId();
        var result = await _reservationService.CreerReservationAsync(
            clientId,
            model.TypeChambreId,
            model.DateArrivee,
            model.DateDepart,
            model.NbPersonnes,
            model.PayerAcompte,
            model.ModePaiementSelectionne);

        if (!result.Success || result.Reservation is null)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = "Votre réservation est enregistrée ! Un bon de réservation PDF avec QR Code est prêt ci-dessous.";
        return RedirectToAction(nameof(Details), new { id = result.Reservation.Id });
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpGet]
    public IActionResult MesReservations(string? statut, string? recherche, int page = 1)
    {
        var clientId = GetCurrentClientId();
        var paged = _reservationService.GetMesReservations(clientId, statut, recherche, page, pageSize: 5);

        var vm = new MesReservationsViewModel
        {
            PageResult = paged,
            StatutFiltre = statut,
            Recherche = recherche
        };

        return View(vm);
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpGet]
    public IActionResult Details(int id)
    {
        var clientId = GetCurrentClientId();
        var reservation = _reservationService.GetDetailReservation(id, clientId);
        if (reservation is null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var clientId = GetCurrentClientId();
        var result = await _reservationService.AnnulerReservationAsync(id, clientId);

        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpGet]
    public IActionResult TelechargerPdf(int id)
    {
        var clientId = GetCurrentClientId();
        var pdfBytes = _reservationService.GenererBonPdf(id, clientId, out _);
        if (pdfBytes is null)
        {
            return NotFound();
        }

        return File(pdfBytes, "application/pdf", $"bon-reservation-{id}.pdf");
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpGet]
    public IActionResult QrCode(int id)
    {
        var clientId = GetCurrentClientId();
        var qrBytes = _reservationService.GenererQrCodeReservation(id, clientId);
        if (qrBytes is null)
        {
            return NotFound();
        }

        return File(qrBytes, "image/png");
    }

    private void ExecuterRecherche(RechercheDisponibiliteViewModel vm)
    {
        var (isValid, errorMessage, resultats) = _reservationService.RechercherDisponibilite(
            vm.DateArrivee, vm.DateDepart, vm.NbPersonnes, vm.TypeChambreId);

        vm.RechercheEffectuee = true;
        vm.MessageErreur = isValid ? null : errorMessage;
        vm.Resultats = resultats;
    }

    private int GetCurrentClientId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : 0;
    }
}
