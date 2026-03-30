// ============================================================
// ViewModels/CreateUserViewModel.cs - ViewModel pour la création d'utilisateur
// Projet : Fleet Manager - BTS SIO SLAM
// Pattern : MVVM (Model-View-ViewModel)
// Description : Gère la logique de création d'utilisateur (admin uniquement)
// ============================================================

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using WpfApp1.Helpers;
using WpfApp1.Models;
using WpfApp1.Services;
using WpfApp1.View;

namespace WpfApp1.ViewModels
{
    /// <summary>
    /// ViewModel pour la fenêtre de création d'utilisateur.
    /// Implémente INotifyPropertyChanged pour le data binding bidirectionnel.
    /// </summary>
    public class CreateUserViewModel : INotifyPropertyChanged
    {
        #region Champs privés

        private readonly AuthService _auth = AuthService.Instance;
        private readonly DatabaseService _db = new();

        private string _nom = "";
        private string _prenom = "";
        private string _email = "";
        private string _password = "";
        private string _confirmPassword = "";
        private int _selectedRoleId = 2; // Standard par défaut
        private string _errorMessage = "";
        private bool _isLoading = false;
        private List<RoleItem> _roles = new();

        #endregion

        #region Propriétés publiques

        public string Nom
        {
            get => _nom;
            set { _nom = value; OnPropertyChanged(); ClearError(); }
        }

        public string Prenom
        {
            get => _prenom;
            set { _prenom = value; OnPropertyChanged(); ClearError(); }
        }

        public string Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(); ClearError(); }
        }

        public string Password
        {
            get => _password;
            set { _password = value; OnPropertyChanged(); ClearError(); }
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set { _confirmPassword = value; OnPropertyChanged(); ClearError(); }
        }

        public int SelectedRoleId
        {
            get => _selectedRoleId;
            set { _selectedRoleId = value; OnPropertyChanged(); }
        }

        public List<RoleItem> Roles
        {
            get => _roles;
            set { _roles = value; OnPropertyChanged(); }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasError)); }
        }

        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// Indique si l'utilisateur connecté est Super Admin (peut créer tous les rôles)
        /// </summary>
        public bool IsSuperAdmin
        {
            get => _auth.IsSuperAdmin;
        }

        /// <summary>
        /// Indique si le ComboBox de sélection de rôle doit être visible
        /// (visible uniquement pour les Super Admins)
        /// </summary>
        public bool IsRoleSelectorVisible => IsSuperAdmin;

        #endregion

        #region Commandes

        public ICommand CreateUserCommand { get; }
        public ICommand CancelCommand { get; }

        #endregion

        #region Constructeur

        public CreateUserViewModel()
        {
            CreateUserCommand = new RelayCommand(_ => CreateUser(), _ => !IsLoading);
            CancelCommand = new RelayCommand(_ => Cancel());
            LoadRolesAsync().ConfigureAwait(false);
        }

        #endregion

        #region Méthodes privées

        private async Task LoadRolesAsync()
        {
            try
            {
                var dt = await _auth.GetRolesAsync();
                var rolesList = new List<RoleItem>();
                
                if (IsSuperAdmin)
                {
                    // Super Admin : charger tous les rôles
                    foreach (DataRow row in dt.Rows)
                    {
                        rolesList.Add(new RoleItem
                        {
                            IdRole = Convert.ToInt32(row["idRole"]),
                            Libelle = row["libelle"]?.ToString() ?? ""
                        });
                    }
                    // Par défaut, sélectionner Standard
                    if (SelectedRoleId == 0 || SelectedRoleId != 2)
                        SelectedRoleId = 2;
                }
                else
                {
                    // Admin classique : charger uniquement le rôle Standard (idRole = 2)
                    foreach (DataRow row in dt.Rows)
                    {
                        int idRole = Convert.ToInt32(row["idRole"]);
                        string libelle = row["libelle"]?.ToString() ?? "";
                        
                        if (idRole == 2)
                        {
                            rolesList.Add(new RoleItem
                            {
                                IdRole = idRole,
                                Libelle = libelle
                            });
                        }
                    }
                    // Forcer la sélection du rôle Standard
                    SelectedRoleId = 2;
                }
                
                Roles = rolesList;
                
                // Notifier les changements de propriétés calculées
                OnPropertyChanged(nameof(IsSuperAdmin));
                OnPropertyChanged(nameof(IsRoleSelectorVisible));
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erreur de chargement des rôles : {ex.Message}";
            }
        }

        private async void CreateUser()
        {
            ErrorMessage = "";

            // Validation
            if (string.IsNullOrWhiteSpace(Nom))
            {
                ErrorMessage = "⚠️ Le nom est obligatoire";
                return;
            }

            if (string.IsNullOrWhiteSpace(Prenom))
            {
                ErrorMessage = "⚠️ Le prénom est obligatoire";
                return;
            }

            if (string.IsNullOrWhiteSpace(Email))
            {
                ErrorMessage = "⚠️ L'email est obligatoire";
                return;
            }

            if (!Email.Contains("@") || !Email.Contains("."))
            {
                ErrorMessage = "⚠️ Format d'email invalide";
                return;
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "⚠️ Le mot de passe est obligatoire";
                return;
            }

            if (Password.Length < 6)
            {
                ErrorMessage = "⚠️ Le mot de passe doit contenir au moins 6 caractères";
                return;
            }

            if (Password != ConfirmPassword)
            {
                ErrorMessage = "⚠️ Les mots de passe ne correspondent pas";
                return;
            }

            // Validation selon le type d'administrateur
            if (!IsSuperAdmin && SelectedRoleId != 2)
            {
                // Admin classique : seulement Standard autorisé
                ErrorMessage = "⚠️ Les administrateurs classiques ne peuvent créer que des utilisateurs Standard";
                SelectedRoleId = 2; // Réinitialiser au rôle Standard
                return;
            }

            try
            {
                IsLoading = true;

                // Super Admin peut créer avec n'importe quel rôle, Admin classique seulement Standard
                bool success = await _auth.CreateUserAsync(
                    Nom.Trim(),
                    Prenom.Trim(),
                    Email.Trim().ToLower(),
                    Password,
                    SelectedRoleId // Utiliser le rôle sélectionné (validé ci-dessus)
                );

                if (success)
                {
                    MessageBox.Show(
                        $"✅ Utilisateur créé avec succès !\n\n{_prenom} {_nom}\n{_email}",
                        "Succès",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information
                    );
                    Cancel(); // Ferme la fenêtre
                }
                else
                {
                    ErrorMessage = "❌ Cet email est déjà utilisé";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"❌ Erreur : {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void Cancel()
        {
            // Trouve la fenêtre et la ferme
            var window = Application.Current.Windows
                .OfType<CreateUserWindow>()
                .FirstOrDefault();
            window?.Close();
        }

        private void ClearError()
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
                ErrorMessage = "";
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        #endregion
    }

    /// <summary>
    /// Classe helper pour représenter un rôle dans le ComboBox
    /// </summary>
    public class RoleItem
    {
        public int IdRole { get; set; }
        public string Libelle { get; set; } = "";
    }
}

