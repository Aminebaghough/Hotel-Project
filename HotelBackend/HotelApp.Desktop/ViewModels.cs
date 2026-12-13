using System.Collections;
using System.Windows;
using System.Windows.Input;
using HotelApp.Core;
using HotelApp.Data;
using HotelApp.Services;

namespace HotelApp.Desktop;

public record ClientRow(
    int Id,
    string Nom,
    string Prenom,
    string Email,
    string? Telephone,
    string? Adresse,
    string? CinPasseport,
    bool Actif);

public record ChambreRow(
    int Id,
    string Numero,
    int Etage,
    string TypeLibelle,
    decimal TarifNuit,
    string Statut,
    int TypeChambreId);

public class LoginViewModel : ViewModelBase
{
    string _email = "", _message = "";
    public string Email { get => _email; set => Set(ref _email, value); }
    public string Message { get => _message; set => Set(ref _message, value); }

    public bool Connecter(string motDePasse)
    {
        try
        {
            var u = new AuthService(Config.Db).Connecter(Email.Trim(), motDePasse);
            if (u is { Role: "Admin" or "Receptionniste" }) return true;
            Message = "Email ou mot de passe incorrect.";
        }
        catch (Exception ex) { Message = "Erreur : " + ex.Message; }
        return false;
    }
}

public class MainViewModel : ViewModelBase
{
    private readonly ClientRepository _clientRepo = new(Config.Db);
    private readonly ChambreRepository _chambreRepo = new(Config.Db);
    private readonly TypeChambreRepository _typeRepo = new(Config.Db);
    private readonly ReservationRepository _resaRepo = new(Config.Db);
    private readonly ReservationService _resaService = new(Config.Db);

    IEnumerable? _lignes;
    object? _ligneSelectionnee;
    string _titre = "", _recherche = "", _page = "Clients", _statutInfo = "Prêt.";
    int _nombreLignes;

    public IEnumerable? Lignes { get => _lignes; set => Set(ref _lignes, value); }
    public object? LigneSelectionnee { get => _ligneSelectionnee; set => Set(ref _ligneSelectionnee, value); }
    public string Titre { get => _titre; set => Set(ref _titre, value); }
    public string Recherche { get => _recherche; set { Set(ref _recherche, value); Charger(); } }
    public string StatutInfo { get => _statutInfo; set => Set(ref _statutInfo, value); }
    public int NombreLignes { get => _nombreLignes; set => Set(ref _nombreLignes, value); }

    public string SectionEyebrow => _page switch
    {
        "Chambres" => "GESTION DU PARC HÔTELIER • RG7",
        "Types de chambres" => "CATALOGUE & TARIFS SITE WEB • RG4",
        "Réservations" => "SUIVI DES SÉJOURS & PAIEMENTS • RG1-RG6",
        _ => "BASE CLIENTS PARTAGÉE • UTILISATEUR"
    };

    public bool IsClients => _page == "Clients";
    public bool IsChambres => _page == "Chambres";
    public bool IsTypes => _page == "Types de chambres";
    public bool IsReservations => _page == "Réservations";

    public Visibility VisibiliteCrud => _page == "Réservations" ? Visibility.Collapsed : Visibility.Visible;
    public Visibility VisibiliteReservations => _page == "Réservations" ? Visibility.Visible : Visibility.Collapsed;

    public ICommand Afficher { get; }
    public ICommand ActualiserCommand { get; }
    public ICommand AjouterCommand { get; }
    public ICommand ModifierCommand { get; }
    public ICommand SupprimerCommand { get; }
    public ICommand PayerAcompteCommand { get; }
    public ICommand CheckInCommand { get; }
    public ICommand CheckOutCommand { get; }
    public ICommand AnnulerResaCommand { get; }

    public MainViewModel()
    {
        Afficher = new RelayCommand(p =>
        {
            _page = (string)p!;
            OnPropertyChanged(nameof(VisibiliteCrud));
            OnPropertyChanged(nameof(VisibiliteReservations));
            OnPropertyChanged(nameof(SectionEyebrow));
            OnPropertyChanged(nameof(IsClients));
            OnPropertyChanged(nameof(IsChambres));
            OnPropertyChanged(nameof(IsTypes));
            OnPropertyChanged(nameof(IsReservations));
            Charger();
        });

        ActualiserCommand = new RelayCommand(_ => { Charger(); StatutInfo = "Liste actualisée depuis HotelAppDB."; });
        AjouterCommand = new RelayCommand(_ => Ajouter());
        ModifierCommand = new RelayCommand(_ => Modifier());
        SupprimerCommand = new RelayCommand(_ => Supprimer());
        PayerAcompteCommand = new RelayCommand(_ => EnregistrerPaiement());
        CheckInCommand = new RelayCommand(_ => ChangerStatutReservation("CheckIn"));
        CheckOutCommand = new RelayCommand(_ => ChangerStatutReservation("CheckOut"));
        AnnulerResaCommand = new RelayCommand(_ => ChangerStatutReservation("Annuler"));

        Charger();
    }

    private static Window? GetOwnerWindow() =>
        Application.Current.Windows
            .OfType<Window>()
            .FirstOrDefault(w => w is MainWindow && w.IsVisible && w.IsLoaded)
        ?? Application.Current.Windows
            .OfType<Window>()
            .FirstOrDefault(w => w.IsVisible && w.IsLoaded);

    public void Charger()
    {
        try
        {
            Titre = _page;
            var q = Recherche ?? "";
            bool Contient(string s) => s.Contains(q, StringComparison.OrdinalIgnoreCase);

            switch (_page)
            {
                case "Chambres":
                {
                    var typesDict = _typeRepo.GetAll().ToDictionary(t => t.Id);
                    var list = _chambreRepo.GetAll()
                        .Select(c =>
                        {
                            typesDict.TryGetValue(c.TypeChambreId, out var t);
                            return new ChambreRow(c.Id, c.Numero, c.Etage, t?.Libelle ?? $"Type #{c.TypeChambreId}", t?.TarifNuit ?? 0m, c.Statut, c.TypeChambreId);
                        })
                        .Where(c => Contient(c.Numero) || Contient(c.TypeLibelle) || Contient(c.Statut))
                        .ToList();
                    Lignes = list;
                    NombreLignes = list.Count;
                    break;
                }
                case "Types de chambres":
                {
                    var list = _typeRepo.GetAll()
                        .Where(t => Contient(t.Libelle) || Contient(t.Description ?? ""))
                        .ToList();
                    Lignes = list;
                    NombreLignes = list.Count;
                    break;
                }
                case "Réservations":
                {
                    var list = _resaRepo.GetAllDetails(q);
                    Lignes = list;
                    NombreLignes = list.Count;
                    break;
                }
                default:
                {
                    var list = _clientRepo.Rechercher(q)
                        .Select(c => new ClientRow(c.Id, c.Nom, c.Prenom, c.Email, c.Telephone, c.Adresse, c.CinPasseport, c.Actif))
                        .ToList();
                    Lignes = list;
                    NombreLignes = list.Count;
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Titre = "Erreur : " + ex.Message;
            StatutInfo = "Erreur SQL : " + ex.Message;
        }
    }

    private void Ajouter()
    {
        try
        {
            var owner = GetOwnerWindow();

            switch (_page)
            {
                case "Clients":
                {
                    var dlg = new ClientDialog();
                    if (owner is not null) dlg.Owner = owner;
                    if (dlg.ShowDialog() != true) return;

                    if (_clientRepo.EmailExiste(dlg.ClientResult.Email))
                    {
                        MessageBox.Show("Un compte existe déjà avec cet email.", "Doublon", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    _clientRepo.Add(dlg.ClientResult);
                    Charger();
                    StatutInfo = $"Client {dlg.ClientResult.Prenom} {dlg.ClientResult.Nom} ajouté — peut se connecter sur le site web.";
                    break;
                }
                case "Chambres":
                {
                    var types = _typeRepo.GetAll().ToList();
                    if (types.Count == 0)
                    {
                        MessageBox.Show("Ajoutez d'abord au moins un type de chambre.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    var dlg = new ChambreDialog(types);
                    if (owner is not null) dlg.Owner = owner;
                    if (dlg.ShowDialog() != true) return;

                    if (_chambreRepo.NumeroExiste(dlg.ChambreResult.Numero))
                    {
                        MessageBox.Show($"La chambre {dlg.ChambreResult.Numero} existe déjà.", "Doublon", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    _chambreRepo.Add(dlg.ChambreResult);
                    Charger();
                    StatutInfo = $"Chambre {dlg.ChambreResult.Numero} ajoutée — disponible sur le site web.";
                    break;
                }
                case "Types de chambres":
                {
                    var dlg = new TypeChambreDialog();
                    if (owner is not null) dlg.Owner = owner;
                    if (dlg.ShowDialog() != true) return;

                    _typeRepo.Add(dlg.TypeResult);
                    Charger();
                    StatutInfo = $"Type '{dlg.TypeResult.Libelle}' ajouté — visible dans le catalogue du site web.";
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur lors de l'ajout : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Modifier()
    {
        if (LigneSelectionnee is null)
        {
            MessageBox.Show("Veuillez sélectionner une ligne à modifier.", "Sélection requise", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var owner = GetOwnerWindow();

            switch (_page)
            {
                case "Clients" when LigneSelectionnee is ClientRow row:
                {
                    var client = _clientRepo.GetById(row.Id);
                    if (client is null) return;

                    var dlg = new ClientDialog(client);
                    if (owner is not null) dlg.Owner = owner;
                    if (dlg.ShowDialog() != true) return;

                    if (_clientRepo.EmailExiste(dlg.ClientResult.Email, dlg.ClientResult.Id))
                    {
                        MessageBox.Show("Un autre compte utilise déjà cet email.", "Doublon", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    _clientRepo.Update(dlg.ClientResult);
                    Charger();
                    StatutInfo = $"Client #{dlg.ClientResult.Id} modifié — mis à jour sur le site web.";
                    break;
                }
                case "Chambres" when LigneSelectionnee is ChambreRow row:
                {
                    var chambre = _chambreRepo.GetById(row.Id);
                    if (chambre is null) return;

                    var types = _typeRepo.GetAll().ToList();
                    var dlg = new ChambreDialog(types, chambre);
                    if (owner is not null) dlg.Owner = owner;
                    if (dlg.ShowDialog() != true) return;

                    if (_chambreRepo.NumeroExiste(dlg.ChambreResult.Numero, dlg.ChambreResult.Id))
                    {
                        MessageBox.Show($"Le numéro {dlg.ChambreResult.Numero} est déjà utilisé par une autre chambre.", "Doublon", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    _chambreRepo.Update(dlg.ChambreResult);
                    Charger();
                    StatutInfo = $"Chambre {dlg.ChambreResult.Numero} modifiée — synchronisée avec le site web.";
                    break;
                }
                case "Types de chambres" when LigneSelectionnee is TypeChambre tc:
                {
                    var dlg = new TypeChambreDialog(tc);
                    if (owner is not null) dlg.Owner = owner;
                    if (dlg.ShowDialog() != true) return;

                    _typeRepo.Update(dlg.TypeResult);
                    Charger();
                    StatutInfo = $"Type '{dlg.TypeResult.Libelle}' modifié — tarifs/détails mis à jour sur le site web.";
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erreur lors de la modification : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Supprimer()
    {
        if (LigneSelectionnee is null)
        {
            MessageBox.Show("Veuillez sélectionner une ligne à supprimer.", "Sélection requise", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show("Confirmer la suppression de l'élément sélectionné ?", "Confirmation",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            switch (_page)
            {
                case "Clients" when LigneSelectionnee is ClientRow row:
                    _clientRepo.Delete(row.Id);
                    Charger();
                    StatutInfo = $"Client #{row.Id} supprimé/désactivé.";
                    break;

                case "Chambres" when LigneSelectionnee is ChambreRow row:
                    _chambreRepo.Delete(row.Id);
                    Charger();
                    StatutInfo = $"Chambre {row.Numero} supprimée.";
                    break;

                case "Types de chambres" when LigneSelectionnee is TypeChambre tc:
                    _typeRepo.Delete(tc.Id);
                    Charger();
                    StatutInfo = $"Type '{tc.Libelle}' supprimé.";
                    break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Suppression impossible (élément probablement lié à des réservations) :\n" + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void EnregistrerPaiement()
    {
        if (LigneSelectionnee is not ReservationVue res)
        {
            MessageBox.Show("Sélectionnez une réservation.", "Sélection requise", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var reste = res.MontantTotal - res.MontantPaye;
        if (reste <= 0)
        {
            MessageBox.Show("Cette réservation est déjà intégralement payée.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var montant = res.MontantPaye == 0 ? Math.Round(res.MontantTotal * 0.30m, 2) : reste;
        if (MessageBox.Show($"Enregistrer un paiement de {montant:N2} DH (Espèces/Réception) pour la réservation #{res.Id} ?",
            "Confirmer le paiement", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            _resaService.Payer(res.Id, montant, "Especes", $"REC-{DateTime.Now:yyyyMMddHHmm}");
            Charger();
            StatutInfo = $"Paiement de {montant:N2} DH enregistré pour la réservation #{res.Id}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Erreur paiement", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ChangerStatutReservation(string action)
    {
        if (LigneSelectionnee is not ReservationVue res)
        {
            MessageBox.Show("Sélectionnez une réservation.", "Sélection requise", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            bool ok = action switch
            {
                "CheckIn" => _resaService.CheckIn(res.Id),
                "CheckOut" => _resaService.CheckOut(res.Id),
                "Annuler" => Config.Db.Exec("UPDATE dbo.Reservation SET Statut='Annulee' WHERE Id=@Id AND Statut IN ('EnAttente','Confirmee')", ("@Id", res.Id)) > 0,
                _ => false
            };

            if (!ok)
            {
                MessageBox.Show("Transition de statut non autorisée pour le statut actuel de cette réservation.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Charger();
            StatutInfo = $"Réservation #{res.Id} mise à jour ({action}) — visible sur le site web.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
