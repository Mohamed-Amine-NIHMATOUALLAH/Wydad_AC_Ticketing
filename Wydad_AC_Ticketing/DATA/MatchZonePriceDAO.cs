using Microsoft.Extensions.Logging;
using MySqlConnector;  // Ajouté pour Dapper
using System.Data;
using System.Data.SqlClient;
using Wydad_AC_Ticketing.Models;
using Dapper;  // Nécessaire pour QueryFirstOrDefault et Query

namespace Wydad_AC_Ticketing.DATA
{
    public class MatchZonePriceDAO
    {
        private readonly DBConnection _db;
        private readonly ILogger<MatchZonePriceDAO> _logger;
        private readonly string _connectionString;  // Pour Dapper

        public MatchZonePriceDAO(IConfiguration config, ILogger<MatchZonePriceDAO> logger = null)
        {
            _db = new DBConnection(config);
            _logger = logger;
            // Récupérer la chaîne de connexion pour Dapper
            _connectionString = config.GetConnectionString("DefaultConnection")
                              ?? config.GetConnectionString("SqlServerConnection");
        }

        public bool AddMatchZonePrice(MatchZonePrice mzp)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO MatchZonePrice (MatchId, ZoneStadeId, Price, Status)
                        VALUES (@matchId, @zoneId, @price, @status);
                        SELECT SCOPE_IDENTITY();", con);

                    cmd.Parameters.AddWithValue("@matchId", mzp.MatchId);
                    cmd.Parameters.AddWithValue("@zoneId", mzp.ZoneStadeId);
                    cmd.Parameters.AddWithValue("@price", mzp.Price);
                    cmd.Parameters.AddWithValue("@status", mzp.Status ?? "Available");

                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        mzp.Id = Convert.ToInt32(result);
                        _logger?.LogInformation($"MatchZonePrice ajouté : Match={mzp.MatchId}, Zone={mzp.ZoneStadeId}");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de l'ajout de MatchZonePrice");
                return false;
            }
        }

        public List<MatchZonePrice> GetAllForMatch(int matchId)
        {
            var list = new List<MatchZonePrice>();
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    // 🔍 Joindre avec ZoneStade pour afficher le nom, etc.
                    SqlCommand cmd = new SqlCommand(@"
                        SELECT 
                            mzp.Id, mzp.MatchId, mzp.ZoneStadeId, mzp.Price, mzp.Status,
                            z.Name AS ZoneName, z.Type AS ZoneType, z.Capacity AS ZoneCapacity
                        FROM MatchZonePrice mzp
                        JOIN ZoneStade z ON mzp.ZoneStadeId = z.Id
                        WHERE mzp.MatchId = @matchId", con);

                    cmd.Parameters.AddWithValue("@matchId", matchId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new MatchZonePrice
                            {
                                Id = reader.GetInt32("Id"),
                                MatchId = reader.GetInt32("MatchId"),
                                ZoneStadeId = reader.GetInt32("ZoneStadeId"),
                                Price = reader.GetDecimal("Price"),
                                Status = reader.GetString("Status"),
                                ZoneStade = new ZoneStade
                                {
                                    Id = reader.GetInt32("ZoneStadeId"),
                                    Name = reader.GetString("ZoneName"),
                                    type = reader.GetString("ZoneType"),
                                    Capacity = reader.GetInt32("ZoneCapacity")
                                }
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors du chargement des zones/prix pour le match {matchId}");
            }
            return list;
        }

        public MatchZonePrice? GetById(int id)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(@"
                        SELECT Id, MatchId, ZoneStadeId, Price, Status
                        FROM MatchZonePrice
                        WHERE Id = @id", con);

                    cmd.Parameters.AddWithValue("@id", id);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new MatchZonePrice
                            {
                                Id = reader.GetInt32("Id"),
                                MatchId = reader.GetInt32("MatchId"),
                                ZoneStadeId = reader.GetInt32("ZoneStadeId"),
                                Price = reader.GetDecimal("Price"),
                                Status = reader.GetString("Status")
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetById({id})");
            }
            return null;
        }

        public bool UpdateMatchZonePrice(MatchZonePrice mzp)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(@"
                        UPDATE MatchZonePrice
                        SET Price = @price, Status = @status
                        WHERE Id = @id", con);

                    cmd.Parameters.AddWithValue("@price", mzp.Price);
                    cmd.Parameters.AddWithValue("@status", mzp.Status ?? "Available");
                    cmd.Parameters.AddWithValue("@id", mzp.Id);

                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                    {
                        _logger?.LogInformation($"MatchZonePrice mis à jour : ID={mzp.Id}");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de la mise à jour de MatchZonePrice ID={mzp.Id}");
                return false;
            }
        }

        public bool DeleteMatchZonePrice(int id)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("DELETE FROM MatchZonePrice WHERE Id = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);
                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                    {
                        _logger?.LogInformation($"MatchZonePrice supprimé : ID={id}");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de la suppression de MatchZonePrice ID={id}");
                return false;
            }
        }

        // Optionnel : Vérifier si une combinaison Match+Zone existe déjà
        public bool ExistsForMatchAndZone(int matchId, int zoneId)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "SELECT COUNT(1) FROM MatchZonePrice WHERE MatchId = @matchId AND ZoneStadeId = @zoneId", con);
                    cmd.Parameters.AddWithValue("@matchId", matchId);
                    cmd.Parameters.AddWithValue("@zoneId", zoneId);
                    return (int)cmd.ExecuteScalar() > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans ExistsForMatchAndZone");
                return false;
            }
        }

        public List<MatchZonePrice> GetAllMatchZonePrices()
        {
            var list = new List<MatchZonePrice>();
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("SELECT Id, MatchId, ZoneStadeId, Price, Status FROM MatchZonePrice", con);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new MatchZonePrice
                            {
                                Id = reader.GetInt32("Id"),
                                MatchId = reader.GetInt32("MatchId"),
                                ZoneStadeId = reader.GetInt32("ZoneStadeId"),
                                Price = reader.GetDecimal("Price"),
                                Status = reader.GetString("Status")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors du chargement de tous les MatchZonePrices");
            }
            return list;
        }

        // NOUVELLE FONCTION : Récupérer les zones par ID de match (avec Dapper)
        public List<MatchZonePrice> GetZonesByMatchId(int matchId)
        {
            try
            {
                using (var connection = new MySqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        SELECT mzp.*, zs.Name as ZoneName, zs.Type as ZoneType, zs.Capacity
                        FROM MatchZonePrice mzp
                        JOIN ZoneStade zs ON mzp.ZoneStadeId = zs.Id
                        WHERE mzp.MatchId = @MatchId 
                        AND mzp.Status != 'Disabled'";

                    var zones = connection.Query<MatchZonePrice, ZoneStade, MatchZonePrice>(
                        sql,
                        (matchZonePrice, zoneStade) =>
                        {
                            matchZonePrice.ZoneStade = zoneStade;
                            return matchZonePrice;
                        },
                        new { MatchId = matchId },
                        splitOn: "Id"
                    ).ToList();

                    return zones;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetZonesByMatchId({matchId})");
                return new List<MatchZonePrice>();
            }
        }

        // Alternative sans Dapper (si vous préférez)
        public List<MatchZonePrice> GetZonesByMatchIdAlternative(int matchId)
        {
            var list = new List<MatchZonePrice>();
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(@"
                        SELECT mzp.Id, mzp.MatchId, mzp.ZoneStadeId, mzp.Price, mzp.Status,
                               zs.Name as ZoneName, zs.Type as ZoneType, zs.Capacity
                        FROM MatchZonePrice mzp
                        JOIN ZoneStade zs ON mzp.ZoneStadeId = zs.Id
                        WHERE mzp.MatchId = @MatchId 
                        AND mzp.Status != 'Disabled'", con);

                    cmd.Parameters.AddWithValue("@MatchId", matchId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new MatchZonePrice
                            {
                                Id = reader.GetInt32("Id"),
                                MatchId = reader.GetInt32("MatchId"),
                                ZoneStadeId = reader.GetInt32("ZoneStadeId"),
                                Price = reader.GetDecimal("Price"),
                                Status = reader.GetString("Status"),
                                ZoneStade = new ZoneStade
                                {
                                    Id = reader.GetInt32("ZoneStadeId"),
                                    Name = reader.GetString("ZoneName"),
                                    type = reader.GetString("ZoneType"),
                                    Capacity = reader.GetInt32("Capacity")
                                }
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetZonesByMatchIdAlternative({matchId})");
            }
            return list;
        }
    }
}