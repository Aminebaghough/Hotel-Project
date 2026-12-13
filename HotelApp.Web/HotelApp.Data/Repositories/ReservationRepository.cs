using System.Data;
using HotelApp.Core.Enums;
using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using HotelApp.Core.Records;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace HotelApp.Data.Repositories;

/// <summary>
/// Repository ADO.NET pour les réservations : pagination OFFSET/FETCH, transactions SQL, détails.
/// </summary>
public sealed class ReservationRepository : BaseAdoRepository, IReservationRepository
{
    public ReservationRepository(IConfiguration configuration) : base(configuration)
    {
    }

    public IEnumerable<Reservation> GetAll()
    {
        var list = new List<Reservation>();
        const string sql = @"SELECT Id, ClientId, ChambreId, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, CodeQR, DateCreation
                             FROM dbo.Reservation ORDER BY DateCreation DESC";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(MapReservationBase(reader));
        }
        return list;
    }

    public Reservation? GetById(int id) => GetDetailById(id);

    /// <summary>
    /// Pagination côté base de données (Section 3.3 du rapport : OFFSET / FETCH).
    /// </summary>
    public PagedResult<Reservation> GetByClientPaged(int clientId, string? statut, string? recherche, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        const string whereClause = @"
            WHERE r.ClientId = @ClientId
              AND (@Statut IS NULL OR r.Statut = @Statut)
              AND (@Recherche IS NULL
                   OR CAST(r.Id AS NVARCHAR(20)) LIKE '%' + @Recherche + '%'
                   OR tc.Libelle LIKE '%' + @Recherche + '%'
                   OR c.Numero LIKE '%' + @Recherche + '%'
                   OR r.CodeQR LIKE '%' + @Recherche + '%')";

        var sqlCount = $@"
            SELECT COUNT(1)
            FROM dbo.Reservation r
            INNER JOIN dbo.Chambre c ON c.Id = r.ChambreId
            INNER JOIN dbo.TypeChambre tc ON tc.Id = c.TypeChambreId
            {whereClause};";

        var sqlData = $@"
            SELECT r.Id, r.ClientId, r.ChambreId, r.DateArrivee, r.DateDepart, r.NbPersonnes,
                   r.Statut, r.MontantTotal, r.CodeQR, r.DateCreation,
                   c.Numero AS ChambreNumero, c.Etage AS ChambreEtage, c.Statut AS ChambreStatut, c.TypeChambreId,
                   tc.Libelle AS TypeLibelle, tc.Description AS TypeDescription, tc.Capacite AS TypeCapacite, tc.TarifNuit,
                   ISNULL((SELECT SUM(p.Montant) FROM dbo.Paiement p WHERE p.ReservationId = r.Id), 0) AS TotalPaye
            FROM dbo.Reservation r
            INNER JOIN dbo.Chambre c ON c.Id = r.ChambreId
            INNER JOIN dbo.TypeChambre tc ON tc.Id = c.TypeChambreId
            {whereClause}
            ORDER BY r.DateCreation DESC
            OFFSET (@Page - 1) * @Taille ROWS FETCH NEXT @Taille ROWS ONLY;";

        using var cn = CreateConnection();
        cn.Open();

        var statutParam = string.IsNullOrWhiteSpace(statut) ? null : statut.Trim();
        var rechercheParam = string.IsNullOrWhiteSpace(recherche) ? null : recherche.Trim();

        int totalCount;
        using (var cmdCount = new SqlCommand(sqlCount, cn))
        {
            cmdCount.Parameters.AddWithValue("@ClientId", clientId);
            cmdCount.Parameters.AddWithValue("@Statut", (object?)statutParam ?? DBNull.Value);
            cmdCount.Parameters.AddWithValue("@Recherche", (object?)rechercheParam ?? DBNull.Value);
            totalCount = Convert.ToInt32(cmdCount.ExecuteScalar());
        }

        var items = new List<Reservation>();
        using (var cmdData = new SqlCommand(sqlData, cn))
        {
            cmdData.Parameters.AddWithValue("@ClientId", clientId);
            cmdData.Parameters.AddWithValue("@Statut", (object?)statutParam ?? DBNull.Value);
            cmdData.Parameters.AddWithValue("@Recherche", (object?)rechercheParam ?? DBNull.Value);
            cmdData.Parameters.AddWithValue("@Page", page);
            cmdData.Parameters.AddWithValue("@Taille", pageSize);

            using var reader = cmdData.ExecuteReader();
            while (reader.Read())
            {
                var res = MapReservationWithDetails(reader);
                var totalPaye = reader.GetDecimal(reader.GetOrdinal("TotalPaye"));
                if (totalPaye > 0)
                {
                    res.Paiements.Add(new Paiement
                    {
                        ReservationId = res.Id,
                        Montant = totalPaye,
                        Mode = ModePaiement.EnLigne
                    });
                }
                items.Add(res);
            }
        }

        return new PagedResult<Reservation>(items, page, pageSize, totalCount);
    }

    public Reservation? GetDetailById(int id)
    {
        const string sql = @"
            SELECT r.Id, r.ClientId, r.ChambreId, r.DateArrivee, r.DateDepart, r.NbPersonnes,
                   r.Statut, r.MontantTotal, r.CodeQR, r.DateCreation,
                   u.Nom AS ClientNom, u.Prenom AS ClientPrenom, u.Email AS ClientEmail,
                   u.Telephone AS ClientTelephone, u.Adresse AS ClientAdresse, u.CinPasseport AS ClientCin,
                   c.Numero AS ChambreNumero, c.Etage AS ChambreEtage, c.Statut AS ChambreStatut, c.TypeChambreId,
                   tc.Libelle AS TypeLibelle, tc.Description AS TypeDescription, tc.Capacite AS TypeCapacite, tc.TarifNuit
            FROM dbo.Reservation r
            INNER JOIN dbo.Utilisateur u ON u.Id = r.ClientId
            INNER JOIN dbo.Chambre c ON c.Id = r.ChambreId
            INNER JOIN dbo.TypeChambre tc ON tc.Id = c.TypeChambreId
            WHERE r.Id = @Id;";

        const string sqlPaiements = @"
            SELECT Id, ReservationId, Montant, Mode, DatePaiement, Reference
            FROM dbo.Paiement
            WHERE ReservationId = @ReservationId
            ORDER BY DatePaiement DESC;";

        const string sqlImages = @"
            SELECT Id, TypeChambreId, Chemin
            FROM dbo.ImageChambre
            WHERE TypeChambreId = @TypeId
            ORDER BY Id;";

        using var cn = CreateConnection();
        cn.Open();

        Reservation? reservation = null;
        using (var cmd = new SqlCommand(sql, cn))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                reservation = MapReservationWithDetails(reader);
                reservation.Client = new Client
                {
                    Id = reservation.ClientId,
                    Nom = reader.GetString(reader.GetOrdinal("ClientNom")),
                    Prenom = reader.GetString(reader.GetOrdinal("ClientPrenom")),
                    Email = reader.GetString(reader.GetOrdinal("ClientEmail")),
                    Telephone = reader.IsDBNull(reader.GetOrdinal("ClientTelephone")) ? null : reader.GetString(reader.GetOrdinal("ClientTelephone")),
                    Adresse = reader.IsDBNull(reader.GetOrdinal("ClientAdresse")) ? null : reader.GetString(reader.GetOrdinal("ClientAdresse")),
                    CinPasseport = reader.IsDBNull(reader.GetOrdinal("ClientCin")) ? null : reader.GetString(reader.GetOrdinal("ClientCin"))
                };
            }
        }

        if (reservation is null) return null;

        using (var cmdPay = new SqlCommand(sqlPaiements, cn))
        {
            cmdPay.Parameters.AddWithValue("@ReservationId", id);
            using var readerPay = cmdPay.ExecuteReader();
            while (readerPay.Read())
            {
                reservation.Paiements.Add(new Paiement
                {
                    Id = readerPay.GetInt32(readerPay.GetOrdinal("Id")),
                    ReservationId = readerPay.GetInt32(readerPay.GetOrdinal("ReservationId")),
                    Montant = readerPay.GetDecimal(readerPay.GetOrdinal("Montant")),
                    Mode = readerPay.GetString(readerPay.GetOrdinal("Mode")),
                    DatePaiement = readerPay.GetDateTime(readerPay.GetOrdinal("DatePaiement")),
                    Reference = readerPay.IsDBNull(readerPay.GetOrdinal("Reference")) ? null : readerPay.GetString(readerPay.GetOrdinal("Reference"))
                });
            }
        }

        if (reservation.TypeChambre is not null)
        {
            using var cmdImg = new SqlCommand(sqlImages, cn);
            cmdImg.Parameters.AddWithValue("@TypeId", reservation.TypeChambre.Id);
            using var readerImg = cmdImg.ExecuteReader();
            while (readerImg.Read())
            {
                reservation.TypeChambre.Images.Add(new ImageChambre
                {
                    Id = readerImg.GetInt32(readerImg.GetOrdinal("Id")),
                    TypeChambreId = reservation.TypeChambre.Id,
                    Chemin = readerImg.GetString(readerImg.GetOrdinal("Chemin"))
                });
            }
        }

        return reservation;
    }

    /// <summary>
    /// Crée la réservation, le paiement éventuel et l'alerte dans une SqlTransaction (RG1, RG5, RG6).
    /// Vérifie à nouveau la disponibilité sous verrou pour éviter toute double réservation concurrente.
    /// </summary>
    public int CreerReservationTransactionnelle(Reservation reservation, Paiement? acompte, Alerte? alerte)
    {
        using var cn = CreateConnection();
        cn.Open();
        using var tx = cn.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            // Vérification atomique d'une chambre disponible (ou re-vérification de la chambre choisie)
            const string sqlCheck = @"
                SELECT COUNT(1)
                FROM dbo.Chambre c WITH (UPDLOCK, HOLDLOCK)
                WHERE c.Id = @ChambreId
                  AND c.Statut <> @StatutMaintenance
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.Reservation r
                      WHERE r.ChambreId = c.Id
                        AND r.Statut <> @StatutAnnulee
                        AND r.DateArrivee < @DateDepart
                        AND @DateArrivee < r.DateDepart
                  );";

            using (var cmdCheck = new SqlCommand(sqlCheck, cn, tx))
            {
                cmdCheck.Parameters.AddWithValue("@ChambreId", reservation.ChambreId);
                cmdCheck.Parameters.AddWithValue("@StatutMaintenance", StatutChambre.Maintenance);
                cmdCheck.Parameters.AddWithValue("@StatutAnnulee", StatutReservation.Annulee);
                cmdCheck.Parameters.AddWithValue("@DateArrivee", reservation.DateArrivee.Date);
                cmdCheck.Parameters.AddWithValue("@DateDepart", reservation.DateDepart.Date);

                var disponible = Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0;
                if (!disponible)
                {
                    throw new InvalidOperationException("La chambre sélectionnée n'est plus disponible sur cette période.");
                }
            }

            const string sqlInsertRes = @"
                INSERT INTO dbo.Reservation (ClientId, ChambreId, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, CodeQR, DateCreation)
                VALUES (@ClientId, @ChambreId, @DateArrivee, @DateDepart, @NbPersonnes, @Statut, @MontantTotal, @CodeQR, @DateCreation);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int reservationId;
            using (var cmdRes = new SqlCommand(sqlInsertRes, cn, tx))
            {
                cmdRes.Parameters.AddWithValue("@ClientId", reservation.ClientId);
                cmdRes.Parameters.AddWithValue("@ChambreId", reservation.ChambreId);
                cmdRes.Parameters.AddWithValue("@DateArrivee", reservation.DateArrivee.Date);
                cmdRes.Parameters.AddWithValue("@DateDepart", reservation.DateDepart.Date);
                cmdRes.Parameters.AddWithValue("@NbPersonnes", reservation.NbPersonnes);
                cmdRes.Parameters.AddWithValue("@Statut", reservation.Statut);
                cmdRes.Parameters.AddWithValue("@MontantTotal", reservation.MontantTotal);
                cmdRes.Parameters.AddWithValue("@CodeQR", reservation.CodeQR);
                cmdRes.Parameters.AddWithValue("@DateCreation", reservation.DateCreation);

                reservationId = Convert.ToInt32(cmdRes.ExecuteScalar());
                reservation.Id = reservationId;
            }

            if (acompte is not null)
            {
                if (acompte.Montant > reservation.MontantTotal)
                {
                    throw new InvalidOperationException("La somme des paiements ne peut pas dépasser le montant total (RG6).");
                }

                const string sqlInsertPay = @"
                    INSERT INTO dbo.Paiement (ReservationId, Montant, Mode, DatePaiement, Reference)
                    VALUES (@ReservationId, @Montant, @Mode, @DatePaiement, @Reference);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                using var cmdPay = new SqlCommand(sqlInsertPay, cn, tx);
                cmdPay.Parameters.AddWithValue("@ReservationId", reservationId);
                cmdPay.Parameters.AddWithValue("@Montant", acompte.Montant);
                cmdPay.Parameters.AddWithValue("@Mode", acompte.Mode);
                cmdPay.Parameters.AddWithValue("@DatePaiement", acompte.DatePaiement);
                cmdPay.Parameters.AddWithValue("@Reference", (object?)acompte.Reference ?? DBNull.Value);

                acompte.ReservationId = reservationId;
                acompte.Id = Convert.ToInt32(cmdPay.ExecuteScalar());
            }

            if (alerte is not null)
            {
                const string sqlInsertAlerte = @"
                    INSERT INTO dbo.Alerte (Type, Message, DateCreation, Lue)
                    VALUES (@Type, @Message, @DateCreation, 0);";

                using var cmdAlerte = new SqlCommand(sqlInsertAlerte, cn, tx);
                cmdAlerte.Parameters.AddWithValue("@Type", alerte.Type);
                cmdAlerte.Parameters.AddWithValue("@Message", alerte.Message);
                cmdAlerte.Parameters.AddWithValue("@DateCreation", alerte.DateCreation);
                cmdAlerte.ExecuteNonQuery();
            }

            tx.Commit();
            return reservationId;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public bool AnnulerReservation(int reservationId, int clientId, Alerte? alerte)
    {
        using var cn = CreateConnection();
        cn.Open();
        using var tx = cn.BeginTransaction();

        try
        {
            const string sqlUpdate = @"
                UPDATE dbo.Reservation
                SET Statut = @StatutAnnulee
                WHERE Id = @Id
                  AND ClientId = @ClientId
                  AND Statut IN (@StatutEnAttente, @StatutConfirmee)
                  AND DateArrivee > CAST(GETDATE() AS DATE);";

            int rows;
            using (var cmd = new SqlCommand(sqlUpdate, cn, tx))
            {
                cmd.Parameters.AddWithValue("@StatutAnnulee", StatutReservation.Annulee);
                cmd.Parameters.AddWithValue("@Id", reservationId);
                cmd.Parameters.AddWithValue("@ClientId", clientId);
                cmd.Parameters.AddWithValue("@StatutEnAttente", StatutReservation.EnAttente);
                cmd.Parameters.AddWithValue("@StatutConfirmee", StatutReservation.Confirmee);
                rows = cmd.ExecuteNonQuery();
            }

            if (rows == 0)
            {
                tx.Rollback();
                return false;
            }

            if (alerte is not null)
            {
                const string sqlAlerte = @"INSERT INTO dbo.Alerte (Type, Message, DateCreation, Lue)
                                           VALUES (@Type, @Message, @DateCreation, 0);";
                using var cmdAlerte = new SqlCommand(sqlAlerte, cn, tx);
                cmdAlerte.Parameters.AddWithValue("@Type", alerte.Type);
                cmdAlerte.Parameters.AddWithValue("@Message", alerte.Message);
                cmdAlerte.Parameters.AddWithValue("@DateCreation", alerte.DateCreation);
                cmdAlerte.ExecuteNonQuery();
            }

            tx.Commit();
            return true;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public int Add(Reservation entity) => CreerReservationTransactionnelle(entity, null, null);

    public void Update(Reservation entity)
    {
        const string sql = @"UPDATE dbo.Reservation
                             SET Statut = @Statut, MontantTotal = @MontantTotal, CodeQR = @CodeQR
                             WHERE Id = @Id";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", entity.Id);
        cmd.Parameters.AddWithValue("@Statut", entity.Statut);
        cmd.Parameters.AddWithValue("@MontantTotal", entity.MontantTotal);
        cmd.Parameters.AddWithValue("@CodeQR", entity.CodeQR);
        cn.Open();
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        const string sql = "UPDATE dbo.Reservation SET Statut = @Statut WHERE Id = @Id";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Statut", StatutReservation.Annulee);
        cn.Open();
        cmd.ExecuteNonQuery();
    }

    private static Reservation MapReservationBase(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(reader.GetOrdinal("Id")),
        ClientId = reader.GetInt32(reader.GetOrdinal("ClientId")),
        ChambreId = reader.GetInt32(reader.GetOrdinal("ChambreId")),
        DateArrivee = reader.GetDateTime(reader.GetOrdinal("DateArrivee")),
        DateDepart = reader.GetDateTime(reader.GetOrdinal("DateDepart")),
        NbPersonnes = reader.GetInt32(reader.GetOrdinal("NbPersonnes")),
        Statut = reader.GetString(reader.GetOrdinal("Statut")),
        MontantTotal = reader.GetDecimal(reader.GetOrdinal("MontantTotal")),
        CodeQR = reader.IsDBNull(reader.GetOrdinal("CodeQR")) ? string.Empty : reader.GetString(reader.GetOrdinal("CodeQR")),
        DateCreation = reader.GetDateTime(reader.GetOrdinal("DateCreation"))
    };

    private static Reservation MapReservationWithDetails(SqlDataReader reader)
    {
        var res = MapReservationBase(reader);
        var typeId = reader.GetInt32(reader.GetOrdinal("TypeChambreId"));
        var typeChambre = new TypeChambre
        {
            Id = typeId,
            Libelle = reader.GetString(reader.GetOrdinal("TypeLibelle")),
            Description = reader.IsDBNull(reader.GetOrdinal("TypeDescription")) ? string.Empty : reader.GetString(reader.GetOrdinal("TypeDescription")),
            Capacite = reader.GetInt32(reader.GetOrdinal("TypeCapacite")),
            TarifNuit = reader.GetDecimal(reader.GetOrdinal("TarifNuit"))
        };

        res.TypeChambre = typeChambre;
        res.Chambre = new Chambre
        {
            Id = res.ChambreId,
            Numero = reader.GetString(reader.GetOrdinal("ChambreNumero")),
            Etage = reader.GetInt32(reader.GetOrdinal("ChambreEtage")),
            Statut = reader.GetString(reader.GetOrdinal("ChambreStatut")),
            TypeChambreId = typeId,
            TypeChambre = typeChambre
        };

        return res;
    }
}
