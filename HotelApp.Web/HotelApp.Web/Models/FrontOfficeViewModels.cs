using System.ComponentModel.DataAnnotations;
using HotelApp.Core.Enums;
using HotelApp.Core.Models;
using HotelApp.Core.Records;

namespace HotelApp.Web.Models;

public class HomeIndexViewModel
{
    public IReadOnlyList<TypeChambre> TypesChambres { get; set; } = Array.Empty<TypeChambre>();
    public DateTime DateArrivee { get; set; } = DateTime.Today.AddDays(1);
    public DateTime DateDepart { get; set; } = DateTime.Today.AddDays(3);
    public int NbPersonnes { get; set; } = 2;
}

public class ChambresIndexViewModel
{
    public IReadOnlyList<TypeChambre> TypesChambres { get; set; } = Array.Empty<TypeChambre>();
    public int? CapaciteMin { get; set; }
    public decimal? TarifMax { get; set; }
}

public class RechercheDisponibiliteViewModel
{
    [Required(ErrorMessage = "La date d'arrivée est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date d'arrivée")]
    public DateTime DateArrivee { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "La date de départ est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date de départ")]
    public DateTime DateDepart { get; set; } = DateTime.Today.AddDays(3);

    [Required(ErrorMessage = "Le nombre de personnes est obligatoire.")]
    [Range(1, 10, ErrorMessage = "Le nombre de personnes doit être compris entre 1 et 10.")]
    [Display(Name = "Nombre de personnes")]
    public int NbPersonnes { get; set; } = 2;

    [Display(Name = "Type de chambre (optionnel)")]
    public int? TypeChambreId { get; set; }

    public bool RechercheEffectuee { get; set; }
    public string? MessageErreur { get; set; }
    public IReadOnlyList<TypeChambre> TousLesTypes { get; set; } = Array.Empty<TypeChambre>();
    public IReadOnlyList<DisponibiliteResult> Resultats { get; set; } = Array.Empty<DisponibiliteResult>();
}

public class ConfirmerReservationViewModel
{
    [Required]
    public int TypeChambreId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime DateArrivee { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime DateDepart { get; set; }

    [Required]
    [Range(1, 10)]
    public int NbPersonnes { get; set; }

    [Display(Name = "Régler un acompte de 30 % maintenant pour confirmer immédiatement")]
    public bool PayerAcompte { get; set; } = true;

    [Display(Name = "Mode de paiement")]
    public string ModePaiementSelectionne { get; set; } = ModePaiement.CarteBancaire;

    public TypeChambre? TypeChambre { get; set; }
    public int NbNuits => Math.Max(0, (DateDepart.Date - DateArrivee.Date).Days);
    public decimal MontantTotal => TypeChambre is not null && NbNuits > 0 ? TypeChambre.CalculerMontant(NbNuits) : 0m;
    public decimal MontantAcompte => Math.Round(MontantTotal * 0.30m, 2, MidpointRounding.AwayFromZero);
}

public class MesReservationsViewModel
{
    public PagedResult<Reservation> PageResult { get; set; } = new(Array.Empty<Reservation>(), 1, 5, 0);
    public string? StatutFiltre { get; set; }
    public string? Recherche { get; set; }
}
