using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Wydad_AC_Ticketing.DATA
{
    public class TicketDAO
    {
        private readonly string _connectionString;
        private readonly ILogger<TicketDAO> _logger;

        public TicketDAO(IConfiguration config, ILogger<TicketDAO> logger = null)
        {
            _connectionString = config.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        /// <summary>
        /// Compte le nombre de tickets réservés par zone pour un match donné
        /// </summary>
        public Dictionary<int, int> GetReservedTicketsByZone(int matchId)
        {
            var reservedByZone = new Dictionary<int, int>();

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Compte tous les tickets actifs par zone pour ce match
                    string query = @"
                        SELECT mzp.ZoneStadeId, COUNT(t.Id) as TicketCount
                        FROM Ticket t
                        INNER JOIN MatchZonePrice mzp ON t.MatchZonePriceId = mzp.Id
                        WHERE mzp.MatchId = @MatchId 
                          AND t.Status = 'Active'
                        GROUP BY mzp.ZoneStadeId";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MatchId", matchId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int zoneId = reader.GetInt32(0);
                                int count = reader.GetInt32(1);
                                reservedByZone[zoneId] = count;
                            }
                        }
                    }
                }

                _logger?.LogInformation($"Tickets réservés pour match {matchId}: {reservedByZone.Count} zones");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors du comptage des tickets pour match {matchId}");
            }

            return reservedByZone;
        }

        /// <summary>
        /// Compte le nombre total de tickets réservés pour un match
        /// </summary>
        public int GetTotalReservedTickets(int matchId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT COUNT(t.Id)
                        FROM Ticket t
                        INNER JOIN MatchZonePrice mzp ON t.MatchZonePriceId = mzp.Id
                        WHERE mzp.MatchId = @MatchId 
                          AND t.Status = 'Active'";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MatchId", matchId);
                        return (int)cmd.ExecuteScalar();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors du comptage total des tickets pour match {matchId}");
                return 0;
            }
        }

        /// <summary>
        /// Obtient la capacité restante pour chaque zone d'un match
        /// </summary>
        public Dictionary<int, int> GetRemainingCapacityByZone(int matchId)
        {
            var remainingCapacity = new Dictionary<int, int>();

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT 
                            z.Id,
                            z.Capacity,
                            ISNULL(COUNT(t.Id), 0) as ReservedCount,
                            z.Capacity - ISNULL(COUNT(t.Id), 0) as Remaining
                        FROM ZoneStade z
                        INNER JOIN MatchZonePrice mzp ON z.Id = mzp.ZoneStadeId
                        LEFT JOIN Ticket t ON t.MatchZonePriceId = mzp.Id AND t.Status = 'Active'
                        WHERE mzp.MatchId = @MatchId
                        GROUP BY z.Id, z.Capacity";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@MatchId", matchId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int zoneId = reader.GetInt32(0);
                                int remaining = reader.GetInt32(3);
                                remainingCapacity[zoneId] = remaining;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors du calcul de la capacité restante pour match {matchId}");
            }

            return remainingCapacity;
        }
    }
}