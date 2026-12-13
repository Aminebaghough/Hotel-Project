using HotelApp.Core.Enums;

namespace HotelApp.Core.Models;

/// <summary>
/// Représente un client de l'hôtel héritant de la classe abstraite Personne.
/// Classe scellée (Cours 1 : sealed).
/// </summary>
public sealed class Client : Personne
{
    public Client() : base()
    {
    }

    public Client(string nom, string prenom, string email, string? telephone = null, string? adresse = null, string? cinPasseport = null)
        : base(nom, prenom, email, telephone)
    {
        Adresse = adresse;
        CinPasseport = cinPasseport;
    }

    public string? Adresse { get; set; }
    public string? CinPasseport { get; set; }

    public override string GetRole() => RoleUtilisateur.Client;

    public override string ToString() => $"{base.ToString()} [{GetRole()}]";
}
