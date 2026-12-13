using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace HotelApp.Data.Repositories;

/// <summary>
/// Classe de base abstraite pour les repositories ADO.NET (Cours 1 &amp; Cours 3).
/// Centralise la gestion de la chaîne de connexion et de SqlConnection.
/// </summary>
public abstract class BaseAdoRepository
{
    protected readonly string ConnectionString;

    protected BaseAdoRepository(IConfiguration configuration)
    {
        ConnectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("La chaîne de connexion 'DefaultConnection' est introuvable dans la configuration.");
    }

    protected SqlConnection CreateConnection() => new(ConnectionString);
}
