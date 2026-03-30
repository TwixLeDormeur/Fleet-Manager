// Models/Utilisateur.cs
namespace WpfApp1.Models
{
    public class Utilisateur
    {
        public int IdUtilisateur { get; set; }
        public string Nom { get; set; } = string.Empty;      // ← ajout
        public string Prenom { get; set; } = string.Empty;   // ← ajout
        public string Email { get; set; } = string.Empty;    // ← ajout
        public string MotDePasse { get; set; } = string.Empty;
        public int IdRole { get; set; }
        public string Role { get; set; } = "Standard";
    }
}