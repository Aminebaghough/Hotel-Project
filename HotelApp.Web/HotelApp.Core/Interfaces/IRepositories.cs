using HotelApp.Core.Models;
using HotelApp.Core.Records;

namespace HotelApp.Core.Interfaces;

public interface IClientRepository : IRepository<Client>
{
    Client? GetByEmail(string email);
    bool EmailExists(string email);
}

public interface ITypeChambreRepository : IRepository<TypeChambre>
{
    IReadOnlyList<TypeChambre> GetAllWithImages();
    TypeChambre? GetByIdWithImages(int id);
}

public interface IChambreRepository : IRepository<Chambre>
{
    IReadOnlyList<Chambre> GetChambresLibres(int typeChambreId, DateTime dateArrivee, DateTime dateDepart);
    IReadOnlyList<DisponibiliteResult> GetDisponibilitesParType(DateTime dateArrivee, DateTime dateDepart, int nbPersonnes);
}

public interface IReservationRepository : IRepository<Reservation>
{
    PagedResult<Reservation> GetByClientPaged(int clientId, string? statut, string? recherche, int page, int pageSize);
    Reservation? GetDetailById(int id);
    int CreerReservationTransactionnelle(Reservation reservation, Paiement? acompte, Alerte? alerte);
    bool AnnulerReservation(int reservationId, int clientId, Alerte? alerte);
}
