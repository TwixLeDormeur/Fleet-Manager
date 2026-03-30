// ============================================================
// Services/AuthService.cs - Service d'authentification
// Projet : Fleet Manager - BTS SIO SLAM
// Description : Gère la connexion et l'authentification des utilisateurs
// ============================================================

using System;
using System.Data;
using MySqlConnector;
using WpfApp1.Models;
using System.Threading.Tasks;

namespace WpfApp1.Services
{
    /// <summary>
    /// Service d'authentification utilisateur (Singleton).
    /// Vérifie les identifiants et gère la session utilisateur.
    /// Accessible globalement via AuthService.Instance
    /// </summary>
    public class AuthService
    {
        // ===== SINGLETON =====
        // Instance unique accessible partout dans l'application
        private static AuthService? _instance;
        public static AuthService Instance => _instance ??= new AuthService();

        private readonly DatabaseService _db = new();
        
        /// <summary>
        /// Utilisateur actuellement connecté (null si non connecté)
        /// </summary>
        public Utilisateur? CurrentUser { get; private set; }

        /// <summary>
        /// Événement déclenché quand l'utilisateur change
        /// </summary>
        public event EventHandler? UserChanged;

        /// <summary>
        /// Tente de connecter un utilisateur avec email et mot de passe
        /// </summary>
        /// <param name="email">Email de l'utilisateur</param>
        /// <param name="password">Mot de passe en clair</param>
        /// <returns>True si connexion réussie, False sinon</returns>
        public async Task<bool> LoginAsync(string email, string password)
        {
            // Requête SQL pour récupérer l'utilisateur avec son rôle
            var dt = await _db.ExecuteQueryAsync(
                @"SELECT u.*, r.libelle as RoleName 
                  FROM Utilisateur u 
                  JOIN Role r ON u.idRole = r.idRole 
                  WHERE u.email = @email",
                new[] { new MySqlParameter("@email", email) });

            // Aucun utilisateur trouvé avec cet email
            if (dt.Rows.Count == 0) return false;

            var row = dt.Rows[0];
            string storedPassword = row["motDePasse"]?.ToString() ?? "";

            // ===== VÉRIFICATION DU MOT DE PASSE =====
            bool passwordValid = false;

            // Vérifie si c'est un hash BCrypt (commence par $2)
            if (storedPassword.StartsWith("$2"))
            {
                // Mot de passe hashé avec BCrypt
                try
                {
                    passwordValid = BCrypt.Net.BCrypt.Verify(password, storedPassword);
                }
                catch
                {
                    // Hash BCrypt invalide
                    passwordValid = false;
                }
            }
            else
            {
                // Mot de passe en clair (pour le développement uniquement !)
                // ⚠️ À SUPPRIMER EN PRODUCTION
                passwordValid = (password == storedPassword);
            }

            if (!passwordValid) return false;

            // ===== CRÉATION DE L'OBJET UTILISATEUR =====
            CurrentUser = new Utilisateur
            {
                IdUtilisateur = Convert.ToInt32(row["idUtilisateur"]),
                Nom = row["nom"]?.ToString() ?? "",
                Prenom = row["prenom"]?.ToString() ?? "",
                Email = row["email"]?.ToString() ?? "",
                IdRole = Convert.ToInt32(row["idRole"]),
                Role = row["RoleName"]?.ToString() ?? "Standard"
            };

            // Notifie le changement d'utilisateur
            UserChanged?.Invoke(this, EventArgs.Empty);

            return true;
        }

        /// <summary>
        /// Vérifie si l'utilisateur connecté est super administrateur
        /// </summary>
        public bool IsAdmin => CurrentUser?.Role == "Super Admin";

        /// <summary>
        /// Vérifie si l'utilisateur connecté est super administrateur (nom complet)
        /// </summary>
        public bool IsSuperAdmin => CurrentUser?.Role == "Super Admin";

        /// <summary>
        /// Vérifie si l'utilisateur connecté est un administrateur (Super Admin ou Admin classique)
        /// </summary>
        public bool IsAnyAdmin => IsSuperAdmin || (CurrentUser?.Role == "Admin");

        /// <summary>
        /// Déconnecte l'utilisateur actuel
        /// </summary>
        public void Logout()
        {
            CurrentUser = null;
            UserChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Hash un mot de passe avec BCrypt (utilitaire)
        /// </summary>
        /// <param name="password">Mot de passe en clair</param>
        /// <returns>Hash BCrypt</returns>
        public static string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        /// <summary>
        /// Crée un nouvel utilisateur dans la base de données
        /// IMPORTANT : 
        /// - Super Admin peut créer des utilisateurs avec tous les rôles
        /// - Admin classique peut seulement créer des utilisateurs Standard (idRole = 2)
        /// </summary>
        /// <param name="nom">Nom de l'utilisateur</param>
        /// <param name="prenom">Prénom de l'utilisateur</param>
        /// <param name="email">Email de l'utilisateur</param>
        /// <param name="password">Mot de passe en clair</param>
        /// <param name="idRole">ID du rôle</param>
        /// <returns>True si création réussie, False si l'email existe déjà ou si l'admin classique tente de créer un rôle autre que Standard</returns>
        public async Task<bool> CreateUserAsync(string nom, string prenom, string email, string password, int idRole = 2)
        {
            try
            {
                // SÉCURITÉ : Vérifier les permissions selon le type d'administrateur
                if (!IsSuperAdmin && idRole != 2)
                {
                    // Admin classique : seulement Standard autorisé
                    System.Diagnostics.Debug.WriteLine($"[SECURITY] Tentative de création d'utilisateur avec un rôle non autorisé par un Admin classique (idRole={idRole}). Refusé.");
                    return false; // Refuser la création
                }

                // Vérifier si l'email existe déjà
                var checkDt = await _db.ExecuteQueryAsync(
                    "SELECT idUtilisateur FROM Utilisateur WHERE email = @email",
                    new[] { new MySqlParameter("@email", email) });

                if (checkDt.Rows.Count > 0)
                {
                    return false; // Email déjà utilisé
                }

                // Hasher le mot de passe
                string hashedPassword = HashPassword(password);

                // Insérer le nouvel utilisateur avec le rôle spécifié (validé ci-dessus)
                var query = @"INSERT INTO Utilisateur (nom, prenom, email, motDePasse, idRole) 
                              VALUES (@nom, @prenom, @email, @password, @idRole)";
                
                var parameters = new[]
                {
                    new MySqlParameter("@nom", nom),
                    new MySqlParameter("@prenom", prenom),
                    new MySqlParameter("@email", email),
                    new MySqlParameter("@password", hashedPassword),
                    new MySqlParameter("@idRole", idRole) // Utiliser le rôle validé
                };

                await _db.ExecuteNonQueryAsync(query, parameters);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Récupère la liste des rôles disponibles
        /// </summary>
        /// <returns>DataTable avec les rôles (idRole, libelle)</returns>
        public async Task<DataTable> GetRolesAsync()
        {
            return await _db.ExecuteQueryAsync("SELECT idRole, libelle FROM Role ORDER BY idRole");
        }

        /// <summary>
        /// Met à jour le nom du rôle "Administrateur" en "Super Admin" dans la base de données
        /// À appeler une fois pour migrer les données existantes
        /// </summary>
        public async Task UpdateAdminRoleNameAsync()
        {
            try
            {
                var query = "UPDATE Role SET libelle = 'Super Admin' WHERE libelle = 'Administrateur'";
                await _db.ExecuteNonQueryAsync(query, null);
            }
            catch
            {
                // Ignore les erreurs (peut-être que le rôle a déjà été renommé)
            }
        }
    }
}