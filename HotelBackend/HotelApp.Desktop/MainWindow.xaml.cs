using System.Windows;
using System.Windows.Input;

namespace HotelApp.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.VisibiliteCrud == Visibility.Visible)
        {
            vm.ModifierCommand.Execute(null);
        }
    }
}
