-- ============================================================
-- Script de création de la table PleinCarburant
-- Projet : Fleet Manager - BTS SIO SLAM
-- À exécuter dans phpMyAdmin ou MySQL Workbench
-- ============================================================

USE fleet_manager;

-- Création de la table PleinCarburant
CREATE TABLE IF NOT EXISTS PleinCarburant (
    idPlein INT AUTO_INCREMENT PRIMARY KEY,
    idVehicule INT NOT NULL,
    DatePlein DATE NOT NULL,
    Kilometrage INT NOT NULL,
    QuantiteLitres DECIMAL(10,2) NOT NULL,
    PrixTotal DECIMAL(10,2) NOT NULL,
    PrixAuLitre DECIMAL(10,3) NOT NULL,
    
    -- Clé étrangère vers la table Véhicule
    CONSTRAINT FK_PleinCarburant_Vehicule 
        FOREIGN KEY (idVehicule) 
        REFERENCES Véhicule(idVehicule)
        ON DELETE CASCADE
        ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Index pour améliorer les performances des requêtes
CREATE INDEX idx_plein_vehicule ON PleinCarburant(idVehicule);
CREATE INDEX idx_plein_date ON PleinCarburant(DatePlein);

-- Données de test (optionnel)
-- INSERT INTO PleinCarburant (idVehicule, DatePlein, Kilometrage, QuantiteLitres, PrixTotal, PrixAuLitre)
-- VALUES 
--     (1, '2024-01-15', 15000, 45.5, 85.50, 1.879),
--     (1, '2024-02-01', 15650, 42.0, 78.00, 1.857),
--     (1, '2024-02-15', 16200, 40.0, 72.00, 1.800);

SELECT 'Table PleinCarburant créée avec succès!' AS Message;

