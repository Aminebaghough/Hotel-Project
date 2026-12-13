using HotelApp.Core.Enums;

namespace HotelApp.Core.Models;

public class Chambre
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int Etage { get; set; }
    public string Statut { get; set; } = StatutChambre.Disponible;
    public int TypeChambreId { get; set; }

    public TypeChambre? TypeChambre { get; set; }

    /// <summary>
    /// Règle de gestion RG7 : Une chambre en maintenance n'est pas réservable.
    /// </summary>
    public bool EstReservable() => !string.Equals(Statut, StatutChambre.Maintenance, StringComparison.OrdinalIgnoreCase);

    public override string ToString() => $"Chambre {Numero} (Étage {Etage}) - {Statut}";
}
