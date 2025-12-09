using Microsoft.Extensions.Configuration;
using System.Data.SqlClient;

namespace Wydad_AC_Ticketing.DATA
{
    public class DBConnection
    {
        private readonly string _connectionString;

        public DBConnection(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }
 
    // Méthode pour créer la table si elle n'existe pas
        public void EnsureTeamsTableExists()
        {
            using (var con = GetConnection())
            {
                con.Open();

                string checkTableSql = @"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Teams' AND xtype='U')
                    BEGIN
                        CREATE TABLE [Teams] (
                            [Id]        INT            IDENTITY (1, 1) NOT NULL,
                            [Name]      NVARCHAR (100) NOT NULL,
                            [ShortName] NVARCHAR (50)  NOT NULL,
                            [Country]   NVARCHAR (50)  NOT NULL,
                            [Logo]      NVARCHAR (MAX) NOT NULL,
                            PRIMARY KEY CLUSTERED ([Id] ASC)
                        );
                        PRINT 'Table Teams créée avec succès';
                    END";

                var cmd = new SqlCommand(checkTableSql, con);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
