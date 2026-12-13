using HotelApp.Core;
using HotelApp.Data;
namespace HotelApp.Services;

public class AuthService(Db db)
{
    // Retourne (Id, Role), ou null si les identifiants sont faux ou le compte désactivé
    public (int Id, string Role)? Connecter(string email, string motDePasse)
    {
        var u = db.Query("SELECT Id,Role,PasswordHash FROM Utilisateur WHERE Email=@E AND Actif=1",
            r => (Id: r.GetInt32(0), Role: r.GetString(1), Hash: r.GetString(2)), ("@E", email)).FirstOrDefault();
        if (u.Hash is null || !BCrypt.Net.BCrypt.Verify(motDePasse, u.Hash))
        {
            Serilog.Log.Warning("Connexion refusée pour {Email}", email);
            return null;
        }
        return (u.Id, u.Role);
    }
    public static string Hacher(string motDePasse) => BCrypt.Net.BCrypt.HashPassword(motDePasse);

    public void AjouterEmploye(Employe e, string motDePasse) => db.Exec(
        "INSERT INTO Utilisateur(Nom,Prenom,Email,PasswordHash,Role) VALUES(@N,@P,@E,@H,@R)",
        ("@N", e.Nom), ("@P", e.Prenom), ("@E", e.Email), ("@H", Hacher(motDePasse)), ("@R", e.Role));
    public void Activer(int id, bool actif) => db.Exec("UPDATE Utilisateur SET Actif=@A WHERE Id=@Id AND Role<>'Client'", ("@A", actif), ("@Id", id));

    public void CreerAdminSiAbsent(string email, string motDePasse)
    {
        if (db.Query("SELECT 1 FROM Utilisateur WHERE Role='Admin'", r => 1).Count == 0)
            AjouterEmploye(new Employe { Nom = "Admin", Prenom = "Hotel", Email = email, Role = "Admin" }, motDePasse);
    }
}
