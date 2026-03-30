// ============================================================
// Views/LoginWindow.xaml.cs - Code-behind de l'écran de connexion
// Projet : Fleet Manager - BTS SIO SLAM
// Description : Gestion des événements de l'interface de connexion
// Pattern : MVVM (Model-View-ViewModel)
// ============================================================

using System.Windows;
using System.Windows.Input;
using WpfApp1.ViewModels;

namespace WpfApp1.View
{
    /// <summary>
    /// Code-behind de la fenêtre de connexion.
    /// Contient uniquement la logique liée à l'interface (pas de logique métier).
    /// La logique métier est dans le ViewModel (pattern MVVM).
    /// </summary>
    public partial class LoginWindow : Window
    {
        #region Champs privés

        /// <summary>
        /// Référence vers le ViewModel pour la transmission du mot de passe
        /// </summary>
        private LoginViewModel? _viewModel;

        #endregion

        #region Constructeur
        
        /// <summary>
        /// Initialise la fenêtre de connexion
        /// </summary>
        public LoginWindow()
        {
            InitializeComponent();

            // Crée et assigne le ViewModel (meilleure pratique)
            _viewModel = new LoginViewModel();
            DataContext = _viewModel;
            
            // Focus automatique sur le champ email au démarrage
            Loaded += (s, e) => EmailTextBox.Focus();
        }

        /// <summary>
        /// Constructeur avec ViewModel externe (pour le mode changement de compte)
        /// </summary>
        public LoginWindow(LoginViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            
            // Change le titre si on est en mode changement de compte
            if (viewModel.IsSwitchAccountMode)
            {
                Title = "Fleet Manager - Changer de compte";
            }
            
            Loaded += (s, e) => EmailTextBox.Focus();
        }
        
        #endregion

        #region Gestion de la barre de titre personnalisée

        /// <summary>
        /// Permet de déplacer la fenêtre en cliquant sur la barre de titre
        /// Événement MouseDown sur le Border de la barre de titre
        /// </summary>
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // Vérifie que c'est un clic gauche
            if (e.ChangedButton == MouseButton.Left)
            {
                // Permet de déplacer la fenêtre
                this.DragMove();
            }
        }

        /// <summary>
        /// Ferme la fenêtre (ou l'application si en mode connexion normale)
        /// </summary>
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            // Si on est en mode changement de compte, ferme juste la fenêtre
            if (_viewModel?.IsSwitchAccountMode == true)
            {
                this.Close();
            }
            else
            {
                // Sinon, ferme l'application
                Application.Current.Shutdown();
            }
        }

        #endregion

        #region Gestion du mot de passe

        /// <summary>
        /// Transmet le mot de passe au ViewModel lors de la saisie.
        /// Note : Le PasswordBox ne supporte pas le binding direct pour des raisons de sécurité.
        /// On doit donc passer par un événement pour transmettre la valeur.
        /// </summary>
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Transmet directement le mot de passe au ViewModel
            if (_viewModel != null)
                _viewModel.Password = PasswordBox.Password;
        }

        #endregion
    }
}