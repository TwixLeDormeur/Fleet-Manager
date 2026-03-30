// Models/Vehicule.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace WpfApp1.Models
{
    /// <summary>
    /// Représente un véhicule du parc automobile
    /// Correspond à la table Véhicule dans la base MySQL
    /// </summary>
    public class Vehicule
    {
        // === Propriétés ===
        public int IdVehicule { get; set; }

        public string Immatriculation { get; set; } = string.Empty;

        public string Marque { get; set; } = string.Empty;

        public string Modele { get; set; } = string.Empty;

        public int Annee { get; set; }

        public string TypeCarburant { get; set; } = "essence"; // essence, diesel, électrique, hybride

        public DateTime DateAcquisition { get; set; } = DateTime.Today;

        public string Statut { get; set; } = "actif"; // actif, en maintenance, hors service

        // === Constructeur vide (pour JSON ou binding) ===
        public Vehicule() { }

        // === Constructeur complet (optionnel) ===
        public Vehicule(string immatriculation, string marque, string modele, int annee,
                        string typeCarburant, DateTime dateAcquisition, string statut = "actif")
        {
            Immatriculation = immatriculation;
            Marque = marque;
            Modele = modele;
            Annee = annee;
            TypeCarburant = typeCarburant;
            DateAcquisition = dateAcquisition;
            Statut = statut;
        }

        // === Validation métier ===
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(Immatriculation))
                errors.Add("L'immatriculation est obligatoire.");

            if (string.IsNullOrWhiteSpace(Marque))
                errors.Add("La marque est obligatoire.");

            if (string.IsNullOrWhiteSpace(Modele))
                errors.Add("Le modèle est obligatoire.");

            if (Annee < 1900 || Annee > DateTime.Now.Year + 1)
                errors.Add($"L'année doit être entre 1900 et {DateTime.Now.Year + 1}.");

            if (!new[] { "essence", "diesel", "électrique", "hybride" }.Contains(TypeCarburant.ToLower()))
                errors.Add("Type de carburant invalide.");

            if (!new[] { "actif", "en maintenance", "hors service" }.Contains(Statut.ToLower()))
                errors.Add("Statut invalide.");

            return errors;
        }

        // === ToString pour affichage (DataGrid, ComboBox) ===
        public override string ToString()
        {
            return $"{Immatriculation} - {Marque} {Modele} ({Annee})";
        }
    }
}