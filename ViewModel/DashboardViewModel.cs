// ============================================================
// ViewModels/DashboardViewModel.cs - ViewModel du tableau de bord
// Projet : Fleet Manager - BTS SIO SLAM
// Description : Gère les indicateurs clés et statistiques du parc
// ============================================================

using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using MySqlConnector;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.ViewModels
{
    /// <summary>
    /// ViewModel pour le tableau de bord
    /// Affiche les indicateurs clés et statistiques du parc automobile
    /// </summary>
    public class DashboardViewModel : BaseViewModel
    {
        private readonly DatabaseService _db = new();

        #region Propriétés - Indicateurs clés

        private int _totalVehicules = 0;
        public int TotalVehicules
        {
            get => _totalVehicules;
            set => SetProperty(ref _totalVehicules, value);
        }

        private int _vehiculesActifs = 0;
        public int VehiculesActifs
        {
            get => _vehiculesActifs;
            set => SetProperty(ref _vehiculesActifs, value);
        }

        private int _vehiculesEnMaintenance = 0;
        public int VehiculesEnMaintenance
        {
            get => _vehiculesEnMaintenance;
            set => SetProperty(ref _vehiculesEnMaintenance, value);
        }

        private int _vehiculesHorsService = 0;
        public int VehiculesHorsService
        {
            get => _vehiculesHorsService;
            set => SetProperty(ref _vehiculesHorsService, value);
        }

        private decimal _coutTotalCarburant = 0;
        public decimal CoutTotalCarburant
        {
            get => _coutTotalCarburant;
            set => SetProperty(ref _coutTotalCarburant, value);
        }

        private decimal _coutCarburantMois = 0;
        public decimal CoutCarburantMois
        {
            get => _coutCarburantMois;
            set => SetProperty(ref _coutCarburantMois, value);
        }

        private decimal _consommationMoyenneGlobale = 0;
        public decimal ConsommationMoyenneGlobale
        {
            get => _consommationMoyenneGlobale;
            set => SetProperty(ref _consommationMoyenneGlobale, value);
        }

        private decimal _totalLitres = 0;
        public decimal TotalLitres
        {
            get => _totalLitres;
            set => SetProperty(ref _totalLitres, value);
        }

        #endregion

        #region Propriétés - Derniers pleins

        public ObservableCollection<PleinCarburant> DerniersPleins { get; set; } = new();

        #endregion

        #region Propriétés - État

        private bool _isBusy = false;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private string _errorMessage = "";
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        #endregion

        #region Commandes

        public ICommand RefreshCommand { get; }

        #endregion

        #region Constructeur

        public DashboardViewModel()
        {
            RefreshCommand = new RelayCommand(_ => _ = LoadDataAsync());
            _ = LoadDataAsync();
        }

        #endregion

        #region Méthodes privées

        /// <summary>
        /// Charge toutes les données du tableau de bord
        /// </summary>
        private async Task LoadDataAsync()
        {
            IsBusy = true;
            ErrorMessage = "";

            try
            {
                // Charge les statistiques des véhicules
                await LoadStatistiquesVehiculesAsync();

                // Charge les statistiques du carburant
                await LoadStatistiquesCarburantAsync();

                // Charge les derniers pleins
                await LoadDerniersPleinsAsync();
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

        /// <summary>
        /// Charge les statistiques des véhicules
        /// </summary>
        private async Task LoadStatistiquesVehiculesAsync()
        {
            var dt = await _db.ExecuteQueryAsync("SELECT * FROM Véhicule");

            TotalVehicules = dt.Rows.Count;
            
            int actifs = 0, maintenance = 0, horsService = 0;
            foreach (DataRow row in dt.Rows)
            {
                string statut = row["statut"]?.ToString()?.ToLower() ?? "";
                if (statut == "actif") actifs++;
                else if (statut == "en maintenance") maintenance++;
                else if (statut == "hors service") horsService++;
            }
            
            VehiculesActifs = actifs;
            VehiculesEnMaintenance = maintenance;
            VehiculesHorsService = horsService;
        }

        /// <summary>
        /// Charge les statistiques du carburant
        /// </summary>
        private async Task LoadStatistiquesCarburantAsync()
        {
            // Total des dépenses carburant
            var dtTotal = await _db.ExecuteQueryAsync(
                "SELECT SUM(coutCarburant) as Total FROM suivi");
            
            if (dtTotal.Rows.Count > 0 && dtTotal.Rows[0]["Total"] != DBNull.Value)
            {
                CoutTotalCarburant = Convert.ToDecimal(dtTotal.Rows[0]["Total"]);
            }

            // Dépenses du mois en cours
            var dtMois = await _db.ExecuteQueryAsync(
                @"SELECT SUM(coutCarburant) as Total FROM suivi 
                  WHERE MONTH(date) = MONTH(CURDATE()) 
                  AND YEAR(date) = YEAR(CURDATE())");
            
            if (dtMois.Rows.Count > 0 && dtMois.Rows[0]["Total"] != DBNull.Value)
            {
                CoutCarburantMois = Convert.ToDecimal(dtMois.Rows[0]["Total"]);
            }

            // Total litres
            var dtLitres = await _db.ExecuteQueryAsync(
                "SELECT SUM(quantiteCarburant) as Total FROM suivi");
            
            if (dtLitres.Rows.Count > 0 && dtLitres.Rows[0]["Total"] != DBNull.Value)
            {
                TotalLitres = Convert.ToDecimal(dtLitres.Rows[0]["Total"]);
            }

            // Consommation moyenne globale (calculée à partir des pleins)
            await CalculerConsommationMoyenneAsync();
        }

        /// <summary>
        /// Calcule la consommation moyenne globale
        /// </summary>
        private async Task CalculerConsommationMoyenneAsync()
        {
            // Récupère tous les pleins avec calcul de consommation
            var dt = await _db.ExecuteQueryAsync(
                @"SELECT s1.*, 
                  (SELECT s2.kilometrage FROM suivi s2 
                   WHERE s2.idVehicule = s1.idVehicule 
                   AND s2.date < s1.date 
                   ORDER BY s2.date DESC, s2.kilometrage DESC 
                   LIMIT 1) as kmPrecedent
                  FROM suivi s1
                  ORDER BY s1.idVehicule, s1.date, s1.kilometrage");

            var consommations = new System.Collections.Generic.List<decimal>();

            foreach (DataRow row in dt.Rows)
            {
                int kmActuel = Convert.ToInt32(row["kilometrage"]);
                var kmPrecObj = row["kmPrecedent"];

                if (kmPrecObj != DBNull.Value && kmPrecObj != null)
                {
                    int kmPrecedent = Convert.ToInt32(kmPrecObj);
                    decimal litres = Convert.ToDecimal(row["quantiteCarburant"]);

                    if (kmActuel > kmPrecedent && litres > 0)
                    {
                        decimal kmParcourus = kmActuel - kmPrecedent;
                        decimal consommation = litres * 100 / kmParcourus;
                        consommations.Add(consommation);
                    }
                }
            }

            if (consommations.Any())
            {
                ConsommationMoyenneGlobale = Math.Round(consommations.Average(), 2);
            }
        }

        /// <summary>
        /// Charge les 5 derniers pleins effectués
        /// </summary>
        private async Task LoadDerniersPleinsAsync()
        {
            var dt = await _db.ExecuteQueryAsync(
                @"SELECT s.*, v.immatriculation 
                  FROM suivi s
                  JOIN Véhicule v ON s.idVehicule = v.idVehicule
                  ORDER BY s.date DESC, s.kilometrage DESC
                  LIMIT 5");

            DerniersPleins.Clear();

            foreach (DataRow row in dt.Rows)
            {
                var plein = new PleinCarburant
                {
                    idPlein = Convert.ToInt32(row["idSuivi"]),
                    idVehicule = Convert.ToInt32(row["idVehicule"]),
                    DatePlein = Convert.ToDateTime(row["date"]),
                    Kilometrage = Convert.ToInt32(row["kilometrage"]),
                    QuantiteLitres = Convert.ToDecimal(row["quantiteCarburant"]),
                    PrixTotal = Convert.ToDecimal(row["coutCarburant"])
                };

                if (plein.QuantiteLitres > 0)
                {
                    plein.PrixAuLitre = Math.Round(plein.PrixTotal / plein.QuantiteLitres, 3);
                }

                DerniersPleins.Add(plein);
            }
        }

        #endregion
    }
}

