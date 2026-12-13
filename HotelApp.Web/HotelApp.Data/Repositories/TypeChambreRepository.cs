using System.Data;
using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace HotelApp.Data.Repositories;

/// <summary>
/// Repository ADO.NET pour les types de chambres.
/// Illustre DataTable.Load(reader) (Cours 3 : ADO.NET).
/// </summary>
public sealed class TypeChambreRepository : BaseAdoRepository, ITypeChambreRepository
{
    public TypeChambreRepository(IConfiguration configuration) : base(configuration)
    {
    }

    public IEnumerable<TypeChambre> GetAll() => GetAllWithImages();

    public IReadOnlyList<TypeChambre> GetAllWithImages()
    {
        var types = new Dictionary<int, TypeChambre>();
        const string sqlTypes = "SELECT Id, Libelle, Description, Capacite, TarifNuit FROM dbo.TypeChambre ORDER BY TarifNuit";
        const string sqlImages = "SELECT Id, TypeChambreId, Chemin FROM dbo.ImageChambre ORDER BY Id";

        using var cn = CreateConnection();
        cn.Open();

        // Utilisation de DataTable.Load(SqlDataReader) vue en cours (ADO.NET)
        using (var cmd = new SqlCommand(sqlTypes, cn))
        using (var reader = cmd.ExecuteReader())
        {
            var table = new DataTable();
            table.Load(reader);

            foreach (DataRow row in table.Rows)
            {
                var tc = new TypeChambre
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Libelle = Convert.ToString(row["Libelle"]) ?? string.Empty,
                    Description = row["Description"] == DBNull.Value ? string.Empty : Convert.ToString(row["Description"]) ?? string.Empty,
                    Capacite = Convert.ToInt32(row["Capacite"]),
                    TarifNuit = Convert.ToDecimal(row["TarifNuit"])
                };
                types[tc.Id] = tc;
            }
        }

        using (var cmdImg = new SqlCommand(sqlImages, cn))
        using (var readerImg = cmdImg.ExecuteReader())
        {
            while (readerImg.Read())
            {
                var typeId = readerImg.GetInt32(readerImg.GetOrdinal("TypeChambreId"));
                if (types.TryGetValue(typeId, out var tc))
                {
                    tc.Images.Add(new ImageChambre
                    {
                        Id = readerImg.GetInt32(readerImg.GetOrdinal("Id")),
                        TypeChambreId = typeId,
                        Chemin = readerImg.GetString(readerImg.GetOrdinal("Chemin"))
                    });
                }
            }
        }

        return types.Values.ToList();
    }

    public TypeChambre? GetById(int id) => GetByIdWithImages(id);

    public TypeChambre? GetByIdWithImages(int id)
    {
        const string sql = "SELECT Id, Libelle, Description, Capacite, TarifNuit FROM dbo.TypeChambre WHERE Id = @Id";
        const string sqlImages = "SELECT Id, TypeChambreId, Chemin FROM dbo.ImageChambre WHERE TypeChambreId = @TypeId ORDER BY Id";

        using var cn = CreateConnection();
        cn.Open();

        TypeChambre? tc = null;
        using (var cmd = new SqlCommand(sql, cn))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                tc = new TypeChambre
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    Libelle = reader.GetString(reader.GetOrdinal("Libelle")),
                    Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? string.Empty : reader.GetString(reader.GetOrdinal("Description")),
                    Capacite = reader.GetInt32(reader.GetOrdinal("Capacite")),
                    TarifNuit = reader.GetDecimal(reader.GetOrdinal("TarifNuit"))
                };
            }
        }

        if (tc is null) return null;

        using (var cmdImg = new SqlCommand(sqlImages, cn))
        {
            cmdImg.Parameters.AddWithValue("@TypeId", id);
            using var readerImg = cmdImg.ExecuteReader();
            while (readerImg.Read())
            {
                tc.Images.Add(new ImageChambre
                {
                    Id = readerImg.GetInt32(readerImg.GetOrdinal("Id")),
                    TypeChambreId = id,
                    Chemin = readerImg.GetString(readerImg.GetOrdinal("Chemin"))
                });
            }
        }

        return tc;
    }

    public int Add(TypeChambre entity)
    {
        const string sql = @"INSERT INTO dbo.TypeChambre (Libelle, Description, Capacite, TarifNuit)
                             VALUES (@Libelle, @Description, @Capacite, @TarifNuit);
                             SELECT CAST(SCOPE_IDENTITY() AS INT);";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Libelle", entity.Libelle);
        cmd.Parameters.AddWithValue("@Description", entity.Description);
        cmd.Parameters.AddWithValue("@Capacite", entity.Capacite);
        cmd.Parameters.AddWithValue("@TarifNuit", entity.TarifNuit);
        cn.Open();
        entity.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return entity.Id;
    }

    public void Update(TypeChambre entity)
    {
        const string sql = @"UPDATE dbo.TypeChambre
                             SET Libelle = @Libelle, Description = @Description, Capacite = @Capacite, TarifNuit = @TarifNuit
                             WHERE Id = @Id";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", entity.Id);
        cmd.Parameters.AddWithValue("@Libelle", entity.Libelle);
        cmd.Parameters.AddWithValue("@Description", entity.Description);
        cmd.Parameters.AddWithValue("@Capacite", entity.Capacite);
        cmd.Parameters.AddWithValue("@TarifNuit", entity.TarifNuit);
        cn.Open();
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        const string sql = "DELETE FROM dbo.TypeChambre WHERE Id = @Id";
        using var cn = CreateConnection();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@Id", id);
        cn.Open();
        cmd.ExecuteNonQuery();
    }
}
