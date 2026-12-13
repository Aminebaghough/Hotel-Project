using System.Windows;
using HotelApp.Services;
using Microsoft.Data.SqlClient;

namespace HotelApp.Desktop;

/// <summary>
/// Point d'entrée WPF : s'assure que la base partagée HotelAppDB et le compte Admin existent.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            InitialiserBasePartagee();
            new AuthService(Config.Db).CreerAdminSiAbsent("admin@hotel.ma", "Admin123!");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Impossible d'initialiser la connexion à la base partagée (HotelAppDB) :\n{ex.Message}",
                "Erreur Base de Données",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private static void InitialiserBasePartagee()
    {
        var builder = new SqlConnectionStringBuilder(Config.ConnectionString);
        var dbName = string.IsNullOrWhiteSpace(builder.InitialCatalog) ? "HotelAppDB" : builder.InitialCatalog;

        var masterBuilder = new SqlConnectionStringBuilder(Config.ConnectionString) { InitialCatalog = "master" };
        using (var masterCn = new SqlConnection(masterBuilder.ConnectionString))
        {
            masterCn.Open();
            using var cmdDb = new SqlCommand(
                @"IF DB_ID(@DbName) IS NULL
                  BEGIN
                      DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE ' + QUOTENAME(@DbName);
                      EXEC sp_executesql @sql;
                  END", masterCn);
            cmdDb.Parameters.AddWithValue("@DbName", dbName);
            cmdDb.ExecuteNonQuery();
        }

        using var cn = Config.Db.Open();
        const string schemaSql = @"
IF OBJECT_ID('dbo.Alerte', 'U') IS NULL
CREATE TABLE dbo.Alerte (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Type NVARCHAR(30) NOT NULL,
    Message NVARCHAR(300) NOT NULL,
    DateCreation DATETIME NOT NULL DEFAULT GETDATE(),
    Lue BIT NOT NULL DEFAULT 0
);

IF OBJECT_ID('dbo.Utilisateur', 'U') IS NULL
CREATE TABLE dbo.Utilisateur (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Nom NVARCHAR(50) NOT NULL,
    Prenom NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    Telephone NVARCHAR(20) NULL,
    Adresse NVARCHAR(200) NULL,
    CinPasseport NVARCHAR(50) NULL,
    Actif BIT NOT NULL DEFAULT 1
);

IF OBJECT_ID('dbo.TypeChambre', 'U') IS NULL
CREATE TABLE dbo.TypeChambre (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Libelle NVARCHAR(50) NOT NULL,
    Description NVARCHAR(500) NULL,
    Capacite INT NOT NULL,
    TarifNuit DECIMAL(10,2) NOT NULL
);

IF OBJECT_ID('dbo.ImageChambre', 'U') IS NULL
CREATE TABLE dbo.ImageChambre (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TypeChambreId INT NOT NULL REFERENCES dbo.TypeChambre(Id),
    Chemin NVARCHAR(200) NOT NULL
);

IF OBJECT_ID('dbo.Chambre', 'U') IS NULL
CREATE TABLE dbo.Chambre (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Numero NVARCHAR(10) NOT NULL UNIQUE,
    Etage INT NOT NULL,
    Statut NVARCHAR(20) NOT NULL DEFAULT 'Disponible',
    TypeChambreId INT NOT NULL REFERENCES dbo.TypeChambre(Id)
);

IF OBJECT_ID('dbo.Reservation', 'U') IS NULL
CREATE TABLE dbo.Reservation (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ClientId INT NOT NULL REFERENCES dbo.Utilisateur(Id),
    ChambreId INT NOT NULL REFERENCES dbo.Chambre(Id),
    DateArrivee DATE NOT NULL,
    DateDepart DATE NOT NULL,
    NbPersonnes INT NOT NULL,
    Statut NVARCHAR(20) NOT NULL DEFAULT 'EnAttente',
    MontantTotal DECIMAL(10,2) NOT NULL,
    CodeQR NVARCHAR(100) NULL,
    DateCreation DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_Reservation_Dates CHECK (DateDepart > DateArrivee)
);

IF OBJECT_ID('dbo.Paiement', 'U') IS NULL
CREATE TABLE dbo.Paiement (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ReservationId INT NOT NULL REFERENCES dbo.Reservation(Id),
    Montant DECIMAL(10,2) NOT NULL,
    Mode NVARCHAR(30) NOT NULL,
    DatePaiement DATETIME NOT NULL DEFAULT GETDATE(),
    Reference NVARCHAR(50) NULL
);";
        using var cmdSchema = new SqlCommand(schemaSql, cn);
        cmdSchema.ExecuteNonQuery();
    }
}
