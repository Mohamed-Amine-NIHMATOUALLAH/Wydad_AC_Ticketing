namespace Wydad_AC_Ticketing.Models
{
        public class Team
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string ShortName { get; set; }
            public string Country { get; set; }
            public byte[] Logo { get; set; }
            public string Continent { get; set; }

        public Team() { }

            public Team(string name, string shortName, string country, byte[] logoBytes, string continent)
            {
                Name = name;
                ShortName = shortName;
                Country = country;
                Logo = logoBytes;
                Continent = continent;
            }
        }
    }

