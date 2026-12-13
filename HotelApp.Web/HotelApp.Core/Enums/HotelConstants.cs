namespace HotelApp.Core.Enums;

/// <summary>
/// Statuts possibles d'une chambre d'hôtel (RG7).
/// </summary>
public static class StatutChambre
{
    public const string Disponible = "Disponible";
    public const string Occupee = "Occupee";
    public const string Maintenance = "Maintenance";
}

/// <summary>
/// Statuts possibles d'une réservation.
/// </summary>
public static class StatutReservation
{
    public const string EnAttente = "EnAttente";
    public const string Confirmee = "Confirmee";
    public const string Annulee = "Annulee";
    public const string CheckIn = "CheckIn";
    public const string CheckOut = "CheckOut";
}

/// <summary>
/// Rôles des utilisateurs du système.
/// </summary>
public static class RoleUtilisateur
{
    public const string Admin = "Admin";
    public const string Receptionniste = "Receptionniste";
    public const string Client = "Client";
}

/// <summary>
/// Modes de paiement acceptés.
/// </summary>
public static class ModePaiement
{
    public const string CarteBancaire = "CarteBancaire";
    public const string EnLigne = "EnLigne";
    public const string Virement = "Virement";
    public const string Especes = "Especes";
}
