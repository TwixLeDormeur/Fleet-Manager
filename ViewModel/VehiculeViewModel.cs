// ============================================================
// ViewModels/VehiculeViewModel.cs - ViewModel pour la gestion des véhicules
// Projet : Fleet Manager - BTS SIO SLAM
// Description : Gère le CRUD des véhicules avec contrôle d'accès par rôle
// ============================================================

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.Services;
using WpfApp1.Views;
using MySqlConnector;

namespace WpfApp1.ViewModels
{
    public class VehiculeViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _db = new();

        private ObservableCollection<Vehicule> _vehicules = new();
        private Vehicule _selectedVehicule = new();
        private string _errorMessage = string.Empty;
        private bool _isBusy;

        #region Propriétés

        public ObservableCollection<Vehicule> Vehicules
        {
            get => _vehicules;
            set { _vehicules = value; OnPropertyChanged(); }
        }

        public Vehicule SelectedVehicule
        {
            get => _selectedVehicule;
            set { _selectedVehicule = value; OnPropertyChanged(); }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        #endregion

        #region Contrôle d'accès par rôle

        /// <summary>
        /// Indique si l'utilisateur connecté est super administrateur
        /// </summary>
        public bool IsAdmin => AuthService.Instance.IsAdmin;

        /// <summary>
        /// Indique si l'utilisateur peut modifier les véhicules (super admin seulement)
        /// </summary>
        public bool CanEditVehicules => IsAdmin && !IsBusy;

        /// <summary>
        /// Nom de l'utilisateur connecté pour affichage
        /// </summary>
        public string CurrentUserName => AuthService.Instance.CurrentUser != null 
            ? $"{AuthService.Instance.CurrentUser.Prenom} {AuthService.Instance.CurrentUser.Nom}"
            : "Non connecté";

        /// <summary>
        /// Rôle de l'utilisateur connecté
        /// </summary>
        public string CurrentUserRole => AuthService.Instance.CurrentUser?.Role ?? "Inconnu";

        #endregion

        #region Commandes

        public AsyncRelayCommand AddCommand { get; }
        public AsyncRelayCommand UpdateCommand { get; }
        public AsyncRelayCommand DeleteCommand { get; }
        public Helpers.RelayCommand OpenCarburantCommand { get; }
        public Helpers.RelayCommand OpenDashboardCommand { get; }
        public Helpers.RelayCommand OpenReportsCommand { get; }
        public Helpers.RelayCommand OpenCreateUserCommand { get; }
        public Helpers.RelayCommand SwitchAccountCommand { get; }
        public Helpers.RelayCommand LogoutCommand { get; }

        #endregion

        #region Constructeur

        public VehiculeViewModel()
        {
            AddCommand = new AsyncRelayCommand(AddVehiculeAsync);
            UpdateCommand = new AsyncRelayCommand(UpdateVehiculeAsync);
            DeleteCommand = new AsyncRelayCommand(DeleteVehiculeAsync);
            OpenCarburantCommand = new Helpers.RelayCommand(_ => OpenCarburantWindow());
            OpenDashboardCommand = new Helpers.RelayCommand(_ => OpenDashboardWindow());
            OpenReportsCommand = new Helpers.RelayCommand(_ => OpenReportsWindow());
            OpenCreateUserCommand = new Helpers.RelayCommand(_ => OpenCreateUserWindow());
            SwitchAccountCommand = new Helpers.RelayCommand(_ => SwitchAccount());
            LogoutCommand = new Helpers.RelayCommand(_ => Logout());
            
            // Écoute les changements d'utilisateur pour rafraîchir l'interface
            AuthService.Instance.UserChanged += OnUserChanged;
            
            LoadVehiculesAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Appelé quand l'utilisateur change (connexion/déconnexion/changement de compte)
        /// Rafraîchit les propriétés liées à l'utilisateur
        /// </summary>
        private void OnUserChanged(object? sender, EventArgs e)
        {
            // Notifie le changement des propriétés liées à l'utilisateur
            OnPropertyChanged(nameof(IsAdmin));
            OnPropertyChanged(nameof(CurrentUserName));
            OnPropertyChanged(nameof(CurrentUserRole));
            OnPropertyChanged(nameof(CanEditVehicules));
        }

        #endregion

        private void OpenCarburantWindow()
        {
            var carburantWindow = new Views.SuiviCarburantWindow();
            carburantWindow.Show();
        }

        private void OpenDashboardWindow()
        {
            var dashboardWindow = new DashboardWindow();
            dashboardWindow.Show();
        }

        private void OpenReportsWindow()
        {
            var reportsWindow = new ReportsWindow();
            reportsWindow.Show();
        }

        private void OpenCreateUserWindow()
        {
            // Vérification des droits d'accès
            if (!IsAdmin)
            {
                MessageBox.Show("⛔ Accès refusé : seuls les super administrateurs peuvent créer des utilisateurs.", 
                    "Accès refusé", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var createUserWindow = new WpfApp1.View.CreateUserWindow();
            createUserWindow.ShowDialog();
        }

        /// <summary>
        /// Ouvre une fenêtre de connexion pour changer de compte sans se déconnecter
        /// </summary>
        private void SwitchAccount()
        {
            var loginViewModel = new WpfApp1.ViewModels.LoginViewModel();
            loginViewModel.IsSwitchAccountMode = true;
            var loginWindow = new WpfApp1.View.LoginWindow(loginViewModel);
            loginWindow.ShowDialog();
        }

        /// <summary>
        /// Déconnecte l'utilisateur et retourne à l'écran de connexion
        /// </summary>
        private void Logout()
        {
            // Déconnecte l'utilisateur
            AuthService.Instance.Logout();

            // Ouvre la fenêtre de connexion
            var loginWindow = new WpfApp1.View.LoginWindow();
            Application.Current.MainWindow = loginWindow;
            loginWindow.Show();

            // Ferme la fenêtre principale
            var mainWindow = Application.Current.Windows.OfType<WpfApp1.MainWindow>().FirstOrDefault();
            mainWindow?.Close();
        }

        private async Task LoadVehiculesAsync()
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            try
            {
                var dt = await _db.ExecuteQueryAsync("SELECT * FROM Véhicule ORDER BY immatriculation");
                var list = new ObservableCollection<Vehicule>();
                foreach (DataRow row in dt.Rows)
                {
                    list.Add(new Vehicule
                    {
                        IdVehicule = Convert.ToInt32(row["idVehicule"]),
                        Immatriculation = row["immatriculation"]?.ToString() ?? "",
                        Marque = row["marque"]?.ToString() ?? "",
                        Modele = row["modele"]?.ToString() ?? "",
                        Annee = Convert.ToInt32(row["annee"]),
                        TypeCarburant = row["typeCarburant"]?.ToString() ?? "essence",
                        DateAcquisition = Convert.ToDateTime(row["dateAcquisition"]),
                        Statut = row["statut"]?.ToString() ?? "actif"
                    });
                }
                Vehicules = list;
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur de chargement : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task AddVehiculeAsync()
        {
            ErrorMessage = string.Empty;
            
            // Vérification des droits d'accès
            if (!IsAdmin)
            {
                ErrorMessage = "⛔ Accès refusé : seuls les super administrateurs peuvent ajouter des véhicules.";
                return;
            }
            
            var errors = SelectedVehicule.Validate();
            if (errors.Count > 0)
            {
                ErrorMessage = string.Join("\n", errors);
                return;
            }
            IsBusy = true;
            try
            {
                var query = "INSERT INTO Véhicule (immatriculation, marque, modele, annee, typeCarburant, dateAcquisition, statut) VALUES (@immat, @marque, @modele, @annee, @type, @date, @statut)";
                var parameters = new[]
                {
                    new MySqlParameter("@immat", SelectedVehicule.Immatriculation),
                    new MySqlParameter("@marque", SelectedVehicule.Marque),
                    new MySqlParameter("@modele", SelectedVehicule.Modele),
                    new MySqlParameter("@annee", SelectedVehicule.Annee),
                    new MySqlParameter("@type", SelectedVehicule.TypeCarburant),
                    new MySqlParameter("@date", SelectedVehicule.DateAcquisition),
                    new MySqlParameter("@statut", SelectedVehicule.Statut)
                };
                await _db.ExecuteNonQueryAsync(query, parameters);
                await LoadVehiculesAsync();
                SelectedVehicule = new Vehicule();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur d'ajout : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task UpdateVehiculeAsync()
        {
            ErrorMessage = string.Empty;
            
            // Vérification des droits d'accès
            if (!IsAdmin)
            {
                ErrorMessage = "⛔ Accès refusé : seuls les super administrateurs peuvent modifier des véhicules.";
                return;
            }
            
            if (SelectedVehicule.IdVehicule == 0)
            {
                ErrorMessage = "Sélectionnez un véhicule à modifier.";
                return;
            }
            var errors = SelectedVehicule.Validate();
            if (errors.Count > 0)
            {
                ErrorMessage = string.Join("\n", errors);
                return;
            }
            IsBusy = true;
            try
            {
                var query = "UPDATE Véhicule SET immatriculation=@immat, marque=@marque, modele=@modele, annee=@annee, typeCarburant=@type, dateAcquisition=@date, statut=@statut WHERE idVehicule=@id";
                var parameters = new[]
                {
                    new MySqlParameter("@id", SelectedVehicule.IdVehicule),
                    new MySqlParameter("@immat", SelectedVehicule.Immatriculation),
                    new MySqlParameter("@marque", SelectedVehicule.Marque),
                    new MySqlParameter("@modele", SelectedVehicule.Modele),
                    new MySqlParameter("@annee", SelectedVehicule.Annee),
                    new MySqlParameter("@type", SelectedVehicule.TypeCarburant),
                    new MySqlParameter("@date", SelectedVehicule.DateAcquisition),
                    new MySqlParameter("@statut", SelectedVehicule.Statut)
                };
                await _db.ExecuteNonQueryAsync(query, parameters);
                await LoadVehiculesAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur de mise à jour : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task DeleteVehiculeAsync()
        {
            ErrorMessage = string.Empty;
            
            // Vérification des droits d'accès
            if (!IsAdmin)
            {
                ErrorMessage = "⛔ Accès refusé : seuls les super administrateurs peuvent supprimer des véhicules.";
                return;
            }
            
            if (SelectedVehicule.IdVehicule == 0)
            {
                ErrorMessage = "Sélectionnez un véhicule à supprimer.";
                return;
            }
            var result = MessageBox.Show($"Supprimer {SelectedVehicule.Immatriculation} ?", "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) return;
            IsBusy = true;
            try
            {
                var query = "DELETE FROM Véhicule WHERE idVehicule = @id";
                var parameters = new[] { new MySqlParameter("@id", SelectedVehicule.IdVehicule) };
                await _db.ExecuteNonQueryAsync(query, parameters);
                await LoadVehiculesAsync();
                SelectedVehicule = new Vehicule();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur de suppression : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class AsyncRelayCommand : System.Windows.Input.ICommand
    {
        private readonly Func<Task> _execute;
        public event EventHandler? CanExecuteChanged;
        public AsyncRelayCommand(Func<Task> execute) => _execute = execute;
        public bool CanExecute(object? parameter) => true;
        public async void Execute(object? parameter) => await _execute();
    }
}