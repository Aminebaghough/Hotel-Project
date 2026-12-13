using HotelApp.Core;
using Microsoft.Data.SqlClient;
namespace HotelApp.Data;

static class R
{
    public static string S(this SqlDataReader r, string col) => r[col] as string ?? "";
    public static bool B(this SqlDataReader r, string col) => r[col] != DBNull.Value && Convert.ToBoolean(r[col]);
}

public class ClientRepository(Db db) : IRepository<Client>
{
    static Client Map(SqlDataReader r) => new()
    {
        Id = (int)r["Id"],
        Nom = r.S("Nom"),
        Prenom = r.S("Prenom"),
        Email = r.S("Email"),
        Telephone = r.S("Telephone"),
        Adresse = r.S("Adresse"),
        CinPasseport = r.S("CinPasseport"),
        PasswordHash = r.S("PasswordHash"),
        Actif = r.B("Actif")
    };

    const string Sel = "SELECT Id, Nom, Prenom, Email, PasswordHash, Telephone, Adresse, CinPasseport, Actif FROM dbo.Utilisateur WHERE Role='Client'";

    public IEnumerable<Client> GetAll() => db.Query(Sel + " ORDER BY Nom, Prenom", Map);
    public Client? GetById(int id) => db.Query(Sel + " AND Id=@Id", Map, ("@Id", id)).FirstOrDefault();

    public IEnumerable<Client> Rechercher(string q, int page = 1, int taille = 50) => db.Query(
        Sel + " AND (Nom LIKE @Q OR Prenom LIKE @Q OR Email LIKE @Q OR CinPasseport LIKE @Q) ORDER BY Nom, Prenom, Id OFFSET @O ROWS FETCH NEXT @T ROWS ONLY",
        Map, ("@Q", $"%{q.Trim()}%"), ("@O", (page - 1) * taille), ("@T", taille));

    public bool EmailExiste(string email, int? excludeId = null) =>
        db.Query(
            "SELECT 1 FROM dbo.Utilisateur WHERE Email=@E AND (@Ex IS NULL OR Id<>@Ex)",
            _ => 1,
            ("@E", email.Trim().ToLowerInvariant()),
            ("@Ex", excludeId)).Count > 0;

    public void Add(Client c) => db.Exec(
        "INSERT INTO dbo.Utilisateur(Nom,Prenom,Email,PasswordHash,Role,Telephone,Adresse,CinPasseport,Actif) VALUES(@N,@P,@E,@H,'Client',@T,@A,@C,@Actif)",
        ("@N", c.Nom.Trim()),
        ("@P", c.Prenom.Trim()),
        ("@E", c.Email.Trim().ToLowerInvariant()),
        ("@H", c.PasswordHash),
        ("@T", string.IsNullOrWhiteSpace(c.Telephone) ? null : c.Telephone.Trim()),
        ("@A", string.IsNullOrWhiteSpace(c.Adresse) ? null : c.Adresse.Trim()),
        ("@C", string.IsNullOrWhiteSpace(c.CinPasseport) ? null : c.CinPasseport.Trim()),
        ("@Actif", c.Actif));

    public void Update(Client c) => db.Exec(
        "UPDATE dbo.Utilisateur SET Nom=@N,Prenom=@P,Email=@E,Telephone=@T,Adresse=@A,CinPasseport=@C,Actif=@Actif WHERE Id=@Id AND Role='Client'",
        ("@N", c.Nom.Trim()),
        ("@P", c.Prenom.Trim()),
        ("@E", c.Email.Trim().ToLowerInvariant()),
        ("@T", string.IsNullOrWhiteSpace(c.Telephone) ? null : c.Telephone.Trim()),
        ("@A", string.IsNullOrWhiteSpace(c.Adresse) ? null : c.Adresse.Trim()),
        ("@C", string.IsNullOrWhiteSpace(c.CinPasseport) ? null : c.CinPasseport.Trim()),
        ("@Actif", c.Actif),
        ("@Id", c.Id));

    public void Delete(int id)
    {
        var hasReservations = db.Query("SELECT 1 FROM dbo.Reservation WHERE ClientId=@Id", _ => 1, ("@Id", id)).Count > 0;
        if (hasReservations)
        {
            // Désactivation si le client possède déjà des réservations (intégrité référentielle)
            db.Exec("UPDATE dbo.Utilisateur SET Actif=0 WHERE Id=@Id AND Role='Client'", ("@Id", id));
        }
        else
        {
            db.Exec("DELETE FROM dbo.Utilisateur WHERE Id=@Id AND Role='Client'", ("@Id", id));
        }
    }
}

public class TypeChambreRepository(Db db) : IRepository<TypeChambre>
{
    static TypeChambre Map(SqlDataReader r) => new()
    {
        Id = (int)r["Id"],
        Libelle = r.S("Libelle"),
        Description = r.S("Description"),
        Capacite = (int)r["Capacite"],
        TarifNuit = (decimal)r["TarifNuit"]
    };

    public IEnumerable<TypeChambre> GetAll() => db.Query("SELECT Id, Libelle, Description, Capacite, TarifNuit FROM dbo.TypeChambre ORDER BY TarifNuit", Map);
    public TypeChambre? GetById(int id) => db.Query("SELECT Id, Libelle, Description, Capacite, TarifNuit FROM dbo.TypeChambre WHERE Id=@Id", Map, ("@Id", id)).FirstOrDefault();

    public IEnumerable<TypeChambre> Disponibles(DateTime a, DateTime d, int nb) => db.Query(
        @"SELECT * FROM dbo.TypeChambre t WHERE t.Capacite>=@Nb AND EXISTS(SELECT 1 FROM dbo.Chambre c WHERE c.TypeChambreId=t.Id AND c.Statut<>'Maintenance'
          AND NOT EXISTS(SELECT 1 FROM dbo.Reservation r WHERE r.ChambreId=c.Id AND r.Statut<>'Annulee' AND r.DateArrivee<@D AND @A<r.DateDepart))",
        Map, ("@A", a.Date), ("@D", d.Date), ("@Nb", nb));

    public void Add(TypeChambre t) => db.Exec(
        "INSERT INTO dbo.TypeChambre(Libelle,Description,Capacite,TarifNuit) VALUES(@L,@D,@C,@T)",
        ("@L", t.Libelle.Trim()),
        ("@D", string.IsNullOrWhiteSpace(t.Description) ? null : t.Description.Trim()),
        ("@C", t.Capacite),
        ("@T", t.TarifNuit));

    public void Update(TypeChambre t) => db.Exec(
        "UPDATE dbo.TypeChambre SET Libelle=@L,Description=@D,Capacite=@C,TarifNuit=@T WHERE Id=@Id",
        ("@L", t.Libelle.Trim()),
        ("@D", string.IsNullOrWhiteSpace(t.Description) ? null : t.Description.Trim()),
        ("@C", t.Capacite),
        ("@T", t.TarifNuit),
        ("@Id", t.Id));

    public void Delete(int id)
    {
        db.Exec("DELETE FROM dbo.ImageChambre WHERE TypeChambreId=@Id", ("@Id", id));
        db.Exec("DELETE FROM dbo.TypeChambre WHERE Id=@Id", ("@Id", id));
    }
}

public class ChambreRepository(Db db) : IRepository<Chambre>
{
    static Chambre Map(SqlDataReader r) => new()
    {
        Id = (int)r["Id"],
        Numero = r.S("Numero"),
        Etage = (int)r["Etage"],
        Statut = r.S("Statut"),
        TypeChambreId = (int)r["TypeChambreId"]
    };

    public IEnumerable<Chambre> GetAll() => db.Query("SELECT Id, Numero, Etage, Statut, TypeChambreId FROM dbo.Chambre ORDER BY Numero", Map);
    public Chambre? GetById(int id) => db.Query("SELECT Id, Numero, Etage, Statut, TypeChambreId FROM dbo.Chambre WHERE Id=@Id", Map, ("@Id", id)).FirstOrDefault();

    public bool NumeroExiste(string numero, int? excludeId = null) =>
        db.Query(
            "SELECT 1 FROM dbo.Chambre WHERE Numero=@N AND (@Ex IS NULL OR Id<>@Ex)",
            _ => 1,
            ("@N", numero.Trim()),
            ("@Ex", excludeId)).Count > 0;

    public void Add(Chambre c) => db.Exec(
        "INSERT INTO dbo.Chambre(Numero,Etage,Statut,TypeChambreId) VALUES(@N,@E,@S,@T)",
        ("@N", c.Numero.Trim()), ("@E", c.Etage), ("@S", c.Statut), ("@T", c.TypeChambreId));

    public void Update(Chambre c) => db.Exec(
        "UPDATE dbo.Chambre SET Numero=@N,Etage=@E,Statut=@S,TypeChambreId=@T WHERE Id=@Id",
        ("@N", c.Numero.Trim()), ("@E", c.Etage), ("@S", c.Statut), ("@T", c.TypeChambreId), ("@Id", c.Id));

    public void Delete(int id) => db.Exec("DELETE FROM dbo.Chambre WHERE Id=@Id", ("@Id", id));
}

public record ReservationVue(
    int Id,
    string ClientNomComplet,
    string ClientEmail,
    string ChambreNumero,
    string TypeLibelle,
    DateTime DateArrivee,
    DateTime DateDepart,
    int NbPersonnes,
    string Statut,
    decimal MontantTotal,
    decimal MontantPaye,
    string CodeQR);

public class ReservationRepository(Db db)
{
    public List<ReservationVue> GetAllDetails(string q = "") => db.Query(
        @"SELECT r.Id,
                 (u.Prenom + ' ' + u.Nom) AS ClientNomComplet,
                 u.Email AS ClientEmail,
                 c.Numero AS ChambreNumero,
                 tc.Libelle AS TypeLibelle,
                 r.DateArrivee,
                 r.DateDepart,
                 r.NbPersonnes,
                 r.Statut,
                 r.MontantTotal,
                 ISNULL((SELECT SUM(p.Montant) FROM dbo.Paiement p WHERE p.ReservationId = r.Id), 0) AS MontantPaye,
                 ISNULL(r.CodeQR, '') AS CodeQR
          FROM dbo.Reservation r
          INNER JOIN dbo.Utilisateur u ON u.Id = r.ClientId
          INNER JOIN dbo.Chambre c ON c.Id = r.ChambreId
          INNER JOIN dbo.TypeChambre tc ON tc.Id = c.TypeChambreId
          WHERE (@Q = '' OR u.Nom LIKE @Like OR u.Prenom LIKE @Like OR u.Email LIKE @Like OR c.Numero LIKE @Like OR r.CodeQR LIKE @Like OR r.Statut LIKE @Like)
          ORDER BY r.DateCreation DESC",
        r => new ReservationVue(
            (int)r["Id"],
            r.S("ClientNomComplet"),
            r.S("ClientEmail"),
            r.S("ChambreNumero"),
            r.S("TypeLibelle"),
            (DateTime)r["DateArrivee"],
            (DateTime)r["DateDepart"],
            (int)r["NbPersonnes"],
            r.S("Statut"),
            (decimal)r["MontantTotal"],
            (decimal)r["MontantPaye"],
            r.S("CodeQR")),
        ("@Q", q.Trim()),
        ("@Like", $"%{q.Trim()}%"));
}
