using HotelApp.Core.Interfaces;

namespace HotelApp.Core.Models;

/// <summary>
/// Classe de base abstraite représentant une personne dans le système (Cours 1 &amp; Cours 6).
/// </summary>
public abstract class Personne : IAffichable
{
    private string _nom = string.Empty;
    private string _prenom = string.Empty;
    private string _email = string.Empty;

    protected Personne()
    {
        Actif = true;
    }

    protected Personne(string nom, string prenom, string email, string? telephone = null)
    {
        Nom = nom;
        Prenom = prenom;
        Email = email;
        Telephone = telephone;
        Actif = true;
    }

    public int Id { get; set; }

    public string Nom
    {
        get => _nom;
        set => _nom = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Le nom est obligatoire.", nameof(Nom))
            : value.Trim();
    }

    public string Prenom
    {
        get => _prenom;
        set => _prenom = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Le prénom est obligatoire.", nameof(Prenom))
            : value.Trim();
    }

    public string Email
    {
        get => _email;
        set => _email = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("L'adresse e-mail est obligatoire.", nameof(Email))
            : value.Trim().ToLowerInvariant();
    }

    public string? Telephone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public bool Actif { get; set; } = true;

    public string NomComplet => $"{Prenom} {Nom}".Trim();

    /// <summary>
    /// Méthode abstraite devant être redéfinie par chaque sous-classe (Client, Employe).
    /// </summary>
    public abstract string GetRole();

    public virtual string AfficherResume() => $"{NomComplet} ({GetRole()}) - {Email}";

    public override string ToString() => $"{Prenom} {Nom}";

    public override bool Equals(object? obj)
    {
        if (obj is null || GetType() != obj.GetType())
        {
            return false;
        }

        var other = (Personne)obj;
        return Id > 0 && other.Id > 0
            ? Id == other.Id
            : string.Equals(Email, other.Email, StringComparison.OrdinalIgnoreCase);
    }

    public override int GetHashCode() =>
        Id > 0 ? Id.GetHashCode() : StringComparer.OrdinalIgnoreCase.GetHashCode(Email);
}
