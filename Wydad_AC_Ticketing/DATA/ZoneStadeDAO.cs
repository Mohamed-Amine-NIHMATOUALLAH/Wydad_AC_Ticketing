using System.Data.SqlClient;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.DATA
{
    public class ZoneStadeDAO
    {
        private readonly DBConnection _db;
        private readonly ILogger<ZoneStadeDAO> _logger;

        public ZoneStadeDAO(IConfiguration config, ILogger<ZoneStadeDAO> logger = null)
        {
            _db = new DBConnection(config);
            _logger = logger;
            Console.WriteLine("=== ZoneStadeDAO initialisé ===");
        }

        public bool AddZoneStade(ZoneStade z)
        {
            try
            {
                Console.WriteLine("=== AddZoneStade ===");
                Console.WriteLine($"Name: '{z.Name}', type: '{z.type}', Capacity: {z.Capacity}");
                Console.WriteLine($"_db est null? {_db == null}");

                using (SqlConnection con = _db.GetConnection())
                {
                    Console.WriteLine("Tentative d'ouverture de connexion...");
                    con.Open();
                    Console.WriteLine("Connexion ouverte avec succès");

                    SqlCommand cmd = new SqlCommand(
                        "INSERT INTO ZoneStade (Name, Type, Capacity) VALUES (@n, @t, @c); SELECT SCOPE_IDENTITY();", con);
                    cmd.Parameters.AddWithValue("@n", z.Name ?? "");
                    cmd.Parameters.AddWithValue("@t", z.type ?? "");
                    cmd.Parameters.AddWithValue("@c", z.Capacity);

                    Console.WriteLine($"Paramètres: @n='{z.Name}', @t='{z.type}', @c={z.Capacity}");
                    Console.WriteLine("Exécution de la commande SQL...");

                    var result = cmd.ExecuteScalar();
                    Console.WriteLine($"Résultat ExecuteScalar: {result}");

                    if (result != null && result != DBNull.Value)
                    {
                        z.Id = Convert.ToInt32(result);
                        _logger?.LogInformation($"ZoneStade ajoutée avec succès: {z.Name} (ID: {z.Id})");
                        Console.WriteLine($"ID généré: {z.Id}");
                        return true;
                    }

                    Console.WriteLine("result est null ou DBNull");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("=== ERREUR AddZoneStade ===");
                Console.WriteLine($"Type: {ex.GetType().Name}");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"InnerException: {ex.InnerException.Message}");
                }
                _logger?.LogError(ex, "Erreur lors de l'ajout de la ZoneStade");
                return false;
            }
        }

        public bool nameExists(string name)
        {
            try
            {
                Console.WriteLine($"=== nameExists: '{name}' ===");
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "SELECT COUNT(*) FROM ZoneStade WHERE Name = @n", con);
                    cmd.Parameters.AddWithValue("@n", name);
                    int count = (int)cmd.ExecuteScalar();
                    Console.WriteLine($"Nombre trouvé: {count}");
                    return count > 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== ERREUR nameExists ===");
                Console.WriteLine($"Message: {ex.Message}");
                _logger?.LogError(ex, "Erreur lors de la vérification de l'existence du nom de la ZoneStade");
                return false;
            }
        }

        public List<ZoneStade> GetAllZones()
        {
            List<ZoneStade> zones = new List<ZoneStade>();
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("SELECT Id, Name, Type, Capacity FROM ZoneStade", con);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ZoneStade z = new ZoneStade
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                type = reader.GetString(2),
                                Capacity = reader.GetInt32(3)
                            };
                            zones.Add(z);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la récupération des zones de stade");
            }
            return zones;
        }

        public ZoneStade GetByID(int id)
        {
            ZoneStade zone = null;
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("SELECT Id, Name, Type, Capacity FROM ZoneStade WHERE Id = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            zone = new ZoneStade
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                type = reader.GetString(2),
                                Capacity = reader.GetInt32(3)
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la récupération de la ZoneStade par ID");
            }
            return zone;
        }

        public bool DeleteZoneStade(int id)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand("DELETE FROM ZoneStade WHERE Id = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);
                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected > 0)
                    {
                        _logger?.LogInformation($"ZoneStade supprimée avec succès: ID {id}");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la suppression de la ZoneStade");
                return false;
            }
        }

        public bool UpdateZoneStade(ZoneStade z)
        {
            try
            {
                using (SqlConnection con = _db.GetConnection())
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(
                        "UPDATE ZoneStade SET Name = @n, Type = @t, Capacity = @c WHERE Id = @id", con);
                    cmd.Parameters.AddWithValue("@n", z.Name);
                    cmd.Parameters.AddWithValue("@t", z.type);
                    cmd.Parameters.AddWithValue("@c", z.Capacity);
                    cmd.Parameters.AddWithValue("@id", z.Id);
                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected > 0)
                    {
                        _logger?.LogInformation($"ZoneStade mise à jour avec succès: {z.Name} (ID: {z.Id})");
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de la mise à jour de la ZoneStade");
                return false;
            }
        }
    }
}