// Models/PleinCarburant.cs
using System;

namespace WpfApp1.Models
{
    public class PleinCarburant
    {
        public int idPlein { get; set; }
        public int idVehicule { get; set; }
        public DateTime DatePlein { get; set; }
        public int Kilometrage { get; set; }
        public decimal QuantiteLitres { get; set; }
        public decimal PrixTotal { get; set; }
        public decimal PrixAuLitre { get; set; }
        public decimal? Consommation { get; set; } // L/100km – calculé dans le ViewModel
    }
}