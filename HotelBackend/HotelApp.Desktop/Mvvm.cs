using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using HotelApp.Data;
namespace HotelApp.Desktop;

public static class Config
{
    public static readonly string ConnectionString =
        @"Server=.\SQLEXPRESS;Database=HotelAppDB;Trusted_Connection=True;TrustServerCertificate=True;";

    public static readonly Db Db = new(ConnectionString);
}
public class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Set<T>(ref T champ, T valeur, [CallerMemberName] string? nom = null)
    {
        champ = valeur;
        OnPropertyChanged(nom);
    }

    protected void OnPropertyChanged([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
public class RelayCommand(Action<object?> action) : ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? p) => true;
    public void Execute(object? p) => action(p);
}
