using HotelApp.Core.Enums;

namespace HotelApp.Core.Models;

/// <summary>
/// Représente un employé (Administrateur ou Réceptionniste) héritant de Personne.
/// </summary>
public sealed class Employe : Personne
{
    public Employe() : base()
    {
    }

    public Employe(string nom, string prenom, string email, string poste, string role)
        : base(nom, prenom, email)
    {
        Poste = poste;
        Role = role;
    }

    public string Poste { get; set; } = string.Empty;
    public string Role { get; set; } = RoleUtilisateur.Receptionniste;

    public override string GetRole() => Role;
}
