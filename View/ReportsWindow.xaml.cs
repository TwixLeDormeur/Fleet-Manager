// ============================================================
// View/ReportsWindow.xaml.cs - Code-behind du module de rapports
// Projet : Fleet Manager - BTS SIO SLAM
// ============================================================

using System.Windows;
using WpfApp1.ViewModels;

namespace WpfApp1
{
    /// <summary>
    /// Fenêtre des rapports et graphiques
    /// </summary>
    public partial class ReportsWindow : Window
    {
        public ReportsWindow()
        {
            InitializeComponent();
            DataContext = new ReportsViewModel();
        }
    }
}

