// Services/DatabaseService.cs
using MySqlConnector;
using System;
using System.Data;
using System.Threading.Tasks;

namespace WpfApp1.Services
{
    /// <summary>
    /// Service centralisé pour toutes les interactions avec la base de données MySQL
    /// Utilisé par tous les ViewModels
    /// </summary>
    public class DatabaseService
    {
        // Chaîne de connexion (à adapter si besoin)
        private readonly string _connectionString =
            "Server=localhost;" +
            "Database=fleet_manager;" +
            "User=root;" +
            "Password=;" +  // Mets ton mot de passe MySQL ici si tu en as un
            "Port=3306;" +
            "AllowUserVariables=True;" +
            "CharSet=utf8mb4;";

        /// <summary>
        /// Ouvre une connexion asynchrone à MySQL
        /// </summary>
        private async Task<MySqlConnection> GetConnectionAsync()
        {
            var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            return connection;
        }

        /// <summary>
        /// Exécute une requête SELECT et retourne un DataTable
        /// </summary>
        public async Task<DataTable> ExecuteQueryAsync(string query, MySqlParameter[]? parameters = null)
        {
            var dataTable = new DataTable();
            try
            {
                using var connection = await GetConnectionAsync();
                using var command = new MySqlCommand(query, connection);
                if (parameters != null)
                    command.Parameters.AddRange(parameters);

                using var adapter = new MySqlDataAdapter(command);
                adapter.Fill(dataTable);
            }
            catch (Exception ex)
            {
                // À remplacer par un logger en prod
                Console.WriteLine($"Erreur DB (Query) : {ex.Message}");
                throw;
            }
            return dataTable;
        }

        /// <summary>
        /// Exécute INSERT, UPDATE, DELETE
        /// </summary>
        public async Task<int> ExecuteNonQueryAsync(string query, MySqlParameter[]? parameters = null)
        {
            try
            {
                using var connection = await GetConnectionAsync();
                using var command = new MySqlCommand(query, connection);
                if (parameters != null)
                    command.Parameters.AddRange(parameters);

                return await command.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur DB (NonQuery) : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Test de connexion (à appeler au démarrage)
        /// </summary>
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var connection = await GetConnectionAsync();
                return connection.State == ConnectionState.Open;
            }
            catch
            {
                return false;
            }
        }

        internal void ExecuteQuery(string v, MySqlParameter mySqlParameter)
        {
            throw new NotImplementedException();
        }
    }
}