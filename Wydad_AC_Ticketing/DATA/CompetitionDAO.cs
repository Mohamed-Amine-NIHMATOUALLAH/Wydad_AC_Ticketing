using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.DATA
{
    public class CompetitionDAO
    {
        private readonly DBConnection _db;

        public CompetitionDAO(IConfiguration configuration)
        {
            _db = new DBConnection(configuration);
        }

        public CompetitionDAO(DBConnection db)
        {
            _db = db;
        }

        // Get all competitions
        public List<Competition> GetAllCompetitions()
        {
            List<Competition> competitions = new List<Competition>();

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();

                string query = "SELECT Id, Name, Logo, Type, Region FROM Competition";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        competitions.Add(new Competition
                        {
                            id = reader.GetInt32(0),
                            name = reader.GetString(1),
                            logo = reader.IsDBNull(2) ? null : reader.GetSqlBinary(2).Value,
                            type = reader.GetString(3),
                            region = reader.GetString(4)
                        });

                    }
                }
            }

            return competitions;
        }

        // Get competition by ID
        public Competition GetByID(int id)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();

                string query = "SELECT Id, Name, Logo, Type, Region FROM Competition WHERE Id = @Id";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Competition
                            {
                                id = reader.GetInt32(0),
                                name = reader.GetString(1),
                                logo = reader.IsDBNull(2) ? null : reader.GetSqlBinary(2).Value,
                                type = reader.GetString(3),
                                region = reader.GetString(4)
                            };

                        }
                    }
                }
            }

            return null;
        }
        public bool AddCompetition(Competition competition)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                string query = "INSERT INTO Competition (Name, Logo, Type, Region) OUTPUT INSERTED.Id VALUES (@Name, @Logo, @Type, @Region)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = competition.name;
                    cmd.Parameters.Add("@Logo", SqlDbType.VarBinary).Value = (object)competition.logo ?? DBNull.Value;
                    cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = competition.type;
                    cmd.Parameters.Add("@Region", SqlDbType.NVarChar).Value = competition.region;

                    // Exécuter et récupérer l'ID
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        competition.id = Convert.ToInt32(result);
                        return true;
                    }
                    return false;
                }
            }
        }
        public bool nameExists(string name)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                string query = "SELECT COUNT(*) FROM Competition WHERE Name = @Name";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = name;
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0;
                }
            }
        }
        public bool DeleteCompetition(int id)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                string query = "DELETE FROM Competition WHERE Id = @Id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    int rowsAffected = cmd.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
        }
        public bool UpdateCompetition(Competition competition)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                string query = "UPDATE Competition SET Name = @Name, Logo = @Logo, Type = @Type, Region = @Region WHERE Id = @Id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = competition.name;
                    cmd.Parameters.Add("@Logo", SqlDbType.VarBinary).Value = (object)competition.logo ?? DBNull.Value;
                    cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = competition.type;
                    cmd.Parameters.Add("@Region", SqlDbType.NVarChar).Value = competition.region;
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = competition.id;
                    int rowsAffected = cmd.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
        }
    }
}
