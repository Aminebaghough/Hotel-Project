using HotelApp.Data;
using HotelApp.Services;

var db = new Db(@"Server=.\SQLEXPRESS;Database=HotelAppDB;Trusted_Connection=True;TrustServerCertificate=True;");
var auth = new AuthService(db);
auth.CreerAdminSiAbsent("admin@hotel.ma", "Admin123!");
Console.WriteLine(auth.Connecter("admin@hotel.ma", "Admin123!"));

foreach (var t in new TypeChambreRepository(db).GetAll())
    Console.WriteLine($"{t.Libelle} : {t.TarifNuit} DH");