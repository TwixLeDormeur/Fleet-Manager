// ============================================================
// View/CreateUserWindow.xaml.cs - Code-behind de la fenêtre de création d'utilisateur
// Projet : Fleet Manager - BTS SIO SLAM
// Description : Gestion des événements de l'interface de création d'utilisateur
// Pattern : MVVM (Model-View-ViewModel)
// ============================================================

using System.Windows;
using System.Windows.Input;
using WpfApp1.ViewModels;

namespace WpfApp1.View
{
    /// <summary>
    /// Code-behind de la fenêtre de création d'utilisateur.
    /// Contient uniquement la logique liée à l'interface (pas de logique métier).
    /// La logique métier est dans le ViewModel (pattern MVVM).
    /// </summary>
    public partial class CreateUserWindow : Window
    {
        #region Champs privés

        /// <summary>
        /// Référence vers le ViewModel pour la transmission des mots de passe
        /// </summary>
        private readonly CreateUserViewModel _viewModel;

        #endregion

        #region Constructeur
        
        /// <summary>
        /// Initialise la fenêtre de création d'utilisateur
        /// </summary>
        public CreateUserWindow()
        {
            InitializeComponent();

            // Crée et assigne le ViewModel
            _viewModel = new CreateUserViewModel();
            DataContext = _viewModel;
            
            // Focus automatique sur le champ nom au démarrage
            Loaded += (s, e) => 
            {
                var firstTextBox = this.FindName("NomTextBox");
                if (firstTextBox == null)
                {
                    // Si pas de TextBox avec ce nom, focus sur le premier champ
                    Keyboard.Focus(PasswordBox);
                }
            };
        }
        
        #endregion

        #region Gestion de la barre de titre personnalisée

        /// <summary>
        /// Permet de déplacer la fenêtre en cliquant sur la barre de titre
        /// </summary>
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        /// <summary>
        /// Ferme la fenêtre lors du clic sur le bouton ✕
        /// </summary>
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        #endregion

        #region Gestion des mots de passe

        /// <summary>
        /// Transmet le mot de passe au ViewModel lors de la saisie.
        /// Note : Le PasswordBox ne supporte pas le binding direct pour des raisons de sécurité.
        /// </summary>
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.Password = PasswordBox.Password;
        }

        /// <summary>
        /// Transmet la confirmation du mot de passe au ViewModel.
        /// </summary>
        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _viewModel.ConfirmPassword = ConfirmPasswordBox.Password;
        }

        #endregion
    }
}

