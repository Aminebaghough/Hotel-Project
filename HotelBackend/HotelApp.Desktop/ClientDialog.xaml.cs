using System.Windows;
using HotelApp.Core;
using HotelApp.Services;

namespace HotelApp.Desktop;

public partial class ClientDialog : Window
{
    public Client ClientResult { get; private set; }
    public string MotDePasseSaisi => TxtMotDePasse.Text;

    public ClientDialog(Client? existant = null)
    {
        InitializeComponent();

        if (existant is not null)
        {
            Title = $"Modifier le client #{existant.Id}";
            ClientResult = new Client
            {
                Id = existant.Id,
                Nom = existant.Nom,
                Prenom = existant.Prenom,
                Email = existant.Email,
                Telephone = existant.Telephone,
                Adresse = existant.Adresse,
                CinPasseport = existant.CinPasseport,
                PasswordHash = existant.PasswordHash,
                Actif = existant.Actif
            };

            TxtNom.Text = existant.Nom;
            TxtPrenom.Text = existant.Prenom;
            TxtEmail.Text = existant.Email;
            TxtTelephone.Text = existant.Telephone;
            TxtAdresse.Text = existant.Adresse;
            TxtCin.Text = existant.CinPasseport;
            ChkActif.IsChecked = existant.Actif;
            PanelMotDePasse.Visibility = Visibility.Collapsed;
        }
        else
        {
            Title = "Ajouter un client";
            ClientResult = new Client();
        }
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNom.Text) ||
            string.IsNullOrWhiteSpace(TxtPrenom.Text) ||
            string.IsNullOrWhiteSpace(TxtEmail.Text))
        {
            MessageBox.Show("Le nom, le prénom et l'email sont obligatoires.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ClientResult.Nom = TxtNom.Text.Trim();
        ClientResult.Prenom = TxtPrenom.Text.Trim();
        ClientResult.Email = TxtEmail.Text.Trim().ToLowerInvariant();
        ClientResult.Telephone = TxtTelephone.Text.Trim();
        ClientResult.Adresse = TxtAdresse.Text.Trim();
        ClientResult.CinPasseport = TxtCin.Text.Trim();
        ClientResult.Actif = ChkActif.IsChecked == true;

        if (ClientResult.Id == 0)
        {
            var mdp = string.IsNullOrWhiteSpace(TxtMotDePasse.Text) ? "Client123!" : TxtMotDePasse.Text.Trim();
            ClientResult.PasswordHash = AuthService.Hacher(mdp);
        }

        DialogResult = true;
    }
}
