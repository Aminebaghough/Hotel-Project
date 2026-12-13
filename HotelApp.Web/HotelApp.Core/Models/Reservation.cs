using HotelApp.Core.Enums;
using HotelApp.Core.Interfaces;

namespace HotelApp.Core.Models;

public class Reservation : IAffichable
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int ChambreId { get; set; }
    public DateTime DateArrivee { get; set; }
    public DateTime DateDepart { get; set; }
    public int NbPersonnes { get; set; }
    public string Statut { get; set; } = StatutReservation.EnAttente;
    public decimal MontantTotal { get; set; }
    public string CodeQR { get; set; } = string.Empty;
    public DateTime DateCreation { get; set; } = DateTime.Now;

    public Client? Client { get; set; }
    public Chambre? Chambre { get; set; }
    public TypeChambre? TypeChambre { get; set; }
    public List<Paiement> Paiements { get; set; } = new();

    public int NombreNuits => Math.Max(0, (DateDepart.Date - DateArrivee.Date).Days);

    public decimal MontantPaye => Paiements.Sum(p => p.Montant);

    public decimal SoldeRestant => Math.Max(0m, MontantTotal - MontantPaye);

    /// <summary>
    /// Vérifie si la réservation peut être annulée selon les règles de l'hôtel.
    /// </summary>
    public bool EstAnnulable(DateTime dateCourante) =>
        (Statut == StatutReservation.EnAttente || Statut == StatutReservation.Confirmee)
        && DateArrivee.Date > dateCourante.Date;

    public string AfficherResume() =>
        $"Réservation #{Id} - {TypeChambre?.Libelle ?? "Chambre"} du {DateArrivee:dd/MM/yyyy} au {DateDepart:dd/MM/yyyy} ({Statut})";

    public override string ToString() => AfficherResume();
}

public class Paiement
{
    private decimal _montant;

    public int Id { get; set; }
    public int ReservationId { get; set; }

    public decimal Montant
    {
        get => _montant;
        set => _montant = value > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Montant), "Le montant du paiement doit être positif.");
    }

    public string Mode { get; set; } = ModePaiement.EnLigne;
    public DateTime DatePaiement { get; set; } = DateTime.Now;
    public string? Reference { get; set; }
}

public class Alerte
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime DateCreation { get; set; } = DateTime.Now;
    public bool Lue { get; set; }
}
