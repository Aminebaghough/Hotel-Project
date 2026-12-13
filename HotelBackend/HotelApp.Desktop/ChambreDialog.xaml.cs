using System.Windows;
using HotelApp.Core;

namespace HotelApp.Desktop;

public partial class ChambreDialog : Window
{
    public Chambre ChambreResult { get; private set; }

    public ChambreDialog(List<TypeChambre> types, Chambre? existante = null)
    {
        InitializeComponent();
        CmbType.ItemsSource = types;
        CmbStatut.ItemsSource = new[] { "Disponible", "Occupee", "Maintenance" };

        if (existante is not null)
        {
            Title = $"Modifier la chambre {existante.Numero}";
            ChambreResult = new Chambre
            {
                Id = existante.Id,
                Numero = existante.Numero,
                Etage = existante.Etage,
                Statut = existante.Statut,
                TypeChambreId = existante.TypeChambreId
            };
            TxtNumero.Text = existante.Numero;
            TxtEtage.Text = existante.Etage.ToString();
            CmbType.SelectedValue = existante.TypeChambreId;
            CmbStatut.SelectedItem = existante.Statut;
            if (CmbStatut.SelectedItem is null) CmbStatut.SelectedIndex = 0;
        }
        else
        {
            Title = "Ajouter une chambre";
            ChambreResult = new Chambre();
            TxtEtage.Text = "1";
            CmbStatut.SelectedIndex = 0;
            if (types.Count > 0) CmbType.SelectedIndex = 0;
        }
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNumero.Text))
        {
            MessageBox.Show("Le numéro de chambre est obligatoire.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(TxtEtage.Text.Trim(), out var etage) || etage < 0)
        {
            MessageBox.Show("L'étage doit être un nombre entier valide.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CmbType.SelectedValue is not int typeId)
        {
            MessageBox.Show("Veuillez sélectionner un type de chambre.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ChambreResult.Numero = TxtNumero.Text.Trim();
        ChambreResult.Etage = etage;
        ChambreResult.TypeChambreId = typeId;
        ChambreResult.Statut = CmbStatut.SelectedItem as string ?? "Disponible";
        DialogResult = true;
    }
}
