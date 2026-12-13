using HotelApp.Core.Enums;
using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using HotelApp.Core.Records;
using Microsoft.Extensions.Logging;

namespace HotelApp.Services;

/// <summary>
/// Service métier central de gestion des réservations front-office (RG1 à RG7).
/// </summary>
public sealed class ReservationService : IReservationService
{
    private const decimal TauxAcompte = 0.30m;

    private readonly ITypeChambreRepository _typeChambreRepository;
    private readonly IChambreRepository _chambreRepository;
    private readonly IReservationRepository _reservationRepository;
    private readonly IClientRepository _clientRepository;
    private readonly IQrService _qrService;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(
        ITypeChambreRepository typeChambreRepository,
        IChambreRepository chambreRepository,
        IReservationRepository reservationRepository,
        IClientRepository clientRepository,
        IQrService qrService,
        IPdfService pdfService,
        IEmailService emailService,
        ILogger<ReservationService> logger)
    {
        _typeChambreRepository = typeChambreRepository;
        _chambreRepository = chambreRepository;
        _reservationRepository = reservationRepository;
        _clientRepository = clientRepository;
        _qrService = qrService;
        _pdfService = pdfService;
        _emailService = emailService;
        _logger = logger;
    }

    public IReadOnlyList<TypeChambre> GetTypesChambres() => _typeChambreRepository.GetAllWithImages();

    public TypeChambre? GetTypeChambreById(int id) => _typeChambreRepository.GetByIdWithImages(id);

    public (bool IsValid, string? ErrorMessage, IReadOnlyList<DisponibiliteResult> Resultats) RechercherDisponibilite(
        DateTime dateArrivee,
        DateTime dateDepart,
        int nbPersonnes,
        int? typeChambreId = null)
    {
        // RG2 : La date de départ doit être strictement postérieure à la date d'arrivée.
        if (dateDepart.Date <= dateArrivee.Date)
        {
            return (false, "La date de départ doit être strictement postérieure à la date d'arrivée (RG2).", Array.Empty<DisponibiliteResult>());
        }

        if (dateArrivee.Date < DateTime.Today)
        {
            return (false, "La date d'arrivée ne peut pas être dans le passé.", Array.Empty<DisponibiliteResult>());
        }

        if (nbPersonnes <= 0)
        {
            return (false, "Le nombre de personnes doit être au moins 1.", Array.Empty<DisponibiliteResult>());
        }

        var resultats = _chambreRepository.GetDisponibilitesParType(dateArrivee, dateDepart, nbPersonnes);
        if (typeChambreId.HasValue)
        {
            resultats = resultats.Where(r => r.TypeChambre.Id == typeChambreId.Value).ToList();
        }

        return (true, null, resultats);
    }

    public async Task<ReservationCreationResult> CreerReservationAsync(
        int clientId,
        int typeChambreId,
        DateTime dateArrivee,
        DateTime dateDepart,
        int nbPersonnes,
        bool payerAcompte,
        string? modePaiement)
    {
        // RG2
        if (dateDepart.Date <= dateArrivee.Date)
        {
            return new ReservationCreationResult(false, "La date de départ doit être strictement postérieure à la date d'arrivée (RG2).");
        }

        if (dateArrivee.Date < DateTime.Today)
        {
            return new ReservationCreationResult(false, "La date d'arrivée ne peut pas être antérieure à aujourd'hui.");
        }

        var client = _clientRepository.GetById(clientId);
        if (client is null || !client.Actif)
        {
            return new ReservationCreationResult(false, "Compte client introuvable ou inactif.");
        }

        var typeChambre = _typeChambreRepository.GetByIdWithImages(typeChambreId);
        if (typeChambre is null)
        {
            return new ReservationCreationResult(false, "Type de chambre introuvable.");
        }

        // RG3 : Le nombre de personnes ne doit pas dépasser la capacité du type de chambre.
        if (nbPersonnes <= 0 || nbPersonnes > typeChambre.Capacite)
        {
            return new ReservationCreationResult(false,
                $"Le nombre de personnes ({nbPersonnes}) dépasse la capacité maximale ({typeChambre.Capacite}) de cette chambre (RG3).");
        }

        // RG1 & RG7 : Trouver une chambre libre hors maintenance sans chevauchement
        var chambresLibres = _chambreRepository.GetChambresLibres(typeChambreId, dateArrivee, dateDepart);
        var chambreAssignee = chambresLibres.FirstOrDefault();
        if (chambreAssignee is null)
        {
            return new ReservationCreationResult(false,
                "Aucune chambre disponible pour ce type sur la période sélectionnée (RG1).");
        }

        // RG4 : Montant total = nombre de nuits * tarif applicable
        var nbNuits = (dateDepart.Date - dateArrivee.Date).Days;
        var montantTotal = typeChambre.CalculerMontant(nbNuits);

        var codeQr = $"HTL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        // RG5 : Statut Confirmée si acompte payé, sinon EnAttente
        var reservation = new Reservation
        {
            ClientId = clientId,
            ChambreId = chambreAssignee.Id,
            DateArrivee = dateArrivee.Date,
            DateDepart = dateDepart.Date,
            NbPersonnes = nbPersonnes,
            Statut = payerAcompte ? StatutReservation.Confirmee : StatutReservation.EnAttente,
            MontantTotal = montantTotal,
            CodeQR = codeQr,
            DateCreation = DateTime.Now,
            Client = client,
            Chambre = chambreAssignee,
            TypeChambre = typeChambre
        };

        Paiement? acompte = null;
        if (payerAcompte)
        {
            var montantAcompte = Math.Round(montantTotal * TauxAcompte, 2, MidpointRounding.AwayFromZero);
            acompte = new Paiement
            {
                Montant = montantAcompte,
                Mode = string.IsNullOrWhiteSpace(modePaiement) ? ModePaiement.EnLigne : modePaiement,
                DatePaiement = DateTime.Now,
                Reference = $"ACP-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            };
        }

        var alerte = new Alerte
        {
            Type = "NouvelleReservation",
            Message = $"Nouvelle réservation web de {client.NomComplet} ({typeChambre.Libelle}, {dateArrivee:dd/MM} - {dateDepart:dd/MM}).",
            DateCreation = DateTime.Now
        };

        try
        {
            _reservationRepository.CreerReservationTransactionnelle(reservation, acompte, alerte);
            if (acompte is not null)
            {
                reservation.Paiements.Add(acompte);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de la création transactionnelle de la réservation pour client {ClientId}.", clientId);
            return new ReservationCreationResult(false, ex.Message);
        }

        // Génération PDF + QR Code et envoi asynchrone de l'e-mail de confirmation
        try
        {
            var qrBytes = _qrService.GenererQr(reservation.CodeQR);
            var pdfBytes = _pdfService.GenererBonReservationPdf(reservation, qrBytes);
            await _emailService.EnvoyerConfirmationAsync(client.Email, client.NomComplet, reservation, pdfBytes);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Réservation #{ReservationId} créée, mais erreur lors de la génération/envoi e-mail.", reservation.Id);
        }

        _logger.LogInformation("Réservation #{ReservationId} créée avec succès (Client={ClientId}, Chambre={ChambreId}).",
            reservation.Id, clientId, chambreAssignee.Id);

        return new ReservationCreationResult(true, "Votre réservation a été enregistrée avec succès.", reservation);
    }

    public PagedResult<Reservation> GetMesReservations(int clientId, string? statut, string? recherche, int page, int pageSize) =>
        _reservationRepository.GetByClientPaged(clientId, statut, recherche, page, pageSize);

    public Reservation? GetDetailReservation(int reservationId, int clientId)
    {
        var reservation = _reservationRepository.GetDetailById(reservationId);
        if (reservation is null || reservation.ClientId != clientId)
        {
            return null;
        }
        return reservation;
    }

    public async Task<OperationResult> AnnulerReservationAsync(int reservationId, int clientId)
    {
        var reservation = GetDetailReservation(reservationId, clientId);
        if (reservation is null)
        {
            return new OperationResult(false, "Réservation introuvable.");
        }

        if (!reservation.EstAnnulable(DateTime.Now))
        {
            return new OperationResult(false, "Cette réservation ne peut plus être annulée (statut ou date d'arrivée dépassée).");
        }

        var alerte = new Alerte
        {
            Type = "AnnulationWeb",
            Message = $"Réservation #{reservation.Id} annulée en ligne par {reservation.Client?.NomComplet ?? "le client"}.",
            DateCreation = DateTime.Now
        };

        var annulee = _reservationRepository.AnnulerReservation(reservationId, clientId, alerte);
        if (!annulee)
        {
            return new OperationResult(false, "Impossible d'annuler la réservation.");
        }

        if (reservation.Client is not null)
        {
            reservation.Statut = StatutReservation.Annulee;
            await _emailService.EnvoyerAnnulationAsync(reservation.Client.Email, reservation.Client.NomComplet, reservation);
        }

        _logger.LogInformation("Réservation #{ReservationId} annulée par le client {ClientId}.", reservationId, clientId);
        return new OperationResult(true, "Votre réservation a bien été annulée.");
    }

    public byte[]? GenererBonPdf(int reservationId, int clientId, out Reservation? reservation)
    {
        reservation = GetDetailReservation(reservationId, clientId);
        if (reservation is null)
        {
            return null;
        }

        var qrBytes = _qrService.GenererQr(string.IsNullOrWhiteSpace(reservation.CodeQR)
            ? $"HTL-{reservation.Id}"
            : reservation.CodeQR);

        return _pdfService.GenererBonReservationPdf(reservation, qrBytes);
    }

    public byte[]? GenererQrCodeReservation(int reservationId, int clientId)
    {
        var reservation = GetDetailReservation(reservationId, clientId);
        if (reservation is null)
        {
            return null;
        }

        var code = string.IsNullOrWhiteSpace(reservation.CodeQR) ? $"HTL-{reservation.Id}" : reservation.CodeQR;
        return _qrService.GenererQr(code);
    }
}
