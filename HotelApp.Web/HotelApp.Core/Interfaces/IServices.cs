using HotelApp.Core.Models;
using HotelApp.Core.Records;

namespace HotelApp.Core.Interfaces;

public interface IQrService
{
    byte[] GenererQr(string contenu);
}

public interface IPdfService
{
    byte[] GenererBonReservationPdf(Reservation reservation, byte[] qrCodeBytes);
}

public interface IEmailService
{
    Task<bool> EnvoyerConfirmationAsync(string to, string nomClient, Reservation reservation, byte[] pdfBytes);
    Task<bool> EnvoyerAnnulationAsync(string to, string nomClient, Reservation reservation);
}

public interface IAuthService
{
    (bool Success, string Message, Client? Client) InscrireClient(
        string nom, string prenom, string email, string motDePasse,
        string? telephone, string? adresse, string? cinPasseport);

    (bool Success, string Message, Client? Client) AuthentifierClient(string email, string motDePasse);

    Client? GetClientById(int id);

    OperationResult MettreAJourProfil(int clientId, string nom, string prenom, string? telephone, string? adresse, string? cinPasseport);
}

public interface IReservationService
{
    IReadOnlyList<TypeChambre> GetTypesChambres();
    TypeChambre? GetTypeChambreById(int id);
    (bool IsValid, string? ErrorMessage, IReadOnlyList<DisponibiliteResult> Resultats) RechercherDisponibilite(
        DateTime dateArrivee, DateTime dateDepart, int nbPersonnes, int? typeChambreId = null);

    Task<ReservationCreationResult> CreerReservationAsync(
        int clientId, int typeChambreId, DateTime dateArrivee, DateTime dateDepart,
        int nbPersonnes, bool payerAcompte, string? modePaiement);

    PagedResult<Reservation> GetMesReservations(int clientId, string? statut, string? recherche, int page, int pageSize);
    Reservation? GetDetailReservation(int reservationId, int clientId);
    Task<OperationResult> AnnulerReservationAsync(int reservationId, int clientId);
    byte[]? GenererBonPdf(int reservationId, int clientId, out Reservation? reservation);
    byte[]? GenererQrCodeReservation(int reservationId, int clientId);
}
