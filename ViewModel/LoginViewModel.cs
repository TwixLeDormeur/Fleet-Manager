// ============================================================
// ViewModels/LoginViewModel.cs - ViewModel pour l'écran de connexion
// Projet : Fleet Manager - BTS SIO SLAM
// Pattern : MVVM (Model-View-ViewModel)
// Description : Gère la logique de connexion utilisateur
// ============================================================

using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using WpfApp1.Helpers;
using WpfApp1.Services;
using WpfApp1.View;

namespace WpfApp1.ViewModels
{
    /// <summary>
    /// ViewModel pour la fenêtre de connexion.
    /// Implémente INotifyPropertyChanged pour le data binding bidirectionnel.
    /// </summary>
    public class LoginViewModel : INotifyPropertyChanged
    {
        #region Champs privés

        /// <summary>
        /// Service d'authentification (Singleton partagé)
        /// </summary>
        private readonly AuthService _auth = AuthService.Instance;

        // Champs privés pour les propriétés (encapsulation)
        private string _email = "";
        private string _password = "";
        private string _errorMessage = "";
        private bool _isLoading = false;
        private bool _isSwitchAccountMode = false;

        #endregion

        #region Propriétés publiques (bindées à la Vue)

        /// <summary>
        /// Email saisi par l'utilisateur
        /// UpdateSourceTrigger=PropertyChanged dans le XAML permet la mise à jour en temps réel
        /// </summary>
        public string Email
        {
            get => _email;
            set
            {
                _email = value;
                OnPropertyChanged();
                // Efface l'erreur quand l'utilisateur modifie le champ
                if (!string.IsNullOrEmpty(ErrorMessage))
                    ErrorMessage = "";
            }
        }

        /// <summary>
        /// Mot de passe saisi par l'utilisateur
        /// Note : Transmis depuis le code-behind car PasswordBox ne supporte pas le binding direct
        /// </summary>
        public string Password
        {
            get => _password;
            set
            {
                _password = value;
                OnPropertyChanged();
                // Efface l'erreur quand l'utilisateur modifie le champ
                if (!string.IsNullOrEmpty(ErrorMessage))
                    ErrorMessage = "";
            }
        }

        /// <summary>
        /// Message d'erreur affiché à l'utilisateur
        /// </summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                _errorMessage = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasError)); // Notifie aussi HasError
            }
        }

        /// <summary>
        /// Indique si une erreur est présente (pour la visibilité du message)
        /// </summary>
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        /// <summary>
        /// Indique si une connexion est en cours (pour désactiver le bouton)
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Indique si on est en mode changement de compte (ne ferme pas MainWindow)
        /// </summary>
        public bool IsSwitchAccountMode
        {
            get => _isSwitchAccountMode;
            set
            {
                _isSwitchAccountMode = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Commandes (actions de l'utilisateur)

        /// <summary>
        /// Commande exécutée lors du clic sur "Se connecter"
        /// Bindée au bouton via Command="{Binding LoginCommand}"
        /// </summary>
        public ICommand LoginCommand { get; }

        #endregion

        #region Constructeur

        /// <summary>
        /// Initialise le ViewModel et configure les commandes
        /// </summary>
        public LoginViewModel()
        {
            // Initialise la commande de connexion
            // Le paramètre _ est ignoré (convention pour les commandes sans paramètre)
            LoginCommand = new RelayCommand(
                execute: _ => Login(),
                canExecute: _ => !IsLoading // Désactive le bouton pendant le chargement
            );
        }

        #endregion

        #region Méthodes privées

        /// <summary>
        /// Méthode de connexion appelée par LoginCommand
        /// async void est acceptable ici car c'est un event handler
        /// </summary>
        private async void Login()
        {
            // Réinitialise le message d'erreur
            ErrorMessage = "";

            // ===== VALIDATION DES CHAMPS =====
            // Vérifie que les champs ne sont pas vides
            if (string.IsNullOrWhiteSpace(Email))
            {
                ErrorMessage = "⚠️ Veuillez saisir votre adresse email";
                return;
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "⚠️ Veuillez saisir votre mot de passe";
                return;
            }

            // Validation basique du format email
            if (!Email.Contains("@") || !Email.Contains("."))
            {
                ErrorMessage = "⚠️ Format d'email invalide";
                return;
            }

            try
            {
                // Active l'indicateur de chargement
                IsLoading = true;

                // DEBUG : Affiche le mot de passe pour vérifier qu'il est bien transmis
                System.Diagnostics.Debug.WriteLine($"[LOGIN] Email: {Email}, Password length: {Password?.Length ?? 0}");

                // ===== APPEL AU SERVICE D'AUTHENTIFICATION =====
                // Méthode asynchrone pour ne pas bloquer l'interface
                bool success = await _auth.LoginAsync(Email.Trim(), Password ?? "");

                if (success)
                {
                    // ===== CONNEXION RÉUSSIE =====
                    if (_isSwitchAccountMode)
                    {
                        // Mode changement de compte : ferme juste la fenêtre de connexion
                        // L'événement UserChanged dans AuthService mettra à jour l'interface
                        var loginWindow = Application.Current.Windows
                            .OfType<LoginWindow>()
                            .FirstOrDefault();
                        loginWindow?.Close();
                    }
                    else
                    {
                        // Mode connexion normale : ouvre MainWindow et ferme LoginWindow
                        var main = new MainWindow();
                        Application.Current.MainWindow = main;
                        main.Show();

                        var loginWindow = Application.Current.Windows
                            .OfType<LoginWindow>()
                            .FirstOrDefault();
                        loginWindow?.Close();
                    }
                }
                else
                {
                    // ===== ÉCHEC DE CONNEXION =====
                    ErrorMessage = "❌ Email ou mot de passe incorrect";
                }
            }
            catch (MySqlConnector.MySqlException ex)
            {
                // Erreur de connexion à la base de données MySQL
                ErrorMessage = $"❌ Erreur base de données : {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"[LOGIN ERROR] MySQL: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Autre erreur
                ErrorMessage = $"❌ Erreur : {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"[LOGIN ERROR] {ex.GetType().Name}: {ex.Message}");
            }
            finally
            {
                // Désactive l'indicateur de chargement dans tous les cas
                IsLoading = false;
            }
        }

        #endregion

        #region INotifyPropertyChanged

        /// <summary>
        /// Événement déclenché quand une propriété change
        /// Permet au binding WPF de mettre à jour l'interface
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Notifie l'interface d'un changement de propriété
        /// [CallerMemberName] récupère automatiquement le nom de la propriété appelante
        /// </summary>
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        #endregion
    }
}