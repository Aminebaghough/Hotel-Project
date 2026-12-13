-- Script SQL complet pour la base de données HotelAppDB (SQL Server)
-- Conforme à la section 2.4 du rapport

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
    Role NVARCHAR(20) NOT NULL, -- Admin, Receptionniste, Client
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
);

-- Données de démonstration initiales (types de chambres, images, chambres)
IF NOT EXISTS (SELECT 1 FROM dbo.TypeChambre)
BEGIN
    INSERT INTO dbo.TypeChambre (Libelle, Description, Capacite, TarifNuit) VALUES
    (N'Chambre Standard', N'Chambre élégante et fonctionnelle avec lit Queen Size, Wi-Fi haut débit, TV connectée, bureau de travail et salle de bain privative.', 2, 650.00),
    (N'Chambre Supérieure Vue Jardin', N'Spacieuse chambre lumineuse avec balcon privé donnant sur les jardins, lit King Size, machine espresso et coin détente.', 2, 920.00),
    (N'Chambre Familiale', N'Idéale pour les familles : deux espaces nuit confortables (lit King + deux lits simples), salon TV, réfrigérateur et grande douche à l''italienne.', 4, 1350.00),
    (N'Suite Prestige Panoramique', N'Suite luxueuse en étage élevé avec salon séparé, terrasse panoramique, baignoire balnéo, service en chambre prioritaire et petit-déjeuner inclus.', 4, 2100.00);

    DECLARE @IdStandard INT = (SELECT Id FROM dbo.TypeChambre WHERE Libelle = N'Chambre Standard');
    DECLARE @IdSuperieure INT = (SELECT Id FROM dbo.TypeChambre WHERE Libelle = N'Chambre Supérieure Vue Jardin');
    DECLARE @IdFamiliale INT = (SELECT Id FROM dbo.TypeChambre WHERE Libelle = N'Chambre Familiale');
    DECLARE @IdSuite INT = (SELECT Id FROM dbo.TypeChambre WHERE Libelle = N'Suite Prestige Panoramique');

    INSERT INTO dbo.ImageChambre (TypeChambreId, Chemin) VALUES
    (@IdStandard, '/images/chambres/standard-1.svg'),
    (@IdStandard, '/images/chambres/standard-2.svg'),
    (@IdSuperieure, '/images/chambres/superieure-1.svg'),
    (@IdSuperieure, '/images/chambres/superieure-2.svg'),
    (@IdFamiliale, '/images/chambres/familiale-1.svg'),
    (@IdFamiliale, '/images/chambres/familiale-2.svg'),
    (@IdSuite, '/images/chambres/suite-1.svg'),
    (@IdSuite, '/images/chambres/suite-2.svg');

    INSERT INTO dbo.Chambre (Numero, Etage, Statut, TypeChambreId) VALUES
    ('101', 1, 'Disponible', @IdStandard),
    ('102', 1, 'Disponible', @IdStandard),
    ('103', 1, 'Maintenance', @IdStandard),
    ('201', 2, 'Disponible', @IdSuperieure),
    ('202', 2, 'Disponible', @IdSuperieure),
    ('203', 2, 'Disponible', @IdSuperieure),
    ('301', 3, 'Disponible', @IdFamiliale),
    ('302', 3, 'Disponible', @IdFamiliale),
    ('401', 4, 'Disponible', @IdSuite),
    ('402', 4, 'Disponible', @IdSuite);
END
