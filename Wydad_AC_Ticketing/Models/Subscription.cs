namespace Wydad_AC_Ticketing.Models
{
    // Type d'abonnement (prédéfini)
    public class SubscriptionType
    {
        public int Id { get; set; }
        public string Name { get; set; } // 'ZONE 4', 'VIP', etc.
        public string Category { get; set; } // 'PELOUSE', 'TRIBUNE', etc.
        public decimal DefaultPrice { get; set; }
        public string Description { get; set; } // Avantages séparés par '|'
        public int? ZoneStadeId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public ZoneStade ZoneStade { get; set; }

        // Helper pour obtenir les avantages sous forme de liste
        public List<string> GetBenefits()
        {
            return Description?.Split('|').ToList() ?? new List<string>();
        }
    }

    // Saison d'abonnement
    public class SubscriptionSeason
    {
        public int Id { get; set; }
        public string Name { get; set; } // '2025/2026'
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }
        public int TotalMatchesBotola { get; set; } = 15;
        public int TotalMatchesCAF { get; set; } = 4;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int TotalMatches => TotalMatchesBotola + TotalMatchesCAF;
    }

    // Prix par type et saison
    public class SubscriptionPrice
    {
        public int Id { get; set; }
        public int SubscriptionTypeId { get; set; }
        public int SeasonId { get; set; }
        public decimal Price { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public SubscriptionType SubscriptionType { get; set; }
        public SubscriptionSeason Season { get; set; }
    }

    // Abonnement d'un utilisateur
    public class UserSubscription
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int SubscriptionTypeId { get; set; }
        public int SeasonId { get; set; }
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        public decimal Price { get; set; } // Prix payé
        public string Status { get; set; } = "Active"; // Active, Expired, Cancelled
        public string CardNumber { get; set; } // Numéro unique
        public DateTime? ExpiryDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public User User { get; set; }
        public SubscriptionType SubscriptionType { get; set; }
        public SubscriptionSeason Season { get; set; }
        public List<SubscriptionUsage> Usages { get; set; }

        // Propriété calculée pour la référence
        public string SubscriptionReference => $"WAC-S{Id:D6}";

        // Helper pour générer le numéro de carte
        public static string GenerateCardNumber(int userId, int subscriptionTypeId)
        {
            string year = DateTime.Now.Year.ToString().Substring(2);
            string unique = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
            return $"WAC-SUB{year}-U{userId}-T{subscriptionTypeId}-{unique}";
        }

        // Vérifier si l'abonnement est valide
        public bool IsValid()
        {
            return Status == "Active" &&
                   (ExpiryDate == null || ExpiryDate.Value >= DateTime.Now);
        }
    }

    // Historique d'utilisation
    public class SubscriptionUsage
    {
        public int Id { get; set; }
        public int UserSubscriptionId { get; set; }
        public int MatchId { get; set; }
        public DateTime UsedDate { get; set; } = DateTime.Now;

        // Navigation
        public UserSubscription UserSubscription { get; set; }
        public Match Match { get; set; }
    }

    // DTO pour affichage des offres
    public class SubscriptionOfferDTO
    {
        public int TypeId { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public List<string> Benefits { get; set; }
        public string ImagePath { get; set; } // Chemin vers l'image de la carte
        public int SeasonId { get; set; }
        public string SeasonName { get; set; }
    }

    // DTO pour la commande d'abonnement
    public class SubscriptionOrderDTO
    {
        public int UserId { get; set; }
        public int SubscriptionTypeId { get; set; }
        public int SeasonId { get; set; }
        public decimal Price { get; set; }
    }
}