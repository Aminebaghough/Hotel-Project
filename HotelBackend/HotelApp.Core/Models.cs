namespace HotelApp.Core;

public abstract class Personne
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Telephone { get; set; }
    public string PasswordHash { get; set; } = "";
    public abstract string GetRole();
    public override string ToString() => $"{Prenom} {Nom}";
}
public class Client : Personne
{
    public string? Adresse { get; set; }
    public string? CinPasseport { get; set; }
    public bool Actif { get; set; } = true;
    public override string GetRole() => "Client";
}
public class Employe : Personne
{
    public string Role { get; set; } = "Receptionniste";
    public bool Actif { get; set; } = true;
    public override string GetRole() => Role;
}
public class TypeChambre
{
    public int Id { get; set; }
    public string Libelle { get; set; } = "";
    public string? Description { get; set; }
    public int Capacite { get; set; }
    public decimal TarifNuit { get; set; }
}
public class Chambre
{
    public int Id { get; set; }
    public string Numero { get; set; } = "";
    public int Etage { get; set; }
    public string Statut { get; set; } = "Disponible";
    public int TypeChambreId { get; set; }
}
public class Reservation
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int ChambreId { get; set; }
    public DateTime DateArrivee { get; set; }
    public DateTime DateDepart { get; set; }
    public int NbPersonnes { get; set; }
    public string Statut { get; set; } = "EnAttente";
    public decimal MontantTotal { get; set; }
    public string CodeQR { get; set; } = "";
}

public interface IRepository<T>
{
    IEnumerable<T> GetAll();
    T? GetById(int id);
    void Add(T e);
    void Update(T e);
    void Delete(int id);
}
public interface IExportable { byte[] ExportToExcel(); byte[] ExportToCsv(); }
public interface IQrService { byte[] Generer(string contenu); }
public interface IPdfService { byte[] Bon(Reservation r, Client c); }
public interface IEmailService { Task EnvoyerAsync(string to, string sujet, string corps, byte[]? pdf = null); }
