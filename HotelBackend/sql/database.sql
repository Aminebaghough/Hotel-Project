CREATE DATABASE HotelAppDB;
GO
USE HotelAppDB;
GO
CREATE TABLE Utilisateur(Id INT IDENTITY PRIMARY KEY, Nom NVARCHAR(50) NOT NULL, Prenom NVARCHAR(50) NOT NULL,
 Email NVARCHAR(100) NOT NULL UNIQUE, PasswordHash NVARCHAR(200) NOT NULL,
 Role NVARCHAR(20) NOT NULL CHECK(Role IN('Admin','Receptionniste','Client')),
 Telephone NVARCHAR(20), Adresse NVARCHAR(200), CinPasseport NVARCHAR(50), Actif BIT NOT NULL DEFAULT 1);
CREATE TABLE TypeChambre(Id INT IDENTITY PRIMARY KEY, Libelle NVARCHAR(50) NOT NULL, Description NVARCHAR(500),
 Capacite INT NOT NULL CHECK(Capacite>0), TarifNuit DECIMAL(10,2) NOT NULL CHECK(TarifNuit>0));
CREATE TABLE ImageChambre(Id INT IDENTITY PRIMARY KEY, TypeChambreId INT NOT NULL REFERENCES TypeChambre(Id), Chemin NVARCHAR(200) NOT NULL);
CREATE TABLE Chambre(Id INT IDENTITY PRIMARY KEY, Numero NVARCHAR(10) NOT NULL UNIQUE, Etage INT NOT NULL,
 Statut NVARCHAR(20) NOT NULL DEFAULT 'Disponible' CHECK(Statut IN('Disponible','Occupee','Maintenance')),
 TypeChambreId INT NOT NULL REFERENCES TypeChambre(Id));
CREATE TABLE Reservation(Id INT IDENTITY PRIMARY KEY, ClientId INT NOT NULL REFERENCES Utilisateur(Id),
 ChambreId INT NOT NULL REFERENCES Chambre(Id), DateArrivee DATE NOT NULL, DateDepart DATE NOT NULL,
 NbPersonnes INT NOT NULL CHECK(NbPersonnes>0),
 Statut NVARCHAR(20) NOT NULL DEFAULT 'EnAttente' CHECK(Statut IN('EnAttente','Confirmee','CheckIn','CheckOut','Arrivee','Terminee','Annulee')),
 MontantTotal DECIMAL(10,2) NOT NULL, CodeQR NVARCHAR(100), DateCreation DATETIME NOT NULL DEFAULT GETDATE(),
 CHECK(DateDepart>DateArrivee));
CREATE TABLE Paiement(Id INT IDENTITY PRIMARY KEY, ReservationId INT NOT NULL REFERENCES Reservation(Id),
 Montant DECIMAL(10,2) NOT NULL CHECK(Montant>0), Mode NVARCHAR(30), DatePaiement DATETIME NOT NULL DEFAULT GETDATE(), Reference NVARCHAR(50));
CREATE TABLE Alerte(Id INT IDENTITY PRIMARY KEY, Type NVARCHAR(30), Message NVARCHAR(300), DateCreation DATETIME DEFAULT GETDATE(), Lue BIT DEFAULT 0);
CREATE INDEX IX_Reservation_Dispo ON Reservation(ChambreId,DateArrivee,DateDepart);
GO
-- Données de test (tarifs en DH). L'admin est créé par AuthService (hash BCrypt).
INSERT INTO TypeChambre(Libelle,Description,Capacite,TarifNuit) VALUES
(N'Simple',N'Lit simple',1,350),(N'Double',N'Lit double',2,550),(N'Familiale',N'Quatre couchages',4,900),(N'Suite',N'Salon et terrasse',3,1400);
INSERT INTO Chambre(Numero,Etage,TypeChambreId,Statut) VALUES
('101',1,1,'Disponible'),('102',1,1,'Disponible'),('103',1,2,'Disponible'),('201',2,2,'Disponible'),
('202',2,2,'Maintenance'),('203',2,3,'Disponible'),('301',3,3,'Disponible'),('302',3,4,'Disponible');
