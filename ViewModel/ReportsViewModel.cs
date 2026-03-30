// ============================================================
// ViewModels/ReportsViewModel.cs - ViewModel pour les rapports
// Projet : Fleet Manager - BTS SIO SLAM
// Description : Gère la génération de rapports et graphiques
// ============================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Win32;
using MySqlConnector;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.Services;

namespace WpfApp1.ViewModels
{
    /// <summary>
    /// ViewModel pour le module de rapports
    /// </summary>
    public class ReportsViewModel : BaseViewModel
    {
        private readonly DatabaseService _db = new();

        #region Propriétés - Période

        private DateTime _dateDebut = DateTime.Now.AddMonths(-1);
        public DateTime DateDebut
        {
            get => _dateDebut;
            set
            {
                SetProperty(ref _dateDebut, value);
                _ = LoadDataAsync();
            }
        }

        private DateTime _dateFin = DateTime.Now;
        public DateTime DateFin
        {
            get => _dateFin;
            set
            {
                SetProperty(ref _dateFin, value);
                _ = LoadDataAsync();
            }
        }

        #endregion

        #region Propriétés - Données pour graphiques

        public ObservableCollection<Vehicule> Vehicules { get; set; } = new();
        public ObservableCollection<StatistiqueVehicule> StatistiquesVehicules { get; set; } = new();
        public ObservableCollection<PointGraphique> EvolutionConsommation { get; set; } = new();
        public ObservableCollection<PointGraphique> EvolutionCouts { get; set; } = new();

        private double _maxConsommation = 20;
        public double MaxConsommation
        {
            get => _maxConsommation;
            set => SetProperty(ref _maxConsommation, value);
        }

        private double _maxCouts = 1000;
        public double MaxCouts
        {
            get => _maxCouts;
            set => SetProperty(ref _maxCouts, value);
        }

        #endregion

        #region Propriétés - Résumés

        private decimal _totalCouts = 0;
        public decimal TotalCouts
        {
            get => _totalCouts;
            set => SetProperty(ref _totalCouts, value);
        }

        private decimal _consommationMoyenne = 0;
        public decimal ConsommationMoyenne
        {
            get => _consommationMoyenne;
            set => SetProperty(ref _consommationMoyenne, value);
        }

        private int _nombrePleins = 0;
        public int NombrePleins
        {
            get => _nombrePleins;
            set => SetProperty(ref _nombrePleins, value);
        }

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

        public ICommand LoadDataCommand { get; }
        public ICommand ExportCsvCommand { get; }

        #endregion

        #region Constructeur

        public ReportsViewModel()
        {
            LoadDataCommand = new RelayCommand(_ => _ = LoadDataAsync());
            ExportCsvCommand = new RelayCommand(_ => ExportCsv());
            _ = LoadDataAsync();
        }

        #endregion

        #region Méthodes privées

        /// <summary>
        /// Charge toutes les données pour les rapports
        /// </summary>
        private async Task LoadDataAsync()
        {
            IsBusy = true;
            ErrorMessage = "";

            try
            {
                // Charger d'abord les véhicules (nécessaire pour les statistiques)
                await LoadVehiculesAsync();
                
                // Ensuite charger les autres données en parallèle
                await Task.WhenAll(
                    LoadStatistiquesAsync(),
                    LoadEvolutionConsommationAsync(),
                    LoadEvolutionCoutsAsync()
                );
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
        /// Charge la liste des véhicules
        /// </summary>
        private async Task LoadVehiculesAsync()
        {
            var dt = await _db.ExecuteQueryAsync("SELECT * FROM Véhicule ORDER BY immatriculation");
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

        /// <summary>
        /// Charge les statistiques par véhicule
        /// </summary>
        private async Task LoadStatistiquesAsync()
        {
            StatistiquesVehicules.Clear();

            foreach (var vehicule in Vehicules)
            {
                var dt = await _db.ExecuteQueryAsync(
                    @"SELECT s.*, 
                      (SELECT s2.kilometrage FROM suivi s2 
                       WHERE s2.idVehicule = s.idVehicule 
                       AND s2.date < s.date 
                       ORDER BY s2.date DESC, s2.kilometrage DESC 
                       LIMIT 1) as kmPrecedent
                      FROM suivi s
                      WHERE s.idVehicule = @id 
                      AND s.date BETWEEN @debut AND @fin
                      ORDER BY s.date, s.kilometrage",
                    new[]
                    {
                        new MySqlParameter("@id", vehicule.IdVehicule),
                        new MySqlParameter("@debut", DateDebut),
                        new MySqlParameter("@fin", DateFin)
                    });

                if (dt.Rows.Count == 0) continue;

                decimal totalCout = 0;
                decimal totalLitres = 0;
                var consommations = new List<decimal>();
                int? kmPrecedent = null;

                foreach (DataRow row in dt.Rows)
                {
                    totalCout += Convert.ToDecimal(row["coutCarburant"]);
                    totalLitres += Convert.ToDecimal(row["quantiteCarburant"]);

                    int kmActuel = Convert.ToInt32(row["kilometrage"]);
                    var kmPrecObj = row["kmPrecedent"];

                    if (kmPrecObj != DBNull.Value && kmPrecObj != null)
                    {
                        int kmPrec = Convert.ToInt32(kmPrecObj);
                        if (kmActuel > kmPrec)
                        {
                            decimal litres = Convert.ToDecimal(row["quantiteCarburant"]);
                            decimal consommation = litres * 100 / (kmActuel - kmPrec);
                            consommations.Add(consommation);
                        }
                    }
                    kmPrecedent = kmActuel;
                }

                StatistiquesVehicules.Add(new StatistiqueVehicule
                {
                    Vehicule = vehicule,
                    TotalCout = totalCout,
                    TotalLitres = totalLitres,
                    ConsommationMoyenne = consommations.Any() ? consommations.Average() : 0,
                    NombrePleins = dt.Rows.Count
                });
            }

            // Calcul des totaux
            TotalCouts = StatistiquesVehicules.Sum(s => s.TotalCout);
            NombrePleins = StatistiquesVehicules.Sum(s => s.NombrePleins);
            var consos = StatistiquesVehicules.Where(s => s.ConsommationMoyenne > 0)
                .Select(s => s.ConsommationMoyenne).ToList();
            ConsommationMoyenne = consos.Any() ? consos.Average() : 0;
        }

        /// <summary>
        /// Charge l'évolution de la consommation dans le temps
        /// </summary>
        private async Task LoadEvolutionConsommationAsync()
        {
            EvolutionConsommation.Clear();

            // Récupère tous les pleins de la période
            var dt = await _db.ExecuteQueryAsync(
                @"SELECT s.*, 
                  (SELECT s2.kilometrage FROM suivi s2 
                   WHERE s2.idVehicule = s.idVehicule 
                   AND s2.date < s.date 
                   ORDER BY s2.date DESC, s2.kilometrage DESC 
                   LIMIT 1) as kmPrecedent
                  FROM suivi s
                  WHERE s.date BETWEEN @debut AND @fin
                  ORDER BY s.date",
                new[]
                {
                    new MySqlParameter("@debut", DateDebut),
                    new MySqlParameter("@fin", DateFin)
                });

            // Groupe par mois et calcule la moyenne
            var consosParMois = new Dictionary<string, List<decimal>>();

            foreach (DataRow row in dt.Rows)
            {
                var kmPrecObj = row["kmPrecedent"];
                if (kmPrecObj != DBNull.Value && kmPrecObj != null)
                {
                    int kmActuel = Convert.ToInt32(row["kilometrage"]);
                    int kmPrec = Convert.ToInt32(kmPrecObj);
                    if (kmActuel > kmPrec)
                    {
                        decimal litres = Convert.ToDecimal(row["quantiteCarburant"]);
                        decimal consommation = litres * 100 / (kmActuel - kmPrec);
                        DateTime date = Convert.ToDateTime(row["date"]);
                        string mois = date.ToString("yyyy-MM");

                        if (!consosParMois.ContainsKey(mois))
                            consosParMois[mois] = new List<decimal>();
                        consosParMois[mois].Add(consommation);
                    }
                }
            }

            double maxConso = 0;
            foreach (var kvp in consosParMois.OrderBy(x => x.Key))
            {
                double moyenne = (double)kvp.Value.Average();
                if (moyenne > maxConso) maxConso = moyenne;
                EvolutionConsommation.Add(new PointGraphique
                {
                    Label = kvp.Key,
                    Valeur = moyenne
                });
            }
            if (maxConso > 0) MaxConsommation = maxConso * 1.2; // 20% de marge
        }

        /// <summary>
        /// Charge l'évolution des coûts dans le temps
        /// </summary>
        private async Task LoadEvolutionCoutsAsync()
        {
            EvolutionCouts.Clear();

            var dt = await _db.ExecuteQueryAsync(
                @"SELECT DATE_FORMAT(date, '%Y-%m') as Mois, SUM(coutCarburant) as Total
                  FROM suivi
                  WHERE date BETWEEN @debut AND @fin
                  GROUP BY DATE_FORMAT(date, '%Y-%m')
                  ORDER BY Mois",
                new[]
                {
                    new MySqlParameter("@debut", DateDebut),
                    new MySqlParameter("@fin", DateFin)
                });

            double maxCout = 0;
            foreach (DataRow row in dt.Rows)
            {
                double valeur = Convert.ToDouble(row["Total"]);
                if (valeur > maxCout) maxCout = valeur;
                EvolutionCouts.Add(new PointGraphique
                {
                    Label = row["Mois"]?.ToString() ?? "",
                    Valeur = valeur
                });
            }
            if (maxCout > 0) MaxCouts = maxCout * 1.2; // 20% de marge
        }

        /// <summary>
        /// Exporte les données en CSV
        /// </summary>
        private void ExportCsv()
        {
            try
            {
                var saveDialog = new SaveFileDialog
                {
                    Filter = "Fichiers CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*",
                    FileName = $"Rapport_FleetManager_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    DefaultExt = "csv"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    using var writer = new StreamWriter(saveDialog.FileName, false, System.Text.Encoding.UTF8);

                    // En-tête
                    writer.WriteLine("Rapport Fleet Manager");
                    writer.WriteLine($"Période : {DateDebut:dd/MM/yyyy} au {DateFin:dd/MM/yyyy}");
                    writer.WriteLine($"Généré le : {DateTime.Now:dd/MM/yyyy HH:mm}");
                    writer.WriteLine();

                    // Statistiques globales
                    writer.WriteLine("STATISTIQUES GLOBALES");
                    writer.WriteLine($"Total coûts;{TotalCouts:N2} €");
                    writer.WriteLine($"Consommation moyenne;{ConsommationMoyenne:F2} L/100km");
                    writer.WriteLine($"Nombre de pleins;{NombrePleins}");
                    writer.WriteLine();

                    // Statistiques par véhicule
                    writer.WriteLine("STATISTIQUES PAR VÉHICULE");
                    writer.WriteLine("Véhicule;Coût total;Litres;Consommation moyenne;Nombre pleins");
                    foreach (var stat in StatistiquesVehicules)
                    {
                        writer.WriteLine($"{stat.Vehicule.Immatriculation};" +
                                       $"{stat.TotalCout:N2};" +
                                       $"{stat.TotalLitres:F2};" +
                                       $"{stat.ConsommationMoyenne:F2};" +
                                       $"{stat.NombrePleins}");
                    }

                    System.Windows.MessageBox.Show(
                        $"Rapport exporté avec succès !\n{saveDialog.FileName}",
                        "Export réussi",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur lors de l'export : {ex.Message}";
            }
        }

        #endregion
    }

    #region Classes auxiliaires

    /// <summary>
    /// Statistiques pour un véhicule
    /// </summary>
    public class StatistiqueVehicule
    {
        public Vehicule Vehicule { get; set; } = new();
        public decimal TotalCout { get; set; }
        public decimal TotalLitres { get; set; }
        public decimal ConsommationMoyenne { get; set; }
        public int NombrePleins { get; set; }
    }

    /// <summary>
    /// Point pour les graphiques
    /// </summary>
    public class PointGraphique
    {
        public string Label { get; set; } = "";
        public double Valeur { get; set; }
    }

    #endregion
}

