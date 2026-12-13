using System.Windows;

namespace HotelApp.Desktop;

public partial class LoginWindow : Window
{
    readonly LoginViewModel _vm = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    void Connexion_Click(object sender, RoutedEventArgs e)
    {
        if (!_vm.Connecter(Mdp.Password)) return;

        var main = new MainWindow();
        Application.Current.MainWindow = main;
        main.Show();
        Close();
    }
}
