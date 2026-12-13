using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HotelApp.Data.Database;

/// <summary>
/// Initialise automatiquement la base de données SQL Server (HotelAppDB) et ses tables si nécessaire.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IConfiguration configuration, ILogger<DatabaseInitializer> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public void Initialize()
    {
        var connStr = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr))
        {
            throw new InvalidOperationException("La chaîne de connexion DefaultConnection est manquante.");
        }

        var builder = new SqlConnectionStringBuilder(connStr);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            databaseName = "HotelAppDB";
        }

        // 1. Créer la base si elle n'existe pas via master
        var masterBuilder = new SqlConnectionStringBuilder(connStr)
        {
            InitialCatalog = "master"
        };

        using (var masterCn = new SqlConnection(masterBuilder.ConnectionString))
        {
            masterCn.Open();
            var sqlCreateDb = $@"
                IF DB_ID(@DbName) IS NULL
                BEGIN
                    DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE ' + QUOTENAME(@DbName);
                    EXEC sp_executesql @sql;
                END";
            using var cmd = new SqlCommand(sqlCreateDb, masterCn);
            cmd.Parameters.AddWithValue("@DbName", databaseName);
            cmd.ExecuteNonQuery();
        }

        // 2. Exécuter le script Schema.sql sur HotelAppDB
        var schemaPath = Path.Combine(AppContext.BaseDirectory, "Database", "Schema.sql");
        if (!File.Exists(schemaPath))
        {
            throw new FileNotFoundException("Le script SQL Schema.sql est introuvable.", schemaPath);
        }

        var script = File.ReadAllText(schemaPath);
        using var dbCn = new SqlConnection(connStr);
        dbCn.Open();
        using var cmdSchema = new SqlCommand(script, dbCn);
        cmdSchema.ExecuteNonQuery();

        _logger.LogInformation("Base de données {DatabaseName} initialisée avec succès.", databaseName);
    }
}
