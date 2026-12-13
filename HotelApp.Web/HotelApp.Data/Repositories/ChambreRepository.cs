using HotelApp.Core.Enums;
using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using HotelApp.Core.Records;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace HotelApp.Data.Repositories;

/// <summary>
/// Repository ADO.NET pour la disponibilité et la gestion des chambres (RG1, RG3, RG7).
/// </summary>
public sealed class ChambreRepository : BaseAdoRepository, IChambreRepository
{
    private readonly ITypeChambreRepository _typeChambreRepository;

    public ChambreRepository(IConfiguration configuration, ITypeChambreRepository typeChambreRepository)
        : base(configuration)
    {
        _typeChambreRepository = typeChambreRepository;
    }

    public IEnumerable<Chambre> GetAll()
    {
        var chambres = new List<Chambre>();
        const string sql = "SELECT Id, Numero, Etage, Statut, TypeChambreId FROM dbo.Chambre ORDER BY Numero";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cn.Open();

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            chambres.Add(MapChambre(reader));
        }
        return chambres;
    }

    public Chambre? GetById(int id)
    {
        const string sql = "SELECT Id, Numero, Etage, Statut, TypeChambreId FROM dbo.Chambre WHERE Id = @Id";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapChambre(reader) : null;
    }

    /// <summary>
    /// Vérifie la disponibilité selon les règles RG1 (non-chevauchement) et RG7 (hors maintenance).
    /// </summary>
    public IReadOnlyList<Chambre> GetChambresLibres(int typeChambreId, DateTime dateArrivee, DateTime dateDepart)
    {
        var chambres = new List<Chambre>();
        const string sql = @"
            SELECT c.Id, c.Numero, c.Etage, c.Statut, c.TypeChambreId
            FROM dbo.Chambre c
            WHERE c.TypeChambreId = @TypeId
              AND c.Statut <> @StatutMaintenance
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.Reservation r
                  WHERE r.ChambreId = c.Id
                    AND r.Statut <> @StatutAnnulee
                    AND r.DateArrivee < @DateDepart
                    AND @DateArrivee < r.DateDepart
              )
            ORDER BY c.Numero;";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@TypeId", typeChambreId);
        cmd.Parameters.AddWithValue("@StatutMaintenance", StatutChambre.Maintenance);
        cmd.Parameters.AddWithValue("@StatutAnnulee", StatutReservation.Annulee);
        cmd.Parameters.AddWithValue("@DateArrivee", dateArrivee.Date);
        cmd.Parameters.AddWithValue("@DateDepart", dateDepart.Date);

        cn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            chambres.Add(MapChambre(reader));
        }

        return chambres;
    }

    /// <summary>
    /// Retourne les types de chambres disponibles pour la période et la capacité demandées (RG1, RG3, RG4, RG7).
    /// </summary>
    public IReadOnlyList<DisponibiliteResult> GetDisponibilitesParType(DateTime dateArrivee, DateTime dateDepart, int nbPersonnes)
    {
        var nbNuits = (dateDepart.Date - dateArrivee.Date).Days;
        if (nbNuits <= 0)
        {
            return Array.Empty<DisponibiliteResult>();
        }

        var typesAvecImages = _typeChambreRepository.GetAllWithImages().ToDictionary(t => t.Id);
        var resultats = new List<DisponibiliteResult>();

        const string sql = @"
            SELECT tc.Id AS TypeChambreId, COUNT(c.Id) AS NbLibres
            FROM dbo.TypeChambre tc
            INNER JOIN dbo.Chambre c ON c.TypeChambreId = tc.Id
            WHERE tc.Capacite >= @NbPersonnes
              AND c.Statut <> @StatutMaintenance
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.Reservation r
                  WHERE r.ChambreId = c.Id
                    AND r.Statut <> @StatutAnnulee
                    AND r.DateArrivee < @DateDepart
                    AND @DateArrivee < r.DateDepart
              )
            GROUP BY tc.Id, tc.TarifNuit
            HAVING COUNT(c.Id) > 0
            ORDER BY tc.TarifNuit;";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@NbPersonnes", nbPersonnes);
        cmd.Parameters.AddWithValue("@StatutMaintenance", StatutChambre.Maintenance);
        cmd.Parameters.AddWithValue("@StatutAnnulee", StatutReservation.Annulee);
        cmd.Parameters.AddWithValue("@DateArrivee", dateArrivee.Date);
        cmd.Parameters.AddWithValue("@DateDepart", dateDepart.Date);

        cn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var typeId = reader.GetInt32(reader.GetOrdinal("TypeChambreId"));
            var nbLibres = reader.GetInt32(reader.GetOrdinal("NbLibres"));

            if (typesAvecImages.TryGetValue(typeId, out var typeChambre))
            {
                var montantTotal = typeChambre.CalculerMontant(nbNuits);
                resultats.Add(new DisponibiliteResult(typeChambre, nbLibres, nbNuits, montantTotal));
            }
        }

        return resultats;
    }

    public int Add(Chambre entity)
    {
        const string sql = @"INSERT INTO dbo.Chambre (Numero, Etage, Statut, TypeChambreId)
                             VALUES (@Numero, @Etage, @Statut, @TypeChambreId);
                             SELECT CAST(SCOPE_IDENTITY() AS INT);";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Numero", entity.Numero);
        cmd.Parameters.AddWithValue("@Etage", entity.Etage);
        cmd.Parameters.AddWithValue("@Statut", entity.Statut);
        cmd.Parameters.AddWithValue("@TypeChambreId", entity.TypeChambreId);
        cn.Open();
        entity.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return entity.Id;
    }

    public void Update(Chambre entity)
    {
        const string sql = @"UPDATE dbo.Chambre
                             SET Numero = @Numero, Etage = @Etage, Statut = @Statut, TypeChambreId = @TypeChambreId
                             WHERE Id = @Id";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", entity.Id);
        cmd.Parameters.AddWithValue("@Numero", entity.Numero);
        cmd.Parameters.AddWithValue("@Etage", entity.Etage);
        cmd.Parameters.AddWithValue("@Statut", entity.Statut);
        cmd.Parameters.AddWithValue("@TypeChambreId", entity.TypeChambreId);
        cn.Open();
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        const string sql = "DELETE FROM dbo.Chambre WHERE Id = @Id";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        cmd.ExecuteNonQuery();
    }

    private static Chambre MapChambre(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(reader.GetOrdinal("Id")),
        Numero = reader.GetString(reader.GetOrdinal("Numero")),
        Etage = reader.GetInt32(reader.GetOrdinal("Etage")),
        Statut = reader.GetString(reader.GetOrdinal("Statut")),
        TypeChambreId = reader.GetInt32(reader.GetOrdinal("TypeChambreId"))
    };
}
