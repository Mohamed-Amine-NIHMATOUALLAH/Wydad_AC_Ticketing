namespace Wydad_AC_Ticketing.Models
{
    public class MatchZonePrice
    {
        public int Id { get; set; }

        // 🔑 ID scalaires (obligatoires pour DAO)
        public int MatchId { get; set; }
        public int ZoneStadeId { get; set; }

        // 💡 Objets de navigation (optionnels, pour affichage)
        public Match? Match { get; set; }
        public ZoneStade? ZoneStade { get; set; }

        public decimal Price { get; set; }
        public string Status { get; set; } = "Available"; // valeur par défaut

        public MatchZonePrice() { }

        // Constructeur avec objets (pour affichage)
        public MatchZonePrice(int id, Match match, ZoneStade zoneStade, decimal price, string status)
        {
            Id = id;
            Match = match;
            ZoneStade = zoneStade;
            Price = price;
            Status = status;
            MatchId = match?.Id ?? 0;
            ZoneStadeId = zoneStade?.Id ?? 0;
        }

        // Constructeur minimal (pour DAO)
        public MatchZonePrice(int matchId, int zoneStadeId, decimal price, string status = "Available")
        {
            MatchId = matchId;
            ZoneStadeId = zoneStadeId;
            Price = price;
            Status = status;
        }
    }
}