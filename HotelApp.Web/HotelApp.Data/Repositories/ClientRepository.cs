using HotelApp.Core.Enums;
using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace HotelApp.Data.Repositories;

/// <summary>
/// Repository ADO.NET pour la gestion des clients dans la table Utilisateur.
/// </summary>
public sealed class ClientRepository : BaseAdoRepository, IClientRepository
{
    public ClientRepository(IConfiguration configuration) : base(configuration)
    {
    }

    public IEnumerable<Client> GetAll()
    {
        var clients = new List<Client>();
        const string sql = @"SELECT Id, Nom, Prenom, Email, PasswordHash, Telephone, Adresse, CinPasseport, Actif
                             FROM dbo.Utilisateur
                             WHERE Role = @Role
                             ORDER BY Nom, Prenom";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Role", RoleUtilisateur.Client);
        cn.Open();

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            clients.Add(MapClient(reader));
        }

        return clients;
    }

    public Client? GetById(int id)
    {
        const string sql = @"SELECT Id, Nom, Prenom, Email, PasswordHash, Telephone, Adresse, CinPasseport, Actif
                             FROM dbo.Utilisateur
                             WHERE Id = @Id AND Role = @Role";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Role", RoleUtilisateur.Client);
        cn.Open();

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapClient(reader) : null;
    }

    public Client? GetByEmail(string email)
    {
        const string sql = @"SELECT Id, Nom, Prenom, Email, PasswordHash, Telephone, Adresse, CinPasseport, Actif
                             FROM dbo.Utilisateur
                             WHERE Email = @Email AND Role = @Role";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Email", email.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("@Role", RoleUtilisateur.Client);
        cn.Open();

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapClient(reader) : null;
    }

    public bool EmailExists(string email)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.Utilisateur WHERE Email = @Email";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Email", email.Trim().ToLowerInvariant());
        cn.Open();

        var count = Convert.ToInt32(cmd.ExecuteScalar());
        return count > 0;
    }

    public int Add(Client entity)
    {
        const string sql = @"INSERT INTO dbo.Utilisateur (Nom, Prenom, Email, PasswordHash, Role, Telephone, Adresse, CinPasseport, Actif)
                             VALUES (@Nom, @Prenom, @Email, @PasswordHash, @Role, @Telephone, @Adresse, @CinPasseport, @Actif);
                             SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Nom", entity.Nom);
        cmd.Parameters.AddWithValue("@Prenom", entity.Prenom);
        cmd.Parameters.AddWithValue("@Email", entity.Email);
        cmd.Parameters.AddWithValue("@PasswordHash", entity.PasswordHash);
        cmd.Parameters.AddWithValue("@Role", entity.GetRole());
        cmd.Parameters.AddWithValue("@Telephone", (object?)entity.Telephone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Adresse", (object?)entity.Adresse ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CinPasseport", (object?)entity.CinPasseport ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Actif", entity.Actif);

        cn.Open();
        var newId = Convert.ToInt32(cmd.ExecuteScalar());
        entity.Id = newId;
        return newId;
    }

    public void Update(Client entity)
    {
        const string sql = @"UPDATE dbo.Utilisateur
                             SET Nom = @Nom,
                                 Prenom = @Prenom,
                                 Telephone = @Telephone,
                                 Adresse = @Adresse,
                                 CinPasseport = @CinPasseport
                             WHERE Id = @Id AND Role = @Role";

        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", entity.Id);
        cmd.Parameters.AddWithValue("@Role", RoleUtilisateur.Client);
        cmd.Parameters.AddWithValue("@Nom", entity.Nom);
        cmd.Parameters.AddWithValue("@Prenom", entity.Prenom);
        cmd.Parameters.AddWithValue("@Telephone", (object?)entity.Telephone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Adresse", (object?)entity.Adresse ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CinPasseport", (object?)entity.CinPasseport ?? DBNull.Value);

        cn.Open();
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        const string sql = "UPDATE dbo.Utilisateur SET Actif = 0 WHERE Id = @Id AND Role = @Role";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Role", RoleUtilisateur.Client);
        cn.Open();
        cmd.ExecuteNonQuery();
    }

    private static Client MapClient(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(reader.GetOrdinal("Id")),
        Nom = reader.GetString(reader.GetOrdinal("Nom")),
        Prenom = reader.GetString(reader.GetOrdinal("Prenom")),
        Email = reader.GetString(reader.GetOrdinal("Email")),
        PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
        Telephone = reader.IsDBNull(reader.GetOrdinal("Telephone")) ? null : reader.GetString(reader.GetOrdinal("Telephone")),
        Adresse = reader.IsDBNull(reader.GetOrdinal("Adresse")) ? null : reader.GetString(reader.GetOrdinal("Adresse")),
        CinPasseport = reader.IsDBNull(reader.GetOrdinal("CinPasseport")) ? null : reader.GetString(reader.GetOrdinal("CinPasseport")),
        Actif = reader.GetBoolean(reader.GetOrdinal("Actif"))
    };
}
