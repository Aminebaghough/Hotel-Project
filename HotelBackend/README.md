# Back-end HotelApp (.NET 8, ADO.NET, SQL Server)

1. Exécuter `sql/database.sql` dans SSMS.
2. Dans ce dossier (les `--force` conservent les fichiers fournis) :

```
dotnet new sln -n HotelApp
dotnet new classlib -f net8.0 -o HotelApp.Core --force
dotnet new classlib -f net8.0 -o HotelApp.Data --force
dotnet new classlib -f net8.0 -o HotelApp.Services --force
dotnet sln add HotelApp.Core HotelApp.Data HotelApp.Services
dotnet add HotelApp.Data reference HotelApp.Core
dotnet add HotelApp.Services reference HotelApp.Core HotelApp.Data
dotnet add HotelApp.Data package Microsoft.Data.SqlClient
for p in BCrypt.Net-Next QRCoder QuestPDF MailKit ClosedXML CsvHelper Serilog.Sinks.File; do dotnet add HotelApp.Services package $p; done
```
(La boucle `for` s'exécute dans Git Bash.) Supprimer les `Class1.cs`.

3. Chaîne de connexion : `Server=.\SQLEXPRESS;Database=HotelAppDB;Trusted_Connection=True;TrustServerCertificate=True;`
4. Au démarrage : `new AuthService(db).CreerAdminSiAbsent(email, motDePasse);`
