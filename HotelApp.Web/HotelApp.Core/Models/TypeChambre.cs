using HotelApp.Core.Interfaces;

namespace HotelApp.Core.Models;

public class ImageChambre
{
    public int Id { get; set; }
    public int TypeChambreId { get; set; }
    public string Chemin { get; set; } = string.Empty;
}

public class TypeChambre : IAffichable
{
    private int _capacite = 1;
    private decimal _tarifNuit;

    public int Id { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public int Capacite
    {
        get => _capacite;
        set => _capacite = value > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Capacite), "La capacité doit être supérieure à 0.");
    }

    public decimal TarifNuit
    {
        get => _tarifNuit;
        set => _tarifNuit = value >= 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(TarifNuit), "Le tarif par nuit ne peut pas être négatif.");
    }

    public List<ImageChambre> Images { get; set; } = new();

    /// <summary>
    /// Règle de gestion RG4 : Montant total = nombre de nuits × tarif applicable.
    /// </summary>
    public decimal CalculerMontant(int nbNuits) =>
        nbNuits > 0 ? nbNuits * TarifNuit : throw new ArgumentOutOfRangeException(nameof(nbNuits));

    public string ImagePrincipale => Images.FirstOrDefault()?.Chemin ?? "/images/chambres/default.svg";

    public string AfficherResume() => $"{Libelle} ({Capacite} pers.) - {TarifNuit:N2} DH/nuit";

    public override string ToString() => AfficherResume();
}
