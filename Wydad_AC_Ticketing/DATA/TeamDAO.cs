namespace Wydad_AC_Ticketing.DATA
{
    using Microsoft.Extensions.Logging;
    using System.Data;
    using System.Data.SqlClient;
    using Wydad_AC_Ticketing.Models;

    public class TeamDAO
    {
        private readonly DBConnection _db;
        private readonly ILogger<TeamDAO> _logger;
        private object value;
        private IConfiguration config;
        private ILogger<MatchDAO> logger;

        public TeamDAO(IConfiguration config, ILogger<TeamDAO> logger = null)
        {
            _db = new DBConnection(config);
            _logger = logger;
        }

        public TeamDAO(DBConnection db, object value)
        {
            _db = db;
            this.value = value;
        }

        public TeamDAO(IConfiguration config, ILogger<MatchDAO> logger)
        {
            this.config = config;
            this.logger = logger;
        }

        public bool AddTeam(Team t)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();

                    SqlCommand cmd = new SqlCommand(
                        "INSERT INTO Teams (Name, ShortName, Country, Logo, Continent) VALUES (@n, @s, @c, @l, @Continent); SELECT SCOPE_IDENTITY();", con);

                    cmd.Parameters.AddWithValue("@n", t.Name);
                    cmd.Parameters.AddWithValue("@s", t.ShortName);
                    cmd.Parameters.AddWithValue("@c", t.Country);

                    if (t.Logo == null || t.Logo.Length == 0)
                    {
                        cmd.Parameters.AddWithValue("@l", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@l", t.Logo);
                    }

                    if (string.IsNullOrEmpty(t.Continent))
                    {
                        cmd.Parameters.AddWithValue("@Continent", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@Continent", t.Continent);
                    }

                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        t.Id = Convert.ToInt32(result);
                        _logger?.LogInformation($"Équipe ajoutée avec succès: {t.Name} (ID: {t.Id})");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de l'ajout de l'équipe: {t.Name}");
                throw;
            }
        }

        public int GetTeamCount()
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Teams", con);
                    int count = (int)cmd.ExecuteScalar();
                    _logger?.LogInformation($"Nombre total d'équipes: {count}");
                    return count;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans GetTeamCount");
                return 0;
            }
        }

        public bool nameExists(string name)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Teams WHERE Name = @name", con);
                    cmd.Parameters.AddWithValue("@name", name);
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans nameExists");
                return false;
            }
        }

        public Team GetByID(int id)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "SELECT Id, Name, ShortName, Country, Logo, Continent FROM Teams WHERE Id = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var team = new Team
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                ShortName = reader.GetString(reader.GetOrdinal("ShortName")),
                                Country = reader.GetString(reader.GetOrdinal("Country")),
                                Logo = reader.IsDBNull(reader.GetOrdinal("Logo"))
                                    ? null
                                    : (byte[])reader["Logo"],
                                Continent = reader.IsDBNull(reader.GetOrdinal("Continent"))
                                    ? string.Empty
                                    : reader.GetString(reader.GetOrdinal("Continent"))
                            };

                            _logger?.LogInformation($"Équipe récupérée: {team.Name}");
                            return team;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de la récupération de l'équipe avec ID: {id}");
            }
            return null;
        }

        public List<Team> GetAllTeams()
        {
            List<Team> teams = new List<Team>();
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "SELECT Id, Name, ShortName, Country, Logo, Continent FROM Teams ORDER BY Name", con);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var team = new Team
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                ShortName = reader.GetString(reader.GetOrdinal("ShortName")),
                                Country = reader.GetString(reader.GetOrdinal("Country")),
                                Logo = reader.IsDBNull(reader.GetOrdinal("Logo"))
                                    ? null
                                    : (byte[])reader["Logo"],
                                Continent = reader.IsDBNull(reader.GetOrdinal("Continent"))
                                    ? string.Empty
                                    : reader.GetString(reader.GetOrdinal("Continent"))
                            };

                            teams.Add(team);
                        }
                    }
                }

                _logger?.LogInformation($"Nombre d'équipes récupérées: {teams.Count}");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la récupération de toutes les équipes");
            }

            return teams;
        }

        public bool DeleteByID(int id)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("DELETE FROM Teams WHERE Id = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);

                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        _logger?.LogInformation($"Équipe supprimée avec ID: {id}");
                        return true;
                    }

                    _logger?.LogWarning($"Aucune équipe trouvée avec ID: {id}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur lors de la suppression de l'équipe avec ID: {id}");
                return false;
            }
        }
    }
}