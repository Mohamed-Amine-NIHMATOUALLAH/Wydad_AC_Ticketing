namespace Wydad_AC_Ticketing.DATA
{
    using Microsoft.Extensions.Logging;
    using System.Data.SqlClient;
    using Wydad_AC_Ticketing.Models;

    public class MatchDAO
    {
        private readonly DBConnection _db;
        private readonly ILogger<MatchDAO> _logger;
        private readonly TeamDAO _teamDAO;
        private readonly CompetitionDAO _competitionDAO;

        public MatchDAO(IConfiguration config, ILogger<MatchDAO> logger = null)
        {
            _db = new DBConnection(config);
            _logger = logger;
            _teamDAO = new TeamDAO(config, logger);
            _competitionDAO = new CompetitionDAO(config);
        }

        public bool AddMatch(Match match)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "INSERT INTO Match (TeamHomeId, TeamVisitorId, MatchDateTime, MatchLocation, CompetitionId, Photo) VALUES (@homeId, @visitorId, @date, @location, @compId, @photo); SELECT SCOPE_IDENTITY();", con);

                    cmd.Parameters.AddWithValue("@homeId", match.TeamHome.Id);
                    cmd.Parameters.AddWithValue("@visitorId", match.TeamVisitor.Id);
                    cmd.Parameters.AddWithValue("@date", match.MatchDateTime);
                    cmd.Parameters.AddWithValue("@location", match.MatchLocation);
                    cmd.Parameters.AddWithValue("@compId", match.Competition.id);
                    cmd.Parameters.AddWithValue("@photo", match.Photo ?? (object)DBNull.Value);

                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        match.Id = Convert.ToInt32(result);
                        _logger?.LogInformation($"Match ajouté avec succès (ID: {match.Id})");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de l'ajout du match");
                throw;
            }
        }

        public bool matchExists(Team teamHome, Team teamVisitor)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "SELECT COUNT(*) FROM Match WHERE TeamHomeId = @homeId AND TeamVisitorId = @visitorId", con);

                    cmd.Parameters.AddWithValue("@homeId", teamHome.Id);
                    cmd.Parameters.AddWithValue("@visitorId", teamVisitor.Id);

                    int count = (int)cmd.ExecuteScalar();
                    return count > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans matchExists");
                return false;
            }
        }

        public List<Match> GetAllMatches()
        {
            List<Match> matches = new List<Match>();
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        @"SELECT 
    m.Id, m.MatchDateTime, m.MatchLocation, m.Photo,

    th.Id as HomeId, th.Name as HomeName, th.ShortName as HomeShortName, 
    th.Country as HomeCountry, th.Logo AS HomeLogo,

    tv.Id as VisitorId, tv.Name as VisitorName, tv.ShortName as VisitorShortName, 
    tv.Country as VisitorCountry, tv.Logo AS VisitorLogo,

    c.Id as CompId, c.Name as CompName, c.Type as CompType, 
    c.Region as CompRegion, c.Logo AS CompLogo
FROM Match m
JOIN Teams th ON m.TeamHomeId = th.Id
JOIN Teams tv ON m.TeamVisitorId = tv.Id
JOIN Competition c ON m.CompetitionId = c.Id
ORDER BY m.MatchDateTime DESC;

", con);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var match = new Match
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                MatchDateTime = reader.GetDateTime(reader.GetOrdinal("MatchDateTime")),
                                MatchLocation = reader.GetString(reader.GetOrdinal("MatchLocation")),
                                Photo = reader.IsDBNull(reader.GetOrdinal("Photo")) ? null : (byte[])reader["Photo"],
                                TeamHome = new Team
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("HomeId")),
                                    Name = reader.GetString(reader.GetOrdinal("HomeName")),
                                    ShortName = reader.GetString(reader.GetOrdinal("HomeShortName")),
                                    Country = reader.GetString(reader.GetOrdinal("HomeCountry")),
                                    Logo = reader.IsDBNull(reader.GetOrdinal("HomeLogo")) ? null : (byte[])reader["HomeLogo"]
                                },

                                TeamVisitor = new Team
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("VisitorId")),
                                    Name = reader.GetString(reader.GetOrdinal("VisitorName")),
                                    ShortName = reader.GetString(reader.GetOrdinal("VisitorShortName")),
                                    Country = reader.GetString(reader.GetOrdinal("VisitorCountry")),
                                    Logo = reader.IsDBNull(reader.GetOrdinal("VisitorLogo")) ? null : (byte[])reader["VisitorLogo"]
                                },

                                Competition = new Competition
                                {
                                    id = reader.GetInt32(reader.GetOrdinal("CompId")),
                                    name = reader.GetString(reader.GetOrdinal("CompName")),
                                    type = reader.GetString(reader.GetOrdinal("CompType")),
                                    region = reader.GetString(reader.GetOrdinal("CompRegion")),
                                    logo = reader.IsDBNull(reader.GetOrdinal("CompLogo")) ? null : (byte[])reader["CompLogo"]
                                }

                            };

                            matches.Add(match);
                        }
                    }
                }
                _logger?.LogInformation($"Nombre de matches récupérés: {matches.Count}");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la récupération des matches");
            }
            return matches;
        }

        public bool DeleteMatch(int id)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("DELETE FROM Match WHERE Id = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);

                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        _logger?.LogInformation($"Match supprimé avec ID: {id}");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de la suppression du match avec ID: {id}");
                return false;
            }
        }

        public Match GetMatchById(int id)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        @"SELECT 
                    m.Id, 
                    m.MatchDateTime, 
                    m.MatchLocation, 
                    m.Photo,

                    th.Id AS HomeId, 
                    th.Name AS HomeName, 
                    th.ShortName AS HomeShortName, 
                    th.Country AS HomeCountry, 
                    th.Logo AS HomeLogo,

                    tv.Id AS VisitorId, 
                    tv.Name AS VisitorName, 
                    tv.ShortName AS VisitorShortName, 
                    tv.Country AS VisitorCountry, 
                    tv.Logo AS VisitorLogo,

                    c.Id AS CompId, 
                    c.Name AS CompName, 
                    c.Type AS CompType, 
                    c.Region AS CompRegion,
                    c.Logo AS CompLogo

                FROM Match m
                JOIN Teams th ON m.TeamHomeId = th.Id
                JOIN Teams tv ON m.TeamVisitorId = tv.Id
                JOIN Competition c ON m.CompetitionId = c.Id
                WHERE m.Id = @id", con);

                    cmd.Parameters.AddWithValue("@id", id);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null; // Aucun match trouvé

                        return new Match
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            MatchDateTime = reader.GetDateTime(reader.GetOrdinal("MatchDateTime")),
                            MatchLocation = reader.GetString(reader.GetOrdinal("MatchLocation")),
                            Photo = reader.IsDBNull(reader.GetOrdinal("Photo")) ? null : (byte[])reader["Photo"],

                            TeamHome = new Team
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("HomeId")),
                                Name = reader.GetString(reader.GetOrdinal("HomeName")),
                                ShortName = reader.GetString(reader.GetOrdinal("HomeShortName")),
                                Country = reader.GetString(reader.GetOrdinal("HomeCountry")),
                                Logo = reader.IsDBNull(reader.GetOrdinal("HomeLogo")) ? null : (byte[])reader["HomeLogo"]
                            },

                            TeamVisitor = new Team
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("VisitorId")),
                                Name = reader.GetString(reader.GetOrdinal("VisitorName")),
                                ShortName = reader.GetString(reader.GetOrdinal("VisitorShortName")),
                                Country = reader.GetString(reader.GetOrdinal("VisitorCountry")),
                                Logo = reader.IsDBNull(reader.GetOrdinal("VisitorLogo")) ? null : (byte[])reader["VisitorLogo"]
                            },

                            Competition = new Competition
                            {
                                id = reader.GetInt32(reader.GetOrdinal("CompId")),
                                name = reader.GetString(reader.GetOrdinal("CompName")),
                                type = reader.GetString(reader.GetOrdinal("CompType")),
                                region = reader.GetString(reader.GetOrdinal("CompRegion")),
                                logo = reader.IsDBNull(reader.GetOrdinal("CompLogo")) ? null : (byte[])reader["CompLogo"]
                            }
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de GetMatchById({id})");
                return null;
            }
        }

        public bool UpdateMatch(Match match)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();

                    SqlCommand cmd = new SqlCommand(
                        @"UPDATE Match 
                  SET 
                      TeamHomeId = @homeId, 
                      TeamVisitorId = @visitorId, 
                      MatchDateTime = @date, 
                      MatchLocation = @location, 
                      CompetitionId = @compId, 
                      Photo = @photo
                  WHERE Id = @id", con);

                    cmd.Parameters.Add("@homeId", System.Data.SqlDbType.Int).Value = match.TeamHome.Id;
                    cmd.Parameters.Add("@visitorId", System.Data.SqlDbType.Int).Value = match.TeamVisitor.Id;
                    cmd.Parameters.Add("@date", System.Data.SqlDbType.DateTime).Value = match.MatchDateTime;
                    cmd.Parameters.Add("@location", System.Data.SqlDbType.NVarChar).Value = match.MatchLocation;
                    cmd.Parameters.Add("@compId", System.Data.SqlDbType.Int).Value = match.Competition.id;
                    cmd.Parameters.Add("@photo", System.Data.SqlDbType.VarBinary).Value = (object?)match.Photo ?? DBNull.Value;
                    cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = match.Id;

                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        _logger?.LogInformation($"Match mis à jour avec succès (ID: {match.Id})");
                        return true;
                    }

                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de la mise à jour du match avec ID: {match.Id}");
                return false;
            }
        }


    }
}