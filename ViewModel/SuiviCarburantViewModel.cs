// ViewModels/SuiviCarburantViewModel.cs
using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using MySqlConnector;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.ViewModels
{
    public class SuiviCarburantViewModel : BaseViewModel
    {
        private readonly DatabaseService _db = new();

        // Collections
        public ObservableCollection<Vehicule> Vehicules { get; set; } = new();
        public ObservableCollection<PleinCarburant> Pleins { get; set; } = new();

        // Véhicule sélectionné
        private Vehicule? _selectedVehicule;
        public Vehicule? SelectedVehicule
        {
            get => _selectedVehicule;
            set
            {
                if (SetProperty(ref _selectedVehicule, value))
                {
                    _ = ChargerPleinsAsync();
                }
            }
        }

        // Formulaire nouveau plein
        private DateTime _datePlein = DateTime.Today;
        public DateTime DatePlein
        {
            get => _datePlein;
            set => SetProperty(ref _datePlein, value);
        }

        private string _kilometrage = "";
        public string Kilometrage
        {
            get => _kilometrage;
            set => SetProperty(ref _kilometrage, value);
        }

        private string _quantiteLitres = "";
        public string QuantiteLitres
        {
            get => _quantiteLitres;
            set => SetProperty(ref _quantiteLitres, value);
        }

        private string _prixTotal = "";
        public string PrixTotal
        {
            get => _prixTotal;
            set => SetProperty(ref _prixTotal, value);
        }

        // Statistiques
        private string _consommationMoyenne = "Sélectionnez un véhicule";
        public string ConsommationMoyenne
        {
            get => _consommationMoyenne;
            set => SetProperty(ref _consommationMoyenne, value);
        }

        private string _totalDepenses = "0,00 €";
        public string TotalDepenses
        {
            get => _totalDepenses;
            set => SetProperty(ref _totalDepenses, value);
        }

        private string _totalLitres = "0 L";
        public string TotalLitres
        {
            get => _totalLitres;
            set => SetProperty(ref _totalLitres, value);
        }

        private string _errorMessage = "";
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        // Commandes
        public ICommand AddPleinCommand { get; }
        public ICommand DeletePleinCommand { get; }

        public SuiviCarburantViewModel()
        {
            AddPleinCommand = new AsyncRelayCommand(AjouterPleinAsync);
            DeletePleinCommand = new AsyncRelayCommand<PleinCarburant>(SupprimerPleinAsync);
            _ = ChargerVehiculesAsync();
        }

        private async Task ChargerVehiculesAsync()
        {
            IsBusy = true;
            try
            {
                var dt = await _db.ExecuteQueryAsync("SELECT * FROM Véhicule ORDER BY Immatriculation");
                Vehicules.Clear();
                foreach (DataRow row in dt.Rows)
                {
                    Vehicules.Add(new Vehicule
                    {
                        IdVehicule = Convert.ToInt32(row["idVehicule"]),
                        Immatriculation = row["immatriculation"]?.ToString() ?? "",
                        Marque = row["marque"]?.ToString() ?? "",
                        Modele = row["modele"]?.ToString() ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur chargement véhicules : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ChargerPleinsAsync()
        {
            Pleins.Clear();
            if (SelectedVehicule == null)
            {
                ConsommationMoyenne = "Sélectionnez un véhicule";
                TotalDepenses = "0,00 €";
                TotalLitres = "0 L";
                return;
            }

            IsBusy = true;
            try
            {
                // Utilise la table 'suivi' de votre base de données
                var dt = await _db.ExecuteQueryAsync(
                    "SELECT * FROM suivi WHERE idVehicule = @id ORDER BY date, kilometrage",
                    new[] { new MySqlParameter("@id", SelectedVehicule.IdVehicule) });

                int? kmPrecedent = null;
                foreach (DataRow row in dt.Rows)
                {
                    // Mapping avec les colonnes de la table 'suivi'
                    var plein = new PleinCarburant
                    {
                        idPlein = Convert.ToInt32(row["idSuivi"]),
                        idVehicule = Convert.ToInt32(row["idVehicule"]),
                        DatePlein = Convert.ToDateTime(row["date"]),
                        Kilometrage = Convert.ToInt32(row["kilometrage"]),
                        QuantiteLitres = Convert.ToDecimal(row["quantiteCarburant"]),
                        PrixTotal = Convert.ToDecimal(row["coutCarburant"]),
                        PrixAuLitre = 0 // Calculé ci-dessous
                    };
                    
                    // Calcul du prix au litre
                    if (plein.QuantiteLitres > 0)
                        plein.PrixAuLitre = Math.Round(plein.PrixTotal / plein.QuantiteLitres, 3);

                    // Calcul de la consommation si on a le km précédent
                    if (kmPrecedent.HasValue && plein.Kilometrage > kmPrecedent.Value)
                    {
                        decimal kmParcourus = plein.Kilometrage - kmPrecedent.Value;
                        plein.Consommation = Math.Round(plein.QuantiteLitres * 100 / kmParcourus, 2);
                    }
                    kmPrecedent = plein.Kilometrage;
                    Pleins.Add(plein);
                }

                CalculerStatistiques();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur chargement pleins : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void CalculerStatistiques()
        {
            var consos = Pleins.Where(p => p.Consommation.HasValue).Select(p => p.Consommation!.Value).ToList();
            
            ConsommationMoyenne = consos.Any()
                ? $"{consos.Average():F2} L/100km"
                : "Pas assez de données";

            TotalDepenses = $"{Pleins.Sum(p => p.PrixTotal):N2} €";
            TotalLitres = $"{Pleins.Sum(p => p.QuantiteLitres):N1} L";
        }

        private async Task AjouterPleinAsync()
        {
            ErrorMessage = "";

            if (SelectedVehicule == null)
            {
                ErrorMessage = "Veuillez sélectionner un véhicule";
                return;
            }

            if (!int.TryParse(Kilometrage, out int km) || km <= 0)
            {
                ErrorMessage = "Kilométrage invalide";
                return;
            }

            if (!decimal.TryParse(QuantiteLitres.Replace(",", "."), System.Globalization.NumberStyles.Any, 
                System.Globalization.CultureInfo.InvariantCulture, out decimal litres) || litres <= 0)
            {
                ErrorMessage = "Quantité de litres invalide";
                return;
            }

            if (!decimal.TryParse(PrixTotal.Replace(",", "."), System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal prix) || prix <= 0)
            {
                ErrorMessage = "Prix total invalide";
                return;
            }

            IsBusy = true;
            try
            {
                // Récupère l'utilisateur connecté
                var currentUser = AuthService.Instance.CurrentUser;
                if (currentUser == null)
                {
                    ErrorMessage = "Erreur : Vous devez être connecté pour ajouter un plein.";
                    IsBusy = false;
                    return;
                }

                // Insertion dans la table 'suivi' avec l'idUtilisateur
                await _db.ExecuteNonQueryAsync(
                    @"INSERT INTO suivi (idVehicule, idUtilisateur, date, kilometrage, quantiteCarburant, coutCarburant) 
                      VALUES (@id, @idUser, @date, @km, @litres, @prix)",
                    new[]
                    {
                        new MySqlParameter("@id", SelectedVehicule.IdVehicule),
                        new MySqlParameter("@idUser", currentUser.IdUtilisateur),
                        new MySqlParameter("@date", DatePlein),
                        new MySqlParameter("@km", km),
                        new MySqlParameter("@litres", litres),
                        new MySqlParameter("@prix", prix)
                    });

                // Reset formulaire
                Kilometrage = "";
                QuantiteLitres = "";
                PrixTotal = "";
                DatePlein = DateTime.Today;

                await ChargerPleinsAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur lors de l'ajout : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task SupprimerPleinAsync(PleinCarburant? plein)
        {
            if (plein == null) return;

            IsBusy = true;
            try
            {
                // Suppression dans la table 'suivi'
                await _db.ExecuteNonQueryAsync(
                    "DELETE FROM suivi WHERE idSuivi = @id",
                    new[] { new MySqlParameter("@id", plein.idPlein) });

                await ChargerPleinsAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur suppression : {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    /// <summary>
    /// RelayCommand asynchrone générique avec paramètre
    /// </summary>
    public class AsyncRelayCommand<T> : ICommand
    {
        private readonly Func<T?, Task> _execute;
        private readonly Func<T?, bool>? _canExecute;

        public AsyncRelayCommand(Func<T?, Task> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object? parameter) => _canExecute == null || _canExecute((T?)parameter);

        public async void Execute(object? parameter) => await _execute((T?)parameter);
    }
}
