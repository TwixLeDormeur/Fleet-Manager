// ============================================================
// View/DashboardWindow.xaml.cs - Code-behind du tableau de bord
// Projet : Fleet Manager - BTS SIO SLAM
// ============================================================

using System.Windows;
using WpfApp1.ViewModels;

namespace WpfApp1
{
    /// <summary>
    /// Fenêtre du tableau de bord
    /// </summary>
    public partial class DashboardWindow : Window
    {
        public DashboardWindow()
        {
            InitializeComponent();
            // Définit le DataContext dans le code-behind pour éviter les erreurs XAML
            DataContext = new DashboardViewModel();
        }
    }
}

