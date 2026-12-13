using System.Globalization;
using System.Windows;
using HotelApp.Core;

namespace HotelApp.Desktop;

public partial class TypeChambreDialog : Window
{
    public TypeChambre TypeResult { get; private set; }

    public TypeChambreDialog(TypeChambre? existant = null)
    {
        InitializeComponent();

        if (existant is not null)
        {
            Title = $"Modifier le type #{existant.Id}";
            TypeResult = new TypeChambre
            {
                Id = existant.Id,
                Libelle = existant.Libelle,
                Description = existant.Description,
                Capacite = existant.Capacite,
                TarifNuit = existant.TarifNuit
            };
            TxtLibelle.Text = existant.Libelle;
            TxtDescription.Text = existant.Description;
            TxtCapacite.Text = existant.Capacite.ToString();
            TxtTarif.Text = existant.TarifNuit.ToString("0.##", CultureInfo.InvariantCulture);
        }
        else
        {
            Title = "Ajouter un type de chambre";
            TypeResult = new TypeChambre();
            TxtCapacite.Text = "2";
            TxtTarif.Text = "700";
        }
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtLibelle.Text))
        {
            MessageBox.Show("Le libellé est obligatoire.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(TxtCapacite.Text.Trim(), out var capacite) || capacite <= 0)
        {
            MessageBox.Show("La capacité doit être un entier supérieur à 0.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var tarifText = TxtTarif.Text.Trim().Replace(',', '.');
        if (!decimal.TryParse(tarifText, NumberStyles.Number, CultureInfo.InvariantCulture, out var tarif) || tarif <= 0)
        {
            MessageBox.Show("Le tarif par nuit doit être un nombre supérieur à 0.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        TypeResult.Libelle = TxtLibelle.Text.Trim();
        TypeResult.Description = TxtDescription.Text.Trim();
        TypeResult.Capacite = capacite;
        TypeResult.TarifNuit = tarif;
        DialogResult = true;
    }
}
